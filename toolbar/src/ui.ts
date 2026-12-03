// The toolbar itself: a launcher button and a non-modal dialog with the settings, inside a
// shadow root so the page's styles do not reach it and its styles do not reach the page.

import { LANG_NAMES, MESSAGES, type Messages } from './i18n'
import { HOST_ID } from './page'
import {
  COLOR_MODES,
  DEFAULTS,
  LANGS,
  TEXT_SIZES,
  pickLang,
  type ColorMode,
  type Lang,
  type Prefs,
} from './settings'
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
  private open = false
  private guideY = -1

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

    this.panel = h(
      doc,
      'div',
      { id: 'panel', class: 'panel', role: 'dialog', 'aria-labelledby': 'title', hidden: !this.open },
      h(doc, 'div', { class: 'head' }, h(doc, 'h2', { id: 'title' }, t.title), close),
      h(doc, 'p', {}, t.intro),
      select(
        'text',
        t.textSize,
        TEXT_SIZES.map((size) => `${Math.round(size * 100)} %`),
      ),
      select('letter', t.letter, levelNames),
      select('word', t.word, levelNames),
      select('line', t.line, levelNames),
      colors,
      h(
        doc,
        'div',
        { class: 'toggles' },
        toggle('font', t.font),
        toggle('links', t.links),
        toggle('motion', t.motion),
        toggle('guide', t.guide),
      ),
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
    this.root.replaceChildren(h(doc, 'div', { class: 'root' }, this.wrap))

    if (focused) (this.root.getElementById(focused) as HTMLElement | null)?.focus()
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
      ;(this.root.getElementById('s-text') as HTMLElement).focus()
    } else {
      this.launch.focus()
    }
  }

  private update(change: Partial<Prefs>, rerender = false): void {
    this.prefs = { ...this.prefs, ...change }
    this.options.onChange(this.prefs)
    if (rerender) {
      this.render()
    } else {
      this.sync()
    }
  }

  /** Brings the controls in line with the preferences without rebuilding them. */
  private sync(): void {
    const p = this.prefs
    for (const id of ['text', 'letter', 'word', 'line'] as const) {
      ;(this.root.getElementById(`s-${id}`) as HTMLSelectElement).value = String(p[id])
    }
    for (const mode of COLOR_MODES) {
      ;(this.root.getElementById(`c-${mode}`) as HTMLInputElement).checked = p.color === mode
    }
    for (const id of ['font', 'links', 'motion', 'guide'] as const) {
      ;(this.root.getElementById(`t-${id}`) as HTMLInputElement).checked = p[id]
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
