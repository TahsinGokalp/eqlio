// Eqlio visitor toolbar. Add it to a page with
//   <script src="eqlio-toolbar.js" defer></script>
// Options on the script tag: data-position="left" puts the button on the left, data-lang="tr"
// picks the language when the page has no lang attribute in one of the supported languages,
// data-color="#0f766e" sets the button colour (ignored below 4.5:1 against white) and
// data-features="text spacing read" limits the settings offered (all when left out).
//
// The toolbar changes only how the page looks for the visitor. It stores the visitor's choices
// in this browser's localStorage, sets no cookies, sends no requests and does not try to detect
// assistive technology.

import { readConfig } from './config'
import { HOST_ID, PageEffects } from './page'
import { load, restrict, save } from './settings'
import { Reader, speechSupported } from './speech'
import { Toolbar } from './ui'

function start(script: HTMLOrSVGScriptElement | null): void {
  const doc = document
  if (doc.getElementById(HOST_ID)) return
  const config = readConfig(script?.dataset)
  const prefs = restrict(load(), config.features)
  let toolbar: Toolbar | null = null
  const effects = new PageEffects(doc, () => toolbar?.host ?? null)
  const reader = config.features.has('read') && speechSupported(doc.defaultView) ? new Reader(doc, () => toolbar?.host ?? null) : null
  const ready = () => {
    if (doc.getElementById(HOST_ID)) return
    toolbar = new Toolbar(doc, prefs, {
      position: config.position,
      lang: config.lang,
      color: config.color,
      hover: config.hover,
      features: config.features,
      reader,
      onChange: (next) => {
        save(next)
        effects.apply(next)
      },
    })
    const host = toolbar.host
    doc.body.append(host)
    effects.apply(prefs)
    // Some single-page apps replace the whole body content; put the toolbar back when that happens.
    new MutationObserver(() => {
      if (!host.isConnected && doc.body) doc.body.append(host)
    }).observe(doc.documentElement, { childList: true, subtree: true })
  }
  if (doc.body) ready()
  else doc.addEventListener('DOMContentLoaded', ready, { once: true })
}

start(document.currentScript as HTMLScriptElement | null)
