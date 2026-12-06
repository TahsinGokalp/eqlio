/**
 * The panel's theme colour. One colour (a ready palette's or the administrator's own) becomes the primary colour of
 * the light theme as it is; the dark theme gets a lighter tone of the same hue, and hover and pressed states get
 * darker or lighter tones, so every derived colour keeps at least the contrast of the one it comes from.
 *
 * The surfaces the colour sits on are the neutral greys of `style.css`. A neutral `oklch(L 0 0)` has the relative
 * luminance L³, so the requirements below are exact and the API checks a custom colour the same way.
 */
import { contrastRatio, parseHex, parseOklch, type Rgba } from '@/lib/contrast'

/** Text and links in the theme colour, and text on it (WCAG 1.4.3). */
export const textContrast = 4.5

/** Focus rings and selected controls (WCAG 1.4.11). */
export const controlContrast = 3

/** Derived tones aim a little above the minimum, so rounding in a browser cannot push them under it. */
const derivedMargin = 0.1

/**
 * Lightness of the neutral surfaces in `style.css`. The theme colour is used as text on all of them and as the
 * background of `primaryForeground`.
 */
export const surfaces = {
  light: { background: 1, card: 1, popover: 1, sidebar: 0.985, muted: 0.96, accent: 0.96, primaryForeground: 0.985, sidebarAccent: 0.93 },
  dark: { background: 0.145, card: 0.205, popover: 0.205, sidebar: 0.205, muted: 0.269, accent: 0.269, primaryForeground: 0.205, sidebarAccent: 0.3 },
} as const

type Mode = keyof typeof surfaces
type Surface = keyof (typeof surfaces)['light']

/** Surfaces that only need the control contrast: a focus ring on the highlighted side menu item. */
const controlOnlySurfaces: Surface[] = ['sidebarAccent']

export const paletteIds = ['indigo', 'blue', 'teal', 'green', 'violet', 'magenta', 'orange', 'graphite'] as const
export type PaletteId = (typeof paletteIds)[number]

export const defaultPalette: PaletteId = 'indigo'

/** Each palette's colour in the light theme; the tests check every palette in both themes. */
export const paletteColors: Record<PaletteId, string> = {
  indigo: '#3b3fd8',
  blue: '#1d4ed8',
  teal: '#0f766e',
  green: '#166534',
  violet: '#6d28d9',
  magenta: '#be185d',
  orange: '#c2410c',
  graphite: '#262626',
}

export interface ThemeTokens {
  primary: string
  primaryHover: string
  primaryActive: string
  primaryForeground: string
  ring: string
}

export interface DerivedTheme {
  light: ThemeTokens
  dark: ThemeTokens
}

/* ---- OKLCH ---- */

export interface Oklch {
  l: number
  c: number
  h: number
}

function toLinear(channel: number) {
  return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4
}

export function rgbToOklch({ r, g, b }: Rgba): Oklch {
  const [lr, lg, lb] = [toLinear(r), toLinear(g), toLinear(b)]
  const l_ = Math.cbrt(0.4122214708 * lr + 0.5363325363 * lg + 0.0514459929 * lb)
  const m_ = Math.cbrt(0.2119034982 * lr + 0.6806995451 * lg + 0.1073969566 * lb)
  const s_ = Math.cbrt(0.0883024619 * lr + 0.2817188376 * lg + 0.6299787005 * lb)
  const l = 0.2104542553 * l_ + 0.793617785 * m_ - 0.0040720468 * s_
  const a = 1.9779984951 * l_ - 2.428592205 * m_ + 0.4505937099 * s_
  const bb = 0.0259040371 * l_ + 0.7827717662 * m_ - 0.808675766 * s_
  const c = Math.hypot(a, bb)
  const h = ((Math.atan2(bb, a) * 180) / Math.PI + 360) % 360
  return { l, c: c < 1e-4 ? 0 : c, h: c < 1e-4 ? 0 : h }
}

