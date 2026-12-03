import axe from 'axe-core'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { MESSAGES } from '../src/i18n'
import { DEFAULTS, LANGS, type Prefs } from '../src/settings'
import { Toolbar } from '../src/ui'

function mount(prefs: Partial<Prefs> = {}, pageLang = 'en') {
  document.documentElement.lang = pageLang
  const onChange = vi.fn()
  const toolbar = new Toolbar(document, { ...DEFAULTS, ...prefs }, { position: 'right', onChange })
  document.body.append(toolbar.host)
  const root = toolbar.host.shadowRoot!
  const $ = <T extends HTMLElement>(id: string) => root.getElementById(id) as T
  return { toolbar, root, $, onChange }
}

function key(target: EventTarget, key: string) {
  target.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, composed: true }))
}

describe('toolbar', () => {
  beforeEach(() => {
    document.body.innerHTML = '<main><h1>Page</h1><p>Text</p></main>'
  })
  afterEach(() => {
    document.body.innerHTML = ''
  })

  it('has a named launcher that opens a labelled dialog and moves focus into it', () => {
    const { root, $ } = mount()
    const launch = $<HTMLButtonElement>('launch')
    expect(launch.getAttribute('aria-label')).toBe('Display preferences')
    expect(launch.getAttribute('aria-expanded')).toBe('false')
    expect($('panel').hidden).toBe(true)
    launch.click()
    expect(launch.getAttribute('aria-expanded')).toBe('true')
    expect($('panel').hidden).toBe(false)
    expect($('panel').getAttribute('role')).toBe('dialog')
    expect(root.activeElement?.id).toBe('s-text')
  })

  it('closes on Escape and returns focus to the launcher', () => {
    const { root, $ } = mount()
    $('launch').click()
    key($('s-word'), 'Escape')
    expect($('panel').hidden).toBe(true)
    expect(root.activeElement?.id).toBe('launch')
  })

  it('closes with the close button', () => {
    const { $ } = mount()
    $('launch').click()
    $('close').click()
    expect($('panel').hidden).toBe(true)
  })

  it('reports every change', () => {
    const { $, onChange } = mount()
    const text = $<HTMLSelectElement>('s-text')
    text.value = '3'
    text.dispatchEvent(new Event('change'))
    expect(onChange).toHaveBeenLastCalledWith(expect.objectContaining({ text: 3 }))
    $<HTMLInputElement>('c-dark').click()
    expect(onChange).toHaveBeenLastCalledWith(expect.objectContaining({ text: 3, color: 'dark' }))
    $<HTMLInputElement>('t-links').click()
    expect(onChange).toHaveBeenLastCalledWith(expect.objectContaining({ links: true }))
  })

  it('shows stored preferences', () => {
    const { $ } = mount({ line: 2, color: 'contrast', motion: true })
    expect($<HTMLSelectElement>('s-line').value).toBe('2')
    expect($<HTMLInputElement>('c-contrast').checked).toBe(true)
    expect($<HTMLInputElement>('t-motion').checked).toBe(true)
  })

  it('resets everything but the chosen language and announces it', () => {
    const { $, onChange } = mount({ text: 4, font: true, guide: true, lang: 'de' })
    $('reset').click()
    expect(onChange).toHaveBeenLastCalledWith({ ...DEFAULTS, lang: 'de' })
    expect($<HTMLSelectElement>('s-text').value).toBe('0')
    expect($<HTMLInputElement>('t-font').checked).toBe(false)
    expect($('reset').parentElement!.querySelector('[role=status]')!.textContent).toBe(MESSAGES.de.resetDone)
  })

  it('follows the page language and can be switched, keeping focus on the language control', () => {
    const { toolbar, root, $, onChange } = mount({}, 'tr-TR')
    expect(toolbar.host.lang).toBe('tr')
    expect($('launch').getAttribute('aria-label')).toBe(MESSAGES.tr.title)
    $('launch').click()
    const lang = $<HTMLSelectElement>('s-lang')
    lang.focus()
    lang.value = 'de'
    lang.dispatchEvent(new Event('change'))
    expect(onChange).toHaveBeenLastCalledWith(expect.objectContaining({ lang: 'de' }))
    expect(toolbar.host.lang).toBe('de')
    expect(root.getElementById('title')!.textContent).toBe(MESSAGES.de.title)
    expect(root.activeElement?.id).toBe('s-lang')
    expect($('panel').hidden).toBe(false)
  })

  it('has every message in every language', () => {
    const keys = Object.keys(MESSAGES.en).sort()
    for (const lang of LANGS) {
      expect(Object.keys(MESSAGES[lang]).sort()).toEqual(keys)
      for (const value of Object.values(MESSAGES[lang])) {
        expect(value.length).toBeGreaterThan(0)
      }
    }
  })

  it('makes no promise of conformance in any language', () => {
    const text = JSON.stringify(MESSAGES).toLowerCase()
    for (const word of ['complian', 'conform', 'uyumlu', 'uyum ', 'barrierefrei', 'konform', 'wcag', 'ada ']) {
      expect(text).not.toContain(word)
    }
  })

  it('passes axe with the panel open in every language', async () => {
    for (const lang of LANGS) {
      document.body.innerHTML = '<main><h1>Page</h1><p>Text</p></main>'
      const { $ } = mount({ lang })
      $('launch').click()
      const result = await axe.run(document.body, { rules: { 'color-contrast': { enabled: false } } })
      expect(result.violations.map((v) => v.id)).toEqual([])
    }
  })
})

describe('options from the site', () => {
  afterEach(() => {
    document.body.innerHTML = ''
  })

  it('offers only the settings the site chose and focuses the first of them', () => {
    document.documentElement.lang = 'en'
    const toolbar = new Toolbar(document, { ...DEFAULTS }, {
      position: 'left',
      onChange: vi.fn(),
      features: new Set(['links', 'guide'] as const),
    })
    document.body.append(toolbar.host)
    const root = toolbar.host.shadowRoot!
    expect(root.getElementById('s-text')).toBeNull()
    expect(root.getElementById('s-letter')).toBeNull()
    expect(root.getElementById('c-default')).toBeNull()
    expect(root.getElementById('t-font')).toBeNull()
    expect(root.getElementById('t-links')).not.toBeNull()
    expect(root.getElementById('s-lang')).not.toBeNull()
    ;(root.getElementById('launch') as HTMLButtonElement).click()
    expect(root.activeElement?.id).toBe('t-links')
    ;(root.getElementById('reset') as HTMLButtonElement).click()
  })

  it('uses the site colour for its buttons', () => {
    const toolbar = new Toolbar(document, { ...DEFAULTS }, { position: 'right', onChange: vi.fn(), color: '#0f766e' })
    document.body.append(toolbar.host)
    const root = toolbar.host.shadowRoot!.querySelector<HTMLElement>('.root')!
    expect(root.style.getPropertyValue('--c')).toBe('#0f766e')
    expect(root.style.getPropertyValue('--ch')).toMatch(/^#[0-9a-f]{6}$/)
  })
})
