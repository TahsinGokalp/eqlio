import { describe, expect, it } from 'vitest'
import { pageCss } from '../src/page'
import { DEFAULTS } from '../src/settings'

describe('page styles', () => {
  it('changes nothing by default', () => {
    expect(pageCss(DEFAULTS)).toBe('')
  })

  it('puts every rule in its own cascade layer, marked important, and leaves the toolbar out', () => {
    const css = pageCss({ ...DEFAULTS, letter: 2, word: 2, line: 1, font: true, color: 'contrast', links: true, motion: true })
    expect(css.startsWith('@layer eqlio-toolbar{')).toBe(true)
    expect(css).toContain('letter-spacing:0.12em!important')
    expect(css).toContain('word-spacing:0.16em!important')
    expect(css).toContain('line-height:1.5!important')
    expect(css).toContain(':not(#eqlio-toolbar)')
    expect(css).toContain('background-color:#000!important')
    expect(css).toContain('animation-duration:0.001ms!important')
  })

  it('keeps icon fonts when the readable font is on', () => {
    expect(pageCss({ ...DEFAULTS, font: true })).toContain(':not([class*="icon"])')
  })

  it('inverts the page in dark mode and turns pictures back', () => {
    const css = pageCss({ ...DEFAULTS, color: 'dark' })
    expect(css).toContain('html{filter:invert(1) hue-rotate(180deg)!important')
    expect(css).toMatch(/:is\(img,picture,video/)
  })

  it('uses a filter for greyscale', () => {
    expect(pageCss({ ...DEFAULTS, color: 'grayscale' })).toContain('filter:grayscale(1)')
  })
})
