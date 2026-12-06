using Eqlio.Core.Data;
using Eqlio.Core.Documents;
using Eqlio.Core.Evidence;
using Eqlio.Core.Flows;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Crawling;
using Eqlio.Scanner.Documents;
using Eqlio.Scanner.Flows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using Npgsql;

namespace Eqlio.Scanner;

/// <summary>
/// One run of a claimed scan. The pages of the scan are its queue: every page found is stored before it is
/// visited, so a run that stops half-way can be resumed by the next one.
/// </summary>
/// <remarks>
/// The start page is checked first; in a site scan the sitemap is read next and then the remaining pages are
/// checked by as many browser contexts as the scan's concurrency allows. Pages found by following links are
/// queued as they are found. The database context is shared, so every database call holds <see cref="_dbLock"/>.
/// </remarks>
internal sealed partial class SiteCrawl : IAsyncDisposable
{
    private const int MaxSitemapFiles = 50;
    private const int MaxSitemapNesting = 3;
    private const int MaxSitemapEntries = 50_000;
    private static readonly TimeSpan MaxCrawlDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan MonitorInterval = TimeSpan.FromSeconds(1);

    private readonly EqlioDbContext _db;
    private readonly PageScanner _scanner;
    private readonly EvidenceStore _evidence;
    private readonly ILogger _logger;
    private readonly Scan _scan;
    private readonly ScanSettings _settings;
    private readonly bool _site;
    private readonly PathFilter _filter;
    private readonly IReadOnlyList<ScanViewport> _viewports;
    private readonly SiteAccess? _access;

    private readonly SemaphoreSlim _dbLock = new(1, 1);
    private readonly SemaphoreSlim _sessionLock = new(1, 1);
    private readonly Lock _state = new();
    private readonly HashSet<string> _origins = new(StringComparer.Ordinal);
    private readonly HashSet<string> _known = new(StringComparer.Ordinal);
    private readonly Queue<QueuedPage> _queue = new();
    private readonly SemaphoreSlim _available = new(0);
    private readonly Dictionary<string, Task<(RobotsTxt Robots, ScanProblem? Problem)>> _robots = new(StringComparer.Ordinal);

    /// <summary>Documents listed so far by address; only read and changed inside a save, which holds <see cref="_dbLock"/>.</summary>
    private readonly Dictionary<string, ScanDocument> _documents = new(StringComparer.Ordinal);

    private SiteFetcher? _fetcher;
    private RequestGate _gate = null!;
    private int _budgetUsed;
    private int _robotsRecorded;
    private int _nextSequence;
    private int _active;
    private bool _limitReached;
    private bool _limitSaved;
    private string? _engineVersion;
    private IReadOnlyDictionary<string, EngineRule> _rules = null!;
    private string[] _ruleIds = [];

    /// <summary>The keyboard rules among <see cref="_ruleIds"/>, run by pressing Tab through each page in the first viewport.</summary>
    private IReadOnlySet<string> _keyboardRules = new HashSet<string>();

    /// <summary>The layout rules among <see cref="_ruleIds"/>, run by changing each page in the first viewport.</summary>
    private IReadOnlySet<string> _layoutRules = new HashSet<string>();

    /// <summary>The extra modes each page is checked in, in the first viewport, and the rules run in them.</summary>
    private Modes.ModePlan? _modes;
    private StopReason _stopReason;
    private CancellationTokenSource? _stop;
    private ScanProblem? _sessionProblem;
    private bool _signInRejected;
    private readonly FlowPlan? _flows;
    private readonly List<FlowStepResult> _flowResults = [];
    private ScanProblem? _flowProblem;

    /// <param name="access">The project's sign-in details; null when the site is scanned signed out.</param>
    /// <param name="flows">The flows the scan runs: the project's sign-in flow and, for a flow scan, its journey.</param>
    public SiteCrawl(
        EqlioDbContext db, PageScanner scanner, EvidenceStore evidence, Scan scan, ILogger logger, SiteAccess? access = null, FlowPlan? flows = null)
    {
        _access = access;
        _flows = flows;
        _db = db;
        _evidence = evidence;
        _scanner = scanner;
        _scan = scan;
        _logger = logger;
        _settings = scan.Settings;
        _site = scan.Mode == ScanMode.Site;
        _filter = new PathFilter(_settings.IncludePatterns, _settings.ExcludePatterns);
        _viewports = ScanViewport.ForSettings(_settings);
        _engineVersion = scan.EngineVersion;
    }

    private enum StopReason
    {
        None,
        Cancelled,
        Deleted,

        /// <summary>Another worker took the scan over because this one stopped renewing it in time.</summary>
        LostLease,

        /// <summary>The site signed the scan out half-way: a page and the start page both looked signed out.</summary>
        SessionLost,
    }

    public async Task RunAsync(CancellationToken shutdown)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(shutdown);
        _stop = stop;
        using var monitorStop = new CancellationTokenSource();
        var monitor = MonitorAsync(stop, monitorStop.Token);

        Exception? failure = null;
        try
        {
            await CrawlAsync(stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested || _stopReason == StopReason.Deleted)
        {
            // Cancelled, deleted or shutting down; handled below.
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            await monitorStop.CancelAsync();
            await monitor;
        }

        switch (_stopReason)
        {
            case StopReason.Deleted:
                // Screenshots written after the scan was deleted would otherwise stay behind.
                _evidence.DeleteScan(_scan.Id);
                _logger.LogInformation("Scan {ScanId} was deleted while it ran", _scan.Id);
                return;
            case StopReason.LostLease:
                _logger.LogWarning("Scan {ScanId} was taken over by another worker; this run stops", _scan.Id);
                return;
            case StopReason.SessionLost:
                // Like an interrupted scan: what was checked stays, but the scan did not see the whole site.
                await SaveLimitAsync();
                await WithDbAsync(() => ScanStore.FinishStoppedAsync(_db, _scan.Id, ScanStatus.Interrupted, _sessionProblem));
                await SaveEngineVersionAsync();
                _logger.LogWarning("Scan {ScanId} stopped because the site's session ended: {Problem}", _scan.Id, _sessionProblem?.Message);
                return;
            case StopReason.Cancelled:
                await SaveLimitAsync();
                await WithDbAsync(() => ScanStore.FinishStoppedAsync(_db, _scan.Id, ScanStatus.Cancelled, null));
                await SaveEngineVersionAsync();
                _logger.LogInformation("Scan {ScanId} was cancelled", _scan.Id);
                return;
        }

        if (shutdown.IsCancellationRequested)
        {
            // The worker is stopping: hand the scan back so the next worker resumes it at once.
            await SaveLimitAsync();
            await WithDbAsync(() => ScanStore.ReleaseAsync(_db, _scan.Id));
            _logger.LogInformation("Scan {ScanId} paused for a worker shutdown", _scan.Id);
            throw new OperationCanceledException(shutdown);
        }

        if (failure is null && _flowProblem is not null)
        {
            // A step of a flow failed: the scan says at which step and why; states checked before keep their results.
            await WithDbAsync(() => ScanStore.FinishStoppedAsync(_db, _scan.Id, ScanStatus.Failed, _flowProblem));
            await SaveEngineVersionAsync();
            _logger.LogWarning("Scan {ScanId} stopped: {Problem}", _scan.Id, _flowProblem.Message);
            return;
        }

        if (failure is not null)
        {
            _logger.LogError(failure, "Scan {ScanId} failed", _scan.Id);
            await WithDbAsync(() => ScanStore.FinishStoppedAsync(_db, _scan.Id, ScanStatus.Failed, ScanProblem.Of(ScanProblemCode.InternalError)));
            return;
        }

        await FinishAsync();
    }

