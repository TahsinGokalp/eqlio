using System.Text.Json;
using Eqlio.Core.Media;
using Eqlio.Core.Scans;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner.Audiovisual;

/// <summary>
/// Reads the video and audio elements and embedded players of a page from its DOM only (<c>docs/media.md</c>): no
/// media file, player or service is asked anything. The same reading confirms the rule engine's undecided media
/// findings that <see cref="MediaJudgement"/> holds for certain.
/// </summary>
public static class MediaReader
{
    /// <summary>The rule engine's rule for captions of video (1.2.2); it can only ask for a review.</summary>
    public const string EngineCaptionRule = "video-caption";

    /// <summary>The rule engine's rule for sound that plays by itself (1.4.2); it always asks for a review.</summary>
    public const string EngineAudioRule = "no-autoplay-audio";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>The media of the page in document order, at most <see cref="PageInventory.ListLimit"/>; null when the page could not be read.</summary>
    public static async Task<(List<InventoryMedia> Media, bool Truncated)?> ReadAsync(IPage page, ILogger logger)
    {
        try
        {
            var result = await page.EvaluateAsync<JsonElement>(Script, Arguments(null));
            return (result.GetProperty("media").Deserialize<List<InventoryMedia>>(JsonOptions) ?? [],
                result.GetProperty("truncated").GetBoolean());
        }
        catch (Exception exception) when (exception is PlaywrightException or JsonException or KeyNotFoundException)
        {
            logger.LogDebug(exception, "Reading the media of {Url} failed", page.Url);
            return null;
        }
    }

    /// <summary>
    /// Turns the rule engine's undecided findings of <see cref="EngineCaptionRule"/> and <see cref="EngineAudioRule"/>
    /// into failures where the element shows the problem for certain. The rest stay for review.
    /// </summary>
    public static async Task ConfirmAsync(IPage page, IEnumerable<ScanIssue> issues, ILogger logger)
    {
        foreach (var issue in issues)
        {
            if (issue.Kind != ScanIssueKind.NeedsReview || issue.Selector is null ||
                issue.RuleId is not (EngineCaptionRule or EngineAudioRule))
            {
                continue;
            }

            InventoryMedia? media;
            try
            {
                var result = await page.EvaluateAsync<JsonElement>(Script, Arguments(issue.Selector));
                media = result.ValueKind == JsonValueKind.Object ? result.Deserialize<InventoryMedia>(JsonOptions) : null;
            }
            catch (Exception exception) when (exception is PlaywrightException or JsonException)
            {
                logger.LogDebug(exception, "Reading the medium {Selector} on {Url} failed", issue.Selector, page.Url);
                continue;
            }

            if (media is null)
            {
                continue;
            }

            var certain = issue.RuleId == EngineCaptionRule
                ? MediaJudgement.IsCaptionFailure(media)
                : MediaJudgement.IsAudioControlFailure(media);
            if (certain)
            {
                issue.Kind = ScanIssueKind.Violation;
            }
        }
    }

    private static object Arguments(string? selector) => new
    {
        selector,
        limit = PageInventory.ListLimit,
        textLimit = PageInventory.TextLimit,
        addressLimit = PageInventory.AddressLimit,
    };

