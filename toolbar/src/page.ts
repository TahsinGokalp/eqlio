// Applies the visitor's preferences to the page. Only the look changes: the toolbar never adds
// labels, text alternatives or other content to the page.

import { LETTER_SPACING, LINE_HEIGHT, TEXT_SIZES, WORD_SPACING, type Prefs } from './settings'

export const HOST_ID = 'eqlio-toolbar'
const LAYER = 'eqlio-toolbar'

/** Everything in the page except the toolbar. */
// :where() keeps the specificity at zero, so the more specific rules below (links) win.
const ALL = `body,body :where(:not(#${HOST_ID}))`
const INVERT = 'invert(1) hue-rotate(180deg)'
/** Icon fonts break when their font is replaced, so elements that look like icons keep theirs. */
const NOT_ICON = ':not(i):not([class*="icon"]):not([class*="fa-"]):not([class*="material-symbols"]):not([class*="glyph"])'

/**
 * The page style sheet for a set of preferences. Rules sit in a cascade layer and are marked
 * important: important declarations in a layer win over the page's unlayered important ones,
 * whatever their specificity, so heavy site styles do not hide the visitor's choice.
 */
export function pageCss(p: Prefs): string {
  const rules: string[] = []
  const letter = LETTER_SPACING[p.letter]
  const word = WORD_SPACING[p.word]
  const line = LINE_HEIGHT[p.line]
  if (letter) rules.push(`${ALL}{letter-spacing:${letter}!important}`)
  if (word) rules.push(`${ALL}{word-spacing:${word}!important}`)
  if (line) rules.push(`${ALL}{line-height:${line}!important}`)
  if (p.font) {
    rules.push(
      `body,body :where(:not(#${HOST_ID})${NOT_ICON}){font-family:"Atkinson Hyperlegible",Verdana,Tahoma,"DejaVu Sans",Arial,sans-serif!important}`,
    )
  }
  if (p.color === 'contrast') {
    rules.push(
      `html,${ALL}{background-color:#000!important;color:#fff!important;border-color:#fff!important;background-image:none!important;text-shadow:none!important;box-shadow:none!important}`,
      `body :is(a[href],[role=link]),body :is(a[href],[role=link]) *{color:#ff0!important}`,
      // Yellow and white differ in colour only, so links are underlined as well.
      `body :is(a[href],[role=link]){text-decoration:underline!important}`,
      `body :is(input,select,textarea,button){border:2px solid #fff!important}`,
      `body ::placeholder{color:#ccc!important;opacity:1!important}`,
      `body svg:not([fill]){fill:currentColor}`,
      `body :focus-visible{outline:3px solid #ff0!important;outline-offset:2px!important}`,
    )
  } else if (p.color === 'dark') {
    // Inverts the page and turns pictures and media back, so photos keep their colours.
    rules.push(
      `html{filter:${INVERT}!important;background-color:#fff}`,
      `body :is(img,picture,video,canvas,iframe,embed,object,[style*="background-image"]){filter:${INVERT}!important}`,
      `body :is(picture img,picture source){filter:none!important}`,
      // Sign-language players are turned back as a whole: their videos sit in a shadow root.
      // Their shadow root resets every property but custom ones, so the filter is passed in one.
      `[data-eqlio-sign]{--eqlio-sign-filter:${INVERT}!important}`,
    )
  } else if (p.color === 'grayscale') {
    rules.push(`html{filter:grayscale(1)!important}`)
  }
  if (p.links) {
    rules.push(
      `body :is(a[href],[role=link]){background-color:#ff0!important;color:#000!important;text-decoration:underline!important;text-decoration-thickness:0.12em!important;text-underline-offset:0.18em!important;outline:2px solid #000!important;outline-offset:1px!important}`,
      `body :is(a[href],[role=link]) *{color:#000!important}`,
    )
  }
  if (p.motion) {
    rules.push(
      `*,*::before,*::after{animation-duration:0.001ms!important;animation-delay:0s!important;animation-iteration-count:1!important;transition-duration:0.001ms!important;transition-delay:0s!important;scroll-behavior:auto!important}`,
    )
  }
  return rules.length ? `@layer ${LAYER}{${rules.join('')}}` : ''
}

