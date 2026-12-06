using System.Collections.Concurrent;
using Eqlio.Core.Links;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Crawling;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Scanner;

/// <summary>The broken-link check of a site scan (<c>docs/broken-links.md</c>).</summary>
internal sealed partial class SiteCrawl
{
    /// <summary>Links listed so far by address; only read and changed inside a save, which holds <see cref="_dbLock"/>.</summary>
    private readonly Dictionary<string, ScanLink> _links = new(StringComparer.Ordinal);

    /// <summary>The ids and anchor names of the pages checked in this run, by their address and final address.</summary>
    private readonly ConcurrentDictionary<string, IReadOnlySet<string>> _anchors = new(StringComparer.Ordinal);

    private async Task LoadLinksAsync(CancellationToken token)
    {
        var links = await WithDbAsync(() => _db.ScanLinks
            .AsNoTracking()
            .Where(link => link.ScanId == _scan.Id)
            .Select(link => new ScanLink { Id = link.Id, Url = link.Url })
            .ToListAsync(token));
        foreach (var link in links)
        {
            _links[link.Url] = link;
        }
    }

    /// <summary>
    /// Lists the page's links with their text there and remembers the places on the page a fragment can point at. A
    /// page checked again after a restart replaces its links of the earlier attempt.
    /// </summary>
    private async Task StagePageLinksAsync(QueuedPage page, PageVisit visit)
    {
        await _db.ScanLinkOccurrences.Where(o => o.PageId == page.Id).ExecuteDeleteAsync(CancellationToken.None);
        if (!_settings.CheckLinks || visit.Status != ScanPageStatus.Completed || visit.PageLinks is not { } pageLinks)
        {
            return;
        }

        var baseUri = new Uri(visit.FinalUrl ?? page.Url);
        _anchors[page.Url] = pageLinks.Anchors;
        if (CrawlUrl.TryNormalize(baseUri.AbsoluteUri, null, out var final))
        {
            _anchors[final.AbsoluteUri] = pageLinks.Anchors;
        }

        var byUrl = new Dictionary<string, (string? Text, bool Skip)>(StringComparer.Ordinal);
        foreach (var link in pageLinks.Links)
        {
            if (!TryLinkAddress(link.Href, baseUri, out var url))
            {
                continue;
            }

            var text = string.IsNullOrWhiteSpace(link.Text) ? null : Truncate(link.Text.Trim(), ScanLinkOccurrence.TextMaxLength);
            if (byUrl.TryGetValue(url, out var known))
            {
                // The first link with a text names the address on this page.
                byUrl[url] = (known.Text ?? text, known.Skip || link.SkipLink);
            }
            else
            {
                byUrl[url] = (text, link.SkipLink);
            }
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var (url, (text, skip)) in byUrl)
        {
            if (_links.TryGetValue(url, out var link) && link.Id > 0)
            {
                _db.ScanLinkOccurrences.Add(new ScanLinkOccurrence { LinkId = link.Id, PageId = page.Id, Text = text, SkipLink = skip });
                continue;
            }

            if (_links.Count >= _scanner.Options.MaxLinks)
            {
                continue;
            }

            // Its id is set when the save goes through, before the next save reads it.
            link = new ScanLink
            {
                ScanId = _scan.Id,
                Url = url,
                External = !IsOnSite(new Uri(url)),
                FoundAt = now,
                Occurrences = [new ScanLinkOccurrence { PageId = page.Id, Text = text, SkipLink = skip }],
            };
            _links[url] = link;
            _db.ScanLinks.Add(link);
        }
    }

    /// <summary>The normalised address of a link with its fragment, if it has one; false for anything but http and https.</summary>
    private static bool TryLinkAddress(string href, Uri baseUri, out string url)
    {
        url = string.Empty;
        if (!CrawlUrl.TryNormalize(href, baseUri, out var normalized) || !Uri.TryCreate(baseUri, href.Trim(), out var resolved))
        {
            return false;
        }

        url = resolved.Fragment.Length > 1 ? normalized.AbsoluteUri + resolved.Fragment : normalized.AbsoluteUri;
        return url.Length <= ScanUrl.MaxLength;
    }

