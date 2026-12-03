// Read aloud with the browser's own speech synthesis (Web Speech API). Nothing is sent to a speech
// service by the toolbar. Reading starts only when the visitor asks for it, so it does not talk
// over a screen reader.

const HIGHLIGHT = 'eqlio-reading'
const SKIP = new Set(['SCRIPT', 'STYLE', 'NOSCRIPT', 'TEMPLATE', 'TEXTAREA', 'SELECT', 'OPTION', 'DATALIST'])

export interface Sentence {
  text: string
  /** The language of the element the text is in, or of the page; empty when neither says. */
  lang: string
  range: Range
}

export type ReadState = 'idle' | 'playing' | 'paused'

/** Whether this browser can read aloud at all. Without it the toolbar shows no reading controls. */
export function speechSupported(win: Window | null): boolean {
  return !!win && 'speechSynthesis' in win && typeof (win as any).SpeechSynthesisUtterance === 'function'
}

/** "de-DE", "de_de" and "DE" all become "de-de"; comparisons use this form. */
const norm = (lang: string) => lang.trim().replace(/_/g, '-').toLowerCase()

/**
 * The best voice for a language. A voice on the device wins over an online voice (which sends the
 * text to the browser maker's service), then the same language and region over the language alone.
 */
export function pickVoice(voices: readonly SpeechSynthesisVoice[], lang: string): SpeechSynthesisVoice | null {
  const want = norm(lang)
  if (!want) return null
  const primary = want.split('-')[0]
  const rank = (v: SpeechSynthesisVoice) => {
    const have = norm(v.lang)
    const score = have === want ? 4 : have.split('-')[0] === primary ? 2 : 0
    return score && score + (v.localService ? 4 : 0) + (v.default ? 0.5 : 0)
  }
  let best: SpeechSynthesisVoice | null = null
  let bestRank = 0
  for (const v of voices) {
    const r = rank(v)
    if (r > bestRank) {
      best = v
      bestRank = r
    }
  }
  return best
}

