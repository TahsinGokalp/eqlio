using System.Text.Json;
using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Ai.Review;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner.AiReview;

/// <summary>
/// Opens each page of a run, with the project's sign-in details and sign-in flow as a scan would, and reads what the
/// reviews judge: images with their text alternative (and a picture of each), links and buttons, headings, field
/// labels and the text. Then hands the run to the API, which asks the model. Nothing goes to a model from here.
/// </summary>
public sealed class AiReviewReader(
    EqlioDbContext db,
    PageScanner scanner,
    EvidenceStore evidence,
    IAiReviewQueue queue,
    TimeProvider time,
    ILogger<AiReviewReader> logger,
    SiteCredentialProtector? secrets = null) : IAiReviewReader
{
    private const int LoadTimeoutMs = 45_000;

    /// <summary>The most links, headings, fields and paragraphs read from one page.</summary>
    public const int ReadLimit = 200;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record ReadImage(
        string Selector, string Kind, string? Source, string? Alt, string? Name, bool Hidden, bool InLink, string? LinkText,
        string? Control, string? ControlText, string? Caption, string? Heading, string? NearbyText, double Width, double Height);

    private sealed record ReadPage(
        string? Title,
        string? Language,
        List<ReadImage> Images,
        List<AiReviewControl> Controls,
        List<AiReviewHeading> Headings,
        List<AiReviewField> Fields,
        List<string> Text);

    public async Task ReadAsync(Guid runId, CancellationToken cancellationToken)
    {
        var run = await db.AiReviewRuns.Include(r => r.Pages).FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);
        if (run is null || run.Status != AiReviewRunStatus.Reading)
        {
            return;
        }

        var access = await ScanSiteAccess.ForScanAsync(db, scanner, run.ScanId, logger, secrets, cancellationToken);
        var queued = run.Pages.Where(p => p.Status == AiReviewPageStatus.Queued).OrderBy(p => p.Id).ToList();
        if (access.Problem is { } problem)
        {
            queued.ForEach(p => Fail(p, problem));
        }
        else
        {
            var urls = await db.ScanPages.AsNoTracking()
                .Where(p => p.ScanId == run.ScanId)
                .Where(p => queued.Select(q => q.PageId).Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.FinalUrl ?? p.Url, cancellationToken);
            await using var slot = await scanner.OpenSlotAsync(access.Site);
            foreach (var page in queued)
            {
                if (urls.TryGetValue(page.PageId, out var url))
                {
                    await ReadPageAsync(slot, run, page, url, cancellationToken);
                }
                else
                {
                    Fail(page, "pageFailed");
                }

                await db.SaveChangesAsync(CancellationToken.None);
            }
        }

        run.Status = AiReviewRunStatus.Reviewing;
        run.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(CancellationToken.None);
        queue.Review(run.Id);
    }

    private async Task ReadPageAsync(BrowserSlot slot, AiReviewRun run, AiReviewPage reviewPage, string url, CancellationToken cancellationToken)
    {
        IPage? page = null;
        try
        {
            if (!(await scanner.Policy.CheckUrlAsync(url, cancellationToken)).Allowed)
            {
                Fail(reviewPage, "pageFailed");
                return;
            }

            page = await slot.OpenLivePageAsync(ScanViewport.Desktop);
            var response = await page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = LoadTimeoutMs });
            if (response is { Ok: false })
            {
                Fail(reviewPage, "pageFailed");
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

            var read = (await page.EvaluateAsync<JsonElement>(
                    Script,
                    new { limit = ReadLimit, textLimit = AiReviewContent.TextLimit, blockLimit = AiReviewContent.BlockLimit }))
                .Deserialize<ReadPage>(Json) ?? throw new JsonException("The page returned nothing.");

            var images = new List<AiReviewImage>();
            if (reviewPage.Kinds.Contains(AiReviewKind.AltText))
            {
                var eligible = read.Images
                    .Where(i => i.Width >= Eqlio.Scanner.AltText.AltTextCapturer.MinSide && i.Height >= Eqlio.Scanner.AltText.AltTextCapturer.MinSide)
                    .Select(i => (Read: i, Inventory: new InventoryImage(i.Selector, i.Kind, i.Source, i.Alt, i.Name, i.Hidden, i.InLink, i.LinkText)))
                    .ToList();
                var chosen = AiReviewItems.Images(new PageInventory { Images = [.. eligible.Select(e => e.Inventory)] })
                    .Select(i => eligible.First(e => e.Inventory.Selector == i.Selector).Read);
                foreach (var image in chosen)
                {
                    var path = await ShootAsync(page, run, reviewPage, image.Selector, images.Count + 1, cancellationToken);
                    images.Add(new AiReviewImage(
                        image.Selector,
                        (string.IsNullOrWhiteSpace(image.Name) ? image.Alt : image.Name) ?? string.Empty,
                        path,
                        image.Control,
                        image.ControlText,
                        image.Caption,
                        image.Heading,
                        image.NearbyText));
                }
            }

            reviewPage.Content = new AiReviewContent
            {
                Title = read.Title,
                Language = read.Language,
                Images = images,
                Controls = read.Controls,
                Headings = read.Headings,
                Fields = read.Fields,
                Text = read.Text,
            };
            reviewPage.Status = AiReviewPageStatus.Read;
            reviewPage.Error = null;
            reviewPage.UpdatedAt = time.GetUtcNow();
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException or JsonException)
        {
            logger.LogInformation(exception, "AI review: page {Url} could not be read", url);
            Fail(reviewPage, "pageFailed");
        }
        finally
        {
            if (page is not null)
            {
                await page.CloseAsync();
            }
        }
    }

    /// <summary>Takes a picture of the image alone, as a visitor sees it; null when it cannot be taken.</summary>
    private async Task<string?> ShootAsync(IPage page, AiReviewRun run, AiReviewPage reviewPage, string selector, int number, CancellationToken cancellationToken)
    {
        try
        {
            await using var handle = await page.EvaluateHandleAsync(
                "selector => { const el = document.querySelector(selector); if (el) el.scrollIntoView({ block: 'center', behavior: 'instant' }); return el; }",
                selector);
            if (handle.AsElement() is not { } element)
            {
                return null;
            }

            var image = await element.ScreenshotAsync(new ElementHandleScreenshotOptions
            {
                Type = ScreenshotType.Jpeg,
                Quality = 85,
                Animations = ScreenshotAnimations.Disabled,
                Scale = ScreenshotScale.Css,
                Timeout = 15_000,
            });
            return await evidence.WriteAsync(
                EvidenceStore.AiReviewPathFor(run.ScanId, run.Id, reviewPage.PageId, number), image, cancellationToken);
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException)
        {
            logger.LogInformation(exception, "AI review: image {Selector} could not be taken", selector);
            return null;
        }
    }

    private void Fail(AiReviewPage page, string error)
    {
        page.Status = AiReviewPageStatus.Failed;
        page.Error = error;
        page.UpdatedAt = time.GetUtcNow();
    }

    /// <summary>Runs in the page; returns a <see cref="ReadPage"/> as JSON.</summary>
    internal const string Script = """
        ({ limit, textLimit, blockLimit }) => {
          const cut = (value, max) => {
            if (value === null || value === undefined) return null;
            const clean = String(value).replace(/\s+/g, ' ').trim();
            return clean.length === 0 ? null : clean.slice(0, max);
          };
          const text = (value) => cut(value, textLimit);
          const rendered = (el) => typeof el.checkVisibility === 'function'
            ? el.checkVisibility({ opacityProperty: true, visibilityProperty: true })
            : el.getClientRects().length > 0;
          const ariaHidden = (el) => el.closest('[aria-hidden="true"]') !== null;
          const shown = (el) => rendered(el) && !ariaHidden(el);
          const selectorOf = (el) => {
            const parts = [];
            let node = el;
            while (node && node.nodeType === 1 && node !== document.documentElement) {
              if (node.id && document.querySelectorAll('#' + CSS.escape(node.id)).length === 1) {
                parts.unshift('#' + CSS.escape(node.id));
                break;
              }
              const tag = node.localName;
              const parent = node.parentElement;
              let part = CSS.escape(tag);
              if (parent) {
                const same = Array.from(parent.children).filter((c) => c.localName === tag);
                if (same.length > 1) part += ':nth-of-type(' + (same.indexOf(node) + 1) + ')';
              }
              parts.unshift(part);
              node = parent;
            }
            return parts.join(' > ').slice(0, 1000);
          };
          const byIds = (ids) => (ids || '').split(/\s+/).filter(Boolean)
            .map((id) => document.getElementById(id)).filter(Boolean)
            .map((el) => el.textContent).join(' ');
          const textOf = (root, without) => {
            const clone = root.cloneNode(true);
            for (const node of clone.querySelectorAll('script, style, noscript, template, [aria-hidden="true"]')) node.remove();
            if (without) {
              const path = [];
              for (let n = without; n && n !== root; n = n.parentElement) {
                path.unshift(Array.prototype.indexOf.call(n.parentElement.children, n));
              }
              let target = clone;
              for (const index of path) target = target && target.children[index];
              if (target && target !== clone) target.remove();
            }
            return cut(clone.textContent, textLimit);
          };
          const block = (el) => {
            let node = el.parentElement;
            while (node && node !== document.body && (node.textContent || '').trim().length < 40) node = node.parentElement;
            return node && node !== document.body ? node : null;
          };
          const nameOf = (el) => {
            let name = el.getAttribute('aria-labelledby') ? byIds(el.getAttribute('aria-labelledby')) : null;
            name = name || el.getAttribute('aria-label');
            if (!name && el.localName === 'input') name = el.value || el.getAttribute('alt');
            if (!name) {
              const clone = el.cloneNode(true);
              for (const img of clone.querySelectorAll('img[alt]')) img.replaceWith(' ' + img.getAttribute('alt') + ' ');
              for (const node of clone.querySelectorAll('script, style, [aria-hidden="true"]')) node.remove();
              name = clone.textContent;
            }
            return text(name || el.getAttribute('title'));
          };

          // Images, with what surrounds them
          const images = [];
          const headingList = Array.from(document.querySelectorAll('h1, h2, h3, h4, h5, h6, [role="heading"]'));
          for (const el of document.querySelectorAll('img, svg, input[type="image" i], [role="img"]')) {
            if (images.length >= limit) break;
            if (el.localName === 'svg' && el.parentElement && el.parentElement.closest('svg')) continue;
            if (!rendered(el)) continue;
            const kind = el.localName === 'img' ? 'img' : el.localName === 'svg' ? 'svg' : el.localName === 'input' ? 'input' : 'role';
            const alt = el.hasAttribute('alt') ? el.getAttribute('alt') : null;
            const role = (el.getAttribute('role') || '').toLowerCase();
            let name = el.getAttribute('aria-labelledby') ? byIds(el.getAttribute('aria-labelledby')) : null;
            name = name || el.getAttribute('aria-label') || alt;
            if (!name && el.localName === 'svg') {
              const title = el.querySelector(':scope > title');
              name = title ? title.textContent : null;
            }
            name = name || el.getAttribute('title');
            const control = el.closest('a[href], button, [role="button"], [role="link"]');
            const figure = el.closest('figure');
            const caption = figure ? figure.querySelector('figcaption') : null;
            let heading = null;
            for (const candidate of headingList) {
              if (candidate.compareDocumentPosition(el) & Node.DOCUMENT_POSITION_FOLLOWING) heading = candidate;
              else break;
            }
            const around = block(el);
            const rect = el.getBoundingClientRect();
            images.push({
              selector: selectorOf(el),
              kind,
              source: cut(el.currentSrc || el.src || el.getAttribute('src'), 500),
              alt: alt === null ? null : text(alt),
              name: text(name),
              hidden: ariaHidden(el) || role === 'presentation' || role === 'none' || alt === '',
              inLink: control !== null && control !== el,
              linkText: control && control !== el ? text(control.innerText || '') : null,
              control: control ? (control.matches('a[href], [role="link"]') ? 'link' : 'button') : (kind === 'input' ? 'button' : null),
              controlText: control && control !== el ? textOf(control, el) : null,
              caption: caption ? text(caption.textContent) : null,
              heading: heading ? text(heading.textContent) : null,
              nearbyText: around ? textOf(around, el) : null,
              width: rect.width, height: rect.height,
            });
          }

          // Links and buttons
          const controls = [];
          for (const el of document.querySelectorAll('a[href], button, [role="link"], [role="button"], input[type="submit" i], input[type="button" i], input[type="reset" i]')) {
            if (controls.length >= limit) break;
            if (!shown(el)) continue;
            const name = nameOf(el);
            if (!name) continue;
            const isLink = el.matches('a[href], [role="link"]');
            const around = block(el);
            controls.push({
              selector: selectorOf(el),
              kind: isLink ? 'link' : 'button',
              name,
              target: isLink && el.href ? cut(el.href, 500) : null,
              context: around ? textOf(around, el) : null,
            });
          }

          // Headings, with the text that follows each
          const headings = [];
          for (const el of headingList) {
            if (headings.length >= limit) break;
            if (!shown(el)) continue;
            const headingText = text(el.innerText || el.textContent);
            if (!headingText) continue;
            const level = el.getAttribute('role') === 'heading'
              ? parseInt(el.getAttribute('aria-level') || '2', 10)
              : parseInt(el.localName.slice(1), 10);
            let following = '';
            const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
            walker.currentNode = el;
            let node;
            while ((node = walker.nextNode())) {
              if (el.contains(node)) continue;
              const parent = node.parentElement;
              if (!parent || parent.closest('script, style, noscript, template')) continue;
              if (parent.closest('h1, h2, h3, h4, h5, h6, [role="heading"]')) break;
              following += ' ' + node.textContent;
              if (following.length > textLimit * 2) break;
            }
            headings.push({
              selector: selectorOf(el),
              level: Math.min(6, Math.max(1, Number.isFinite(level) ? level : 2)),
              text: headingText,
              following: text(following),
            });
          }

          // Form field labels
          const fields = [];
          for (const el of document.querySelectorAll('input, select, textarea, [role="textbox"], [role="combobox"], [role="checkbox"], [role="radio"], [role="switch"], [role="slider"], [role="spinbutton"], [role="listbox"]')) {
            if (fields.length >= limit) break;
            const type = (el.getAttribute('type') || '').toLowerCase();
            if (el.localName === 'input' && ['hidden', 'submit', 'reset', 'button', 'image'].includes(type)) continue;
            if (!shown(el)) continue;
            let label = el.getAttribute('aria-labelledby') ? byIds(el.getAttribute('aria-labelledby')) : null;
            label = label || el.getAttribute('aria-label');
            if (!label && el.labels && el.labels.length > 0) label = Array.from(el.labels).map((l) => l.innerText || l.textContent).join(' ');
            label = text(label || el.getAttribute('title') || el.getAttribute('placeholder'));
            if (!label) continue;
            const fieldset = el.closest('fieldset');
            const legend = fieldset ? fieldset.querySelector('legend') : null;
            const form = el.closest('form');
            const around = block(el);
            fields.push({
              selector: selectorOf(el),
              type: el.localName === 'input' ? 'input:' + (type || 'text')
                : ['select', 'textarea'].includes(el.localName) ? el.localName : 'role:' + el.getAttribute('role'),
              label,
              context: text([legend ? legend.textContent : null, form && form.getAttribute('aria-label'), around ? around.textContent : null]
                .filter(Boolean).join(' · ')),
            });
          }

          // The text, in reading order: paragraphs and list items outside navigation, banners and footers
          const root = document.querySelector('main, [role="main"]') || document.body;
          const blocks = Array.from(root.querySelectorAll('p, li, dd, blockquote, figcaption, td'))
            .filter((el) => !el.closest('nav, header, footer, [role="navigation"], [role="banner"], [role="contentinfo"], [aria-hidden="true"]'))
            .filter((el) => !el.querySelector('p, li, dd, blockquote, td'));
          const paragraphs = [];
          for (const el of blocks) {
            if (paragraphs.length >= limit) break;
            if (!rendered(el)) continue;
            const value = cut(el.innerText || el.textContent, blockLimit);
            if (value) paragraphs.push(value);
          }

          return {
            title: text(document.title),
            language: text(document.documentElement.getAttribute('lang') || ''),
            images, controls, headings, fields,
            text: paragraphs,
          };
        }
        """;
}