export class PageEffects {
  private sheet: CSSStyleSheet | null = null
  private styleEl: HTMLStyleElement | null = null
  private sizes = new Map<HTMLElement | SVGElement, [string, string]>()
  private scale = 1
  private paused = new Set<HTMLMediaElement>()
  private svgsPaused = new Set<SVGSVGElement>()
  private observer: MutationObserver | null = null
  private pending = 0
  private motion = false

  constructor(
    private readonly doc: Document,
    private readonly host: () => Element | null,
  ) {
    // Declare the layer before the page's own layers where the page allows a style element,
    // so a site's important layered rules do not win over the visitor's choice either.
    try {
      const first = doc.createElement('style')
      first.textContent = `@layer ${LAYER};`
      doc.head?.prepend(first)
    } catch {
      // Not essential.
    }
    try {
      // A constructed style sheet is not blocked by a content security policy for inline styles.
      this.sheet = new CSSStyleSheet()
      doc.adoptedStyleSheets = [...doc.adoptedStyleSheets, this.sheet]
    } catch {
      this.sheet = null
      this.styleEl = doc.createElement('style')
      this.styleEl.id = `${HOST_ID}-style`
      ;(doc.head ?? doc.documentElement).append(this.styleEl)
    }
  }

  apply(p: Prefs): void {
    const css = pageCss(p)
    if (this.sheet) this.sheet.replaceSync(css)
    else if (this.styleEl) this.styleEl.textContent = css
    this.scale = TEXT_SIZES[p.text]
    this.motion = p.motion
    this.applyTextSize()
    this.applyMotion()
    this.watch()
  }

  /** Re-applies what CSS alone cannot do after the page adds content (single-page apps). */
  private watch(): void {
    const needed = this.scale !== 1 || this.motion
    if (needed && !this.observer && this.doc.body) {
      this.observer = new MutationObserver((records) => {
        // Our own toolbar changing its content is not page content.
        const host = this.host()
        if (records.every((r) => host && host.contains(r.target))) return
        if (this.pending) return
        const win = this.doc.defaultView
        const run = () => {
          this.pending = 0
          this.applyTextSize()
          this.applyMotion()
        }
        this.pending = win ? win.requestAnimationFrame(run) : (run(), 0)
      })
      this.observer.observe(this.doc.body, { childList: true, subtree: true })
    } else if (!needed && this.observer) {
      this.observer.disconnect()
      this.observer = null
    }
  }

  /**
   * Text size multiplies the size each element has. Sizes are read for every element first and
   * written afterwards, so sizes relative to a parent (em, %) are not multiplied twice. The
   * element's own inline size is kept and put back on reset.
   */
  private applyTextSize(): void {
    for (const [el, [value, priority]] of this.sizes) {
      if (value) el.style.setProperty('font-size', value, priority)
      else el.style.removeProperty('font-size')
    }
    this.sizes.clear()
    const body = this.doc.body
    const win = this.doc.defaultView
    if (this.scale === 1 || !body || !win) return
    const host = this.host()
    const targets: [HTMLElement, number][] = []
    for (const el of [body, ...body.querySelectorAll<HTMLElement>('*')]) {
      if (!(el instanceof win.HTMLElement) || (host && (el === host || host.contains(el)))) continue
      const size = parseFloat(win.getComputedStyle(el).fontSize)
      if (size > 0) targets.push([el, size])
    }
    for (const [el, size] of targets) {
      this.sizes.set(el, [el.style.getPropertyValue('font-size'), el.style.getPropertyPriority('font-size')])
      el.style.setProperty('font-size', `${Math.round(size * this.scale * 100) / 100}px`, 'important')
    }
  }

  /** CSS stops animations and transitions; videos that play on their own and SVG animations are paused here. */
  private applyMotion(): void {
    if (this.motion) {
      for (const media of this.doc.querySelectorAll<HTMLMediaElement>('video[autoplay],audio[autoplay],video[loop]')) {
        if (!media.paused) {
          media.pause()
          this.paused.add(media)
        }
      }
      for (const svg of this.doc.querySelectorAll<SVGSVGElement>('svg')) {
        if (typeof svg.pauseAnimations === 'function' && !svg.animationsPaused()) {
          svg.pauseAnimations()
          this.svgsPaused.add(svg)
        }
      }
    } else {
      for (const media of this.paused) {
        if (media.isConnected) void media.play()?.catch(() => undefined)
      }
      for (const svg of this.svgsPaused) svg.unpauseAnimations()
      this.paused.clear()
      this.svgsPaused.clear()
    }
  }
}
