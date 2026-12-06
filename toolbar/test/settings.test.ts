import { beforeEach, describe, expect, it } from 'vitest'
import { DEFAULTS, STORAGE_KEY, isDefault, load, pickLang, sanitize, save } from '../src/settings'

describe('settings', () => {
  beforeEach(() => localStorage.clear())

  it('falls back to the defaults for missing or broken data', () => {
    expect(sanitize(null)).toEqual(DEFAULTS)
    expect(sanitize('text')).toEqual(DEFAULTS)
    expect(sanitize({ text: 99, letter: -1, word: 1.5, color: 'pink', font: 'yes', lang: 'xx' })).toEqual(DEFAULTS)
  })

  it('keeps valid values', () => {
    const prefs = { ...DEFAULTS, text: 5, line: 3, color: 'dark' as const, guide: true, lang: 'de' as const }
    expect(sanitize(JSON.parse(JSON.stringify(prefs)))).toEqual(prefs)
  })

  it('stores preferences in localStorage and reads them back', () => {
    save({ ...DEFAULTS, text: 2, links: true })
    expect(JSON.parse(localStorage.getItem(STORAGE_KEY)!)).toMatchObject({ text: 2, links: true })
    expect(load()).toEqual({ ...DEFAULTS, text: 2, links: true })
  })

  it('removes the stored entry when everything is back to the defaults', () => {
    save({ ...DEFAULTS, font: true })
    save({ ...DEFAULTS })
    expect(localStorage.getItem(STORAGE_KEY)).toBeNull()
    expect(isDefault(load())).toBe(true)
  })

  it('reads unparseable storage as the defaults', () => {
    localStorage.setItem(STORAGE_KEY, '{not json')
    expect(load()).toEqual(DEFAULTS)
  })

  it('picks the language from the visitor, then the script tag, then the page, then English', () => {
    expect(pickLang({ ...DEFAULTS, lang: 'tr' }, 'de', 'en')).toBe('tr')
    expect(pickLang(DEFAULTS, 'en', 'de')).toBe('de')
    expect(pickLang(DEFAULTS, 'de-AT')).toBe('de')
    expect(pickLang(DEFAULTS, 'fr-CA')).toBe('fr')
    expect(pickLang(DEFAULTS, 'es-MX')).toBe('es')
    expect(pickLang(DEFAULTS, 'pt-PT')).toBe('pt')
    expect(pickLang(DEFAULTS, 'it-CH')).toBe('it')
    expect(pickLang(DEFAULTS, 'nl-BE')).toBe('nl')
    expect(pickLang(DEFAULTS, 'pl-PL')).toBe('pl')
    expect(pickLang(DEFAULTS, 'TR')).toBe('tr')
    expect(pickLang(DEFAULTS, 'ja', 'ko')).toBe('en')
    expect(pickLang(DEFAULTS, '')).toBe('en')
  })
})