    private async Task CrawlAsync(CancellationToken token)
    {
        await LoadRulesAsync();

        if (_scan.Mode == ScanMode.Flow)
        {
            await RunFlowScanAsync(token);
            return;
        }

        if (_flows?.SignIn is not null)
        {
            // The sign-in flow runs once; every browser context of the scan starts with the session it left.
            await using var slot = await _scanner.OpenSlotAsync(_access);
            if (!await SignInAsync(slot, verify: false, token))
            {
                return;
            }
        }

        if (_site)
        {
            _fetcher = new SiteFetcher(_scanner.Policy, await _scanner.GetUserAgentAsync(), _logger, _access);
        }

        await LoadAsync(token);

        if (_site && _settings.RespectRobotsTxt && _robots.Count > 0)
        {
            var (robots, _) = await RobotsForAsync(_origins.First());
            if (robots.CrawlDelay is { } crawlDelay)
            {
                var delay = TimeSpan.FromMilliseconds(_settings.RequestDelayMs);
                var requested = crawlDelay < MaxCrawlDelay ? crawlDelay : MaxCrawlDelay;
                _gate = new RequestGate(requested > delay ? requested : delay);
            }
        }

        // The start page goes first: its links and its final address (after redirects) shape the rest of the crawl.
        QueuedPage? start;
        lock (_state)
        {
            start = _queue.Count > 0 && _queue.Peek().Sequence == 0 ? _queue.Dequeue() : null;
        }

        if (start is not null)
        {
            // Taken out of the queue by hand, so take its signal too.
            await _available.WaitAsync(CancellationToken.None);
        }

        if (start is not null)
        {
            await using var slot = await _scanner.OpenSlotAsync(_access);
            await ProcessAsync(slot, start, token);
        }

        if (_signInRejected)
        {
            // Every other page would be refused the same way; the scan fails with the start page's reason.
            return;
        }

        if (_site && _settings.UseSitemap)
        {
            await ReadSitemapsAsync(token);
        }

        await RunWorkersAsync(token);

        if (_site)
        {
            await CheckDocumentsAsync(token);
            await CheckLinksAsync(token);
        }
    }

    /// <summary>
    /// Runs the project's sign-in flow on a page of its own and keeps the session it leaves for the rest of the scan.
    /// With <paramref name="verify"/> (a sign-in flow tried on its own), the project's home address is opened
    /// afterwards to see whether the site took the session.
    /// </summary>
    /// <returns>False when a step failed; <see cref="_flowProblem"/> says which.</returns>
    private async Task<bool> SignInAsync(BrowserSlot slot, bool verify, CancellationToken token)
    {
        var page = await slot.OpenLivePageAsync(_viewports[0]);
        try
        {
            await using var cancel = token.Register(() => _ = page.CloseAsync());
            var runner = new FlowRunner(slot, page, _flows!.BaseUrl, _logger);
            runner.AddSecrets(_flows.SignInSecrets);
            var signedIn = await RunStepsAsync(runner, _flows.SignIn!, _flows.SignInSecrets, scanState: null, token);
            if (signedIn && verify)
            {
                signedIn = await RunStepAsync(runner, _flows.SignIn!, new FlowStep(FlowAction.Verify, Url: _flows.BaseUrl), _flows.SignIn!.Steps.Count,
                    () => runner.VerifySignedInAsync(token), remaining: []);
            }

            if (signedIn && _access is not null)
            {
                _access.StorageState = await page.Context.StorageStateAsync();
            }

            await SaveFlowStepsAsync();
            return signedIn;
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            throw new OperationCanceledException(token);
        }
        finally
        {
            await ClosePageAsync(page);
        }
    }

    /// <summary>
    /// A flow scan: the sign-in flow if the project has one, then the journey's steps on the same page, each scan step
    /// checking the page as a state of its own. Trying the sign-in flow alone runs it and checks the session.
    /// A resumed flow scan starts again from its first step.
    /// </summary>
    private async Task RunFlowScanAsync(CancellationToken token)
    {
        await WithDbAsync(() => _db.ScanPages.Where(page => page.ScanId == _scan.Id).ExecuteDeleteAsync(CancellationToken.None));
        _evidence.DeleteScan(_scan.Id);

        if (_flows is null || (_flows.Journey is null && _flows.SignIn is null))
        {
            _flowProblem = ScanProblem.Of(ScanProblemCode.FlowNotFound);
            return;
        }

        await using var slot = await _scanner.OpenSlotAsync(_access);
        if (_flows.Journey is null)
        {
            await SignInAsync(slot, verify: true, token);
            return;
        }

        var page = await slot.OpenLivePageAsync(_viewports[0]);
        try
        {
            await using var cancel = token.Register(() => _ = page.CloseAsync());
            var runner = new FlowRunner(slot, page, _flows.BaseUrl, _logger);
            runner.AddSecrets(_flows.SignInSecrets);
            runner.AddSecrets(_flows.JourneySecrets);
            var sequence = 0;
            if (_flows.SignIn is null || await RunStepsAsync(runner, _flows.SignIn, _flows.SignInSecrets, scanState: null, token))
            {
                await RunStepsAsync(runner, _flows.Journey, _flows.JourneySecrets, (step, _) => CheckStateAsync(slot, runner, step, sequence++, token), token);
            }

            await SaveFlowStepsAsync();
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            throw new OperationCanceledException(token);
        }
        finally
        {
            await ClosePageAsync(page);
        }
    }

    /// <summary>Checks the page as it is at a scan step and stores it as a page state of the scan.</summary>
    private async Task<ScanProblem?> CheckStateAsync(BrowserSlot slot, FlowRunner runner, FlowStep step, int sequence, CancellationToken token)
    {
        var state = step.State!;
        var url = StateUrl(runner.Scrub(runner.Page.Url)!, state);
        var page = new ScanPage { ScanId = _scan.Id, Url = url, State = state, Depth = 0, Sequence = sequence, Status = ScanPageStatus.Running };
        await SavePagesAsync([page]);
        var queued = new QueuedPage(page.Id, url, 0, sequence);

        PageVisit visit;
        try
        {
            visit = runner.Scrub(await slot.CheckLiveAsync(runner.Page, _viewports[0], _ruleIds, runner.Secrets, _settings.FullPageScreenshots, token));
        }
        catch (PlaywrightException exception) when (!token.IsCancellationRequested)
        {
            _logger.LogWarning("Checking the state {State} of scan {ScanId} failed: {Error}", state, _scan.Id, runner.Scrub(exception.Message.Split('\n')[0]));
            visit = PageVisit.Failed(ScanPageReason.LoadFailed, ScanProblem.Of(ScanProblemCode.CheckFailed));
        }

        var issues = visit.Issues?.ToList() ?? [];
        var screenshots = new Dictionary<ScanIssue, byte[]>(visit.Screenshots ?? new Dictionary<ScanIssue, byte[]>(), ReferenceEqualityComparer.Instance);
        var screenshotPath = await WriteScreenshotsAsync(queued, issues, screenshots, visit.FullPageScreenshot);
        await SaveVisitAsync(queued, visit with { Issues = issues }, visit.Status == ScanPageStatus.Completed ? [_viewports[0].Name] : [], [], screenshotPath);
        return visit.Status == ScanPageStatus.Completed ? null : visit.Problem;
    }

    /// <summary>
    /// The address a page state is stored under: the page's address with <c>#state=</c> and the state's name, so
    /// states on one address stay apart and match the same state of an earlier run.
    /// </summary>
    internal static string StateUrl(string pageUrl, string state)
    {
        var hash = pageUrl.IndexOf('#', StringComparison.Ordinal);
        var address = hash >= 0 ? pageUrl[..hash] : pageUrl;
        var fragment = "#state=" + Uri.EscapeDataString(state);
        return (address.Length + fragment.Length > ScanUrl.MaxLength ? address[..(ScanUrl.MaxLength - fragment.Length)] : address) + fragment;
    }

    /// <summary>
    /// Runs the steps of <paramref name="flow"/>, recording each; a scan step is handed to <paramref name="scanState"/>.
    /// Stops at the first step that fails, with a screenshot of the page then.
    /// </summary>
    private async Task<bool> RunStepsAsync(
        FlowRunner runner, UserFlow flow, FlowSecrets? secrets, Func<FlowStep, int, Task<ScanProblem?>>? scanState, CancellationToken token)
    {
        for (var index = 0; index < flow.Steps.Count; index++)
        {
            var step = flow.Steps[index];
            var at = index;
            var ok = await RunStepAsync(
                runner,
                flow,
                step,
                index,
                () => step.Action == FlowAction.Scan
                    ? scanState?.Invoke(step, at) ?? Task.FromResult<ScanProblem?>(null)
                    : runner.RunAsync(step, flow, secrets, token),
                flow.Steps.Skip(index + 1).Select((rest, offset) => (rest, index + 1 + offset)));
            if (!ok)
            {
                return false;
            }
        }

        return true;
    }

