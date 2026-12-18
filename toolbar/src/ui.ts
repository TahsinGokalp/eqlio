// The toolbar itself: a launcher button and a non-modal dialog with the settings, inside a
// shadow root so the page's styles do not reach it and its styles do not reach the page.

import { DEFAULT_COLOR, FEATURES, darken, type Feature } from './config'
import { LANG_NAMES, MESSAGES, type Messages } from './i18n'
import { HOST_ID } from './page'
import {
  COLOR_MODES,
  DEFAULTS,
  LANGS,
  RATES,
  TEXT_SIZES,
  pickLang,
  type ColorMode,
  type Lang,
  type Prefs,
} from './settings'
import type { SignMatch } from './sign'
import type { Reader, ReadState } from './speech'
import { TOOLBAR_CSS } from './styles'

type Attrs = Record<string, string | boolean | number | undefined>

function h<K extends keyof HTMLElementTagNameMap>(
  doc: Document,
  tag: K,
  attrs: Attrs = {},
  ...children: (Node | string)[]
): HTMLElementTagNameMap[K] {
  const el = doc.createElement(tag)
  for (const [key, value] of Object.entries(attrs)) {
    if (value === false || value === undefined) continue
    el.setAttribute(key, value === true ? '' : String(value))
  }
  el.append(...children)
  return el
}

const SVG_NS = 'http://www.w3.org/2000/svg'
function icon(doc: Document, paths: string): SVGSVGElement {
  const svg = doc.createElementNS(SVG_NS, 'svg')
  svg.setAttribute('viewBox', '0 0 24 24')
  svg.setAttribute('aria-hidden', 'true')
  svg.setAttribute('focusable', 'false')
  svg.setAttribute('fill', 'none')
  svg.setAttribute('stroke', 'currentColor')
  svg.setAttribute('stroke-width', '2')
  svg.setAttribute('stroke-linecap', 'round')
  for (const d of paths.split('|')) {
    const path = doc.createElementNS(SVG_NS, 'path')
    path.setAttribute('d', d)
    svg.append(path)
  }
  return svg
}

// A person in a circle, and a cross.
const PERSON = 'M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0-20|M12 6.5v.01|M7 9.5l5 1l5-1|M12 10.5v3.5l-2.5 4.5|M12 14l2.5 4.5'
const CROSS = 'M6 6l12 12|M18 6L6 18'

export interface ToolbarOptions {
  position: 'left' | 'right'
  /** A language set by the site on the script tag; the page's lang attribute otherwise. */
  lang?: string | null
  onChange: (prefs: Prefs) => void
  /** Read aloud; null when the browser cannot speak, and the controls are left out. */
  reader?: Reader | null
  /** The accent colour, checked against white beforehand, and its darker hover colour. */
  color?: string
  hover?: string
  /** The settings the panel offers; all when left out. */
  features?: ReadonlySet<Feature>
  /** Opens a sign-language video that belongs to this page; see setSign. */
  onSign?: (match: SignMatch, opener: HTMLElement, messages: Messages) => void
}

export class Toolbar {
  readonly host: HTMLElement
  private readonly root: ShadowRoot
  private readonly doc: Document
  private prefs: Prefs
  private lang: Lang = 'en'
  private wrap!: HTMLElement
  private launch!: HTMLButtonElement
  private panel!: HTMLElement
  private guide!: HTMLElement
  private status!: HTMLElement
  private play: HTMLButtonElement | null = null
  private open = false
  private guideY = -1
  private signs: SignMatch[] = []

