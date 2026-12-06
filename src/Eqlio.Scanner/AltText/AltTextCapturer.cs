using System.Text.Json;
using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Flows;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Flows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner.AltText;

/// <summary>
/// Opens the pages of queued suggestions, with the project's sign-in details and sign-in flow as a scan would, and
/// takes each image (only the image, at its shown size) and what surrounds it. Then hands them to the API, which asks
/// the model. Nothing goes to a model from here.
/// </summary>
public sealed class AltTextCapturer(
    EqlioDbContext db,
    PageScanner scanner,
    EvidenceStore evidence,
    IAltTextQueue queue,
    TimeProvider time,
    ILogger<AltTextCapturer> logger,
    SiteCredentialProtector? secrets = null) : IAltTextCapturer
{
    /// <summary>Images smaller than this on either side are not worth a suggestion (tracking pixels, spacers).</summary>
    public const int MinSide = 8;

    private const int LoadTimeoutMs = 45_000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Finds the element, scrolls it into view and reads what surrounds it. Returns <c>{ state }</c> and, when it is
    /// there, its shown size and its context.
    /// </summary>
    private const string Read = """
        ([selector, limit]) => {
          let element = null;
          try { element = document.querySelector(selector); } catch { }
          if (!element) return { state: 'notFound' };
          const visible = typeof element.checkVisibility !== 'function' ||
            element.checkVisibility({ opacityProperty: true, visibilityProperty: true });
          if (!visible) return { state: 'hidden' };
          element.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
          const rect = element.getBoundingClientRect();
          const text = value => {
            if (value == null) return null;
            const clean = String(value).replace(/\s+/g, ' ').trim();
            return clean.length === 0 ? null : clean.slice(0, limit);
          };
          const textWithout = (root, skip) => {
            const clone = root.cloneNode(true);
            const inner = skip ? clone.querySelectorAll('img, svg, [role=img], input[type=image]') : [];
            for (const node of inner) node.remove();
            for (const node of clone.querySelectorAll('script, style, noscript, template')) node.remove();
            return text(clone.textContent);
          };
          const control = element.closest('a[href], button, [role=button], [role=link]');
          let controlKind = null;
          if (control) controlKind = control.matches('a[href], [role=link]') ? 'link' : 'button';
          if (element.matches('input[type=image]')) controlKind = 'button';
          const figure = element.closest('figure');
          const caption = figure ? figure.querySelector('figcaption') : null;
          let heading = null;
          const headings = Array.from(document.querySelectorAll('h1, h2, h3, h4, h5, h6, [role=heading]'));
          for (const candidate of headings) {
            if (candidate.compareDocumentPosition(element) & Node.DOCUMENT_POSITION_FOLLOWING) heading = candidate;
            else break;
          }
          let block = element.parentElement;
          while (block && block !== document.body && (block.textContent || '').trim().length < 40) block = block.parentElement;
          const source = element.currentSrc || element.src || (element.getAttribute && element.getAttribute('src')) || '';
          let fileName = null;
          try { fileName = source && !source.startsWith('data:') ? decodeURIComponent(new URL(source, document.baseURI).pathname.split('/').pop()) : null; } catch { }
          const lang = (element.closest('[lang]') || document.documentElement).getAttribute('lang');
          return {
            state: rect.width < 1 || rect.height < 1 ? 'zeroSize' : 'ok',
            width: rect.width, height: rect.height,
            context: {
              pageTitle: text(document.title),
              language: text(lang),
              alt: element.hasAttribute('alt') ? element.getAttribute('alt') : null,
              title: text(element.getAttribute('title')),
              ariaLabel: text(element.getAttribute('aria-label')),
              fileName: text(fileName),
              control: controlKind,
              linkTarget: control && control.href ? text(control.href) : null,
              controlText: control ? textWithout(control, true) : null,
              caption: caption ? text(caption.textContent) : null,
              heading: heading ? text(heading.textContent) : null,
              nearbyText: block && block !== document.body ? textWithout(block, true) : null,
              width: Math.round(rect.width), height: Math.round(rect.height),
            },
          };
        }
        """;

    private sealed record ReadResult(string State, double Width, double Height, AltTextContext? Context);

    public async Task CaptureAsync(Guid[] suggestionIds, CancellationToken cancellationToken)
    {
        var suggestions = await db.AltTextSuggestions
            .Where(s => suggestionIds.Contains(s.Id) && s.Status == AltTextStatus.Queued)
            .ToListAsync(cancellationToken);
        if (suggestions.Count == 0)
        {
            return;
        }

        var captured = new List<Guid>();
        foreach (var scanGroup in suggestions.GroupBy(s => s.ScanId))
        {
            var access = await AccessAsync(scanGroup.Key, cancellationToken);
            if (access.Problem is { } problem)
            {
                foreach (var suggestion in scanGroup)
                {
                    Fail(suggestion, problem);
                }

                await db.SaveChangesAsync(CancellationToken.None);
                continue;
            }

            var pages = await db.ScanPages.AsNoTracking()
                .Where(p => p.ScanId == scanGroup.Key)
                .Where(p => scanGroup.Select(s => s.PageId).Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.FinalUrl ?? p.Url, cancellationToken);

            await using var slot = await scanner.OpenSlotAsync(access.Site);
            foreach (var pageGroup in scanGroup.GroupBy(s => s.PageId))
            {
                if (!pages.TryGetValue(pageGroup.Key, out var url))
                {
                    foreach (var suggestion in pageGroup)
                    {
                        Fail(suggestion, "pageFailed");
                    }

                    continue;
                }

                await CapturePageAsync(slot, url, [.. pageGroup], captured, cancellationToken);
                await db.SaveChangesAsync(CancellationToken.None);
            }
        }

        await db.SaveChangesAsync(CancellationToken.None);
        if (captured.Count > 0)
        {
            queue.Suggest(captured);
        }
    }

    private async Task CapturePageAsync(
        BrowserSlot slot, string url, List<AltTextSuggestion> suggestions, List<Guid> captured, CancellationToken cancellationToken)
    {
        IPage? page = null;
        try
        {
            if (!(await scanner.Policy.CheckUrlAsync(url, cancellationToken)).Allowed)
            {
                suggestions.ForEach(s => Fail(s, "pageFailed"));
                return;
            }

            page = await slot.OpenLivePageAsync(ScanViewport.Desktop);
            var response = await page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = LoadTimeoutMs });
            if (response is { Ok: false })
            {
                suggestions.ForEach(s => Fail(s, "pageFailed"));
                return;
            }

            try
            {
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 5000 });
            }
            catch (TimeoutException)
            {
                // Pages that keep a connection open never go idle; what has loaded is enough.
            }

            foreach (var suggestion in suggestions)
            {
                await CaptureImageAsync(page, suggestion, captured, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException)
        {
            logger.LogInformation(exception, "Alt text: page {Url} could not be opened", url);
            foreach (var suggestion in suggestions.Where(s => s.Status == AltTextStatus.Queued))
            {
                Fail(suggestion, "pageFailed");
            }
        }
        finally
        {
            if (page is not null)
            {
                await page.CloseAsync();
            }
        }
    }

    private async Task CaptureImageAsync(IPage page, AltTextSuggestion suggestion, List<Guid> captured, CancellationToken cancellationToken)
    {
        try
        {
            var result = (await page.EvaluateAsync<JsonElement>(Read, new object[] { suggestion.Selector, AltTextContext.TextLimit }))
                .Deserialize<ReadResult>(Json);
            if (result is null || result.State != "ok" || result.Context is null)
            {
                Fail(suggestion, result?.State == "notFound" ? "notFound" : "hidden");
                return;
            }

            if (result.Width < MinSide || result.Height < MinSide)
            {
                Fail(suggestion, "tooSmall");
                return;
            }

            // Only the image, without the frame and surroundings of the evidence screenshots, so the model sees it as
            // a visitor does.
            await using var handle = await page.EvaluateHandleAsync("selector => document.querySelector(selector)", suggestion.Selector);
            if (handle.AsElement() is not { } element)
            {
                Fail(suggestion, "notFound");
                return;
            }

            var image = await element.ScreenshotAsync(new ElementHandleScreenshotOptions
            {
                Type = ScreenshotType.Jpeg,
                Quality = 85,
                Animations = ScreenshotAnimations.Disabled,
                Scale = ScreenshotScale.Css,
                Timeout = 15_000,
            });
            suggestion.ImagePath = await evidence.WriteAsync(
                EvidenceStore.AltTextPathFor(suggestion.ScanId, suggestion.Id), image, cancellationToken);
            suggestion.Context = result.Context;
            if (AltTextPrompt.PrimaryLanguage(result.Context.Language) is { } language)
            {
                suggestion.Language = language;
            }

            suggestion.Status = AltTextStatus.Suggesting;
            suggestion.Error = null;
            suggestion.UpdatedAt = time.GetUtcNow();
            captured.Add(suggestion.Id);
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException or JsonException)
        {
            logger.LogInformation(exception, "Alt text: image {Selector} could not be taken", suggestion.Selector);
            Fail(suggestion, "hidden");
        }
    }

    private void Fail(AltTextSuggestion suggestion, string error)
    {
        suggestion.Status = AltTextStatus.Failed;
        suggestion.Error = error;
        suggestion.UpdatedAt = time.GetUtcNow();
    }

    private sealed record Access(SiteAccess? Site, string? Problem);

    /// <summary>
    /// The sign-in details of the scan's project, and the session its sign-in flow leaves, so images behind a sign-in
    /// are taken as the scan saw them.
    /// </summary>
    private async Task<Access> AccessAsync(Guid scanId, CancellationToken cancellationToken)
    {
        var project = await db.Scans.AsNoTracking()
            .Where(s => s.Id == scanId)
            .Join(db.Projects, s => s.ProjectId, p => p.Id, (s, p) => new { p.Id, p.BaseUrl, p.Authentication })
            .FirstOrDefaultAsync(cancellationToken);
        if (project is null)
        {
            return new Access(null, "pageFailed");
        }

        SiteAccess? access = null;
        if (project.Authentication is { } authentication)
        {
            if (secrets?.TryUnprotect(authentication.Cipher) is not { IsEmpty: false } credentials)
            {
                return new Access(null, "signInFailed");
            }

            access = new SiteAccess(authentication.Origin, credentials, authentication.SignInPattern);
        }

        var signIn = await db.UserFlows.AsNoTracking()
            .FirstOrDefaultAsync(flow => flow.ProjectId == project.Id && flow.Kind == UserFlowKind.SignIn, cancellationToken);
        if (signIn is null)
        {
            return new Access(access, null);
        }

        FlowSecrets? flowSecrets = null;
        if (signIn.SecretsCipher is { } cipher && (flowSecrets = secrets?.TryUnprotectFlow(cipher)) is null)
        {
            return new Access(null, "signInFailed");
        }

        access ??= new SiteAccess(ScanUrl.Origin(project.BaseUrl), new SiteCredentials(), null);
        await using var slot = await scanner.OpenSlotAsync(access);
        var page = await slot.OpenLivePageAsync(ScanViewport.Desktop);
        try
        {
            var runner = new FlowRunner(slot, page, project.BaseUrl, logger);
            runner.AddSecrets(flowSecrets);
            foreach (var step in signIn.Steps)
            {
                if (step.Action == FlowAction.Scan)
                {
                    continue;
                }

                if (await runner.RunAsync(step, signIn, flowSecrets, cancellationToken) is not null)
                {
                    return new Access(null, "signInFailed");
                }
            }

            access.StorageState = await page.Context.StorageStateAsync();
            return new Access(access, null);
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException)
        {
            logger.LogInformation(exception, "Alt text: the sign-in flow of scan {ScanId} failed", scanId);
            return new Access(null, "signInFailed");
        }
        finally
        {
            await page.CloseAsync();
        }
    }
}
