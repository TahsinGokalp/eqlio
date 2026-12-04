import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { composite, contrastRatio, parseHex, parseOklch, withAlpha, type Rgba } from '@/lib/contrast'


const css = readFileSync('src/style.css', 'utf8')

function readTheme(selector: string): Record<string, Rgba> {
  const start = css.indexOf(`${selector} {`)
  const block = css.slice(start, css.indexOf('}', start))
  const colours: Record<string, Rgba> = {}

  for (const [, name, value] of block.matchAll(/--([\w-]+):\s*(oklch\([^)]*\)|#[0-9a-fA-F]{3,6}\b)/g)) {
    colours[name!] = value!.startsWith('#') ? parseHex(value!)! : parseOklch(value!)
  }

  return colours
}

type Pair = [foreground: string, background: string, note?: string]

/** Text: WCAG 1.4.3, 4.5:1. */
const textPairs: Pair[] = [
  ['foreground', 'background'],
  ['card-foreground', 'card'],
  ['popover-foreground', 'popover'],
  ['primary-foreground', 'primary'],
  ['primary-foreground', 'primary-hover', 'button under the pointer'],
  ['primary-foreground', 'primary-active', 'pressed button'],
  ['primary', 'background', 'links'],
  ['secondary-foreground', 'secondary'],
  ['accent-foreground', 'accent'],
  ['muted-foreground', 'background'],
  ['muted-foreground', 'card'],
  ['muted-foreground', 'muted'],
  ['muted-foreground', 'sidebar'],
  ['muted-foreground', 'sidebar-accent'],
  ['destructive', 'background'],
  ['destructive', 'card'],
  ['destructive', 'destructive/10 over background', 'destructive badge and button, light'],
  ['destructive', 'destructive/20 over background', 'destructive badge and button, dark'],
  ['success', 'background'],
  ['success', 'card'],
  ['foreground', 'input/30 over background', 'text in a field, dark'],
  ['sidebar-foreground', 'sidebar'],
  ['sidebar-accent-foreground', 'sidebar-accent'],
  ['sidebar-primary-foreground', 'sidebar-primary'],
]

/** Control borders and focus indicators: WCAG 1.4.11, 3:1. */
const controlPairs: Pair[] = [
  ['input', 'background', 'field border'],
  ['input', 'card', 'field border on a card'],
  ['ring', 'background', 'focus ring'],
  ['ring', 'card', 'focus ring on a card'],
  ['ring', 'popover', 'focus ring in a dialog'],
  ['sidebar-ring', 'sidebar', 'focus ring in the side menu'],
  ['destructive', 'background', 'border of a field with an error'],
  ['primary', 'background', 'chart: the score line'],
  ['primary', 'card', 'chart'],
  ['severity-critical', 'background', 'chart'],
  ['severity-critical', 'card', 'chart'],
  ['severity-serious', 'background', 'chart'],
  ['severity-serious', 'card', 'chart'],
  ['severity-moderate', 'background', 'chart'],
  ['severity-moderate', 'card', 'chart'],
  ['severity-minor', 'background', 'chart'],
  ['severity-minor', 'card', 'chart'],
  ['change-new', 'background', 'chart'],
  ['change-new', 'card', 'chart'],
  ['change-reopened', 'background', 'chart'],
  ['change-reopened', 'card', 'chart'],
  ['change-fixed', 'background', 'chart'],
  ['change-fixed', 'card', 'chart'],
]

/** Decorative separators carry no information; listed for the record, not required. */
const decorativePairs: Pair[] = [
  ['border', 'background'],
  ['sidebar-border', 'sidebar'],
]

function resolve(theme: Record<string, Rgba>, name: string): Rgba {
  const layered = /^([\w-]+)\/(\d+) over ([\w-]+)$/.exec(name)
  if (layered) {
    const [, top, alpha, bottom] = layered
    return composite(withAlpha(theme[top!]!, Number(alpha) / 100), resolve(theme, bottom!))
  }

  const colour = theme[name]
  if (!colour) {
    throw new Error(`Unknown theme colour: ${name}`)
  }

  // Translucent colours are measured over the page background.
  return colour.a < 1 ? composite(colour, theme.background!) : colour
}

const themes = { light: readTheme(':root'), dark: readTheme('.dark') }

export function measure() {
  return Object.entries(themes).flatMap(([themeName, theme]) =>
    [
      ...textPairs.map((pair) => ({ pair, kind: 'text', minimum: 4.5 })),
      ...controlPairs.map((pair) => ({ pair, kind: 'control', minimum: 3 })),
      ...decorativePairs.map((pair) => ({ pair, kind: 'decorative', minimum: 0 })),
    ].map(({ pair: [foreground, background, note], kind, minimum }) => ({
      theme: themeName,
      kind,
      foreground,
      background,
      note,
      minimum,
      ratio: contrastRatio(resolve(theme, foreground), resolve(theme, background)),
    })),
  )
}

describe('theme contrast', () => {
  for (const row of measure()) {
    const label = `${row.theme}: ${row.foreground} on ${row.background} is ${row.ratio.toFixed(2)}:1`
    if (row.kind === 'decorative') {
      it.skip(`${label} (decorative)`, () => {})
      continue
    }

    it(`${label} (needs ${row.minimum}:1)`, () => {
      expect(row.ratio).toBeGreaterThanOrEqual(row.minimum)
    })
  }
})