  constructor(doc: Document, prefs: Prefs, private readonly options: ToolbarOptions) {
    this.doc = doc
    this.prefs = prefs
    this.host = doc.createElement('div')
    this.host.id = HOST_ID
    this.root = this.host.attachShadow({ mode: 'open' })
    try {
      const sheet = new CSSStyleSheet()
      sheet.replaceSync(TOOLBAR_CSS)
      this.root.adoptedStyleSheets = [sheet]
    } catch {
      this.root.append(h(doc, 'style', {}, TOOLBAR_CSS))
    }
    const reader = options.reader
    if (reader) {
      reader.rate = RATES[prefs.rate]
      reader.events = {
        onState: () => this.syncReading(),
        onMissingVoices: (langs) => this.say(langs.map((lang) => this.t.noVoice.replace('{lang}', this.langName(lang))).join(' ')),
        onEmpty: () => this.say(this.t.nothingToRead),
        onError: () => this.say(this.t.readFailed),
      }
    }
    this.render()
    const win = doc.defaultView
    win?.addEventListener('pointermove', (e) => this.moveGuide(e.clientY), { passive: true })
    doc.addEventListener('focusin', (e) => {
      const target = e.composedPath()[0]
      if (target instanceof Element && !this.host.contains(target) && target !== this.host) {
        const box = target.getBoundingClientRect()
        this.moveGuide(box.bottom + 4)
      }
    })
  }

  private has(feature: Feature): boolean {
    return (this.options.features ?? new Set(FEATURES)).has(feature)
  }

  private get t(): Messages {
    return MESSAGES[this.lang]
  }

  /** Builds the whole toolbar again, for example after the language changes. Focus stays on the same control. */
  private render(): void {
    const doc = this.doc
    const focused = this.root.activeElement?.id
    this.lang = pickLang(this.prefs, doc.documentElement.lang, this.options.lang)
    const t = this.t
    this.host.setAttribute('lang', this.lang)
    this.host.setAttribute('dir', 'ltr')

    this.launch = h(doc, 'button', {
      type: 'button',
      id: 'launch',
      class: 'launch',
      'aria-expanded': String(this.open),
      'aria-controls': 'panel',
      'aria-label': t.title,
    })
    this.launch.append(icon(doc, PERSON))
    this.launch.addEventListener('click', () => this.setOpen(!this.open))

    const close = h(doc, 'button', { type: 'button', id: 'close', class: 'close', 'aria-label': t.close })
    close.append(icon(doc, CROSS))
    close.addEventListener('click', () => this.setOpen(false))

    const levelNames = t.levels
    const select = (id: keyof Prefs, label: string, options: string[]) => {
      const el = h(doc, 'select', { id: `s-${id}` })
      options.forEach((text, value) => {
        el.append(h(doc, 'option', { value, selected: this.prefs[id] === value }, text))
      })
      el.addEventListener('change', () => this.update({ [id]: Number(el.value) }))
      return h(doc, 'div', { class: 'field' }, h(doc, 'label', { for: `s-${id}` }, label), el)
    }

    const colorNames: Record<ColorMode, string> = {
      default: t.colorDefault,
      contrast: t.contrast,
      dark: t.dark,
      grayscale: t.grayscale,
    }
    const colors = h(doc, 'fieldset', {}, h(doc, 'legend', {}, t.colors))
    const radios = h(doc, 'div', { class: 'radios' })
    for (const mode of COLOR_MODES) {
      const input = h(doc, 'input', {
        type: 'radio',
        name: 'color',
        id: `c-${mode}`,
        value: mode,
        checked: this.prefs.color === mode,
      })
      input.addEventListener('change', () => input.checked && this.update({ color: mode }))
      radios.append(h(doc, 'label', { class: 'check', for: `c-${mode}` }, input, colorNames[mode]))
    }
    colors.append(radios)

    const toggle = (id: 'font' | 'links' | 'motion' | 'guide', label: string) => {
      const input = h(doc, 'input', { type: 'checkbox', id: `t-${id}`, checked: this.prefs[id] })
      input.addEventListener('change', () => this.update({ [id]: input.checked }))
      return h(doc, 'label', { class: 'check', for: `t-${id}` }, input, label)
    }

    const langSelect = h(doc, 'select', { id: 's-lang' })
    for (const lang of LANGS) {
      langSelect.append(h(doc, 'option', { value: lang, lang, selected: lang === this.lang }, LANG_NAMES[lang]))
    }
    langSelect.addEventListener('change', () => this.update({ lang: langSelect.value as Lang }, true))

    const reset = h(doc, 'button', { type: 'button', id: 'reset', class: 'reset' }, t.reset)
    reset.addEventListener('click', () => {
      this.update({ ...DEFAULTS, lang: this.prefs.lang })
      this.say(this.t.resetDone)
    })

    this.status = h(doc, 'p', { class: 'status', role: 'status' })

    const reading = this.has('read') ? this.readingControls(t) : []
    const sign = this.signControls(t)
    const toggles = (['font', 'links', 'motion', 'guide'] as const).filter((id) => this.has(id))
    const sections: Node[] = []
    if (this.has('text')) {
      sections.push(
        select(
          'text',
          t.textSize,
          TEXT_SIZES.map((size) => `${Math.round(size * 100)} %`),
        ),
      )
    }
    if (this.has('spacing')) {
      sections.push(select('letter', t.letter, levelNames), select('word', t.word, levelNames), select('line', t.line, levelNames))
    }
    if (this.has('colors')) sections.push(colors)
    if (toggles.length > 0) sections.push(h(doc, 'div', { class: 'toggles' }, ...toggles.map((id) => toggle(id, t[id]))))

    this.panel = h(
      doc,
      'div',
      { id: 'panel', class: 'panel', role: 'dialog', 'aria-labelledby': 'title', hidden: !this.open },
      h(doc, 'div', { class: 'head' }, h(doc, 'h2', { id: 'title' }, t.title), close),
      h(doc, 'p', {}, t.intro),
      ...sign,
      ...sections,
      ...reading,
      h(doc, 'div', { class: 'field' }, h(doc, 'label', { for: 's-lang' }, t.lang), langSelect),
      reset,
      this.status,
    )
    this.panel.addEventListener('keydown', (e) => this.onKey(e))
    this.launch.addEventListener('keydown', (e) => this.onKey(e))

    this.guide = h(doc, 'div', { class: 'guide', 'aria-hidden': 'true', hidden: !this.prefs.guide || this.guideY < 0 })
    if (this.guideY >= 0) this.guide.style.top = `${this.guideY}px`

    // A named region, so the launcher is not content outside every landmark.
    this.wrap = h(doc, 'section', { class: this.classes(), 'aria-label': t.title }, this.launch, this.panel, this.guide)
    const color = this.options.color ?? DEFAULT_COLOR
    const rootEl = h(doc, 'div', { class: 'root' }, this.wrap)
    rootEl.style.setProperty('--c', color)
    rootEl.style.setProperty('--ch', this.options.hover ?? darken(color))
    this.root.replaceChildren(rootEl)

    if (focused) (this.root.getElementById(focused) as HTMLElement | null)?.focus()
  }

