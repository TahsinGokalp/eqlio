namespace Eqlio.Scanner.Layout;

/// <summary>The helpers the layout checks install in the page, under a property name of their own.</summary>
internal static class LayoutScript
{
    /// <summary>
    /// Installs the helpers as <c>window[key]</c>. <c>snapshot</c> measures where every piece of text is and how much
    /// of it a box with hidden overflow cuts off; <c>compare</c> measures again after the page was changed and returns
    /// text that is newly cut off or newly runs over other text. <c>reflow</c> finds what goes past the sides of a
    /// narrow viewport; <c>targets</c> measures the clickable elements. Nothing is added to the document, apart from
    /// the style element of <c>spacing</c>.
    /// </summary>
    public const string Install = """
        ({ key, selectorLimit, elementLimit, textLimit }) => {
          if (window[key]) return true;
          const state = { nodes: [], before: null, overlaps: null, style: null };

          const parentOf = (node) => node.parentElement || (node.parentNode && node.parentNode.host) || null;
          const shown = (el) => typeof el.checkVisibility === 'function'
            ? el.checkVisibility({ opacityProperty: true, visibilityProperty: true })
            : el.getClientRects().length > 0;
          const style = (el) => getComputedStyle(el);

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
          // The element's full path from the root, as the rule engine's ancestry, so the issue fingerprint stays the same.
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
          const describe = (el, kind, what) => ({ selector: selectorOf(el), path: pathOf(el), html: htmlOf(el), kind, what });

          const elements = () => {
            const all = document.body ? [document.body, ...document.body.querySelectorAll('*')] : [];
            return all.slice(0, elementLimit);
          };

          // The text of the page, piece by piece. Pieces the page does not show are left out when measured.
          const collect = () => {
            const nodes = [];
            if (!document.body) return nodes;
            const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT, {
              acceptNode: (node) => {
                if (!/\S/.test(node.nodeValue || '')) return NodeFilter.FILTER_REJECT;
                const parent = node.parentElement;
                if (!parent || parent.closest('script, style, noscript, template, svg, [data-eqlio-frame]')) return NodeFilter.FILTER_REJECT;
                return NodeFilter.FILTER_ACCEPT;
              },
            });
            while (walker.nextNode() && nodes.length < textLimit) nodes.push(walker.currentNode);
            return nodes;
          };

          // The nearest box that cuts off what goes past it: an element whose overflow is not visible. The page's
          // own scrolling (html, body) does not cut anything off.
          const clipperOf = (el, cache) => {
            const chain = [];
            let node = el, found = null;
            while (node && node !== document.body && node !== document.documentElement) {
              if (cache.has(node)) { found = cache.get(node); break; }
              chain.push(node);
              const s = style(node);
              const x = s.overflowX !== 'visible', y = s.overflowY !== 'visible';
              if (x || y) {
                found = { el: node, x, y, scroll: /auto|scroll/.test(s.overflowX + s.overflowY), s };
                break;
              }
              node = parentOf(node);
            }
            for (const n of chain) cache.set(n, found);
            return found;
          };
          // The part of a clipping box that shows its content: inside its borders.
          const clipRect = (el) => {
            const r = el.getBoundingClientRect();
            const left = r.left + el.clientLeft, top = r.top + el.clientTop;
            return { left, top, right: left + el.clientWidth, bottom: top + el.clientHeight };
          };
          const range = document.createRange();

          // For each piece of text: its lines on screen, and whether a clipping box cuts each one off.
          const measure = () => {
            window.scrollTo(0, 0);
            const cache = new Map();
            return state.nodes.map((node) => {
              if (!node.isConnected) return null;
              const parent = node.parentElement;
              if (!parent || !shown(parent)) return null;
              range.selectNodeContents(node);
              const lines = Array.from(range.getClientRects()).filter((r) => r.width >= 1 && r.height >= 1);
              if (lines.length === 0) return null;
              const clip = clipperOf(parent, cache);
              const box = clip ? clipRect(clip.el) : null;
              const measured = lines.map((r) => {
                let hidden = false;
                if (box && box.right - box.left >= 2 && box.bottom - box.top >= 2) {
                  const limit = Math.max(4, r.height / 4);
                  const cutX = clip.x ? r.width - Math.max(0, Math.min(r.right, box.right) - Math.max(r.left, box.left)) : 0;
                  const cutY = clip.y ? r.height - Math.max(0, Math.min(r.bottom, box.bottom) - Math.max(r.top, box.top)) : 0;
                  hidden = cutX >= Math.min(limit, r.width) || cutY >= Math.min(limit, r.height);
                } else if (box) {
                  // A box with no room at all is a collapsed part of the page (a closed menu), not cut-off text.
                  return null;
                }
                return { left: r.left, top: r.top, right: r.right, bottom: r.bottom, hidden };
              }).filter(Boolean);
              if (measured.length === 0) return null;
              return { lines: measured, clip: clip ? clip.el : null, clipStyle: clip ? clip.s : null };
            });
          };

          // Pairs of pieces of text whose shown lines cover each other by at least a third of the smaller line.
          const overlapsOf = (measured) => {
            const lines = [];
            measured.forEach((m, index) => m && m.lines.forEach((l) => { if (!l.hidden) lines.push({ ...l, index }); }));
            lines.sort((a, b) => a.top - b.top);
            const pairs = new Map();
            let comparisons = 0;
            for (let i = 0; i < lines.length && comparisons < 300000; i++) {
              const a = lines[i];
              for (let j = i + 1; j < lines.length && lines[j].top < a.bottom; j++) {
                comparisons++;
                const b = lines[j];
                if (a.index === b.index) continue;
                const width = Math.min(a.right, b.right) - Math.max(a.left, b.left);
                const height = Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top);
                if (width <= 0 || height <= 0) continue;
                const smaller = Math.min((a.right - a.left) * (a.bottom - a.top), (b.right - b.left) * (b.bottom - b.top));
                if (width * height < smaller / 3) continue;
                const low = Math.min(a.index, b.index), high = Math.max(a.index, b.index);
                pairs.set(low + ':' + high, [low, high]);
              }
            }
            return pairs;
          };

          const api = {
            snapshot() {
              state.nodes = collect();
              state.before = measure();
              state.overlaps = overlapsOf(state.before);
              return state.nodes.length;
            },

            // Text cut off or running over other text now that was not before the change.
            compare(limit) {
              const after = measure();
              const found = new Map();
              const add = (el, kind, what) => {
                if (!el || found.has(el) || found.size >= limit) return;
                found.set(el, describe(el, kind, what));
              };

              // Boxes that show some of their text: one that shows none is closed on purpose.
              const showing = new Set();
              after.forEach((m) => m && m.clip && m.lines.some((l) => !l.hidden) && showing.add(m.clip));

              after.forEach((m, index) => {
                const was = state.before[index];
                if (!m || !was || !m.clip || !showing.has(m.clip)) return;
                if (!m.lines.some((l) => l.hidden) || was.lines.some((l) => l.hidden)) return;
                // Cut off with an ellipsis or a line clamp is a choice that may leave the text elsewhere: a person decides.
                const s = m.clipStyle;
                const shortened = s.textOverflow === 'ellipsis' || (s.webkitLineClamp && s.webkitLineClamp !== 'none');
                add(m.clip, shortened || m.clip.matches('[role=marquee], [aria-live]') ? 'review' : 'fail', 'clipped');
              });

              for (const [pair, [low, high]] of overlapsOf(after)) {
                if (state.overlaps.has(pair)) continue;
                const first = state.nodes[low].parentElement, second = state.nodes[high].parentElement;
                if (!first || !second || first.contains(second) || second.contains(first)) continue;
                add(first, 'review', 'overlap');
              }

              return Array.from(found.values());
            },

            // Wider spacing as in the success criterion; the page's own spacing stays when it is wider.
            spacing(on) {
              if (state.style) { state.style.remove(); state.style = null; }
              if (!on) return true;
              const el = document.createElement('style');
              el.setAttribute('data-eqlio-spacing', '');
              el.textContent =
                '*:not([data-eqlio-frame]) { line-height: 1.5 !important; letter-spacing: 0.12em !important; word-spacing: 0.16em !important; }' +
                ' p { margin-bottom: 2em !important; }';
              (document.head || document.documentElement).appendChild(el);
              state.style = el;
              return true;
            },

            // What goes past the sides of the viewport, outermost first, and what scrolls or is cut off sideways in
            // a box of its own.
            reflow(limit) {
              window.scrollTo(0, 0);
              const root = document.documentElement;
              const width = root.clientWidth || window.innerWidth;
              const scrollWidth = Math.max(root.scrollWidth, document.body ? document.body.scrollWidth : 0);
              // Content that needs two dimensions to be used or understood (the criterion's exception).
              const twoDimensional = 'table:not([role=presentation]):not([role=none]), [role=table], [role=grid], ' +
                '[role=treegrid], pre, code, samp, kbd, canvas, video, iframe, embed, object, math, [role=application]';
              const dataTable = (el) => el.localName !== 'table' ||
                el.querySelector('th, caption, thead, [role=columnheader], [role=rowheader]') !== null;
              const exempt = (el) => {
                const area = el.closest(twoDimensional);
                return area !== null && dataTable(area);
              };
              const cache = new Map();
              const past = (r) => (r.right > width + 1 && r.left < width - 1) || (r.left < -1 && r.right > 1);
              const found = [];
              const seen = new Set();
              let exempted = 0;
              const add = (el, kind, what) => {
                if (seen.has(el) || found.length >= limit) return;
                seen.add(el);
                found.push(describe(el, kind, what));
              };

              for (const el of elements()) {
                if (!shown(el)) continue;
                const r = el.getBoundingClientRect();
                if (r.width <= 1 || r.height <= 1 || !past(r)) continue;
                const clip = clipperOf(parentOf(el), cache);
                if (clip) {
                  const box = clip.el.getBoundingClientRect();
                  if (box.left >= -1 && box.right <= width + 1) {
                    // Inside a box that fits: it scrolls sideways in that box, or the box cuts it off.
                    if (exempt(el) || exempt(clip.el) || !(el.innerText || '').trim()) { exempted++; continue; }
                    add(clip.el, 'review', clip.scroll ? 'scrollBox' : 'clippedBox');
                    continue;
                  }
                }
                const parent = parentOf(el);
                if (parent && parent !== document.documentElement && parent !== document.body && seen.has(parent)) continue;
                if (parent && parent !== document.documentElement && parent !== document.body && shown(parent) &&
                    past(parent.getBoundingClientRect())) continue;
                if (exempt(el)) { exempted++; continue; }
                // A wider element made wide by two-dimensional content inside it.
                const inner = Array.from(el.querySelectorAll(twoDimensional)).filter(dataTable);
                if (inner.some((t) => { const b = t.getBoundingClientRect(); return b.right >= r.right - 1 || b.left <= r.left + 1; })) {
                  exempted++;
                  continue;
                }
                add(el, el.matches('img, svg, picture') ? 'review' : 'fail', 'overflow');
              }

              if (scrollWidth > width + 1 && found.length === 0 && exempted === 0) {
                add(document.documentElement, 'review', 'pageScrolls');
              }

              return { width, scrollWidth, exempted, found };
            },

            // Clickable elements smaller than minSize by minSize CSS pixels: 24 without the space around them that
            // 2.5.8 asks for (spacing true), or 44 for 2.5.5, which has no spacing exception. Elements the rule engine
            // judged (given by selector) are left to it but count as neighbours.
            targets(judgedSelectors, limit, minSize, spacing) {
              window.scrollTo(0, 0);
              const width = document.documentElement.clientWidth || window.innerWidth;
              const controls = 'a[href], area[href], button, input:not([type=hidden]), select, textarea, summary, ' +
                '[role=button], [role=link], [role=checkbox], [role=radio], [role=switch], [role=tab], [role=menuitem], ' +
                '[role=menuitemcheckbox], [role=menuitemradio], [role=option], [role=slider], [role=spinbutton], ' +
                '[onclick], [tabindex]:not([tabindex^="-"])';
              const judged = new Set();
              for (const selector of judgedSelectors) {
                try { document.querySelectorAll(selector).forEach((el) => judged.add(el)); } catch { }
              }

              const targets = [];
              for (const el of elements()) {
                const control = el.matches(controls);
                // Elements made clickable only by a pointer cursor are taken when their parent does not set it too.
                const pointer = !control && style(el).cursor === 'pointer' &&
                  !(parentOf(el) && style(parentOf(el)).cursor === 'pointer');
                if (!control && !pointer) continue;
                if (el.disabled || el.closest('[inert]') || !shown(el)) continue;
                // Inside another target (an image in a link) it is part of that one.
                const outer = parentOf(el) && parentOf(el).closest(controls);
                if (outer) continue;
                const r = el.getBoundingClientRect();
                if (r.width < 1 || r.height < 1 || r.right < 0 || r.left > width) continue;
                targets.push({ el, r, control, judged: judged.has(el) });
              }

              const small = (t) => t.r.width < minSize - 0.05 || t.r.height < minSize - 0.05;
              const centre = (t) => [(t.r.left + t.r.right) / 2, (t.r.top + t.r.bottom) / 2];
              // The spacing exception: a circle of 24 CSS pixels on the target's centre meets no other target and no
              // other small target's circle.
              const spaced = (t) => {
                const [x, y] = centre(t);
                return targets.every((o) => {
                  if (o === t) return true;
                  if (small(o)) {
                    const [ox, oy] = centre(o);
                    if (Math.hypot(ox - x, oy - y) < 24) return false;
                  }
                  const dx = Math.max(o.r.left - x, 0, x - o.r.right);
                  const dy = Math.max(o.r.top - y, 0, y - o.r.bottom);
                  return Math.hypot(dx, dy) >= 12;
                });
              };
              // The inline exception: a link in a sentence, whose size the line of text sets.
              const inline = (el) => {
                if (!style(el).display.startsWith('inline') || el.localName !== 'a') return false;
                let block = parentOf(el);
                while (block && style(block).display.startsWith('inline')) block = parentOf(block);
                if (!block) return false;
                const all = (block.innerText || '').replace(/\s+/g, '');
                const own = (el.innerText || '').replace(/\s+/g, '');
                return all.length - own.length >= 2;
              };

              const found = [];
              for (const t of targets) {
                if (found.length >= limit) break;
                if (t.judged || !small(t) || inline(t.el) || (spacing && spaced(t))) continue;
                // A form control drawn by the browser (the user agent exception), or an element known as clickable
                // only by its cursor, is for a person to judge.
                // A field with a label can be used by clicking the label too (the equivalent exception).
                const native = t.el.matches('input, select, textarea') && style(t.el).appearance !== 'none';
                const labelled = t.el.labels && t.el.labels.length > 0;
                const what = native ? 'nativeControl' : labelled ? 'labelled' : t.control ? 'small' : 'pointer';
                const item = describe(t.el, what === 'small' ? 'fail' : 'review', what);
                item.width = Math.round(t.r.width * 10) / 10;
                item.height = Math.round(t.r.height * 10) / 10;
                found.push(item);
              }
              return found;
            },
          };

          Object.defineProperty(window, key, { value: api, configurable: true });
          return true;
        }
        """;
}