    /// <summary>
    /// Runs in the page. With a selector, returns that element's medium or null; without, every medium of the page as
    /// <c>{ media, truncated }</c>. Reads attributes and what the browser already knows; starts no request.
    /// </summary>
    internal const string Script = """
        ({ selector, limit, textLimit, addressLimit }) => {
          const cut = (value, max) => {
            if (value === null || value === undefined) return null;
            const text = String(value).replace(/\s+/g, ' ').trim();
            return text.length > max ? text.slice(0, max) : text;
          };
          const rendered = (el) => {
            if (typeof el.checkVisibility === 'function') return el.checkVisibility({ visibilityProperty: true });
            return el.getClientRects().length > 0;
          };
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

          // Known players by host name; a frame elsewhere counts as a player only when it is allowed full screen or
          // autoplay and its path says embed, player or video.
          const players = [
            [/(^|\.)(youtube\.com|youtube-nocookie\.com|youtu\.be)$/i, 'youtube'],
            [/(^|\.)vimeo\.com$/i, 'vimeo'],
            [/(^|\.)(dailymotion\.com|dai\.ly)$/i, 'dailymotion'],
            [/(^|\.)(wistia\.com|wistia\.net|wi\.st)$/i, 'wistia'],
            [/(^|\.)(brightcove\.net|brightcove\.com)$/i, 'brightcove'],
            [/(^|\.)(jwplayer\.com|jwplatform\.com|jwpcdn\.com)$/i, 'jwplayer'],
            [/(^|\.)kaltura\.com$/i, 'kaltura'],
            [/(^|\.)twitch\.tv$/i, 'twitch'],
            [/(^|\.)tiktok\.com$/i, 'tiktok'],
            [/(^|\.)loom\.com$/i, 'loom'],
            [/(^|\.)ted\.com$/i, 'ted'],
            [/(^|\.)soundcloud\.com$/i, 'soundcloud'],
            [/(^|\.)spotify\.com$/i, 'spotify'],
            [/(^|\.)mixcloud\.com$/i, 'mixcloud'],
            [/(^|\.)podbean\.com$/i, 'podbean'],
          ];
          const providerOf = (el, src) => {
            let url;
            try { url = new URL(src, document.baseURI); } catch { return null; }
            if (!/^https?:$/.test(url.protocol)) return null;
            for (const [pattern, name] of players) if (pattern.test(url.hostname)) return name;
            const allow = (el.getAttribute('allow') || '').toLowerCase();
            const playerLike = el.hasAttribute('allowfullscreen') || /fullscreen|autoplay|picture-in-picture/.test(allow);
            return playerLike && /\/(embed|player|video|videos|watch|audio|podcast)(\/|$)/i.test(url.pathname) ? 'other' : null;
          };

          // Words that name a transcript, in the interface languages and a few more.
          const transcriptWords = /\b(transcripts?|transkript\w*|transkription|transcription|mitschrift|abschrift|textfassung|textversion|texte intégral|version texte|trascrizione|transcripción)\b|metin dökümü|deşifre|yazılı metni?/i;
          // The medium's own box: its figure, or its parent and up to two more ancestors that hold no other medium.
          const scopeOf = (el) => {
            const figure = el.closest('figure');
            if (figure) return figure;
            let scope = el.parentElement;
            for (let i = 0; i < 2 && scope && scope.parentElement && scope.parentElement !== document.body; i++) {
              if (scope.parentElement.querySelectorAll('video, audio, iframe, embed, object').length > 1) break;
              scope = scope.parentElement;
            }
            return scope || el;
          };
          const transcriptNear = (el) => {
            const described = cut(byIds(el.getAttribute('aria-describedby')), textLimit);
            if (described && transcriptWords.test(described)) return described.slice(0, 120);
            const scope = scopeOf(el);
            const media = 'video, audio, iframe, embed, object';
            const named = 'a, button, summary, h2, h3, h4, h5, h6, [role="button"], [role="heading"], [role="link"]';
            // The box itself and the two elements after it, unless they belong to another medium.
            const places = [scope];
            let next = scope.nextElementSibling;
            for (let i = 0; i < 2 && next && !next.matches(media) && !next.querySelector(media); i++, next = next.nextElementSibling) {
              places.push(next);
            }
            for (const place of places) {
              const candidates = [...(place !== scope && place.matches(named) ? [place] : []), ...place.querySelectorAll(named)];
              for (const candidate of candidates) {
                const label = cut(candidate.getAttribute('aria-label') || candidate.textContent, textLimit) || '';
                const href = candidate.localName === 'a' ? candidate.getAttribute('href') || '' : '';
                if (transcriptWords.test(label.slice(0, 200)) || transcriptWords.test(href)) {
                  return (label || href).slice(0, 120);
                }
              }
            }
            return null;
          };
          const pauseNearby = (el) => {
            const scope = scopeOf(el);
            return scope !== el &&
              scope.querySelector('button, [role="button"], input[type="button" i], input[type="image" i]') !== null;
          };

          const read = (el) => {
            const tag = el.localName;
            const isPlayer = tag === 'video' || tag === 'audio';
            const firstSource = isPlayer ? el.querySelector('source[src]') : null;
            const src = isPlayer
              ? (el.currentSrc || (el.getAttribute('src') ? el.src : '') || (firstSource ? firstSource.src : ''))
              : (el.getAttribute('src') ? el.src : el.getAttribute('data') ? el.data : '');
            const provider = isPlayer ? null : providerOf(el, src);
            if (!isPlayer && !provider) return null;
            // A track without a kind is subtitles; an unknown kind is metadata.
            const kinds = isPlayer
              ? Array.from(el.querySelectorAll('track')).map((t) => {
                  const kind = (t.getAttribute('kind') || 'subtitles').toLowerCase();
                  return ['subtitles', 'captions', 'descriptions', 'chapters'].includes(kind) ? kind : 'metadata';
                })
              : [];
            const name = cut(byIds(el.getAttribute('aria-labelledby')) || el.getAttribute('aria-label') || el.getAttribute('title'), textLimit);
            return {
              selector: selectorOf(el),
              kind: isPlayer ? tag : 'embed',
              source: cut(src, addressLimit),
              captions: kinds.includes('captions') || kinds.includes('subtitles'),
              autoplay: isPlayer ? el.autoplay : /[?&]autoplay=(1|true)\b/i.test(src),
              muted: isPlayer ? (el.muted || el.hasAttribute('muted')) : /[?&](mute|muted)=(1|true)\b/i.test(src),
              controls: isPlayer ? el.controls : true,
              descriptions: kinds.includes('descriptions'),
              loop: isPlayer ? el.loop : /[?&]loop=(1|true)\b/i.test(src),
              duration: isPlayer && Number.isFinite(el.duration) && el.duration > 0 ? el.duration : null,
              hidden: !rendered(el) || el.closest('[aria-hidden="true"]') !== null,
              pauseNearby: isPlayer ? pauseNearby(el) : false,
              transcript: transcriptNear(el),
              provider,
              name: name || null,
            };
          };

          if (selector) {
            let el = null;
            try { el = document.querySelector(selector); } catch { }
            return el && ['video', 'audio'].includes(el.localName) ? read(el) : null;
          }

          const media = [];
          let truncated = false;
          for (const el of document.querySelectorAll('video, audio, iframe, embed, object')) {
            const item = read(el);
            if (!item) continue;
            if (media.length >= limit) { truncated = true; break; }
            media.push(item);
          }
          return { media, truncated };
        }
        """;
}