  /** The sign-language videos that belong to this page, offered only when there are any. */
  setSign(matches: SignMatch[]): void {
    const key = (list: SignMatch[]) => list.map((m) => `${m.video.id}:${m.kind}:${m.name}`).join('|')
    if (key(matches) === key(this.signs) && matches.every((m, i) => m.target === this.signs[i]?.target)) return
    this.signs = matches
    this.render()
  }

  private signControls(t: Messages): Node[] {
    const doc = this.doc
    if (this.signs.length === 0 || !this.options.onSign) return []
    const buttons = this.signs.map((match, index) => {
      const detail =
        match.kind === 'section' && match.name ? t.signSection.replace('{name}', match.name)
        : match.kind === 'document' ? t.signDocument.replace('{name}', match.name)
        : match.kind === 'video' ? t.signWithVideo
        : ''
      const button = h(doc, 'button', { type: 'button', id: `sl-${index}`, class: 'btn sign' }, match.video.title)
      if (detail) button.append(h(doc, 'span', { class: 'detail' }, detail))
      button.addEventListener('click', () => this.options.onSign?.(match, this.launch, this.t))
      return button
    })
    return [
      h(
        doc,
        'fieldset',
        { class: 'signs' },
        h(doc, 'legend', {}, t.sign),
        h(doc, 'p', { class: 'hint' }, t.signHint),
        h(doc, 'div', { class: 'list' }, ...buttons),
      ),
    ]
  }

