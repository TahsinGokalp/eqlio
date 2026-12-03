import { describe, expect, it } from 'vitest'
import { DEFAULT_COLOR, FEATURES, accent, contrast, darken, parseColor, parseFeatures, readConfig } from '../src/config'
import { DEFAULTS, restrict } from '../src/settings'

describe('script tag options', () => {
  it('reads colours in short and long form and refuses anything else', () => {
    expect(parseColor('#0F766E')).toBe('#0f766e')
    expect(parseColor(' #abc ')).toBe('#aabbcc')
    expect(parseColor('red')).toBeNull()
    expect(parseColor('#12345')).toBeNull()
    expect(parseColor('url(x)')).toBeNull()
  })

  it('measures contrast like WCAG', () => {
    expect(contrast('#000000', '#ffffff')).toBeCloseTo(21, 5)
    expect(contrast('#767676', '#ffffff')).toBeGreaterThanOrEqual(4.5)
    expect(contrast('#777777', '#ffffff')).toBeLessThan(4.5)
  })

  it('keeps a colour with enough contrast against white and replaces one without', () => {
    expect(accent('#0f766e')).toBe('#0f766e')
    expect(accent('#facc15')).toBe(DEFAULT_COLOR)
    expect(accent(undefined)).toBe(DEFAULT_COLOR)
    expect(contrast(darken('#0f766e'), '#ffffff')).toBeGreaterThan(contrast('#0f766e', '#ffffff'))
  })

  it('offers every setting unless the site names some', () => {
    expect([...parseFeatures(undefined)]).toEqual([...FEATURES])
    expect([...parseFeatures('nothing known')]).toEqual([...FEATURES])
    expect([...parseFeatures('read, TEXT  links')]).toEqual(['read', 'text', 'links'])
  })

  it('reads the whole tag', () => {
    const config = readConfig({ position: 'left', lang: 'de', color: '#0f766e', features: 'text' })
    expect(config).toMatchObject({ position: 'left', lang: 'de', color: '#0f766e' })
    expect([...config.features]).toEqual(['text'])
    expect(readConfig(undefined)).toMatchObject({ position: 'right', lang: null, color: DEFAULT_COLOR })
  })

  it('switches off stored settings the site does not offer', () => {
    const prefs = { ...DEFAULTS, text: 3, letter: 2, color: 'dark' as const, links: true, guide: true }
    expect(restrict(prefs, new Set(['links']))).toEqual({ ...DEFAULTS, links: true })
    expect(restrict(prefs, new Set(FEATURES))).toEqual(prefs)
  })
})
