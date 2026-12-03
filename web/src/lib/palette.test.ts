import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import {
  contrastPairs,
  defaultPalette,
  deriveTheme,
  isUsableColor,
  lowestTextContrast,
  normalizeHex,
  paletteColors,
  paletteIds,
  suggestColor,
  surfaces,
  textContrast,
} from '@/lib/palette'

const css = readFileSync('src/style.css', 'utf8')

function block(selector: string) {
  const start = css.indexOf(`${selector} {`)
  return css.slice(start, css.indexOf('}', start))
}

function token(selector: string, name: string) {
  return new RegExp(`--${name}:\\s*([^;]+);`).exec(block(selector))?.[1]?.trim()
}

describe('ready palettes', () => {
  for (const id of paletteIds) {
    const theme = deriveTheme(paletteColors[id])
    for (const mode of ['light', 'dark'] as const) {
      for (const pair of contrastPairs(theme[mode], mode)) {
        it(`${id}, ${mode}: ${pair.label} is ${pair.ratio.toFixed(2)}:1 (needs ${pair.minimum}:1)`, () => {
          expect(pair.ratio).toBeGreaterThanOrEqual(pair.minimum)
        })
      }
    }
  }

  it('offers at least six palettes', () => {
    expect(paletteIds.length).toBeGreaterThanOrEqual(6)
  })

  it('style.css carries the default palette, so the page has it before the settings load', () => {
    const theme = deriveTheme(paletteColors[defaultPalette])
    for (const [selector, tokens] of [[':root', theme.light], ['.dark', theme.dark]] as const) {
      expect(token(selector, 'primary')).toBe(tokens.primary)
      expect(token(selector, 'primary-hover')).toBe(tokens.primaryHover)
      expect(token(selector, 'primary-active')).toBe(tokens.primaryActive)
      expect(token(selector, 'primary-foreground')).toBe(tokens.primaryForeground)
      expect(token(selector, 'ring')).toBe(tokens.ring)
      expect(token(selector, 'sidebar-primary')).toBe(tokens.primary)
      expect(token(selector, 'sidebar-ring')).toBe(tokens.ring)
    }
  })

  it('measures against the surface colours style.css has', () => {
    const names: Record<string, string> = {
      background: 'background',
      card: 'card',
      popover: 'popover',
      sidebar: 'sidebar',
      muted: 'muted',
      accent: 'accent',
      sidebarAccent: 'sidebar-accent',
    }
    for (const [selector, mode] of [[':root', 'light'], ['.dark', 'dark']] as const) {
      for (const [name, l] of Object.entries(surfaces[mode])) {
        if (name === 'primaryForeground') {
          continue
        }
        expect(token(selector, names[name]!), `${mode} ${name}`).toBe(`oklch(${l} 0 0)`)
      }
    }
  })
})

describe('custom colour', () => {
  it('accepts a dark enough colour as it is', () => {
    expect(isUsableColor('#7a1fa2')).toBe(true)
    expect(deriveTheme('#7a1fa2').light.primary).toBe('#7a1fa2')
    expect(suggestColor('#7a1fa2')).toBeNull()
  })

  it.each(['#ffcc00', '#60a5fa', '#22c55e', '#f472b6', '#ffffff', '#888888', '#ff0000'])(
    'refuses %s and suggests the nearest usable tone of it',
    (colour) => {
      expect(isUsableColor(colour)).toBe(false)
      const suggestion = suggestColor(colour)!
      expect(suggestion).toMatch(/^#[0-9a-f]{6}$/)
      expect(lowestTextContrast(suggestion, 'light')).toBeGreaterThanOrEqual(textContrast)
      // Nearest: a slightly lighter tone of the same hue would not pass.
      expect(lowestTextContrast(suggestion, 'light')).toBeLessThan(textContrast + 0.25)
    },
  )

  it.each(['#000000', '#0b1f33', '#7a1fa2', '#9a3412', '#3b3fd8', '#14532d', '#5b21b6'])(
    'derives a dark theme from %s that passes every check',
    (colour) => {
      const theme = deriveTheme(colour)
      for (const mode of ['light', 'dark'] as const) {
        for (const pair of contrastPairs(theme[mode], mode)) {
          expect(pair.ratio, `${mode}: ${pair.label}`).toBeGreaterThanOrEqual(pair.minimum)
        }
      }
    },
  )

  it('reads short and upper-case hex', () => {
    expect(normalizeHex('#ABC')).toBe('#aabbcc')
    expect(normalizeHex(' #3B3FD8 ')).toBe('#3b3fd8')
    expect(normalizeHex('blue')).toBeNull()
    expect(suggestColor('nope')).toBeNull()
  })
})