function format({ l, c, h }: Oklch): string {
  const round = (value: number, digits: number) => Number(value.toFixed(digits))
  return `oklch(${round(l, 4)} ${round(c, 4)} ${round(h, 2)})`
}

/** Whether the colour fits in sRGB without clipping. */
function inGamut({ l, c, h }: Oklch): boolean {
  const radians = (h * Math.PI) / 180
  const a = c * Math.cos(radians)
  const b = c * Math.sin(radians)
  const lc = (l + 0.3963377774 * a + 0.2158037573 * b) ** 3
  const mc = (l - 0.1055613458 * a - 0.0638541728 * b) ** 3
  const sc = (l - 0.0894841775 * a - 1.291485548 * b) ** 3
  const linear = [
    4.0767416621 * lc - 3.3077115913 * mc + 0.2309699292 * sc,
    -1.2684380046 * lc + 2.6097574011 * mc - 0.3413193965 * sc,
    -0.0041960863 * lc - 0.7034186147 * mc + 1.707614701 * sc,
  ]
  return linear.every((channel) => channel >= -1e-4 && channel <= 1 + 1e-4)
}

/** The colour at lightness `l`, with its chroma lowered until it fits in sRGB, as a CSS value. */
function tone(base: Oklch, l: number): string {
  const lightness = Math.min(0.99, Math.max(0, l))
  let c = base.c
  while (c > 0 && !inGamut({ l: lightness, c, h: base.h })) {
    c = Math.max(0, c - 0.002)
  }
  return format({ l: lightness, c, h: base.h })
}

/* ---- Contrast ---- */

/** Reads `#rrggbb`, `#rgb` or `oklch(...)`. */
export function parseColor(value: string): Rgba {
  const colour = value.trim().startsWith('#') ? parseHex(value) : parseOklch(value)
  if (!colour) {
    throw new Error(`Not a colour: ${value}`)
  }
  return colour
}

const grey = (l: number): Rgba => parseOklch(`oklch(${l} 0 0)`)

/** The lowest contrast of the colour against the surfaces it is used as text on in this theme. */
export function lowestTextContrast(colour: string, mode: Mode): number {
  const rgb = parseColor(colour)
  return Math.min(
    ...Object.entries(surfaces[mode])
      .filter(([name]) => !controlOnlySurfaces.includes(name as Surface))
      .map(([, l]) => contrastRatio(rgb, grey(l))),
  )
}

/** Every pair to check for one theme: what is measured, against what, and the minimum. */
export function contrastPairs(tokens: ThemeTokens, mode: Mode) {
  const pairs: { foreground: string; background: string; label: string; minimum: number }[] = []
  for (const [name, l] of Object.entries(surfaces[mode]) as [Surface, number][]) {
    const surface = `oklch(${l} 0 0)`
    if (name === 'primaryForeground') {
      continue
    }
    if (!controlOnlySurfaces.includes(name)) {
      pairs.push({ foreground: tokens.primary, background: surface, label: `primary on ${name}`, minimum: textContrast })
    }
    pairs.push({ foreground: tokens.ring, background: surface, label: `ring on ${name}`, minimum: controlContrast })
  }
  for (const state of ['primary', 'primaryHover', 'primaryActive'] as const) {
    pairs.push({ foreground: tokens.primaryForeground, background: tokens[state], label: `text on ${state}`, minimum: textContrast })
  }
  return pairs.map((pair) => ({ ...pair, ratio: contrastRatio(parseColor(pair.foreground), parseColor(pair.background)) }))
}

/* ---- Derivation ---- */

/** The lower-case `#rrggbb` form, or null when the text is not a colour. */
export function normalizeHex(value: string): string | null {
  const colour = parseHex(value)
  if (!colour) {
    return null
  }
  const hex = (channel: number) => Math.round(channel * 255).toString(16).padStart(2, '0')
  return `#${hex(colour.r)}${hex(colour.g)}${hex(colour.b)}`
}

