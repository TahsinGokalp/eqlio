using System.Diagnostics;
using System.Text.RegularExpressions;
using Eqlio.Core.Flows;
using Eqlio.Core.Scans;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner.Flows;

/// <summary>
/// Runs the steps of a user flow on one open page. Each step is one of the fixed actions of <see cref="FlowAction"/>;
/// nothing the user wrote is run as code. After every step the slot's proxy and the scan target policy are asked
/// again, so a flow cannot reach an address a scan may not.
/// </summary>
/// <remarks>
/// Secret values are typed only into pages of the origin they were saved for, and never written anywhere: step
/// results describe a step by its action and element, problems and logs pass through <see cref="Scrub"/>, and every
/// screenshot masks password fields and fields holding a secret.
/// </remarks>
internal sealed partial class FlowRunner
{
    private const int LoadTimeoutMs = 45_000;
    private const int SettleTimeoutMs = 5_000;
    private const string Hidden = "••••";

    private readonly BrowserSlot _slot;
    private readonly IPage _page;
    private readonly string _baseUrl;
    private readonly ILogger _logger;
    private readonly List<string> _typed = [];
    private readonly List<string> _secrets = [];

    public FlowRunner(BrowserSlot slot, IPage page, string baseUrl, ILogger logger)
    {
        _slot = slot;
        _page = page;
        _baseUrl = baseUrl;
        _logger = logger;
    }

    /// <summary>Secret values typed so far, which screenshots mask.</summary>
    public IReadOnlyList<string> Typed => _typed;

    public IPage Page => _page;

    /// <summary>Adds the values of a flow's secrets, so they are hidden wherever text from the page is kept.</summary>
    public void AddSecrets(FlowSecrets? secrets)
    {
        if (secrets is null)
        {
            return;
        }

        // The longest first, so a secret containing another is hidden whole.
        _secrets.AddRange(secrets.Values.Values.Where(value => value.Length > 0));
        _secrets.Sort((a, b) => b.Length.CompareTo(a.Length));
    }