    private async Task<bool> RunStepAsync(
        FlowRunner runner, UserFlow flow, FlowStep step, int index, Func<Task<ScanProblem?>> run, IEnumerable<(FlowStep Step, int Index)> remaining)
    {
        var clock = FlowRunner.Clock();
        var problem = await run();
        var duration = (int)clock.ElapsedMilliseconds;
        var url = Truncate(runner.Scrub(runner.Page.Url), ScanUrl.MaxLength);
        var description = Truncate(runner.Scrub(step.Describe()), 500) ?? string.Empty;
        if (problem is null)
        {
            _flowResults.Add(new FlowStepResult(flow.Kind, index, step.Action, description, FlowStepStatus.Passed, url, duration));
            return true;
        }

        string? screenshot = null;
        if (await runner.CaptureFailureAsync(_viewports[0]) is { } image)
        {
            try
            {
                screenshot = await _evidence.WriteAsync(EvidenceStore.FlowPathFor(_scan.Id, _flowResults.Count), image, CancellationToken.None);
            }
            catch (IOException exception)
            {
                _logger.LogWarning(exception, "Storing the screenshot of a failed flow step of scan {ScanId} failed", _scan.Id);
            }
        }

        _flowResults.Add(new FlowStepResult(flow.Kind, index, step.Action, description, FlowStepStatus.Failed, url, duration, problem, screenshot));
        foreach (var (rest, restIndex) in remaining)
        {
            _flowResults.Add(new FlowStepResult(flow.Kind, restIndex, rest.Action, Truncate(runner.Scrub(rest.Describe()), 500) ?? string.Empty, FlowStepStatus.NotRun));
        }

        _flowProblem = ScanProblem.Of(
            ScanProblemCode.FlowStepFailed, ("flow", flow.Name), ("step", index + 1), ("action", step.Action));
        await SaveFlowStepsAsync();
        return false;
    }

    private Task SaveFlowStepsAsync()
    {
        var results = _flowResults.ToList();
        return WithDbAsync(() => _db.Scans
            .Where(scan => scan.Id == _scan.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(scan => scan.FlowSteps, results), CancellationToken.None));
    }

    private static async Task ClosePageAsync(Microsoft.Playwright.IPage page)
    {
        try
        {
            await page.CloseAsync();
        }
        catch (PlaywrightException)
        {
            // Already closed.
        }
    }

    /// <summary>Stores the engine's rule catalog if it is new and picks the rules the scan's WCAG version and level ask for.</summary>
    private async Task LoadRulesAsync()
    {
        var build = await _scanner.GetRuleCatalogAsync();
        _rules = await WithDbAsync(() => RuleCatalogStore.EnsureAsync(_db, build.Catalog, CancellationToken.None));
        _ruleIds = RuleSelection.Select(_rules.Values, _settings.WcagVersion, _settings.WcagLevel);

        // Keyboard rules run only when the project has them on, and never on the pages of a user flow, which are
        // checked as the flow left them; rules that do not run must not mark their issues fixed.
        if (!_settings.KeyboardChecks || _scan.Mode == ScanMode.Flow)
        {
            _ruleIds = [.. _ruleIds.Where(id => !KeyboardRules.IsKeyboardRule(id))];
        }

        // Layout rules likewise: a flow's page state cannot be narrowed or zoomed without changing it.
        if (!_settings.LayoutChecks || _scan.Mode == ScanMode.Flow)
        {
            _ruleIds = [.. _ruleIds.Where(id => !LayoutRules.IsLayoutRule(id))];
        }

        // The extra modes likewise; without them their rules do not run (docs/display-modes.md).
        var modes = _scan.Mode == ScanMode.Flow ? [] : ProjectRules.OrderModes(_settings.Modes).Where(m => m != ProjectRules.DefaultMode).ToList();
        if (modes.Count == 0)
        {
            _ruleIds = [.. _ruleIds.Where(id => !ModeRules.IsModeRule(id))];
        }
        else
        {
            if (!modes.Contains(ProjectRules.ReducedMotionMode))
            {
                _ruleIds = [.. _ruleIds.Where(id => id != ModeRules.ReducedMotion)];
            }

            if (!modes.Contains(ProjectRules.ForcedColorsMode))
            {
                _ruleIds = [.. _ruleIds.Where(id => id != ModeRules.ForcedColorsVisibility)];
            }
        }

        _keyboardRules = _ruleIds.Where(KeyboardRules.IsKeyboardRule).ToHashSet(StringComparer.Ordinal);
        _layoutRules = _ruleIds.Where(LayoutRules.IsLayoutRule).ToHashSet(StringComparer.Ordinal);
        _modes = modes.Count == 0
            ? null
            : new Modes.ModePlan(
                modes,
                [.. _ruleIds.Where(ScanIssue.ContrastRules.Contains)],
                _ruleIds.Where(id => ModeRules.IsModeRule(id) || (id == KeyboardRules.FocusVisible && _keyboardRules.Contains(id)))
                    .ToHashSet(StringComparer.Ordinal));
        _engineVersion = build.Catalog.EngineVersion;
        await SaveEngineVersionAsync();
    }

    /// <summary>Reads the pages stored so far; a fresh scan gets its start page.</summary>
    private async Task LoadAsync(CancellationToken token)
    {
        var startUri = new Uri(_scan.Url);
        _origins.Add(CrawlUrl.Origin(startUri));

        var pages = await WithDbAsync(() => _db.ScanPages
            .AsNoTracking()
            .Where(page => page.ScanId == _scan.Id)
            .OrderBy(page => page.Sequence)
            .Select(page => new { page.Id, page.Url, page.FinalUrl, page.Depth, page.Sequence, page.Status, page.Reason })
            .ToListAsync(token));

        _gate = new RequestGate(TimeSpan.FromMilliseconds(_settings.RequestDelayMs));

        if (_site)
        {
            var documents = await WithDbAsync(() => _db.ScanDocuments
                .AsNoTracking()
                .Where(document => document.ScanId == _scan.Id)
                .Select(document => new ScanDocument { Id = document.Id, Url = document.Url, Type = document.Type })
                .ToListAsync(token));
            foreach (var document in documents)
            {
                _documents[document.Url] = document;
            }

            await LoadLinksAsync(token);
        }

        foreach (var page in pages)
        {
            _known.Add(page.Url);
            _nextSequence = Math.Max(_nextSequence, page.Sequence + 1);
            if (page.Reason == ScanPageReason.Robots)
            {
                _robotsRecorded++;
            }
            else
            {
                _budgetUsed++;
            }

            if (page.Sequence == 0 && _site && page.FinalUrl is not null && Uri.TryCreate(page.FinalUrl, UriKind.Absolute, out var final))
            {
                _origins.Add(CrawlUrl.Origin(final));
            }

            if (page.Status is ScanPageStatus.Queued or ScanPageStatus.Running)
            {
                Enqueue(new QueuedPage(page.Id, page.Url, page.Depth, page.Sequence));
            }
        }

        if (_site && _settings.RespectRobotsTxt)
        {
            foreach (var origin in _origins)
            {
                await RobotsForAsync(origin);
            }
        }

        if (pages.Count > 0)
        {
            // Pages that were being checked when the last run stopped are checked again.
            await WithDbAsync(() => _db.ScanPages
                .Where(page => page.ScanId == _scan.Id && page.Status == ScanPageStatus.Running)
                .ExecuteUpdateAsync(set => set.SetProperty(page => page.Status, ScanPageStatus.Queued), CancellationToken.None));
            return;
        }

        // The start page is scanned even if the include and exclude patterns leave it out, so its links can be followed.
        CrawlUrl.TryNormalize(_scan.Url, null, out var normalized);
        var url = (normalized ?? startUri).AbsoluteUri;
        var startPage = new ScanPage { ScanId = _scan.Id, Url = url, Depth = 0, Sequence = 0 };

        if (_site && _settings.RespectRobotsTxt)
        {
            var (robots, problem) = await RobotsForAsync(CrawlUrl.Origin(startUri));
            if (!robots.IsAllowed(CrawlUrl.PathAndQuery(new Uri(url))))
            {
                startPage.Status = ScanPageStatus.Skipped;
                startPage.Reason = ScanPageReason.Robots;
                startPage.Problem = problem ?? ScanProblem.Of(ScanProblemCode.RobotsDisallowed);
                startPage.Error = startPage.Problem.Message;
                startPage.FinishedAt = DateTimeOffset.UtcNow;
            }
        }

        await SavePagesAsync([startPage]);
        _known.Add(url);
        _nextSequence = 1;
        if (startPage.Status == ScanPageStatus.Queued)
        {
            _budgetUsed = 1;
            Enqueue(new QueuedPage(startPage.Id, url, 0, 0));
        }
        else
        {
            _robotsRecorded = 1;
        }
    }