/** Whether the colour can be the light theme's primary colour as it is. */
export function isUsableColor(hex: string): boolean {
  return lowestTextContrast(hex, 'light') >= textContrast
}

/** Hex of an OKLCH colour, rounded to 8 bits per channel. */
export function toHex(base: Oklch, l: number): string {
  const rgb = parseOklch(tone(base, l))
  const hex = (channel: number) => Math.round(Math.min(1, Math.max(0, channel)) * 255).toString(16).padStart(2, '0')
  return `#${hex(rgb.r)}${hex(rgb.g)}${hex(rgb.b)}`
}

/**
 * The nearest usable tone of a colour that is too light: the same hue and chroma, as light as the contrast allows.
 * Null when the colour is usable already or is not a colour.
 */
export function suggestColor(value: string): string | null {
  const hex = normalizeHex(value)
  if (!hex || isUsableColor(hex)) {
    return null
  }

  const base = rgbToOklch(parseHex(hex)!)
  let low = 0
  let high = base.l
  for (let step = 0; step < 30; step++) {
    const middle = (low + high) / 2
    if (isUsableColor(toHex(base, middle))) {
      low = middle
    } else {
      high = middle
    }
  }

  // Rounding to 8 bits can land just under the line; step down until the hex passes.
  let l = low
  let candidate = toHex(base, l)
  while (!isUsableColor(candidate) && l > 0) {
    l -= 0.002
    candidate = toHex(base, l)
  }
  return candidate
}

/** The lightest dark-theme tone (from `start` upward) whose contrast reaches the target everywhere. */
function darkTone(base: Oklch): string {
  const target = textContrast + derivedMargin
  for (let l = Math.max(0.6, base.l); l <= 0.99; l += 0.005) {
    const value = tone(base, l)
    if (lowestTextContrast(value, 'dark') >= target) {
      return value
    }
  }
  return tone({ ...base, c: 0 }, 0.95)
}

/**
 * The theme tokens for a light-theme colour. The colour must be usable ({@link isUsableColor}); the derived tones
 * keep its contrast: darker in the light theme, lighter in the dark one.
 */
export function deriveTheme(hex: string): DerivedTheme {
  const base = rgbToOklch(parseColor(hex))
  // The dark theme does not need the colour's full chroma; a calmer tone reads better on dark grey.
  const darkBase = { ...base, c: Math.min(base.c, 0.16) }
  const dark = rgbToOklch(parseColor(darkTone(darkBase)))

  return {
    light: {
      primary: hex,
      primaryHover: tone(base, base.l - 0.06),
      primaryActive: tone(base, base.l - 0.12),
      primaryForeground: `oklch(${surfaces.light.primaryForeground} 0 0)`,
      ring: hex,
    },
    dark: {
      primary: format(dark),
      primaryHover: tone(dark, dark.l + 0.05),
      primaryActive: tone(dark, dark.l + 0.1),
      primaryForeground: `oklch(${surfaces.dark.primaryForeground} 0 0)`,
      ring: format(dark),
    },
  }
}

/** The CSS that applies a theme: the tokens of `style.css`, set on the root in both themes. */
export function themeCss(theme: DerivedTheme): string {
  const block = (tokens: ThemeTokens) =>
    [
      `--primary: ${tokens.primary};`,
      `--primary-hover: ${tokens.primaryHover};`,
      `--primary-active: ${tokens.primaryActive};`,
      `--primary-foreground: ${tokens.primaryForeground};`,
      `--ring: ${tokens.ring};`,
      `--sidebar-primary: ${tokens.primary};`,
      `--sidebar-primary-foreground: ${tokens.primaryForeground};`,
      `--sidebar-ring: ${tokens.ring};`,
    ].join(' ')
  // Doubled selectors outrank the defaults in style.css whatever order the style sheets load in.
  return `:root:root { ${block(theme.light)} }\n:root:root.dark { ${block(theme.dark)} }`
}