    /// <summary>
    /// Checks every link not yet checked, each address once: links to pages the scan checked take the page's answer,
    /// the rest are asked with <c>HEAD</c> (or <c>GET</c>) through the same target checks as the pages. Requests to
    /// the site wait their turn like the pages; requests to another site wait their turn per host.
    /// </summary>
    private async Task CheckLinksAsync(CancellationToken token)
    {
        if (!_settings.CheckLinks)
        {
            return;
        }

        var pending = await WithDbAsync(() => _db.ScanLinks
            .AsNoTracking()
            .Where(link => link.ScanId == _scan.Id && link.Status == LinkStatus.Pending)
            .OrderBy(link => link.Id)
            .Select(link => new PendingLink(link.Id, link.Url))
            .ToListAsync(token));
        if (pending.Count == 0)
        {
            return;
        }

        var pages = await WithDbAsync(() => _db.ScanPages
            .AsNoTracking()
            .Where(page => page.ScanId == _scan.Id && page.HttpStatus != null)
            .Select(page => new { page.Url, page.FinalUrl, page.HttpStatus })
            .ToListAsync(token));
        var pageStatus = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var page in pages.Where(page => page.FinalUrl is null))
        {
            pageStatus[page.Url] = page.HttpStatus!.Value;
        }

        var hostGates = new ConcurrentDictionary<string, RequestGate>(StringComparer.OrdinalIgnoreCase);
        var options = new ParallelOptions { MaxDegreeOfParallelism = _scanner.Options.LinkConcurrency, CancellationToken = token };
        var groups = pending.GroupBy(link => ScanLink.WithoutFragment(link.Url), StringComparer.Ordinal).ToList();
        await Parallel.ForEachAsync(groups, options, async (group, ct) =>
        {
            var results = await CheckAddressAsync(group.Key, [.. group], pageStatus, hostGates, ct);
            var now = DateTimeOffset.UtcNow;
            await WithDbAsync(async () =>
            {
                foreach (var result in results)
                {
                    await _db.ScanLinks
                        .Where(link => link.Id == result.Id)
                        .ExecuteUpdateAsync(set => set
                            .SetProperty(l => l.External, result.External)
                            .SetProperty(l => l.Status, result.Status)
                            .SetProperty(l => l.Problem, result.Problem)
                            .SetProperty(l => l.HttpStatus, result.HttpStatus)
                            .SetProperty(l => l.FinalUrl, result.FinalUrl)
                            .SetProperty(l => l.Redirects, result.Redirects)
                            .SetProperty(l => l.CheckedAt, now), CancellationToken.None);
                }
            });
        });
    }

    private sealed record PendingLink(long Id, string Url);

    /// <summary>Asks one address, at most once, and judges each link to it (with its fragment, if any).</summary>
    private async Task<List<ScanLink>> CheckAddressAsync(
        string address, List<PendingLink> links, Dictionary<string, int> pageStatus,
        ConcurrentDictionary<string, RequestGate> hostGates, CancellationToken token)
    {
        var uri = new Uri(address);
        var external = !IsOnSite(uri);
        var fragments = links.Select(link => ScanLink.FragmentOf(link.Url)).ToList();

        // Places on pages are only looked for on the site.
        _anchors.TryGetValue(address, out var anchors);
        var wantAnchors = !external && anchors is null && fragments.Any(f => f is not null && !string.Equals(f, "top", StringComparison.OrdinalIgnoreCase));

        LinkResponse? response = null;
        (LinkStatus Status, LinkProblem? Problem)? skipped = null;
        if (external && !_settings.CheckExternalLinks)
        {
            skipped = (LinkStatus.Skipped, LinkProblem.ExternalOff);
        }
        else if (!await RobotsAllowAsync(uri))
        {
            skipped = (LinkStatus.Skipped, LinkProblem.Robots);
        }
        else if (!external && !wantAnchors && pageStatus.TryGetValue(address, out var status))
        {
            // A page the scan checked: its answer is known.
            response = new LinkResponse(status, uri, 0, LinkFailure.None);
        }
        else if (external && _scanner.LinkCache.TryGet(address, out var cached))
        {
            response = cached;
        }
        else
        {
            var gate = external
                ? hostGates.GetOrAdd(uri.IdnHost, _ => new RequestGate(TimeSpan.FromMilliseconds(_scanner.Options.ExternalLinkDelayMs)))
                : _gate;
            await gate.WaitTurnAsync(token);
            response = await _fetcher!.CheckLinkAsync(uri, wantAnchors, TimeSpan.FromSeconds(_scanner.Options.LinkTimeoutSeconds), token);
            if (external)
            {
                _scanner.LinkCache.Set(address, response);
            }

            anchors ??= response.Anchors;
        }

        var results = new List<ScanLink>(links.Count);
        for (var i = 0; i < links.Count; i++)
        {
            var result = new ScanLink { Id = links[i].Id, Url = links[i].Url, External = external };
            if (skipped is { } skip)
            {
                (result.Status, result.Problem) = skip;
            }
            else
            {
                Judge(result, response!, external);
                if (result.Status is LinkStatus.Ok or LinkStatus.Warning && !external && fragments[i] is { } fragment &&
                    anchors is not null && !ScanLink.AnchorExists(fragment, anchors))
                {
                    result.Status = LinkStatus.Broken;
                    result.Problem = LinkProblem.MissingAnchor;
                }
            }

            results.Add(result);
        }

        return results;
    }

    /// <summary>
    /// Whether robots.txt allows the address, when the project respects it. A robots.txt that cannot be read because
    /// the site does not answer does not stop the check: the link's own request shows the site is unreachable.
    /// </summary>
    private async Task<bool> RobotsAllowAsync(Uri uri)
    {
        if (!_settings.RespectRobotsTxt)
        {
            return true;
        }

        var (robots, problem) = await RobotsForAsync(CrawlUrl.Origin(uri));
        return problem?.Code == ScanProblemCode.RobotsUnreadable || robots.IsAllowed(CrawlUrl.PathAndQuery(uri));
    }

    private static void Judge(ScanLink result, LinkResponse response, bool external)
    {
        result.HttpStatus = response.Status;
        result.Redirects = response.Redirects;
        result.FinalUrl = response.Redirects > 0 ? Truncate(response.FinalUrl.AbsoluteUri, ScanUrl.MaxLength) : null;
        (result.Status, result.Problem) = response.Failure switch
        {
            LinkFailure.Timeout => (LinkStatus.Broken, LinkProblem.Timeout),
            LinkFailure.DnsError => (LinkStatus.Broken, LinkProblem.DnsError),
            LinkFailure.Unreachable => (LinkStatus.Broken, LinkProblem.Unreachable),
            LinkFailure.Blocked => (LinkStatus.Skipped, LinkProblem.Blocked),
            LinkFailure.TooManyRedirects => (LinkStatus.Broken, LinkProblem.TooManyRedirects),
            _ => response.Status switch
            {
                // Rate limits and bot blocks say nothing about the page itself.
                429 => (LinkStatus.Unverified, LinkProblem.BotBlocked),
                401 or 403 or 999 when external => (LinkStatus.Unverified, LinkProblem.BotBlocked),
                >= 400 => (LinkStatus.Broken, LinkProblem.HttpError),
                _ when response.Redirects >= ScanLink.ChainRedirects => (LinkStatus.Warning, LinkProblem.RedirectChain),
                _ => (LinkStatus.Ok, (LinkProblem?)null),
            },
        };
    }
}
