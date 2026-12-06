import { describe, expect, it } from 'vitest'
import {
  confusablePairs,
  contrast,
  decodePalette,
  displayRatio,
  encodePalette,
  exportCss,
  exportJson,
  pairResult,
  paletteText,
  parsePalette,
  simulate,
  suggestTone,
} from '@/lib/colorTool'

describe('contrast', () => {
  // Reference values from the WCAG relative luminance formula, as published by common contrast checkers.
  it.each([
    ['#000000', '#ffffff', 21],
    ['#ffffff', '#ffffff', 1],
    ['#777777', '#ffffff', 4.47],
    ['#767676', '#ffffff', 4.54],
    ['#595959', '#ffffff', 7],
    ['#ff0000', '#ffffff', 3.99],
    ['#0000ff', '#ffffff', 8.59],
    ['#008000', '#ffffff', 5.13], // 5.1356: cut, where other checkers round to 5.14
    ['#1d4ed8', '#ffffff', 6.7],
  ])('of %s on %s is %s:1', (foreground, background, expected) => {
    expect(displayRatio(contrast(foreground, background))).toBe(expected)
    // The ratio does not depend on which colour is the text.
    expect(displayRatio(contrast(background, foreground))).toBe(expected)
  })

  it('is cut, not rounded, so a pair just under the minimum never shows the minimum', () => {
    const ratio = contrast('#777777', '#ffffff')
    expect(ratio).toBeLessThan(4.5)
    expect(displayRatio(ratio)).toBe(4.47)
  })

  it('judges normal text, large text and interface components against level AA', () => {
    expect(pairResult({ name: null, hex: '#777777' }, { name: null, hex: '#ffffff' }).passes).toEqual({ normalText: false, largeText: true, ui: true })
    expect(pairResult({ name: null, hex: '#767676' }, { name: null, hex: '#ffffff' }).passes).toEqual({ normalText: true, largeText: true, ui: true })
    expect(pairResult({ name: null, hex: '#aaaaaa' }, { name: null, hex: '#ffffff' }).passes).toEqual({ normalText: false, largeText: false, ui: false })
  })

  it('suggests the nearest tone of the text colour that passes, in the same hue', () => {
    const suggestion = suggestTone('#777777', '#ffffff')!
    expect(suggestion.ratio).toBeGreaterThanOrEqual(4.5)
    expect(suggestion.ratio).toBeLessThan(4.7)
    expect(suggestTone('#000000', '#ffffff')).toBeNull()

    // A light text on a dark background gets lighter, not darker.
    const light = suggestTone('#555555', '#222222')!
    expect(light.ratio).toBeGreaterThanOrEqual(4.5)
    expect(parseInt(light.hex.slice(1, 3), 16)).toBeGreaterThan(0x55)

    const red = suggestTone('#ff4d4d', '#ffffff')!
    expect(red.ratio).toBeGreaterThanOrEqual(4.5)
    const [r, g, b] = [1, 3, 5].map((i) => parseInt(red.hex.slice(i, i + 2), 16))
    expect(r).toBeGreaterThan(g! + 60)
    expect(r).toBeGreaterThan(b! + 60)
  })
})