    private async Task ReadSitemapsAsync(CancellationToken token)
    {
        var pending = new Queue<(Uri Url, int Nesting)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var origin in _origins.ToList())
        {
            // Even when its rules are ignored, robots.txt is where a site declares its sitemaps.
            var declared = (await RobotsForAsync(origin)).Robots.Sitemaps;

            foreach (var entry in declared.DefaultIfEmpty($"{origin}/sitemap.xml"))
            {
                if (CrawlUrl.TryNormalize(entry, null, out var uri) && IsOnSite(uri) && seen.Add(uri.AbsoluteUri))
                {
                    pending.Enqueue((uri, 0));
                }
            }
        }

        var files = 0;
        while (pending.Count > 0 && files < MaxSitemapFiles && !BudgetFull())
        {
            var (url, nesting) = pending.Dequeue();
            await _gate.WaitTurnAsync(token);
            var content = await _fetcher!.GetSitemapAsync(url, MaxSitemapEntries, token);
            files++;
            if (content is null)
            {
                continue;
            }

            if (nesting < MaxSitemapNesting)
            {
                foreach (var entry in content.Sitemaps)
                {
                    if (CrawlUrl.TryNormalize(entry, null, out var uri) && IsOnSite(uri) && seen.Add(uri.AbsoluteUri))
                    {
                        pending.Enqueue((uri, nesting + 1));
                    }
                }
            }

            var found = new List<ScanPage>();
            foreach (var entry in content.Pages)
            {
                // Sitemap pages count as one link away from the start page.
                if (CrawlUrl.TryNormalize(entry, null, out var uri) && !await TryAddAsync(uri, depth: 1, found))
                {
                    break;
                }
            }

            await SavePagesAsync(found);
            EnqueueQueued(found);
            await SaveLimitAsync();
        }
    }

    private async Task RunWorkersAsync(CancellationToken token)
    {
        using var done = CancellationTokenSource.CreateLinkedTokenSource(token);
        lock (_state)
        {
            if (_queue.Count == 0)
            {
                return;
            }
        }

        Exception? failure = null;
        var workers = Enumerable.Range(0, Math.Max(1, _site ? _settings.Concurrency : 1)).Select(async _ =>
        {
            BrowserSlot? slot = null;
            try
            {
                while (true)
                {
                    try
                    {
                        await _available.WaitAsync(done.Token);
                    }
                    catch (OperationCanceledException) when (done.IsCancellationRequested)
                    {
                        return;
                    }

                    QueuedPage page;
                    lock (_state)
                    {
                        page = _queue.Dequeue();
                        _active++;
                    }

                    try
                    {
                        if (slot is null || slot.PagesVisited >= _scanner.Options.PagesPerBrowserContext)
                        {
                            if (slot is not null)
                            {
                                await slot.DisposeAsync();
                                slot = null;
                            }

                            slot = await _scanner.OpenSlotAsync(_access);
                        }

                        if (!await ProcessAsync(slot, page, done.Token))
                        {
                            // The browser context broke; start a fresh one for the next page.
                            await slot.DisposeAsync();
                            slot = null;
                        }
                    }
                    finally
                    {
                        lock (_state)
                        {
                            _active--;
                            if (_active == 0 && _queue.Count == 0)
                            {
                                done.Cancel();
                            }
                        }
                    }
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !done.IsCancellationRequested)
            {
                failure ??= exception;
                await done.CancelAsync();
            }
            finally
            {
                if (slot is not null)
                {
                    await slot.DisposeAsync();
                }
            }
        }).ToList();

        await Task.WhenAll(workers);
        token.ThrowIfCancellationRequested();
        if (failure is not null)
        {
            throw failure;
        }
    }

    /// <summary>Checks one page in every viewport of the scan and stores the result with the pages found on it.</summary>
    /// <returns>False when a browser context failed and the slot should be replaced.</returns>
    /// <remarks>
    /// The first viewport decides the page's outcome (status, redirects, title). The others are checked only when
    /// it was checked; a viewport that fails there leaves the page checked in the rest and is noted on the page.
    /// </remarks>
    private async Task<bool> ProcessAsync(BrowserSlot slot, QueuedPage page, CancellationToken token)
    {
        await WithDbAsync(() => _db.ScanPages
            .Where(p => p.Id == page.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, ScanPageStatus.Running), CancellationToken.None));

        // A page checked again after a restart starts without the screenshots of the earlier attempt.
        _evidence.DeletePage(_scan.Id, page.Id);

        var healthy = true;
        var visit = await VisitAsync(_viewports[0], final => CheckFinalUrl(page, final), _settings.FullPageScreenshots);
        if (visit.SignedOut is { } sign)
        {
            if (page.Sequence == 0)
            {
                // The start page is where the sign-in details are known to work; if it looks signed out, they do not.
                _signInRejected = true;
                var problem = sign.Status is { } status
                    ? ScanProblem.Of(ScanProblemCode.SignInRejected, ("url", page.Url), ("status", status))
                    : ScanProblem.Of(ScanProblemCode.SignInRedirected, ("url", page.Url), ("signInUrl", sign.SignInUrl ?? string.Empty));
                visit = PageVisit.Failed(visit.Reason ?? ScanPageReason.HttpError, problem, visit.HttpStatus, visit.FinalUrl);
                _logger.LogWarning("Scan {ScanId}: the site did not accept the sign-in details: {Problem}", _scan.Id, problem.Message);
                await SaveVisitAsync(page, visit, [], [], null);
                return healthy;
            }

            if (await SessionLostAsync(slot, sign, token))
            {
                return healthy;
            }
        }
        var checkedIn = new List<string>();
        var issues = new List<ScanIssue>();
        var screenshots = new Dictionary<ScanIssue, byte[]>(ReferenceEqualityComparer.Instance);
        var links = new List<string>();
        var problems = new List<ViewportProblem>();

        if (visit.Status == ScanPageStatus.Completed)
        {
            checkedIn.Add(_viewports[0].Name);
            MergeIssues(issues, screenshots, visit, _viewports[0].Name);
            links.AddRange(visit.Links ?? []);

            foreach (var viewport in _viewports.Skip(1))
            {
                var other = await VisitAsync(viewport, CheckOtherViewport, false);
                if (other.SignedOut is { } otherSign && await SessionLostAsync(slot, otherSign, token))
                {
                    return healthy;
                }

                if (other.Status == ScanPageStatus.Completed)
                {
                    checkedIn.Add(viewport.Name);
                    MergeIssues(issues, screenshots, other, viewport.Name);
                    links.AddRange(other.Links ?? []);
                }
                else
                {
                    problems.Add(new ViewportProblem(viewport.Name, other.Problem ?? ScanProblem.Of(ScanProblemCode.CheckFailed)));
                }
            }

            visit = visit with
            {
                Issues = issues,
                Links = links,
                Problem = null,
                ViewportProblems = problems.Count > 0 ? problems : null,
            };
        }

        var found = new List<ScanPage>();
        if (visit.Status == ScanPageStatus.Completed && _site && _settings.FollowLinks && page.Depth < _settings.MaxDepth &&
            visit.Links is { Count: > 0 })
        {
            var baseUri = new Uri(visit.FinalUrl ?? page.Url);
            foreach (var href in visit.Links.Distinct(StringComparer.Ordinal))
            {
                if (CrawlUrl.TryNormalize(href, baseUri, out var uri) && !await TryAddAsync(uri, page.Depth + 1, found))
                {
                    break;
                }
            }
        }

        var screenshotPath = await WriteScreenshotsAsync(page, issues, screenshots, visit.FullPageScreenshot, visit.BeforeScreenshots);
        var keyboardPath = await WriteKeyboardScreenshotAsync(page, visit.KeyboardScreenshot);
        await SaveVisitAsync(page, visit, checkedIn, found, screenshotPath, keyboardPath);
        EnqueueQueued(found);
        await SaveLimitAsync();
        return healthy;

        async Task<PageVisit> VisitAsync(
            ScanViewport viewport, Func<Uri, (ScanPageReason Reason, ScanProblem Problem)?> checkFinalUrl, bool fullPage)
        {
            await _gate.WaitTurnAsync(token);
            PageVisit result;
            try
            {
                result = await slot.VisitAsync(
                    new Uri(page.Url), viewport, _ruleIds, checkFinalUrl, fullPage, token, inventory: viewport == _viewports[0],
                    keyboard: viewport == _viewports[0] ? _keyboardRules : null,
                    layout: viewport == _viewports[0] ? _layoutRules : null,
                    modes: viewport == _viewports[0] ? _modes : null);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Checking {Url} in the {Viewport} viewport failed in scan {ScanId}", page.Url, viewport.Name, _scan.Id);
                healthy = false;
                return PageVisit.Failed(ScanPageReason.LoadFailed, ScanProblem.Of(ScanProblemCode.CheckFailed));
            }

            if (result.Status == ScanPageStatus.Completed && result.EngineVersion is { } version && version != _engineVersion)
            {
                _logger.LogWarning("Scan {ScanId} ran engine {Version}, but its rule catalog is {Catalog}", _scan.Id, version, _engineVersion);
            }

            return result;
        }
    }

    /// <summary>
    /// Decides whether a page that looked signed out means the session ended: the start page is loaded again, and
    /// if it looks signed out too, the scan stops with the reason. Otherwise only that page is closed to the user (a
    /// <c>403</c> for one area, a link to the sign-in page) and it keeps its own result.
    /// </summary>
    /// <returns>True when the session ended and the scan is stopping.</returns>
    private async Task<bool> SessionLostAsync(BrowserSlot slot, SignOutSign sign, CancellationToken token)
    {
        await _sessionLock.WaitAsync(token);
        try
        {
            if (_stopReason == StopReason.SessionLost)
            {
                return true;
            }

            SignOutSign? start;
            try
            {
                await _gate.WaitTurnAsync(token);
                start = await slot.ProbeSignedOutAsync(new Uri(_scan.Url), _viewports[0], token);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Checking the session of scan {ScanId} on its start page failed", _scan.Id);
                return false;
            }

            if (start is null)
            {
                return false;
            }

            _sessionProblem = sign.Status is { } status
                ? ScanProblem.Of(ScanProblemCode.SessionLostStatus, ("url", sign.Url), ("status", status))
                : ScanProblem.Of(ScanProblemCode.SessionLostRedirect, ("url", sign.Url), ("signInUrl", sign.SignInUrl ?? string.Empty));
            _stopReason = StopReason.SessionLost;
            await _stop!.CancelAsync();
            return true;
        }
        finally
        {
            _sessionLock.Release();
        }
    }

    /// <summary>
    /// In a viewport after the first, a page may still redirect (for example to a mobile address); it is checked
    /// there only if it stays on the site.
    /// </summary>
    private (ScanPageReason Reason, ScanProblem Problem)? CheckOtherViewport(Uri final)
    {
        if (!_site || !CrawlUrl.TryNormalize(final.AbsoluteUri, null, out var normalized) || IsOnSite(normalized))
        {
            return null;
        }

        return (ScanPageReason.OffSite, ScanProblem.Of(ScanProblemCode.OffSite, ("url", normalized.AbsoluteUri)));
    }

    /// <summary>
    /// Adds the issues one viewport found. An element that fails the same rule in an earlier viewport (same kind,
    /// rule and selector) stays one issue, with this viewport added to its list; it keeps the earlier viewport's
    /// screenshot, or takes this one's if it had none.
    /// </summary>
    private static void MergeIssues(
        List<ScanIssue> merged, Dictionary<ScanIssue, byte[]> screenshots, PageVisit visit, string viewport)
    {
        var found = visit.Issues;
        var shots = visit.Screenshots ?? new Dictionary<ScanIssue, byte[]>();
        var earlier = merged
            .Where(issue => !issue.Viewports.Contains(viewport))
            .GroupBy(IssueKey)
            .ToDictionary(group => group.Key, group => new Queue<ScanIssue>(group));

        foreach (var issue in found ?? [])
        {
            if (earlier.TryGetValue(IssueKey(issue), out var same) && same.TryDequeue(out var match))
            {
                match.Viewports = [.. match.Viewports, viewport];
                if (issue.Modes.Except(match.Modes).Any())
                {
                    match.Modes = [.. ProjectRules.OrderModes([.. match.Modes, .. issue.Modes])];
                }
                if (!screenshots.ContainsKey(match) && shots.TryGetValue(issue, out var image))
                {
                    screenshots[match] = image;
                    match.ScreenshotSkip = null;
                }

                if (ImpactRank(issue.Impact) < ImpactRank(match.Impact))
                {
                    match.Impact = issue.Impact;
                }

                if (match.ForegroundColor is null && issue.ForegroundColor is not null)
                {
                    match.ForegroundColor = issue.ForegroundColor;
                    match.BackgroundColor = issue.BackgroundColor;
                }
            }
            else
            {
                issue.Viewports = [viewport];
                merged.Add(issue);
                if (shots.TryGetValue(issue, out var image))
                {
                    screenshots[issue] = image;
                }
            }
        }

        static (ScanIssueKind, string, string?) IssueKey(ScanIssue issue) => (issue.Kind, issue.RuleId, issue.Selector);
    }

    private static int ImpactRank(string impact) => impact switch
    {
        "critical" => 0,
        "serious" => 1,
        "moderate" => 2,
        _ => 3,
    };

    /// <summary>Decides whether a page that ended on another address after redirects is still checked.</summary>
    private (ScanPageReason Reason, ScanProblem Problem)? CheckFinalUrl(QueuedPage page, Uri final)
    {
        if (!_site || !CrawlUrl.TryNormalize(final.AbsoluteUri, null, out var normalized) || normalized.AbsoluteUri == page.Url)
        {
            return null;
        }

        lock (_state)
        {
            var origin = CrawlUrl.Origin(normalized);
            if (!_origins.Contains(origin))
            {
                // The start page may move to another address, for example from http to https or to www;
                // the site is then crawled there too.
                if (page.Sequence == 0)
                {
                    _origins.Add(origin);
                    _known.Add(normalized.AbsoluteUri);
                    return null;
                }

                return (ScanPageReason.OffSite, ScanProblem.Of(ScanProblemCode.OffSite, ("url", normalized.AbsoluteUri)));
            }

            if (!_known.Add(normalized.AbsoluteUri))
            {
                return (ScanPageReason.Duplicate, ScanProblem.Of(ScanProblemCode.Duplicate, ("url", normalized.AbsoluteUri)));
            }
        }

        return null;
    }

    /// <summary>Queues a found address if it belongs to the scan.</summary>
    /// <returns>False once the page limit is reached, so the caller can stop looking.</returns>
    private async Task<bool> TryAddAsync(Uri uri, int depth, List<ScanPage> found)
    {
        var url = uri.AbsoluteUri;
        if (!IsOnSite(uri) || CrawlUrl.LooksLikeFile(uri) || !_filter.Allows(uri))
        {
            return true;
        }

        lock (_state)
        {
            if (_known.Contains(url))
            {
                return true;
            }
        }

        var (robots, problem) = _settings.RespectRobotsTxt ? await RobotsForAsync(CrawlUrl.Origin(uri)) : (RobotsTxt.AllowAll, null);

        lock (_state)
        {
            if (_known.Contains(url))
            {
                return true;
            }

            if (!robots.IsAllowed(CrawlUrl.PathAndQuery(uri)))
            {
                // Listed so the result shows why the page was left out, up to as many as the page limit.
                if (_robotsRecorded < _settings.MaxPages)
                {
                    _known.Add(url);
                    _robotsRecorded++;
                    found.Add(new ScanPage
                    {
                        ScanId = _scan.Id,
                        Url = url,
                        Depth = depth,
                        Sequence = _nextSequence++,
                        Status = ScanPageStatus.Skipped,
                        Reason = ScanPageReason.Robots,
                        Problem = problem ?? ScanProblem.Of(ScanProblemCode.RobotsDisallowed),
                        Error = (problem ?? ScanProblem.Of(ScanProblemCode.RobotsDisallowed)).Message,
                        FinishedAt = DateTimeOffset.UtcNow,
                    });
                }

                return true;
            }

            if (_budgetUsed >= _settings.MaxPages)
            {
                _limitReached = true;
                return false;
            }

            _known.Add(url);
            _budgetUsed++;
            found.Add(new ScanPage { ScanId = _scan.Id, Url = url, Depth = depth, Sequence = _nextSequence++ });
            return true;
        }
    }

    private bool IsOnSite(Uri uri)
    {
        lock (_state)
        {
            return _origins.Contains(CrawlUrl.Origin(uri));
        }
    }

    private bool BudgetFull()
    {
        lock (_state)
        {
            return _budgetUsed >= _settings.MaxPages;
        }
    }

    private Task<(RobotsTxt Robots, ScanProblem? Problem)> RobotsForAsync(string origin)
    {
        lock (_state)
        {
            if (!_robots.TryGetValue(origin, out var robots))
            {
                robots = _fetcher!.GetRobotsAsync(origin, CancellationToken.None);
                _robots[origin] = robots;
            }

            return robots;
        }
    }

    private void Enqueue(QueuedPage page)
    {
        lock (_state)
        {
            _queue.Enqueue(page);
        }

        _available.Release();
    }

    private void EnqueueQueued(List<ScanPage> pages)
    {
        foreach (var page in pages.Where(p => p.Status == ScanPageStatus.Queued))
        {
            Enqueue(new QueuedPage(page.Id, page.Url, page.Depth, page.Sequence));
        }
    }

    private async Task SavePagesAsync(List<ScanPage> pages)
    {
        if (pages.Count == 0)
        {
            return;
        }

        await SaveAsync(() => _db.ScanPages.AddRange(pages));
    }

    /// <summary>
    /// Writes the page's screenshots and records their paths on the issues; returns the full-page screenshot's
    /// path. A file that cannot be written leaves its issue without a screenshot rather than failing the page.
    /// </summary>
    private async Task<string?> WriteScreenshotsAsync(
        QueuedPage page, List<ScanIssue> issues, Dictionary<ScanIssue, byte[]> screenshots, byte[]? fullPage,
        IReadOnlyDictionary<ScanIssue, byte[]>? before = null)
    {
        for (var index = 0; index < issues.Count; index++)
        {
            var issue = issues[index];
            if (before is not null && before.TryGetValue(issue, out var earlier))
            {
                try
                {
                    issue.BeforeScreenshotPath = await _evidence.WriteAsync(
                        _scan.Id, page.Id, index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-before", earlier, CancellationToken.None);
                }
                catch (IOException exception)
                {
                    _logger.LogWarning(exception, "Storing a screenshot of scan {ScanId} failed", _scan.Id);
                }
            }

            if (!screenshots.TryGetValue(issue, out var image))
            {
                continue;
            }

            try
            {
                issue.ScreenshotPath = await _evidence.WriteAsync(_scan.Id, page.Id, index.ToString(System.Globalization.CultureInfo.InvariantCulture), image, CancellationToken.None);
                issue.ScreenshotSkip = null;
            }
            catch (IOException exception)
            {
                _logger.LogWarning(exception, "Storing a screenshot of scan {ScanId} failed", _scan.Id);
                issue.ScreenshotSkip = ScreenshotSkip.Failed;
            }
        }

        if (fullPage is null)
        {
            return null;
        }

        try
        {
            return await _evidence.WriteAsync(_scan.Id, page.Id, "page", fullPage, CancellationToken.None);
        }
        catch (IOException exception)
        {
            _logger.LogWarning(exception, "Storing a full-page screenshot of scan {ScanId} failed", _scan.Id);
            return null;
        }
    }

    /// <summary>Writes the page screenshot of the keyboard walk; null without one or when it cannot be written.</summary>
    private async Task<string?> WriteKeyboardScreenshotAsync(QueuedPage page, byte[]? image)
    {
        if (image is null)
        {
            return null;
        }

        try
        {
            return await _evidence.WriteAsync(_scan.Id, page.Id, "keyboard", image, CancellationToken.None);
        }
        catch (IOException exception)
        {
            _logger.LogWarning(exception, "Storing the keyboard screenshot of scan {ScanId} failed", _scan.Id);
            return null;
        }
    }

    private Task SaveVisitAsync(
        QueuedPage page, PageVisit visit, List<string> viewports, List<ScanPage> found, string? screenshotPath,
        string? keyboardPath = null) => SaveAsync(async () =>
    {
        await LinkIssuesAsync(visit.Issues ?? []);

        var entity = new ScanPage { Id = page.Id, ScanId = _scan.Id, Url = page.Url };
        _db.ScanPages.Attach(entity);
        entity.Status = visit.Status;
        entity.Reason = visit.Reason;
        entity.Error = Truncate(visit.Error, 1000);
        entity.Problem = visit.Problem;
        entity.ViewportProblems = visit.ViewportProblems is { Count: > 0 } missed ? [.. missed] : null;
        entity.HttpStatus = visit.HttpStatus;
        entity.FinalUrl = visit.FinalUrl is { Length: <= ScanUrl.MaxLength } final && final != page.Url ? final : null;
        entity.Title = Truncate(visit.Title, 500);
        entity.Viewports = [.. viewports];
        entity.SkippedModes = visit.SkippedModes is { Count: > 0 } skipped ? [.. skipped] : null;
        entity.ScreenshotPath = screenshotPath;
        entity.FinishedAt = DateTimeOffset.UtcNow;

        foreach (var issue in visit.Issues ?? [])
        {
            issue.ScanId = _scan.Id;
            issue.PageId = page.Id;
            issue.EngineRuleId = _rules.TryGetValue(issue.RuleId, out var rule) ? rule.Id : null;
            _db.ScanIssues.Add(issue);
        }

        if (visit.Inventory is { } inventory)
        {
            // A page checked again after a restart replaces the inventory of the earlier attempt.
            await _db.ScanPageInventories.Where(i => i.PageId == page.Id).ExecuteDeleteAsync(CancellationToken.None);
            _db.ScanPageInventories.Add(new ScanPageInventory { PageId = page.Id, Data = inventory });
        }

        if (visit.Keyboard is { } keyboard)
        {
            await _db.ScanPageKeyboards.Where(k => k.PageId == page.Id).ExecuteDeleteAsync(CancellationToken.None);
            _db.ScanPageKeyboards.Add(new ScanPageKeyboard { PageId = page.Id, Data = keyboard, ScreenshotPath = keyboardPath });
        }

        _db.ScanPages.AddRange(found);

        if (_site)
        {
            await StageDocumentLinksAsync(page, visit);
            await StagePageLinksAsync(page, visit);
        }
    });

    /// <summary>
    /// Lists the documents the page links to, with the link's text there. A page checked again after a restart
    /// replaces its links of the earlier attempt; a document already listed gets the page added to it.
    /// </summary>
    private async Task StageDocumentLinksAsync(QueuedPage page, PageVisit visit)
    {
        await _db.ScanDocumentLinks.Where(link => link.PageId == page.Id).ExecuteDeleteAsync(CancellationToken.None);
        if (visit.Status != ScanPageStatus.Completed || visit.DocumentLinks is not { Count: > 0 } links)
        {
            return;
        }

        var baseUri = new Uri(visit.FinalUrl ?? page.Url);
        var byUrl = new Dictionary<string, (DocumentType Type, string? Text)>(StringComparer.Ordinal);
        foreach (var link in links)
        {
            if (!CrawlUrl.TryNormalize(link.Href, baseUri, out var uri) || ScanDocument.TypeOf(uri) is not { } type)
            {
                continue;
            }

            var text = string.IsNullOrWhiteSpace(link.Text) ? null : Truncate(link.Text.Trim(), ScanDocumentLink.TextMaxLength);
            if (!byUrl.TryGetValue(uri.AbsoluteUri, out var known) || (known.Text is null && text is not null))
            {
                // The first link with a text names the document on this page.
                byUrl[uri.AbsoluteUri] = (type, text);
            }
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var (url, (type, text)) in byUrl)
        {
            if (_documents.TryGetValue(url, out var document) && document.Id > 0)
            {
                _db.ScanDocumentLinks.Add(new ScanDocumentLink { DocumentId = document.Id, PageId = page.Id, Text = text });
                continue;
            }

            if (_documents.Count >= _scanner.Options.MaxDocuments)
            {
                continue;
            }

            // Its id is set when the save goes through, before the next save reads it.
            document = new ScanDocument
            {
                ScanId = _scan.Id,
                Url = url,
                Type = type,
                FoundAt = now,
                Links = [new ScanDocumentLink { PageId = page.Id, Text = text }],
            };
            _documents[url] = document;
            _db.ScanDocuments.Add(document);
        }
    }

    /// <summary>
    /// Asks for the headers of every document not yet checked, and for the first bytes of each PDF, through the same
    /// target checks and with the same spacing between requests as the pages. Documents on other sites, or that
    /// robots.txt refuses, are listed without a request.
    /// </summary>
    private async Task CheckDocumentsAsync(CancellationToken token)
    {
        var pending = await WithDbAsync(() => _db.ScanDocuments
            .AsNoTracking()
            .Where(document => document.ScanId == _scan.Id && document.Status == DocumentStatus.Pending)
            .OrderBy(document => document.Id)
            .Select(document => new { document.Id, document.Url, document.Type })
            .ToListAsync(token));

        foreach (var document in pending)
        {
            token.ThrowIfCancellationRequested();
            var uri = new Uri(document.Url);
            var result = new ScanDocument { Id = document.Id, Url = document.Url, Type = document.Type };

            if (!IsOnSite(uri))
            {
                result.Status = DocumentStatus.Skipped;
                result.Problem = DocumentProblem.OffSite;
            }
            else if (_settings.RespectRobotsTxt && !(await RobotsForAsync(CrawlUrl.Origin(uri))).Robots.IsAllowed(CrawlUrl.PathAndQuery(uri)))
            {
                result.Status = DocumentStatus.Skipped;
                result.Problem = DocumentProblem.Robots;
            }
            else
            {
                await _gate.WaitTurnAsync(token);
                var peek = document.Type == DocumentType.Pdf ? _scanner.Options.DocumentPeekBytes : 0;
                var response = await _fetcher!.InspectDocumentAsync(uri, peek, token);
                Describe(result, response);
            }

            await WithDbAsync(() => _db.ScanDocuments
                .Where(d => d.Id == document.Id)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(d => d.Status, result.Status)
                    .SetProperty(d => d.Problem, result.Problem)
                    .SetProperty(d => d.HttpStatus, result.HttpStatus)
                    .SetProperty(d => d.ContentType, result.ContentType)
                    .SetProperty(d => d.Size, result.Size)
                    .SetProperty(d => d.Tagged, result.Tagged)
                    .SetProperty(d => d.HasTitle, result.HasTitle)
                    .SetProperty(d => d.HasLanguage, result.HasLanguage)
                    .SetProperty(d => d.Language, result.Language)
                    .SetProperty(d => d.CheckedAt, DateTimeOffset.UtcNow), CancellationToken.None));
        }

        static void Describe(ScanDocument result, DocumentResponse response)
        {
            result.HttpStatus = response.Status;
            result.ContentType = Truncate(response.ContentType, ScanDocument.ContentTypeMaxLength);
            result.Size = response.Size;
            if (response.Blocked)
            {
                result.Status = DocumentStatus.Skipped;
                result.Problem = DocumentProblem.Blocked;
                return;
            }

            if (response.Status is not { } status)
            {
                result.Status = DocumentStatus.Failed;
                result.Problem = DocumentProblem.Unreachable;
                return;
            }

            if (status >= 400)
            {
                result.Status = DocumentStatus.Failed;
                result.Problem = DocumentProblem.HttpError;
                return;
            }

            result.Status = DocumentStatus.Checked;
            if (result.Type == DocumentType.Pdf && response.Head is { } head)
            {
                var facts = PdfFirstLook.Read(head, response.Complete);
                result.Tagged = facts.Tagged;
                result.HasTitle = facts.HasTitle;
                result.HasLanguage = facts.HasLanguage;
                result.Language = facts.Language;
            }
        }
    }

    /// <summary>
    /// Links each finding to the project's issue with the same fingerprint, creating the issues seen for the first
    /// time. Runs inside the page's save, so the issues and their occurrences are stored together; an insert that
    /// races another scan of the project ends on the same issue.
    /// </summary>
    /// <remarks>
    /// The finding type is not part of the fingerprint, so the issue takes the type found now: an element the engine
    /// could not decide on and now finds failing stays the same issue, now a failure (and the other way round). Within
    /// one scan a failure wins: a page where the element fails is not undone by another where it is undecided.
    /// </remarks>
    private async Task LinkIssuesAsync(IReadOnlyList<ScanIssue> findings)
    {
        var keyed = findings.Where(finding => finding.Fingerprint is not null).ToList();
        if (keyed.Count == 0)
        {
            return;
        }

        var distinct = keyed
            .GroupBy(finding => finding.Fingerprint, StringComparer.Ordinal)
            .Select(group => group.OrderBy(finding => finding.Kind == ScanIssueKind.Violation ? 0 : 1).First())
            .ToList();
        var now = DateTimeOffset.UtcNow;
        var rows = await _db.Database.SqlQueryRaw<IssueKey>(
            """
            INSERT INTO "Issues" ("ProjectId", "Fingerprint", "Signature", "Kind", "RuleId", "FirstSeenAt", "LastSeenAt", "LastScanId")
            SELECT @project, f.fingerprint, f.signature, f.kind, f.rule, @now, @now, @scan
            FROM unnest(@fingerprints, @signatures, @kinds, @rules) AS f(fingerprint, signature, kind, rule)
            ON CONFLICT ("ProjectId", "Fingerprint") DO UPDATE
                SET "LastSeenAt" = EXCLUDED."LastSeenAt", "LastScanId" = EXCLUDED."LastScanId",
                    "Kind" = CASE
                        WHEN "Issues"."LastScanId" = EXCLUDED."LastScanId" AND "Issues"."Kind" = 'Violation' THEN 'Violation'
                        ELSE EXCLUDED."Kind"
                    END
            RETURNING "Id", "Fingerprint", "Review" IS NOT NULL AND "Review" = 'Problem' AS "Confirmed"
            """,
            new NpgsqlParameter("project", _scan.ProjectId),
            new NpgsqlParameter("now", now),
            new NpgsqlParameter("scan", _scan.Id),
            new NpgsqlParameter("fingerprints", distinct.Select(f => f.Fingerprint!).ToArray()),
            new NpgsqlParameter("signatures", distinct.Select(f => Truncate(f.Signature, Issue.SignatureMaxLength) ?? string.Empty).ToArray()),
            new NpgsqlParameter("kinds", distinct.Select(f => f.Kind.ToString()).ToArray()),
            new NpgsqlParameter("rules", distinct.Select(f => f.RuleId).ToArray()))
            .ToListAsync(CancellationToken.None);

        var byFingerprint = rows.ToDictionary(row => row.Fingerprint, StringComparer.Ordinal);
        await IssueStatusRules.ReopenFoundAsync(_db, _scan.Id, [.. rows.Select(row => row.Id)], CancellationToken.None);
        foreach (var finding in keyed)
        {
            var row = byFingerprint[finding.Fingerprint!];
            finding.IssueId = row.Id;

            // A person decided that this undecided result is a barrier, so it counts as a failure here too.
            if (row.Confirmed && finding.Kind == ScanIssueKind.NeedsReview)
            {
                finding.Kind = ScanIssueKind.Violation;
            }
        }
    }

    private sealed record IssueKey(long Id, string Fingerprint, bool Confirmed);

    /// <summary>Saves in one transaction. A failure because the scan was deleted stops the crawl quietly.</summary>
    private Task SaveAsync(Action stage) => SaveAsync(() =>
    {
        stage();
        return Task.CompletedTask;
    });

    /// <inheritdoc cref="SaveAsync(Action)"/>
    private async Task SaveAsync(Func<Task> stage)
    {
        await _dbLock.WaitAsync(CancellationToken.None);
        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(CancellationToken.None);
            await stage();
            await _db.SaveChangesAsync(CancellationToken.None);
            await transaction.CommitAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is DbUpdateException or PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            _db.ChangeTracker.Clear();
            if (await _db.Scans.AnyAsync(scan => scan.Id == _scan.Id, CancellationToken.None))
            {
                throw;
            }

            _stopReason = StopReason.Deleted;
            throw new OperationCanceledException("The scan was deleted.");
        }
        finally
        {
            _db.ChangeTracker.Clear();
            _dbLock.Release();
        }
    }

    private async Task SaveLimitAsync()
    {
        if (!_limitReached || _limitSaved)
        {
            return;
        }

        _limitSaved = true;
        await WithDbAsync(() => _db.Scans
            .Where(scan => scan.Id == _scan.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(scan => scan.LimitReached, true), CancellationToken.None));
    }

    private async Task SaveEngineVersionAsync()
    {
        if (_engineVersion is null)
        {
            return;
        }

        await WithDbAsync(() => _db.Scans
            .Where(scan => scan.Id == _scan.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(scan => scan.EngineVersion, _engineVersion), CancellationToken.None));
    }

    /// <summary>Records the end of a scan that ran through: completed if any page was checked, failed otherwise.</summary>
    private async Task FinishAsync()
    {
        await SaveLimitAsync();
        await WithDbAsync(async () =>
        {
            var pages = _db.ScanPages.AsNoTracking().Where(page => page.ScanId == _scan.Id);
            var anyCompleted = await pages.AnyAsync(page => page.Status == ScanPageStatus.Completed);
            var start = await pages.OrderBy(page => page.Sequence).Select(page => new { page.Title }).FirstOrDefaultAsync();
            var firstProblem = anyCompleted
                ? null
                : await pages.Where(page => page.Problem != null).OrderBy(page => page.Sequence).Select(page => page.Problem).FirstOrDefaultAsync();

            // A flow scan that ran through is complete, even trying a sign-in flow that checks no page state.
            var ranThrough = anyCompleted || _scan.Mode == ScanMode.Flow;
            var status = ranThrough ? ScanStatus.Completed : ScanStatus.Failed;
            var problem = ranThrough ? null : firstProblem ?? ScanProblem.Of(ScanProblemCode.NoPageScanned);
            var error = problem?.Message;
            var updated = await _db.Scans
                .Where(scan => scan.Id == _scan.Id)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(scan => scan.Status, status)
                    .SetProperty(scan => scan.Error, error)
                    .SetProperty(scan => scan.Problem, problem)
                    .SetProperty(scan => scan.PageTitle, start == null ? null : start.Title)
                    .SetProperty(scan => scan.EngineVersion, _engineVersion)
                    .SetProperty(scan => scan.HeartbeatAt, (DateTimeOffset?)null)
                    .SetProperty(scan => scan.FinishedAt, DateTimeOffset.UtcNow));

            if (updated > 0 && status == ScanStatus.Completed)
            {
                var fixedCount = await IssueStatusRules.FixMissingAsync(_db, _scan.Id, _ruleIds, CancellationToken.None);
                if (fixedCount > 0)
                {
                    _logger.LogInformation("Scan {ScanId} no longer found {Count} issues", _scan.Id, fixedCount);
                }

                await CompareAsync();
            }

            if (updated == 0)
            {
                _logger.LogInformation("Scan {ScanId} was deleted while it ran", _scan.Id);
            }
            else if (status == ScanStatus.Failed)
            {
                _logger.LogWarning("Scan {ScanId} failed: {Error}", _scan.Id, error);
            }

            return updated;
        });
    }

    /// <summary>
    /// Stores what changed since the project's completed scan before this one. Runs with the database held; a failure
    /// leaves the scan without a stored comparison, which can still be asked for, rather than failing the scan.
    /// </summary>
    private async Task CompareAsync()
    {
        try
        {
            var result = await ScanComparison.StoreAsync(_db, _scan.Id, CancellationToken.None);
            if (result is not null)
            {
                _logger.LogInformation(
                    "Scan {ScanId} compared with scan {EarlierScanId} on {PageCount} pages: {New} new, {Fixed} fixed, {Reopened} reopened",
                    _scan.Id,
                    result.EarlierScanId,
                    result.CommonPageCount,
                    result.Changes.Count(change => change.Value == ScanChangeKind.New),
                    result.Changes.Count(change => change.Value == ScanChangeKind.Fixed),
                    result.Changes.Count(change => change.Value == ScanChangeKind.Reopened));
            }
        }
        catch (Exception exception) when (exception is DbUpdateException or NpgsqlException or InvalidOperationException)
        {
            _db.ChangeTracker.Clear();
            _logger.LogWarning(exception, "Scan {ScanId} could not be compared with the scan before it", _scan.Id);
        }
    }

    /// <summary>Renews the heartbeat and watches for a cancel request or the scan being deleted.</summary>
    private async Task MonitorAsync(CancellationTokenSource stop, CancellationToken monitorStop)
    {
        var lastBeat = DateTimeOffset.UtcNow;
        while (!monitorStop.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(MonitorInterval, monitorStop);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                var now = DateTimeOffset.UtcNow;
                var beat = now - lastBeat >= ScanLease.HeartbeatInterval;
                var state = await WithDbAsync(async () =>
                {
                    var row = await _db.Scans
                        .AsNoTracking()
                        .Where(scan => scan.Id == _scan.Id)
                        .Select(scan => new { scan.CancelRequested })
                        .FirstOrDefaultAsync(CancellationToken.None);
                    var renewed = true;
                    if (row is not null && beat)
                    {
                        renewed = await _db.Scans
                            .Where(scan => scan.Id == _scan.Id && scan.Status == ScanStatus.Running)
                            .ExecuteUpdateAsync(set => set.SetProperty(scan => scan.HeartbeatAt, now), CancellationToken.None) > 0;
                    }

                    return (Exists: row is not null, CancelRequested: row?.CancelRequested ?? false, Renewed: renewed);
                });

                if (beat)
                {
                    lastBeat = now;
                }

                var reason = !state.Exists ? StopReason.Deleted
                    : state.CancelRequested ? StopReason.Cancelled
                    : !state.Renewed ? StopReason.LostLease
                    : StopReason.None;
                if (reason != StopReason.None)
                {
                    _stopReason = reason;
                    await stop.CancelAsync();
                    return;
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Checking the state of scan {ScanId} failed", _scan.Id);
            }
        }
    }

    private Task WithDbAsync(Func<Task> action) => WithDbAsync(async () =>
    {
        await action();
        return true;
    });

    private async Task<T> WithDbAsync<T>(Func<Task<T>> action)
    {
        await _dbLock.WaitAsync(CancellationToken.None);
        try
        {
            return await action();
        }
        finally
        {
            _db.ChangeTracker.Clear();
            _dbLock.Release();
        }
    }

    private static string? Truncate(string? value, int length) =>
        value is not null && value.Length > length ? value[..length] : value;

    public async ValueTask DisposeAsync()
    {
        if (_fetcher is not null)
        {
            await _fetcher.DisposeAsync();
        }

        _dbLock.Dispose();
        _sessionLock.Dispose();
        _available.Dispose();
    }

    private sealed record QueuedPage(long Id, string Url, int Depth, int Sequence);
}

/// <summary>Spaces out requests of one scan: each waits until the delay after the previous one has passed.</summary>
internal sealed class RequestGate(TimeSpan delay)
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private DateTimeOffset _next = DateTimeOffset.MinValue;

    public async Task WaitTurnAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var wait = _next - DateTimeOffset.UtcNow;
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, cancellationToken);
            }

            _next = DateTimeOffset.UtcNow + delay;
        }
        finally
        {
            _lock.Release();
        }
    }
}
