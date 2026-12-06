namespace Eqlio.Scanner.Keyboard;

/// <summary>The helpers the keyboard walk installs in the page, under a property name of its own.</summary>
internal static class KeyboardScript
{
    /// <summary>
    /// Installs the helpers as <c>window[key]</c>. They keep the elements the focus reached in a list, so a stop is
    /// known again by its number; nothing is added to the document.
    /// </summary>
    public const string Install = """
        ({ key, textLimit, selectorLimit }) => {
          if (window[key]) return true;
          const known = [];
          let current = null;

          const cut = (value, max) => {
            if (value === null || value === undefined) return '';
            const text = String(value).replace(/\s+/g, ' ').trim();
            return text.length > max ? text.slice(0, max) : text;
          };
          const parentOf = (node) => node.parentElement || (node.parentNode && node.parentNode.host) || null;
          const hostOf = (el) => {
            let node = el;
            while (node && node.getRootNode() !== document && node.getRootNode().host) node = node.getRootNode().host;
            return node;
          };
          const deepActive = () => {
            let active = document.activeElement;
            while (active && active.shadowRoot && active.shadowRoot.activeElement) active = active.shadowRoot.activeElement;
            return active;
          };
          const rendered = (el) => typeof el.checkVisibility === 'function'
            ? el.checkVisibility({ visibilityProperty: true })
            : el.getClientRects().length > 0;

          const focusable = 'a[href], area[href], button, input:not([type="hidden"]), select, textarea, iframe, ' +
            'summary, [tabindex], [contenteditable=""], [contenteditable="true"], audio[controls], video[controls]';
          const tabbable = (el) => el.matches(focusable) && el.tabIndex >= 0 && !el.disabled &&
            el.closest('[inert]') === null && rendered(el);

          const selectorOf = (start) => {
            const el = hostOf(start);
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
          // The element's full path from the root, as the rule engine's ancestry, so the issue fingerprint stays the same.
          const pathOf = (el) => {
            const parts = [];
            let node = el;
            while (node && node.nodeType === 1) {
              const parent = node.parentElement;
              let part = CSS.escape(node.localName);
              if (parent) part += ':nth-child(' + (Array.from(parent.children).indexOf(node) + 1) + ')';
              parts.unshift(part);
              if (!parent && node.getRootNode().host) {
                parts.unshift('>>>');
                node = node.getRootNode().host;
              } else {
                node = parent;
              }
            }
            return parts.join(' > ').replace(/ > >>> > /g, ' >>> ').slice(0, selectorLimit);
          };
          const htmlOf = (el) => {
            const html = el.outerHTML || '';
            if (html.length <= 300) return html;
            const open = html.indexOf('>');
            return (open > 0 ? html.slice(0, open + 1) : html.slice(0, 300)) + '…';
          };
          const nameOf = (el) => {
            const byIds = (ids) => (ids || '').split(/\s+/).filter(Boolean)
              .map((id) => document.getElementById(id)).filter(Boolean).map((n) => n.textContent).join(' ');
            const label = el.getAttribute('aria-label') || byIds(el.getAttribute('aria-labelledby'));
            if (cut(label, textLimit)) return cut(label, textLimit);
            if (el.labels && el.labels.length) return cut(Array.from(el.labels, (l) => l.textContent).join(' '), textLimit);
            const text = cut(el.innerText || el.textContent, textLimit);
            if (text) return text;
            const img = el.querySelector && el.querySelector('img[alt]');
            return cut((img && img.alt) || el.getAttribute('title') || el.getAttribute('placeholder') ||
              (el.localName === 'input' ? el.value : ''), textLimit);
          };
          const roleOf = (el) => el.getAttribute('role') ||
            (el.localName === 'input' ? 'input:' + (el.getAttribute('type') || 'text').toLowerCase() : el.localName);
          const pinned = (el) => {
            for (let node = el; node && node.nodeType === 1; node = parentOf(node)) {
              const position = getComputedStyle(node).position;
              if (position === 'fixed' || position === 'sticky') return node;
            }
            return null;
          };
          const viewport = () => ({
            width: document.documentElement.clientWidth || window.innerWidth,
            height: document.documentElement.clientHeight || window.innerHeight,
          });
          const opaque = (cover, until) => {
            for (let node = cover; node && node.nodeType === 1; node = parentOf(node)) {
              const style = getComputedStyle(node);
              const colour = style.backgroundColor;
              const transparent = colour === 'transparent' || /rgba\([^)]*,\s*0\)$/.test(colour);
              if (!transparent || style.backgroundImage !== 'none') return true;
              if (node === until) break;
            }
            return false;
          };
          // How much of the element fixed or sticky content covers, from five points of its visible part.
          const coverOf = (el, rect, view) => {
            const left = Math.max(0, rect.left), top = Math.max(0, rect.top);
            const right = Math.min(view.width, rect.right), bottom = Math.min(view.height, rect.bottom);
            if (right - left < 1 || bottom - top < 1) return { state: 'none', opaque: false };
            const inset = (a, b) => Math.min(2, (b - a) / 2);
            const points = [
              [(left + right) / 2, (top + bottom) / 2],
              [left + inset(left, right), top + inset(top, bottom)],
              [right - inset(left, right), top + inset(top, bottom)],
              [left + inset(left, right), bottom - inset(top, bottom)],
              [right - inset(left, right), bottom - inset(top, bottom)],
            ];
            const target = hostOf(el);
            const related = (node) => node === target || target.contains(node) || node.contains(target);
            let covered = 0, solid = false;
            for (const [x, y] of points) {
              for (const node of document.elementsFromPoint(x, y)) {
                if (related(node)) break;
                const fixed = pinned(node);
                if (fixed && !fixed.contains(target)) {
                  const style = getComputedStyle(node);
                  if (style.visibility === 'hidden' || Number(style.opacity) === 0) continue;
                  covered++;
                  if (opaque(node, fixed)) solid = true;
                  break;
                }
              }
            }
            return { state: covered === 0 ? 'no' : covered === points.length ? 'entirely' : 'partly', opaque: solid };
          };
          // The parts of an element's look that focus styles change, left out where they draw nothing (an outline or
          // a border without width or style), so a change that cannot be seen is not taken for an indicator.
          const styleOf = (el) => {
            const read = (node, pseudo) => {
              const style = getComputedStyle(node, pseudo);
              const value = (name) => style.getPropertyValue(name);
              const drawn = (prefix) => value(prefix + '-style') !== 'none' && value(prefix + '-style') !== 'hidden' &&
                parseFloat(value(prefix + '-width')) > 0;
              const outline = drawn('outline')
                ? [value('outline-style'), value('outline-width'), value('outline-color'), value('outline-offset')].join(' ')
                : 'none';
              const borders = ['top', 'right', 'bottom', 'left'].map((side) => drawn('border-' + side)
                ? [value('border-' + side + '-style'), value('border-' + side + '-width'), value('border-' + side + '-color')].join(' ')
                : 'none');
              const decoration = value('text-decoration-line') === 'none'
                ? 'none'
                : value('text-decoration-line') + ' ' + value('text-decoration-color');
              return [outline, ...borders, decoration, value('box-shadow'), value('background-color'),
                value('background-image'), value('color'), value('opacity'), value('transform'), value('filter')].join('|');
            };
            const parent = parentOf(el);
            return [read(el), read(el, '::before'), read(el, '::after'), parent ? read(parent) : ''].join('#');
          };
          const fragmentOf = (el) => {
            if (el.localName !== 'a' || !el.hasAttribute('href')) return null;
            try {
              const target = new URL(el.href, location.href), here = new URL(location.href);
              if (target.hash.length > 1 && target.origin === here.origin && target.pathname === here.pathname &&
                target.search === here.search) return decodeURIComponent(target.hash.slice(1));
            } catch { }
            return null;
          };
          const targetOf = (fragment) => document.getElementById(fragment) || document.getElementsByName(fragment)[0] || null;
          const exits = 'button, a[href], [role="button"], [role="link"], input[type="button"], input[type="submit"], ' +
            'input[type="reset"], input[type="image"], summary';

          window[key] = {
            start() {
              const modal = document.querySelector('dialog:modal');
              const root = modal || document;
              const all = [];
              const walk = (scope) => {
                for (const el of scope.querySelectorAll('*')) {
                  if (el.shadowRoot) walk(el.shadowRoot);
                  if (tabbable(el)) all.push(el);
                }
              };
              walk(root);
              const active = deepActive();
              return {
                tabbable: all.length,
                hasMain: document.querySelector('main, [role="main"]') !== null,
                active: active && active !== document.body && active !== document.documentElement,
              };
            },
            describe() {
              const el = deepActive();
              if (!el || el === document.body || el === document.documentElement) return { body: true };
              current = el;
              let id = known.indexOf(el);
              if (id < 0) { known.push(el); id = known.length - 1; }
              const frame = el.localName === 'iframe' || el.localName === 'frame';
              const rect = el.getBoundingClientRect();
              const view = viewport();
              const fixed = pinned(el) !== null;
              const cover = frame ? { state: 'no', opaque: false } : coverOf(el, rect, view);
              const tabIndex = el.getAttribute('tabindex');
              const offscreen = !rendered(el) || rect.width * rect.height < 4 || cover.state === 'none';
              return {
                body: false, id, frame, fixed, offscreen,
                selector: selectorOf(el), path: pathOf(el), html: htmlOf(el),
                role: cut(roleOf(el), 50), name: nameOf(el),
                tabIndex: tabIndex !== null && /^-?\d+$/.test(tabIndex.trim()) ? Number(tabIndex.trim()) : null,
                x: rect.left, y: rect.top, width: rect.width, height: rect.height,
                docX: fixed ? rect.left : rect.left + window.scrollX, docY: fixed ? rect.top : rect.top + window.scrollY,
                viewWidth: view.width, viewHeight: view.height,
                obscured: cover.state === 'none' ? 'no' : cover.state, opaque: cover.opaque,
                inMain: hostOf(el).closest('main, [role="main"]') !== null,
                fragment: fragmentOf(el),
                exit: el.matches(exits),
                style: styleOf(el),
              };
            },
            // Takes the focus away, so the next Tab still starts from the element, and tells whether its style changed.
            blur() {
              if (!current) return false;
              const focused = styleOf(current);
              current.blur();
              return styleOf(current) !== focused;
            },
            refocus() {
              if (current) current.focus({ preventScroll: true });
            },
            focusStop(id) {
              const el = known[id];
              if (!el) return false;
              el.focus();
              return deepActive() === el;
            },
            exitIn(ids) {
              return ids.some((id) => known[id] && known[id].matches(exits));
            },
            // The closest element holding all the given stops: where focus stayed.
            areaOf(ids) {
              const elements = ids.map((id) => known[id]).filter(Boolean).map(hostOf);
              if (elements.length === 0) return null;
              let area = elements[0];
              while (area && !elements.every((el) => area.contains(el))) area = area.parentElement;
              area = area || document.documentElement;
              return { selector: selectorOf(area), path: pathOf(area), html: htmlOf(area) };
            },
            skipTarget(fragment) {
              return targetOf(fragment) !== null;
            },
            // After following a skip link and pressing Tab: whether focus is at the target or after it.
            skipWorks(fragment) {
              const target = targetOf(fragment);
              const active = deepActive();
              if (!target || !active || active === document.body) return false;
              const el = hostOf(active);
              return target === el || target.contains(el) ||
                (target.compareDocumentPosition(el) & Node.DOCUMENT_POSITION_FOLLOWING) !== 0;
            },
            // Elements that look clickable but cannot get focus, and contain nothing that can.
            unreachable(limit) {
              const found = [];
              for (const el of document.body ? document.body.querySelectorAll('*') : []) {
                if (found.length >= limit) break;
                const click = el.hasAttribute('onclick');
                if (!click) {
                  if (getComputedStyle(el).cursor !== 'pointer') continue;
                  const parent = el.parentElement;
                  if (parent && parent !== document.body && getComputedStyle(parent).cursor === 'pointer') continue;
                }
                if (['label', 'option', 'optgroup', 'html', 'body'].includes(el.localName)) continue;
                if (el.closest('label, [aria-hidden="true"], [inert]')) continue;
                let inFocusable = false;
                for (let node = el; node; node = node.parentElement) {
                  if (node.matches(focusable) && node.tabIndex >= 0 && !node.disabled) { inFocusable = true; break; }
                }
                if (inFocusable || el.disabled) continue;
                if (Array.from(el.querySelectorAll(focusable)).some(tabbable)) continue;
                const rect = el.getBoundingClientRect();
                if (!rendered(el) || rect.width < 8 || rect.height < 8) continue;
                found.push({ selector: selectorOf(el), path: pathOf(el), html: htmlOf(el) });
              }
              return found;
            },
            reset() {
              const active = deepActive();
              if (active && active.blur) active.blur();
              window.scrollTo(0, 0);
            },
          };
          return true;
        }
        """;
}
