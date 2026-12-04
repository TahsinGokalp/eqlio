using System.Text.Json;
using Eqlio.Core.Scans;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>
/// Reads what a page holds for the guided tests (<see cref="PageInventory"/>): images, headings, form fields, media,
/// landmarks and skip links, each with a selector to find it again.
/// </summary>
public static class PageInventoryReader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Reads the inventory; null when the page could not be read, which leaves the scan of the page as it is.</summary>
    public static async Task<PageInventory?> ReadAsync(IPage page, ILogger logger)
    {
        try
        {
            var result = await page.EvaluateAsync<JsonElement>(
                Script,
                new { limit = PageInventory.ListLimit, textLimit = PageInventory.TextLimit, addressLimit = PageInventory.AddressLimit });
            return result.Deserialize<PageInventory>(JsonOptions);
        }
        catch (Exception exception) when (exception is PlaywrightException or JsonException)
        {
            logger.LogDebug(exception, "Reading the inventory of {Url} failed", page.Url);
            return null;
        }
    }

    /// <summary>Runs in the page; returns a <see cref="PageInventory"/> as JSON.</summary>
    internal const string Script = """
        ({ limit, textLimit, addressLimit }) => {
          const cut = (value, max) => {
            if (value === null || value === undefined) return null;
            const text = String(value).replace(/\s+/g, ' ').trim();
            return text.length > max ? text.slice(0, max) : text;
          };
          const text = (value) => cut(value, textLimit);
          const address = (value) => cut(value, addressLimit);

          const rendered = (el) => {
            if (typeof el.checkVisibility === 'function') {
              return el.checkVisibility({ visibilityProperty: true });
            }
            return el.getClientRects().length > 0;
          };
          const ariaHidden = (el) => el.closest('[aria-hidden="true"]') !== null;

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

          const take = (elements, map) => {
            const items = [];
            let truncated = false;
            for (const el of elements) {
              const item = map(el);
              if (!item) continue;
              if (items.length >= limit) { truncated = true; break; }
              items.push(item);
            }
            return [items, truncated];
          };

          // Images
          const imageElements = document.querySelectorAll('img, svg, input[type="image" i], area, [role="img"]');
          const [images, imagesTruncated] = take(imageElements, (el) => {
            if (el.localName === 'svg' && el.parentElement && el.parentElement.closest('svg')) return null;
            if (el.localName !== 'area' && !rendered(el)) return null;
            const kind = el.localName === 'img' ? 'img'
              : el.localName === 'svg' ? 'svg'
              : el.localName === 'input' ? 'input'
              : el.localName === 'area' ? 'area' : 'role';
            const alt = el.hasAttribute('alt') ? el.getAttribute('alt') : null;
            const role = (el.getAttribute('role') || '').toLowerCase();
            let name = el.getAttribute('aria-labelledby') ? byIds(el.getAttribute('aria-labelledby')) : null;
            name = name || el.getAttribute('aria-label') || alt;
            if (!name && el.localName === 'svg') {
              const title = el.querySelector(':scope > title');
              name = title ? title.textContent : null;
            }
            name = name || el.getAttribute('title');
            const hidden = ariaHidden(el) || role === 'presentation' || role === 'none' || alt === '';
            const link = el.closest('a[href], button, [role="button"], [role="link"]');
            const source = el.localName === 'img' ? (el.currentSrc || el.src)
              : el.localName === 'input' ? el.src
              : el.localName === 'area' ? el.href : null;
            return {
              selector: selectorOf(el),
              kind,
              source: address(source),
              alt: alt === null ? null : text(alt),
              name: text(name),
              hidden,
              inLink: link !== null && link !== el,
              linkText: link && link !== el ? text(link.innerText || link.getAttribute('aria-label') || '') : null,
            };
          });

          // Headings
          const headingElements = document.querySelectorAll('h1, h2, h3, h4, h5, h6, [role="heading"]');
          const [headings, headingsTruncated] = take(headingElements, (el) => {
            if (!rendered(el) || ariaHidden(el)) return null;
            const level = el.getAttribute('role') === 'heading'
              ? parseInt(el.getAttribute('aria-level') || '2', 10)
              : parseInt(el.localName.slice(1), 10);
            return {
              selector: selectorOf(el),
              level: Math.min(6, Math.max(1, Number.isFinite(level) ? level : 2)),
              text: text(el.innerText || el.textContent || '') || '',
            };
          });

          // Form fields
          const fieldElements = document.querySelectorAll('input, select, textarea, [role="textbox"], [role="combobox"], [role="checkbox"], [role="radio"], [role="switch"], [role="slider"], [role="spinbutton"], [role="listbox"]');
          const [fields, fieldsTruncated] = take(fieldElements, (el) => {
            const type = (el.getAttribute('type') || '').toLowerCase();
            if (el.localName === 'input' && ['hidden', 'submit', 'reset', 'button', 'image'].includes(type)) return null;
            if (!rendered(el) || ariaHidden(el)) return null;
            let label = null;
            let source = 'none';
            if (el.getAttribute('aria-labelledby')) {
              label = byIds(el.getAttribute('aria-labelledby'));
              source = 'aria-labelledby';
            }
            if (!label && el.getAttribute('aria-label')) {
              label = el.getAttribute('aria-label');
              source = 'aria-label';
            }
            if (!label && el.labels && el.labels.length > 0) {
              label = Array.from(el.labels).map((l) => l.innerText || l.textContent).join(' ');
              source = 'label';
            }
            if (!label && el.getAttribute('title')) {
              label = el.getAttribute('title');
              source = 'title';
            }
            if (!label && el.getAttribute('placeholder')) {
              label = el.getAttribute('placeholder');
              source = 'placeholder';
            }
            label = text(label);
            if (!label) source = 'none';
            const tag = el.localName === 'input' ? 'input:' + (type || 'text')
              : ['select', 'textarea'].includes(el.localName) ? el.localName
              : 'role:' + el.getAttribute('role');
            return {
              selector: selectorOf(el),
              type: tag,
              label,
              labelSource: source,
              required: el.required === true || el.getAttribute('aria-required') === 'true',
              autocomplete: text(el.getAttribute('autocomplete')),
            };
          });

          // Media
          const players = /youtube\.com|youtube-nocookie\.com|youtu\.be|vimeo\.com|dailymotion\.com|wistia|brightcove|jwplayer|kaltura|soundcloud\.com|spotify\.com|twitch\.tv/i;
          const mediaElements = document.querySelectorAll('video, audio, iframe, embed, object');
          const [media, mediaTruncated] = take(mediaElements, (el) => {
            const isPlayer = el.localName === 'video' || el.localName === 'audio';
            const src = isPlayer
              ? (el.currentSrc || el.src || (el.querySelector('source') ? el.querySelector('source').src : ''))
              : (el.src || el.data || '');
            if (!isPlayer && !players.test(src)) return null;
            const tracks = isPlayer
              ? Array.from(el.querySelectorAll('track')).some((t) => ['captions', 'subtitles'].includes((t.getAttribute('kind') || 'subtitles').toLowerCase()))
              : false;
            return {
              selector: selectorOf(el),
              kind: isPlayer ? el.localName : 'embed',
              source: address(src),
              captions: tracks,
              autoplay: isPlayer ? el.autoplay : /[?&]autoplay=(1|true)/i.test(src),
              muted: isPlayer ? el.muted : /[?&](mute|muted)=(1|true)/i.test(src),
              controls: isPlayer ? el.controls : true,
            };
          });

          // Landmarks
          const implicit = { header: 'banner', nav: 'navigation', main: 'main', aside: 'complementary', footer: 'contentinfo', search: 'search' };
          const landmarkRoles = ['banner', 'navigation', 'main', 'complementary', 'contentinfo', 'search', 'form', 'region'];
          const landmarks = [];
          for (const el of document.querySelectorAll('header, nav, main, aside, footer, search, form, section, [role]')) {
            if (landmarks.length >= limit || !rendered(el) || ariaHidden(el)) continue;
            let role = (el.getAttribute('role') || '').toLowerCase() || implicit[el.localName] || null;
            const name = text((el.getAttribute('aria-labelledby') ? byIds(el.getAttribute('aria-labelledby')) : null) || el.getAttribute('aria-label'));
            if (!role && (el.localName === 'section' || el.localName === 'form') && name) role = el.localName === 'form' ? 'form' : 'region';
            if (!role || !landmarkRoles.includes(role)) continue;
            // header and footer are landmarks only outside sectioning content
            if (!el.getAttribute('role') && ['header', 'footer'].includes(el.localName) &&
                el.parentElement && el.parentElement.closest('article, aside, main, nav, section')) continue;
            if ((role === 'region' || role === 'form') && !name) continue;
            landmarks.push({ role, name });
          }

          // Skip links: links to a place on the page among the first focusable elements
          const focusable = Array.from(document.querySelectorAll('a[href], button, input, select, textarea, [tabindex]'))
            .filter((el) => el.tabIndex >= 0 && !el.disabled).slice(0, 5);
          const skipLinks = focusable
            .filter((el) => el.localName === 'a' && (el.getAttribute('href') || '').startsWith('#') && el.getAttribute('href').length > 1)
            .map((el) => {
              const target = decodeURIComponent(el.getAttribute('href').slice(1));
              return {
                text: text(el.innerText || el.textContent || el.getAttribute('aria-label') || '') || '',
                target,
                targetExists: document.getElementById(target) !== null || document.getElementsByName(target).length > 0,
              };
            });

          return {
            language: text(document.documentElement.getAttribute('lang') || ''),
            title: text(document.title),
            images, imagesTruncated,
            headings, headingsTruncated,
            fields, fieldsTruncated,
            media, mediaTruncated,
            landmarks,
            skipLinks,
          };
        }
        """;
}