function splitSentences(text: string, lang: string): [number, number][] {
  const out: [number, number][] = []
  const Segmenter = (Intl as any).Segmenter
  if (typeof Segmenter === 'function') {
    let seg
    try {
      seg = new Segmenter(lang || undefined, { granularity: 'sentence' })
    } catch {
      seg = new Segmenter(undefined, { granularity: 'sentence' })
    }
    for (const s of seg.segment(text) as Iterable<{ index: number; segment: string }>) {
      out.push([s.index, s.index + s.segment.length])
    }
    return out
  }
  const re = /[^.!?…]+(?:[.!?…]+["'”’)\]]*|$)/g
  let m: RegExpExecArray | null
  while ((m = re.exec(text)) && m[0]) out.push([m.index, m.index + m[0].length])
  return out
}

/**
 * The text to read as sentences, in reading order. Text in hidden elements, form fields, scripts and
 * the toolbar itself is left out. A sentence never spans two blocks or two languages, so headings,
 * list items and table cells are read on their own, each in its own language.
 */
export function collectSentences(doc: Document, scope: Node | Range, exclude: Element | null): Sentence[] {
  const win = doc.defaultView
  const range = 'startContainer' in scope ? (scope as Range) : null
  const root: Node = range ? range.commonAncestorContainer : (scope as Node)
  const pageLang = doc.documentElement.getAttribute('lang') ?? ''
  const shown = new Map<Element, boolean>()
  const blocks = new Map<Element, Element>()

  const visible = (el: Element): boolean => {
    let v = shown.get(el)
    if (v === undefined) {
      if (SKIP.has(el.tagName) || el.hasAttribute('hidden') || el.getAttribute('aria-hidden') === 'true') v = false
      else if (el.parentElement && !visible(el.parentElement)) v = false
      else {
        const s = win?.getComputedStyle(el)
        v = !s || (s.display !== 'none' && s.visibility !== 'hidden' && s.visibility !== 'collapse')
      }
      shown.set(el, v)
    }
    return v
  }
  const blockOf = (el: Element): Element => {
    let b = blocks.get(el)
    if (!b) {
      const display = win?.getComputedStyle(el).display ?? 'block'
      b = el.parentElement && /^(inline|contents)/.test(display) && display !== 'inline-block' ? blockOf(el.parentElement) : el
      blocks.set(el, b)
    }
    return b
  }

  type Piece = { node: Text; start: number; end: number }
  type Run = { block: Element; lang: string; pieces: Piece[] }
  const runs: Run[] = []
  const rootEl = root.nodeType === 1 ? (root as Element) : root.parentElement
  const walker = doc.createTreeWalker(root, 4 /* NodeFilter.SHOW_TEXT */)
  const texts: Text[] = root.nodeType === 3 ? [root as Text] : []
  for (let n = walker.nextNode(); n; n = walker.nextNode()) texts.push(n as Text)
  for (const node of texts) {
    const el = node.parentElement
    if (!el || !node.data.trim()) continue
    if (exclude && (exclude === el || exclude.contains(el))) continue
    if (range && !range.intersectsNode(node)) continue
    if (!visible(el) || (rootEl && !visible(rootEl))) continue
    let start = 0
    let end = node.data.length
    if (range) {
      if (range.startContainer === node) start = range.startOffset
      if (range.endContainer === node) end = range.endOffset
      if (start >= end) continue
    }
    const lang = el.closest('[lang]')?.getAttribute('lang') || pageLang
    const block = blockOf(el)
    const last = runs[runs.length - 1]
    if (last && last.block === block && last.lang === lang) last.pieces.push({ node, start, end })
    else runs.push({ block, lang, pieces: [{ node, start, end }] })
  }

  const sentences: Sentence[] = []
  for (const run of runs) {
    let text = ''
    const at: number[] = []
    for (const p of run.pieces) {
      at.push(text.length)
      text += p.node.data.slice(p.start, p.end)
    }
    /** The text node and offset for a position in the run's text. */
    const locate = (pos: number, end: boolean): [Text, number] => {
      let i = at.length - 1
      while (i > 0 && (end ? at[i] >= pos : at[i] > pos)) i--
      const p = run.pieces[i]
      return [p.node, p.start + pos - at[i]]
    }
    for (let [s, e] of splitSentences(text, run.lang)) {
      while (s < e && /\s/.test(text[s])) s++
      while (e > s && /\s/.test(text[e - 1])) e--
      if (s >= e || !/[\p{L}\p{N}]/u.test(text.slice(s, e))) continue
      const r = doc.createRange()
      r.setStart(...locate(s, false))
      r.setEnd(...locate(e, true))
      sentences.push({ text: text.slice(s, e).replace(/\s+/g, ' '), lang: run.lang, range: r })
    }
  }
  return sentences
}

export interface ReaderEvents {
  onState: (state: ReadState) => void
  /** Languages the text has but the browser has no voice for. */
  onMissingVoices: (langs: string[]) => void
  onEmpty: () => void
  onError: () => void
}

/**
 * Reads the selected text, or the page's main content, one sentence at a time and highlights the
 * sentence being read. Pausing stops the current sentence and resuming starts it again: pausing the
 * speech engine itself is unreliable across browsers and platforms.
 */
export class Reader {
  state: ReadState = 'idle'
  rate = 1
  events: ReaderEvents | null = null
  private sentences: Sentence[] = []
  private index = 0
  private token = 0
  private selection: Range | null = null
  private pointerInHost = false
  private sheetAdded = false
  private readonly synth: SpeechSynthesis
  private readonly win: Window & typeof globalThis

  constructor(
    private readonly doc: Document,
    private readonly host: () => Element | null,
  ) {
    this.win = doc.defaultView as Window & typeof globalThis
    this.synth = this.win.speechSynthesis
    // Clicking the toolbar can clear the page's selection, so the last selection made on the page
    // is remembered until the visitor clicks somewhere else on the page.
    doc.addEventListener(
      'pointerdown',
      (e) => {
        this.pointerInHost = this.inHost(e.composedPath()[0])
        if (!this.pointerInHost) this.selection = null
      },
      true,
    )
    doc.addEventListener('selectionchange', () => {
      const r = this.pageSelection()
      if (r) this.selection = r
      else if (!this.pointerInHost && doc.activeElement !== this.host()) this.selection = null
    })
    this.win.addEventListener('pagehide', () => this.stop())
  }

  private inHost(node: unknown): boolean {
    const host = this.host()
    return !!host && node instanceof this.win.Node && (node === host || host.contains(node))
  }

  /** The page's current selection, when there is one outside the toolbar. */
  private pageSelection(): Range | null {
    const sel = this.doc.getSelection()
    if (!sel || sel.isCollapsed || !sel.rangeCount) return null
    const r = sel.getRangeAt(0)
    return this.inHost(r.commonAncestorContainer) || !r.toString().trim() ? null : r.cloneRange()
  }

  /** The main content: the main landmark, else a single article, else the whole body. */
  private mainContent(): Element {
    const doc = this.doc
    const articles = doc.querySelectorAll('article')
    return doc.querySelector('main,[role=main]') ?? (articles.length === 1 ? articles[0] : doc.body)
  }

  async start(): Promise<void> {
    this.stop()
    const host = this.host()
    const scope = this.pageSelection() ?? this.selection ?? this.mainContent()
    this.sentences = collectSentences(this.doc, scope, host)
    this.index = 0
    if (!this.sentences.length) {
      this.events?.onEmpty()
      return
    }
    const token = this.token
    const voices = await this.voices()
    if (token !== this.token) return
    const langs = [...new Set(this.sentences.map((s) => s.lang).filter(Boolean))]
    const missing = langs.filter((lang) => !pickVoice(voices, lang))
    if (missing.length) this.events?.onMissingVoices(missing)
    this.addHighlightStyle()
    this.speak(voices)
  }

  /** Voices load late in some browsers; waits a moment for them. */
  private voices(): Promise<SpeechSynthesisVoice[]> {
    const now = this.synth.getVoices()
    if (now.length) return Promise.resolve(now)
    return new Promise((done) => {
      const finish = () => {
        this.synth.removeEventListener?.('voiceschanged', finish)
        clearTimeout(timer)
        done(this.synth.getVoices())
      }
      const timer = setTimeout(finish, 1000)
      this.synth.addEventListener?.('voiceschanged', finish)
    })
  }

  private speak(voices = this.synth.getVoices()): void {
    const s = this.sentences[this.index]
    if (!s) {
      this.stop()
      return
    }
    const token = ++this.token
    const u = new this.win.SpeechSynthesisUtterance(s.text)
    if (s.lang) u.lang = s.lang
    const voice = pickVoice(voices, s.lang)
    if (voice) u.voice = voice
    u.rate = this.rate
    u.onend = () => {
      if (token !== this.token) return
      this.index++
      this.speak(voices)
    }
    u.onerror = (e) => {
      if (token !== this.token || e.error === 'interrupted' || e.error === 'canceled') return
      this.stop()
      this.events?.onError()
    }
    this.highlight(s.range)
    this.setState('playing')
    this.synth.speak(u)
  }

  pause(): void {
    if (this.state !== 'playing') return
    this.token++
    this.synth.cancel()
    this.setState('paused')
  }

  resume(): void {
    if (this.state === 'paused') this.speak()
  }

  stop(): void {
    this.token++
    if (this.state !== 'idle') this.synth.cancel()
    this.highlight(null)
    this.setState('idle')
  }

  /** A new speed applies from the sentence being read, which starts again. */
  setRate(rate: number): void {
    this.rate = rate
    if (this.state === 'playing') {
      this.token++
      this.synth.cancel()
      this.speak()
    }
  }

  private setState(state: ReadState): void {
    if (state === this.state) return
    this.state = state
    this.events?.onState(state)
  }

  /** The sentence is marked with the CSS Custom Highlight API, which leaves the page's DOM alone. */
  private highlight(range: Range | null): void {
    const highlights = (this.win.CSS as any)?.highlights
    const Highlight = (this.win as any).Highlight
    if (!highlights || typeof Highlight !== 'function') return
    if (!range) {
      highlights.delete(HIGHLIGHT)
      return
    }
    highlights.set(HIGHLIGHT, new Highlight(range))
    const box = range.getBoundingClientRect()
    const el = range.startContainer.parentElement
    if (el && box.height && (box.bottom < 0 || box.top > this.win.innerHeight)) el.scrollIntoView({ block: 'center' })
  }

  private addHighlightStyle(): void {
    if (this.sheetAdded) return
    this.sheetAdded = true
    const css = `::highlight(${HIGHLIGHT}){background-color:#ff0;color:#000}`
    try {
      const sheet = new this.win.CSSStyleSheet()
      sheet.replaceSync(css)
      this.doc.adoptedStyleSheets = [...this.doc.adoptedStyleSheets, sheet]
    } catch {
      const style = this.doc.createElement('style')
      style.textContent = css
      ;(this.doc.head ?? this.doc.documentElement).append(style)
    }
  }
}