describe('reading a palette', () => {
  it('reads hex, rgb and hsl values and CSS custom properties with their names', () => {
    const parsed = parsePalette(':root {\n  --brand: #1D4ED8;\n  --text: rgb(31, 41, 55);\n}\n#fff, hsl(0 100% 50%)\nrgb(0 128 0 / 50%)\nnot a colour')
    expect(parsed.colors).toEqual([
      { name: '--brand', hex: '#1d4ed8' },
      { name: '--text', hex: '#1f2937' },
      { name: null, hex: '#ffffff' },
      { name: null, hex: '#ff0000' },
      { name: null, hex: '#008000' },
    ])
    expect(parsed.invalid).toEqual(['not a colour'])
    expect(parsed.alphaIgnored).toBe(true)
  })

  it('reads hue units, short hex with alpha and percentages', () => {
    expect(parsePalette('hsl(120deg, 100%, 25%)').colors[0]!.hex).toBe('#008000')
    expect(parsePalette('hsl(0.5turn 100% 50%)').colors[0]!.hex).toBe('#00ffff')
    expect(parsePalette('#f008').colors[0]!.hex).toBe('#ff0000')
    expect(parsePalette('rgb(100%, 50%, 0%)').colors[0]!.hex).toBe('#ff8000')
    expect(parsePalette('rgb(300, 0, 0)').invalid).toEqual(['rgb(300, 0, 0)'])
  })

  it('keeps each colour once and at most twelve', () => {
    const many = Array.from({ length: 14 }, (_, i) => `#0000${(i + 1).toString(16).padStart(2, '0')}`).join('\n')
    const parsed = parsePalette(`#000001\n${many}`)
    expect(parsed.colors).toHaveLength(12)
    expect(parsed.dropped).toBe(2)
  })

  it('goes into the address and back, and is written back as text', () => {
    const colors = [{ name: '--brand', hex: '#1d4ed8' }, { name: null, hex: '#ffffff' }]
    const encoded = encodePalette(colors)
    expect(encoded).toEqual(['--brand:1d4ed8', 'ffffff'])
    expect(decodePalette(encoded)).toEqual(colors)
    expect(decodePalette(['zzz', null, 'fff'])).toEqual([{ name: null, hex: '#ffffff' }])
    expect(paletteText(colors)).toBe('--brand: #1d4ed8;\n#ffffff')
    expect(parsePalette(paletteText(colors)).colors).toEqual(colors)
  })

  it('exports as CSS custom properties and as JSON with the result of every pair', () => {
    const colors = [{ name: '--brand', hex: '#1d4ed8' }, { name: null, hex: '#ffffff' }]
    expect(exportCss(colors)).toBe(':root {\n  --brand: #1d4ed8;\n  --color-2: #ffffff;\n}\n')
    const json = JSON.parse(exportJson(colors))
    expect(json.colors).toEqual([{ name: '--brand', value: '#1d4ed8' }, { name: null, value: '#ffffff' }])
    expect(json.pairs[0]).toEqual({ foreground: '#1d4ed8', background: '#ffffff', ratio: 6.7, normalText: true, largeText: true, ui: true })
  })
})

describe('colour-vision simulation', () => {
  it('leaves black, white and greys alone and turns colours grey without colour vision', () => {
    for (const view of ['protanopia', 'deuteranopia', 'tritanopia', 'achromatopsia'] as const) {
      expect(simulate('#000000', view)).toBe('#000000')
      expect(simulate('#ffffff', view)).toBe('#ffffff')
    }
    const grey = simulate('#ff0000', 'achromatopsia')
    expect(grey.slice(1, 3)).toBe(grey.slice(3, 5))
    expect(grey.slice(3, 5)).toBe(grey.slice(5, 7))
    // Without colour vision the grey keeps the colour's luminance, so contrast is unchanged.
    expect(contrast(grey, '#ffffff')).toBeCloseTo(contrast('#ff0000', '#ffffff'), 1)
  })

  it('flags red and green as hard to tell apart with deuteranopia but not with typical vision or tritanopia', () => {
    const colors = [{ name: 'error', hex: '#d32f2f' }, { name: 'success', hex: '#388e3c' }, { name: 'text', hex: '#000000' }]
    expect(confusablePairs(colors, 'normal')).toEqual([])
    expect(confusablePairs(colors, 'deuteranopia')).toEqual([[colors[0], colors[1]]])
    expect(confusablePairs(colors, 'tritanopia')).toEqual([])
  })

  it('flags orange and sky blue without colour vision, as their lightness is the same', () => {
    const colors = [{ name: null, hex: '#e69f00' }, { name: null, hex: '#56b4e9' }]
    expect(confusablePairs(colors, 'protanopia')).toEqual([])
    expect(confusablePairs(colors, 'achromatopsia')).toHaveLength(1)
  })
})