  /** Start/pause/resume, stop and speed; nothing when the browser cannot speak. */
  private readingControls(t: Messages): Node[] {
    const reader = this.options.reader
    const doc = this.doc
    this.play = null
    if (!reader) return []
    const play = h(doc, 'button', { type: 'button', id: 'r-play', class: 'btn', 'aria-describedby': 'r-hint' })
    play.addEventListener('click', () => {
      this.status.textContent = ''
      if (reader.state === 'playing') reader.pause()
      else if (reader.state === 'paused') reader.resume()
      else void reader.start()
    })
    const stop = h(doc, 'button', { type: 'button', id: 'r-stop', class: 'btn' }, t.stop)
    stop.addEventListener('click', () => reader.stop())
    const rate = h(doc, 'select', { id: 's-rate' })
    let number: Intl.NumberFormat | null = null
    try {
      number = new Intl.NumberFormat(this.lang)
    } catch {
      // Plain numbers below.
    }
    RATES.forEach((r, value) => {
      rate.append(h(doc, 'option', { value, selected: this.prefs.rate === value }, `${number ? number.format(r) : r} ×`))
    })
    rate.addEventListener('change', () => this.update({ rate: Number(rate.value) }))
    this.play = play
    this.syncReading()
    return [
      h(
        doc,
        'fieldset',
        { class: 'reading' },
        h(doc, 'legend', {}, t.read),
        h(doc, 'p', { id: 'r-hint', class: 'hint' }, t.readHint),
        h(doc, 'div', { class: 'btns' }, play, stop),
        h(doc, 'div', { class: 'field' }, h(doc, 'label', { for: 's-rate' }, t.speed), rate),
      ),
    ]
  }

  /** The play button says what it will do next. */
  private syncReading(): void {
    const state: ReadState = this.options.reader?.state ?? 'idle'
    if (this.play) this.play.textContent = state === 'playing' ? this.t.pause : state === 'paused' ? this.t.resume : this.t.start
  }

  private langName(lang: string): string {
    try {
      return new Intl.DisplayNames([this.lang], { type: 'language' }).of(lang) ?? lang
    } catch {
      return lang
    }
  }

  private classes(): string {
    return [this.options.position === 'left' ? 'left' : '', this.prefs.color === 'dark' ? 'inv' : '']
      .filter(Boolean)
      .join(' ')
  }

  private onKey(e: KeyboardEvent): void {
    if (e.key === 'Escape' && this.open) {
      e.preventDefault()
      e.stopPropagation()
      this.setOpen(false)
    }
  }

  setOpen(open: boolean): void {
    this.open = open
    this.panel.hidden = !open
    this.launch.setAttribute('aria-expanded', String(open))
    if (open) {
      this.status.textContent = ''
      // While reading, the visitor most likely opens the panel to pause or stop.
      const reading = this.play && this.options.reader?.state !== 'idle'
      // Otherwise focus goes to the first setting, whichever settings the site offers.
      const first = this.panel.querySelector<HTMLElement>('select, input, .btn')
      ;((reading ? this.play : first) as HTMLElement | null)?.focus()
    } else {
      this.launch.focus()
    }
  }

  private update(change: Partial<Prefs>, rerender = false): void {
    this.prefs = { ...this.prefs, ...change }
    this.options.onChange(this.prefs)
    const reader = this.options.reader
    if (reader && reader.rate !== RATES[this.prefs.rate]) reader.setRate(RATES[this.prefs.rate])
    if (rerender) {
      this.render()
    } else {
      this.sync()
    }
  }

  /** Brings the controls in line with the preferences without rebuilding them. */
  private sync(): void {
    const p = this.prefs
    for (const id of ['text', 'letter', 'word', 'line', 'rate'] as const) {
      const select = this.root.getElementById(`s-${id}`) as HTMLSelectElement | null
      if (select) select.value = String(p[id])
    }
    for (const mode of COLOR_MODES) {
      const radio = this.root.getElementById(`c-${mode}`) as HTMLInputElement | null
      if (radio) radio.checked = p.color === mode
    }
    for (const id of ['font', 'links', 'motion', 'guide'] as const) {
      const box = this.root.getElementById(`t-${id}`) as HTMLInputElement | null
      if (box) box.checked = p[id]
    }
    this.wrap.className = this.classes()
    this.guide.hidden = !p.guide || this.guideY < 0
    this.status.textContent = ''
  }

  private say(text: string): void {
    this.status.textContent = text
  }

  private moveGuide(y: number): void {
    this.guideY = Math.round(y)
    if (!this.prefs.guide) return
    this.guide.style.top = `${this.guideY}px`
    this.guide.hidden = false
  }
}
