namespace Eqlio.Scanner.Modes;

/// <summary>The helpers the mode checks install in the page, under a property name of their own.</summary>
internal static class ModeScript
{
    /// <summary>
    /// Installs the helpers as <c>window[key]</c>. <c>signature</c> sums up the colours the page shows, to tell
    /// whether a colour scheme changes anything; <c>animations</c> lists animations still running; <c>positions</c>
    /// and <c>moved</c> find content that moves or changes by itself between two moments; <c>controls</c> and
    /// <c>boundaries</c> find controls whose edge is drawn only with a background or a shadow; <c>icons</c> lists small
    /// pictures without text, to be looked at in a screenshot. Nothing is added to the document.
    /// </summary>
    public const string Install = """
        ({ key, selectorLimit, elementLimit }) => {
          if (window[key]) return true;
          const state = { positions: null };

          const shown = (el) => typeof el.checkVisibility === 'function'
            ? el.checkVisibility({ opacityProperty: true, visibilityProperty: true })
            : el.getClientRects().length > 0;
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
            return (parts.join(' > ') || 'html').slice(0, selectorLimit);
          };
          const pathOf = (el) => {
            const parts = [];
            let node = el;
            while (node && node.nodeType === 1) {
              const parent = node.parentElement;
              let part = CSS.escape(node.localName);
              if (parent) part += ':nth-child(' + (Array.from(parent.children).indexOf(node) + 1) + ')';
              parts.unshift(part);
              node = parent;
            }
            return parts.join(' > ').slice(0, selectorLimit);
          };
          const htmlOf = (el) => {
            const html = el.outerHTML || '';
            if (html.length <= 300) return html;
            const open = html.indexOf('>');
            return (open > 0 ? html.slice(0, open + 1) : html.slice(0, 300)) + '…';
          };
          const describe = (el, what) => ({ selector: selectorOf(el), path: pathOf(el), html: htmlOf(el), what });
          const elements = () => {
            const all = document.body ? [document.documentElement, document.body, ...document.body.querySelectorAll('*')] : [];
            return all.slice(0, elementLimit);
          };
          const ignored = (el) => el.closest('script, style, noscript, template, head, [data-eqlio-frame]');

          // The colours of every element, and the page's own colour scheme, as one string: if it is the same with
          // a dark colour scheme, the page does not have one.
          const signature = () => {
            const parts = [];
            for (const el of elements()) {
              if (ignored(el)) continue;
              const s = getComputedStyle(el);
              parts.push(s.color, s.backgroundColor, s.backgroundImage, s.borderTopColor, s.borderBottomColor,
                s.outlineColor, s.fill, s.stroke, s.boxShadow, s.colorScheme, s.filter);
            }
            for (const img of document.querySelectorAll('img')) parts.push(img.currentSrc);
            let hash = 0;
            const text = parts.join('|');
            for (let i = 0; i < text.length; i++) hash = (hash * 31 + text.charCodeAt(i)) | 0;
            return text.length + ':' + hash;
          };

          // Animations that still run: forever, or longer than five seconds from now (2.2.2).
          const animations = (limit) => {
            const found = [];
            const seen = new Set();
            const list = typeof document.getAnimations === 'function' ? document.getAnimations() : [];
            for (const animation of list) {
              if (found.length >= limit) break;
              if (animation.playState !== 'running' || !animation.effect) continue;
              const target = animation.effect.target;
              if (!target || target.nodeType !== 1 || seen.has(target) || ignored(target) || !shown(target)) continue;
              const rect = target.getBoundingClientRect();
              if (rect.width < 1 || rect.height < 1) continue;
              const timing = animation.effect.getComputedTiming();
              const endTime = timing.endTime;
              const now = typeof timing.localTime === 'number' ? timing.localTime : 0;
              const forever = timing.iterations === Infinity || endTime === Infinity;
              const left = forever ? Infinity : (endTime - now) / (animation.playbackRate || 1);
              if (!forever && left <= 5000) continue;
              seen.add(target);
              const name = animation.animationName || animation.transitionProperty || animation.id || '';
              found.push(describe(target, (forever ? 'forever' : Math.round(left / 1000) + 's') + (name ? ' ' + name : '')));
            }
            return found;
          };

          // Where the visible elements are and how opaque they are, to compare with a later moment.
          const positions = () => {
            const map = new Map();
            for (const el of elements()) {
              if (ignored(el) || el.localName === 'video' || el.localName === 'html' || el.localName === 'body') continue;
              const rect = el.getBoundingClientRect();
              if (rect.width < 16 || rect.height < 16 || !shown(el)) continue;
              map.set(el, { x: rect.left + window.scrollX, y: rect.top + window.scrollY, w: rect.width, h: rect.height,
                opacity: getComputedStyle(el).opacity });
            }
            state.positions = { map, height: document.documentElement.scrollHeight,
              scrollX: window.scrollX, scrollY: window.scrollY };
            return map.size;
          };

          // Elements that moved within a parent that stayed where it was, or faded, since `positions`: content that
          // moves or changes by itself. Only the outermost moving element is named; layout shifts that change the
          // height of the page are left out.
          const moved = (limit, skip) => {
            const before = state.positions;
            state.positions = null;
            if (!before || document.documentElement.scrollHeight !== before.height ||
                window.scrollX !== before.scrollX || window.scrollY !== before.scrollY) return [];
            const skipped = new Set();
            for (const selector of skip) {
              try { const el = document.querySelector(selector); if (el) skipped.add(el); } catch { }
            }
            const now = (el) => {
              const rect = el.getBoundingClientRect();
              return { x: rect.left + window.scrollX, y: rect.top + window.scrollY, w: rect.width, h: rect.height,
                opacity: getComputedStyle(el).opacity };
            };
            const changed = new Set();
            const what = new Map();
            for (const [el, then] of before.map) {
              if (!el.isConnected) continue;
              const current = now(el);
              const shifted = Math.abs(current.x - then.x) > 2 || Math.abs(current.y - then.y) > 2;
              const resized = Math.abs(current.w - then.w) > 1 || Math.abs(current.h - then.h) > 1;
              const faded = current.opacity !== then.opacity && then.w >= 48 && then.h >= 48;
              if ((shifted && !resized) || faded) {
                changed.add(el);
                what.set(el, faded && !shifted ? 'fades' : 'moves');
              }
            }
            const found = [];
            for (const el of changed) {
              if (found.length >= limit) break;
              let parent = el.parentElement, inner = false;
              while (parent) {
                if (changed.has(parent) || skipped.has(parent)) { inner = true; break; }
                parent = parent.parentElement;
              }
              if (inner || skipped.has(el)) continue;
              found.push(describe(el, what.get(el)));
            }
            return found;
          };

          const controlSelector = 'button, input:not([type=hidden]), select, textarea, summary, [role=button], ' +
            '[role=checkbox], [role=radio], [role=switch], [role=tab], [role=slider], [role=textbox], [role=combobox], ' +
            '[role=menuitem], [role=option]';
          const visibleBorder = (s) => ['Top', 'Right', 'Bottom', 'Left'].some((side) =>
            parseFloat(s['border' + side + 'Width']) >= 1 && s['border' + side + 'Style'] !== 'none' &&
            s['border' + side + 'Style'] !== 'hidden' && !/rgba\(.*,\s*0\)$/.test(s['border' + side + 'Color']));
          const visibleOutline = (s) => parseFloat(s.outlineWidth) >= 1 && s.outlineStyle !== 'none' &&
            !/rgba\(.*,\s*0\)$/.test(s.outlineColor);
          const transparent = (color) => color === 'transparent' || /rgba\(.*,\s*0\)$/.test(color);
          const backdrop = (el) => {
            let node = el.parentElement;
            while (node) {
              const color = getComputedStyle(node).backgroundColor;
              if (!transparent(color)) return color;
              node = node.parentElement;
            }
            return 'rgb(255, 255, 255)';
          };

          // In the page's own colours: controls with no border whose shape is shown only by a background colour, a
          // gradient or a shadow, all of which forced colours take away.
          const controls = (limit) => {
            const found = [];
            state.controls = [];
            for (const el of document.querySelectorAll(controlSelector)) {
              if (found.length >= limit) break;
              if (ignored(el) || !shown(el)) continue;
              if (el.localName === 'input' && ['checkbox', 'radio', 'range', 'color', 'file', 'image'].includes(el.type)) continue;
              const rect = el.getBoundingClientRect();
              if (rect.width < 8 || rect.height < 8) continue;
              const s = getComputedStyle(el);
              if (s.appearance !== 'none' && s.appearance !== 'auto' && s.appearance !== '') continue;
              if (visibleBorder(s)) continue;
              const filled = !transparent(s.backgroundColor) && s.backgroundColor !== backdrop(el);
              const shadow = s.boxShadow && s.boxShadow !== 'none';
              const gradient = /gradient\(/.test(s.backgroundImage);
              if (!filled && !shadow && !gradient) continue;
              state.controls.push(el);
              found.push(selectorOf(el));
            }
            return found.length;
          };

          // With forced colours on: of the controls found by `controls`, those that still show no border or outline.
          const boundaries = (limit) => {
            const found = [];
            for (const el of state.controls || []) {
              if (found.length >= limit) break;
              if (!el.isConnected || !shown(el)) continue;
              const s = getComputedStyle(el);
              if (s.forcedColorAdjust === 'none' || visibleBorder(s) || visibleOutline(s)) continue;
              found.push(describe(el, 'boundary'));
            }
            state.controls = null;
            return found;
          };

          // Small pictures without text of their own: icons drawn with SVG, a background, a mask or a font.
          const icons = (limit) => {
            const found = [];
            const seen = new Set();
            for (const el of elements()) {
              if (found.length >= limit) break;
              if (ignored(el) || el.localName === 'img' || el.localName === 'html' || el.localName === 'body') continue;
              const rect = el.getBoundingClientRect();
              if (rect.width < 8 || rect.height < 8 || rect.width > 96 || rect.height > 96) continue;
              if (rect.bottom < 0 || rect.right < 0 || rect.top > window.innerHeight || rect.left > window.innerWidth) continue;
              if (!shown(el)) continue;
              let parent = el.parentElement, inner = false;
              while (parent) { if (seen.has(parent)) { inner = true; break; } parent = parent.parentElement; }
              if (inner) continue;
              const s = getComputedStyle(el);
              const svg = el.localName === 'svg';
              const mask = (s.maskImage && s.maskImage !== 'none') || (s.webkitMaskImage && s.webkitMaskImage !== 'none');
              const picture = /url\(|gradient\(/.test(s.backgroundImage);
              const text = (el.textContent || '').trim();
              if (!svg && !mask && !picture) continue;
              if (!svg && text.length > 2) continue;
              seen.add(el);
              const item = describe(el, svg ? 'svg' : mask ? 'mask' : 'background');
              item.x = rect.left; item.y = rect.top; item.width = rect.width; item.height = rect.height;
              found.push(item);
            }
            return found;
          };

          // Elements reached with Tab, in document order: visible, enabled, not taken out of the tab order.
          const focusables = (limit) => {
            const found = [];
            const selector = 'a[href], area[href], button, input:not([type=hidden]), select, textarea, summary, ' +
              '[tabindex], [contenteditable=""], [contenteditable=true]';
            for (const el of document.querySelectorAll(selector)) {
              if (found.length >= limit) break;
              if (ignored(el) || el.disabled || el.tabIndex < 0 || el.closest('[inert]') || !shown(el)) continue;
              const rect = el.getBoundingClientRect();
              if (rect.width < 1 || rect.height < 1) continue;
              found.push(describe(el, 'focus'));
            }
            return found;
          };

          // Scrolls the element into view, focuses or blurs it, and returns where it is in the viewport.
          const place = (selector, focus) => {
            let el = null;
            try { el = document.querySelector(selector); } catch { }
            if (!el) return null;
            if (focus) {
              el.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
              el.focus({ preventScroll: true });
              if (document.activeElement !== el) return null;
            } else if (document.activeElement && document.activeElement !== document.body) {
              document.activeElement.blur();
            }
            const rect = el.getBoundingClientRect();
            return { x: rect.left, y: rect.top, width: rect.width, height: rect.height };
          };

          window[key] = { signature, animations, positions, moved, controls, boundaries, icons, focusables, place };
          return true;
        }
        """;
}