    /// <summary>Replaces every secret value in <paramref name="text"/>.</summary>
    public string? Scrub(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        foreach (var secret in _secrets)
        {
            text = text.Replace(secret, Hidden, StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>Hides secrets in what was read from a checked page state.</summary>
    public PageVisit Scrub(PageVisit visit)
    {
        foreach (var issue in visit.Issues ?? [])
        {
            issue.Html = Scrub(issue.Html);
            issue.Selector = Scrub(issue.Selector);
        }

        return visit with { Title = Scrub(visit.Title), FinalUrl = Scrub(visit.FinalUrl) };
    }

    /// <summary>Runs one step; returns null when it went through, or why it failed.</summary>
    /// <param name="flow">The flow the step belongs to, for its secrets and their origin.</param>
    public async Task<ScanProblem?> RunAsync(FlowStep step, UserFlow flow, FlowSecrets? secrets, CancellationToken cancellationToken)
    {
        var blockedBefore = _slot.BlockedCount;
        ScanProblem? problem;
        try
        {
            problem = step.Action switch
            {
                FlowAction.Goto => await GotoAsync(step, cancellationToken),
                FlowAction.Click => await ClickAsync(step),
                FlowAction.Fill => await FillAsync(step, flow, secrets),
                FlowAction.Select => await SelectAsync(step),
                FlowAction.Wait => await WaitAsync(step, cancellationToken),
                _ => null,
            };
        }
        catch (TimeoutException) when (!cancellationToken.IsCancellationRequested)
        {
            problem = NotFound(step);
        }
        catch (PlaywrightException exception) when (!cancellationToken.IsCancellationRequested)
        {
            problem = Explain(step, exception);
        }

        // A refused connection during the step (a click that leads to an internal address, a form posted there) fails
        // the step, whatever the page shows afterwards.
        if (problem is null && _slot.BlockedCount > blockedBefore && _slot.LastBlocked is { } blocked)
        {
            problem = blocked;
        }

        if (problem is null && Uri.TryCreate(_page.Url, UriKind.Absolute, out var now) &&
            (now.Scheme == Uri.UriSchemeHttp || now.Scheme == Uri.UriSchemeHttps))
        {
            var decision = await _slot.Policy.CheckUrlAsync(now.AbsoluteUri, cancellationToken);
            if (!decision.Allowed)
            {
                problem = decision.Problem;
            }
        }

        if (problem is not null)
        {
            _logger.LogInformation("Flow step {Action} ({Description}) failed: {Problem}", step.Action, Scrub(step.Describe()), Scrub(problem.Message));
        }

        return problem;
    }

    /// <summary>
    /// After a sign-in flow is tried: opens the project's home address and tells whether the site took the session.
    /// </summary>
    public async Task<ScanProblem?> VerifySignedInAsync(CancellationToken cancellationToken)
    {
        var url = new Uri(_baseUrl);
        var (problem, status) = await OpenAsync(url, cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        return await _slot.SignedOutAsync(_page, url, status) switch
        {
            { Status: { } refused } => ScanProblem.Of(ScanProblemCode.SignInRejected, ("url", url.AbsoluteUri), ("status", refused)),
            { SignInUrl: { } signIn } => ScanProblem.Of(ScanProblemCode.SignInRedirected, ("url", url.AbsoluteUri), ("signInUrl", Scrub(signIn)!)),
            _ => null,
        };
    }

    /// <summary>A screenshot of the page with password fields and the typed secrets masked; null when none can be taken.</summary>
    public async Task<byte[]?> CaptureFailureAsync(ScanViewport viewport)
    {
        try
        {
            return await _slot.CaptureFailureAsync(_page, viewport, _secrets);
        }
        catch (Exception exception) when (exception is PlaywrightException or InvalidOperationException)
        {
            _logger.LogDebug(exception, "No screenshot of the failed step");
            return null;
        }
    }

    /// <summary>All secret values of the flows, for masking screenshots of checked page states.</summary>
    public IReadOnlyList<string> Secrets => _secrets;

    private async Task<ScanProblem?> GotoAsync(FlowStep step, CancellationToken cancellationToken)
    {
        var resolved = FlowRules.Resolve(step.Url, _baseUrl);
        if (resolved is null)
        {
            return ScanProblem.Of(ScanProblemCode.InvalidUrl);
        }

        var (problem, status) = await OpenAsync(new Uri(resolved), cancellationToken);
        if (problem is not null)
        {
            return problem;
        }

        return status >= 400 ? ScanProblem.Of(ScanProblemCode.HttpStatus, ("status", status!.Value)) : null;
    }

    private async Task<(ScanProblem? Problem, int? Status)> OpenAsync(Uri url, CancellationToken cancellationToken)
    {
        var decision = await _slot.Policy.CheckUrlAsync(url.AbsoluteUri, cancellationToken);
        if (!decision.Allowed)
        {
            return (decision.Problem, null);
        }

        var blockedBefore = _slot.BlockedCount;
        IResponse? response;
        try
        {
            response = await _page.GotoAsync(url.AbsoluteUri, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = LoadTimeoutMs });
        }
        catch (PlaywrightException exception) when (!cancellationToken.IsCancellationRequested)
        {
            if (exception.Message.Contains("Download is starting", StringComparison.OrdinalIgnoreCase))
            {
                return (ScanProblem.Of(ScanProblemCode.Download), null);
            }

            if (_slot.BlockedCount > blockedBefore && _slot.LastBlocked is { } blocked)
            {
                return (blocked, null);
            }

            return (ScanProblem.Of(ScanProblemCode.NetworkError, ("detail", Detail(exception.Message))), null);
        }
        catch (TimeoutException) when (!cancellationToken.IsCancellationRequested)
        {
            return (ScanProblem.Of(ScanProblemCode.Timeout, ("seconds", LoadTimeoutMs / 1000)), null);
        }

        if (response is null)
        {
            return (null, null);
        }

        if (response.Status == 403 && Uri.TryCreate(response.Url, UriKind.Absolute, out var final) && _slot.BlockedProblem(final.IdnHost) is { } refused)
        {
            return (refused, response.Status);
        }

        await SettleAsync();
        return (null, response.Status);
    }

    private async Task<ScanProblem?> ClickAsync(FlowStep step)
    {
        await Locate(step.Target!).ClickAsync(new LocatorClickOptions { Timeout = FlowRules.StepTimeoutMs });
        await SettleAsync();
        return null;
    }

    private async Task<ScanProblem?> FillAsync(FlowStep step, UserFlow flow, FlowSecrets? secrets)
    {
        var value = step.Text ?? string.Empty;
        if (step.Secret is { } name)
        {
            if (secrets?.Values.GetValueOrDefault(name) is not { Length: > 0 } secret)
            {
                return ScanProblem.Of(ScanProblemCode.FlowSecretMissing, ("name", name));
            }

            // Secrets go only to the site they were saved for, wherever the steps before have led.
            var origin = Uri.TryCreate(_page.Url, UriKind.Absolute, out var here) ? ScanUrl.Origin(here.AbsoluteUri) : string.Empty;
            if (flow.SecretsOrigin is null || !string.Equals(origin, flow.SecretsOrigin, StringComparison.Ordinal))
            {
                return ScanProblem.Of(ScanProblemCode.FlowSecretOrigin, ("url", Scrub(_page.Url)!), ("origin", flow.SecretsOrigin ?? string.Empty));
            }

            value = secret;
            _typed.Add(secret);
        }

        await Locate(step.Target!).FillAsync(value, new LocatorFillOptions { Timeout = FlowRules.StepTimeoutMs });
        return null;
    }

    private async Task<ScanProblem?> SelectAsync(FlowStep step)
    {
        var locator = Locate(step.Target!);
        var option = step.Option!;
        try
        {
            // By label first, as a person reads the list; then by value.
            await locator.SelectOptionAsync(new SelectOptionValue { Label = option }, new LocatorSelectOptionOptions { Timeout = FlowRules.StepTimeoutMs });
        }
        catch (PlaywrightException exception) when (IsMissingOption(exception))
        {
            try
            {
                await locator.SelectOptionAsync(new SelectOptionValue { Value = option }, new LocatorSelectOptionOptions { Timeout = FlowRules.StepTimeoutMs });
            }
            catch (PlaywrightException again) when (IsMissingOption(again))
            {
                return ScanProblem.Of(ScanProblemCode.FlowOptionNotFound, ("option", option));
            }
        }
        catch (TimeoutException)
        {
            // The list is there, but the option never appeared; otherwise the list itself was not found.
            if (await locator.CountAsync() == 1)
            {
                return ScanProblem.Of(ScanProblemCode.FlowOptionNotFound, ("option", option));
            }

            throw;
        }

        await SettleAsync();
        return null;
    }

    private async Task<ScanProblem?> WaitAsync(FlowStep step, CancellationToken cancellationToken)
    {
        if (step.Target is { } target)
        {
            await Locate(target).WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = FlowRules.MaxWaitMilliseconds });
        }
        else
        {
            await Task.Delay(Math.Clamp(step.Milliseconds ?? 0, 0, FlowRules.MaxWaitMilliseconds), cancellationToken);
        }

        return null;
    }

    private ILocator Locate(FlowTarget target)
    {
        if (target.Role is { } role)
        {
            if (Enum.TryParse<AriaRole>(role, ignoreCase: true, out var aria))
            {
                return _page.GetByRole(aria, new PageGetByRoleOptions { Name = target.Name });
            }

            // Roles the browser library does not list are found by the attribute alone.
            return _page.Locator($"[role=\"{role}\"]");
        }

        return target.Label is { } label ? _page.GetByLabel(label) : _page.Locator(target.Css!);
    }

    /// <summary>Waits for a page a step started to load, and briefly for it to go idle.</summary>
    private async Task SettleAsync()
    {
        try
        {
            await _page.WaitForLoadStateAsync(LoadState.Load, new PageWaitForLoadStateOptions { Timeout = FlowRules.StepTimeoutMs });
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = SettleTimeoutMs });
        }
        catch (TimeoutException)
        {
            // Pages that never go idle go on as they are.
        }
    }

    private ScanProblem NotFound(FlowStep step) => step.Target is { } target
        ? ScanProblem.Of(
            ScanProblemCode.FlowElementNotFound,
            ("target", target.Describe()),
            ("seconds", (step.Action == FlowAction.Wait ? FlowRules.MaxWaitMilliseconds : FlowRules.StepTimeoutMs) / 1000))
        : ScanProblem.Of(ScanProblemCode.Timeout, ("seconds", LoadTimeoutMs / 1000));

    private ScanProblem Explain(FlowStep step, PlaywrightException exception)
    {
        var message = exception.Message;
        if (step.Target is { } target)
        {
            if (StrictMode().Match(message) is { Success: true } strict)
            {
                return ScanProblem.Of(ScanProblemCode.FlowElementAmbiguous, ("target", target.Describe()), ("count", strict.Groups[1].Value));
            }

            if (message.Contains("Timeout", StringComparison.Ordinal) && message.Contains("exceeded", StringComparison.Ordinal))
            {
                return NotFound(step);
            }
        }

        return ScanProblem.Of(ScanProblemCode.FlowActionFailed, ("detail", Detail(message)));
    }

    private static bool IsMissingOption(PlaywrightException exception) =>
        exception.Message.Contains("did not find some options", StringComparison.OrdinalIgnoreCase);

    private string Detail(string message)
    {
        var line = Scrub(message.Split('\n', 2)[0].Trim())!;
        return line.Length > ScanProblem.DetailMaxLength ? line[..ScanProblem.DetailMaxLength] : line;
    }

    [GeneratedRegex(@"strict mode violation: .* resolved to (\d+) elements")]
    private static partial Regex StrictMode();

    /// <summary>Times a step.</summary>
    public static Stopwatch Clock() => Stopwatch.StartNew();
}
