// Eqlio visitor toolbar. Add it to a page with
//   <script src="eqlio-toolbar.js" defer></script>
// Options on the script tag: data-position="left" puts the button on the left, data-lang="tr"
// picks the language when the page has no lang attribute in one of the supported languages,
// data-color="#0f766e" sets the button colour (ignored below 4.5:1 against white) and
// data-features="text spacing read" limits the settings offered (all when left out).
//
// data-sign-language="<address of a list of sign-language videos>" offers the videos that belong to
// the page in the panel; data-toolbar="off" shows no toolbar, only the players a page places with
// data-eqlio-sign-video="<video id>".
//
// The toolbar changes only how the page looks for the visitor. It stores the visitor's choices
// in this browser's localStorage, sets no cookies and does not try to detect assistive technology.
// It sends no requests, except for the sign-language list and videos when the site names a list.

import { readConfig } from './config'
import { MESSAGES } from './i18n'
import { HOST_ID, PageEffects } from './page'
import { mountPlayers, SignWindow } from './player'
import { load, pickLang, restrict, save } from './settings'
import { findMatches, loadManifest, type SignVideo } from './sign'
import { Reader, speechSupported } from './speech'
import { Toolbar } from './ui'

function start(script: HTMLOrSVGScriptElement | null): void {
  const doc = document
  if (doc.getElementById(HOST_ID)) return
  const config = readConfig(script?.dataset)
  const prefs = restrict(load(), config.features)
  const win = doc.defaultView!
  const lists = new Map<string, Promise<SignVideo[]>>()
  const list = (address: string) => {
    if (!lists.has(address)) lists.set(address, loadManifest(win, address))
    return lists.get(address)!
  }
  const players = () => {
    if (!doc.querySelector('[data-eqlio-sign-video]')) return
    const lang = pickLang(prefs, doc.documentElement.lang, config.lang)
    void mountPlayers(doc, config.signLanguage, MESSAGES[lang], config.color, list)
  }
  if (!config.toolbar) {
    if (doc.body) players()
    else doc.addEventListener('DOMContentLoaded', players, { once: true })
    return
  }
  let toolbar: Toolbar | null = null
  let open: SignWindow | null = null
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
      onSign: (match, opener, messages) => {
        open?.close()
        open = new SignWindow(doc, match.video, messages, {
          color: config.color,
          lang: host.getAttribute('lang') ?? 'en',
          position: config.position,
          opener,
          follow: match.kind === 'video' ? (match.target as HTMLVideoElement) : null,
          onClose: () => {
            open = null
          },
        })
      },
    })
    const host = toolbar.host
    doc.body.append(host)
    effects.apply(prefs)
    // Some single-page apps replace the whole body content; put the toolbar back when that happens.
    let matching = 0
    new MutationObserver(() => {
      if (!host.isConnected && doc.body) doc.body.append(host)
      // Single-page apps change the address and the content without a new page: look again.
      if (config.signLanguage && !matching) matching = win.setTimeout(match, 300)
      players()
    }).observe(doc.documentElement, { childList: true, subtree: true })
    const own = (el: Element) => host.contains(el) || (open?.host.contains(el) ?? false)
    const match = () => {
      matching = 0
      if (!config.signLanguage) return
      void list(config.signLanguage).then((videos) => toolbar?.setSign(findMatches(videos, doc, win.location.href, own)))
    }
    match()
    win.addEventListener('popstate', match)
    players()
  }
  if (doc.body) ready()
  else doc.addEventListener('DOMContentLoaded', ready, { once: true })
}

start(document.currentScript as HTMLScriptElement | null)
