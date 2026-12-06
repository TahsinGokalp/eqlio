/**
 * The palette tool's arithmetic: reading a list of colours, the WCAG contrast of every pair, the nearest tone that
 * has enough contrast, and how the palette looks with colour-vision deficiencies. Everything runs in the browser;
 * nothing here talks to the server.
 */
import { contrastRatio, type Rgba } from '@/lib/contrast'
import { normalizeHex, rgbToOklch, toHex } from '@/lib/palette'

/** Most colours the tool compares; a matrix of more stops being readable. */
export const maxColors = 12

/** WCAG 2.2 level AA minimums: 1.4.3 for normal and large text, 1.4.11 for interface components and graphics. */
export const minimums = { normalText: 4.5, largeText: 3, ui: 3 } as const

export type ContrastUse = keyof typeof minimums

export const contrastUses: readonly ContrastUse[] = ['normalText', 'largeText', 'ui']

export interface PaletteColor {
  /** The CSS custom property or other name the colour was given, if any. */
  name: string | null
  /** Lower-case `#rrggbb`. */
  hex: string
}

export interface ParsedPalette {
  colors: PaletteColor[]
  /** Entries that hold no colour the tool can read, as typed. */
  invalid: string[]
  /** Some colour had transparency, which the tool leaves out. */
  alphaIgnored: boolean
  /** Colours past {@link maxColors}, left out. */
  dropped: number
}

/* ---- Reading colours ---- */

const tokenPattern = /#[0-9a-f]{3,8}\b|(?:rgba?|hsla?)\([^)]*\)/gi

interface Channel {
  hex: string
  alpha: number
}

const hexOf = (r: number, g: number, b: number) =>
  '#' + [r, g, b].map((c) => Math.round(Math.min(255, Math.max(0, c))).toString(16).padStart(2, '0')).join('')

function parseAlpha(text: string | undefined): number | null {
  if (text === undefined) return 1
  const value = text.endsWith('%') ? parseFloat(text) / 100 : parseFloat(text)
  return Number.isFinite(value) && value >= 0 && value <= 1 ? value : null
}

/** Splits the arguments of `rgb()` or `hsl()` in either the comma or the space syntax. */
function argumentsOf(token: string): string[] {
  const inner = token.slice(token.indexOf('(') + 1, -1).trim()
  return inner
    .replace('/', ' / ')
    .split(/[\s,]+/)
    .filter((part) => part.length > 0 && part !== '/')
}

function parseHexToken(token: string): Channel | null {
  const digits = token.slice(1).toLowerCase()
  if (![3, 4, 6, 8].includes(digits.length)) return null
  const full = digits.length <= 4 ? [...digits].map((c) => c + c).join('') : digits
  const alpha = full.length === 8 ? parseInt(full.slice(6, 8), 16) / 255 : 1
  return { hex: '#' + full.slice(0, 6), alpha }
}

function parseRgbToken(token: string): Channel | null {
  const parts = argumentsOf(token)
  if (parts.length < 3 || parts.length > 4) return null
  const channels = parts.slice(0, 3).map((part) => (part.endsWith('%') ? (parseFloat(part) / 100) * 255 : parseFloat(part)))
  if (channels.some((c) => !Number.isFinite(c) || c < 0 || c > 255)) return null
  const alpha = parseAlpha(parts[3])
  if (alpha === null) return null
  return { hex: hexOf(channels[0]!, channels[1]!, channels[2]!), alpha }
}

function parseHue(text: string): number | null {
  const value = parseFloat(text)
  if (!Number.isFinite(value)) return null
  if (text.endsWith('turn')) return value * 360
  if (text.endsWith('rad')) return (value * 180) / Math.PI
  if (text.endsWith('grad')) return value * 0.9
  return value
}

function parseHslToken(token: string): Channel | null {
  const parts = argumentsOf(token)
  if (parts.length < 3 || parts.length > 4) return null
  const hue = parseHue(parts[0]!)
  const saturation = parseFloat(parts[1]!) / 100
  const lightness = parseFloat(parts[2]!) / 100
  if (hue === null || !(saturation >= 0 && saturation <= 1) || !(lightness >= 0 && lightness <= 1)) return null
  const alpha = parseAlpha(parts[3])
  if (alpha === null) return null

  const h = (((hue % 360) + 360) % 360) / 30
  const a = saturation * Math.min(lightness, 1 - lightness)
  const f = (n: number) => {
    const k = (n + h) % 12
    return lightness - a * Math.max(-1, Math.min(k - 3, 9 - k, 1))
  }
  return { hex: hexOf(f(0) * 255, f(8) * 255, f(4) * 255), alpha }
}

/** Reads one colour value: `#rgb`, `#rrggbb` (with or without alpha), `rgb()`/`rgba()` or `hsl()`/`hsla()`. */
export function parseColorToken(token: string): Channel | null {
  const text = token.trim().toLowerCase()
  if (text.startsWith('#')) return parseHexToken(text)
  if (text.startsWith('rgb')) return parseRgbToken(text)
  if (text.startsWith('hsl')) return parseHslToken(text)
  return null
}

/**
 * Reads a list of colours: one or more per line, or CSS custom properties as pasted from a style sheet
 * (`--brand: #1d4ed8;`), whose names are kept. Selectors and braces around them are skipped.
 */
export function parsePalette(text: string): ParsedPalette {
  const colors: PaletteColor[] = []
  const invalid: string[] = []
  let alphaIgnored = false
  let dropped = 0

  const add = (color: PaletteColor) => {
    if (colors.some((existing) => existing.hex === color.hex)) return
    if (colors.length >= maxColors) {
      dropped++
      return
    }
    colors.push(color)
  }

  for (const raw of text.split(/[\n;]/)) {
    let entry = raw
    if (entry.includes('{')) entry = entry.slice(entry.lastIndexOf('{') + 1)
    entry = entry.replace(/}/g, '').replace(/\/\*.*?\*\//g, '').trim()
    if (!entry) continue

    const property = /^(--[\w-]+)\s*:\s*(.*)$/.exec(entry)
    const value = property ? property[2]! : entry
    const tokens = value.match(tokenPattern) ?? []
    const read = tokens.map(parseColorToken).filter((channel): channel is Channel => channel !== null)
    if (read.length === 0 || read.length < tokens.length) {
      invalid.push(entry)
      if (read.length === 0) continue
    }

    for (const channel of property ? read.slice(0, 1) : read) {
      if (channel.alpha < 1) alphaIgnored = true
      add({ name: property ? property[1]! : null, hex: channel.hex })
    }
  }

  return { colors, invalid, alphaIgnored, dropped }
}

/** The palette as the tool's text box shows it: one colour per line, named ones as custom properties. */
export function paletteText(colors: PaletteColor[]): string {
  return colors.map((color) => (color.name?.startsWith('--') ? `${color.name}: ${color.hex};` : color.hex)).join('\n')
}

/* ---- Contrast ---- */

function rgb(hex: string): Rgba {
  const value = normalizeHex(hex)
  if (!value) throw new Error(`Not a colour: ${hex}`)
  const channel = (index: number) => parseInt(value.slice(index, index + 2), 16) / 255
  return { r: channel(1), g: channel(3), b: channel(5), a: 1 }
}

export function contrast(foreground: string, background: string): number {
  return contrastRatio(rgb(foreground), rgb(background))
}

/** The ratio as shown: cut, not rounded, to two decimals, so a failing 4.499 never reads as 4.5. */
export function displayRatio(ratio: number): number {
  return Math.floor(ratio * 100) / 100
}

export interface PairResult {
  foreground: PaletteColor
  background: PaletteColor
  ratio: number
  passes: Record<ContrastUse, boolean>
  /** The nearest tone of the text colour that reaches the normal-text minimum on this background; null when it does already. */
  suggestion: { hex: string; ratio: number } | null
}

/**
 * The nearest tone of `foreground` with at least `target` contrast against `background`: the same hue and chroma
 * (as far as sRGB allows), the lightness moved as little as possible, either way.
 */
export function suggestTone(foreground: string, background: string, target: number = minimums.normalText): { hex: string; ratio: number } | null {
  if (contrast(foreground, background) >= target) return null
  const base = rgbToOklch(rgb(foreground))
  for (let step = 0.005; step <= 1; step += 0.005) {
    const candidates = [base.l - step, base.l + step]
      .filter((l) => l >= 0 && l <= 1)
      .map((l) => toHex(base, l))
      .map((hex) => ({ hex, ratio: contrast(hex, background) }))
      .filter((candidate) => candidate.ratio >= target)
    if (candidates.length > 0) {
      return candidates.sort((x, y) => y.ratio - x.ratio)[0]!
    }
  }
  const extremes = ['#000000', '#ffffff'].map((hex) => ({ hex, ratio: contrast(hex, background) })).sort((x, y) => y.ratio - x.ratio)
  return extremes[0]!.ratio >= target ? extremes[0]! : null
}

export function pairResult(foreground: PaletteColor, background: PaletteColor): PairResult {
  const ratio = contrast(foreground.hex, background.hex)
  const passes = {
    normalText: ratio >= minimums.normalText,
    largeText: ratio >= minimums.largeText,
    ui: ratio >= minimums.ui,
  }
  return {
    foreground,
    background,
    ratio,
    passes,
    suggestion: passes.normalText ? null : suggestTone(foreground.hex, background.hex),
  }
}

/* ---- Colour-vision deficiencies ---- */

export const simulations = ['protanopia', 'deuteranopia', 'tritanopia', 'achromatopsia'] as const
export type Simulation = (typeof simulations)[number]
export type View = 'normal' | Simulation

/**
 * Full-strength dichromacy in linear RGB, from Machado, Oliveira and Fernandes, "A Physiologically-based Model for
 * Simulation of Color Vision Deficiency" (2009).
 */
const machado: Record<Exclude<Simulation, 'achromatopsia'>, number[][]> = {
  protanopia: [
    [0.152286, 1.052583, -0.204868],
    [0.114503, 0.786281, 0.099216],
    [-0.003882, -0.048116, 1.051998],
  ],
  deuteranopia: [
    [0.367322, 0.860646, -0.227968],
    [0.280085, 0.672501, 0.047413],
    [-0.01182, 0.04294, 0.968881],
  ],
  tritanopia: [
    [1.255528, -0.076749, -0.178779],
    [-0.078411, 0.930809, 0.147602],
    [0.004733, 0.691367, 0.3039],
  ],
}

const toLinear = (c: number) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4)
const fromLinear = (c: number) => {
  const clamped = Math.min(1, Math.max(0, c))
  return clamped <= 0.0031308 ? 12.92 * clamped : 1.055 * clamped ** (1 / 2.4) - 0.055
}

/** How the colour looks to someone with the deficiency, as `#rrggbb`. */
export function simulate(hex: string, view: View): string {
  if (view === 'normal') return normalizeHex(hex)!
  const { r, g, b } = rgb(hex)
  const linear = [toLinear(r), toLinear(g), toLinear(b)]
  let out: number[]
  if (view === 'achromatopsia') {
    const y = 0.2126 * linear[0]! + 0.7152 * linear[1]! + 0.0722 * linear[2]!
    out = [y, y, y]
  } else {
    out = machado[view].map((row) => row[0]! * linear[0]! + row[1]! * linear[1]! + row[2]! * linear[2]!)
  }
  return hexOf(fromLinear(out[0]!) * 255, fromLinear(out[1]!) * 255, fromLinear(out[2]!) * 255)
}

/** Distance in OKLab (ΔE OK): about 0.02 is just noticeable side by side. */
export function colorDistance(first: string, second: string): number {
  const lab = (hex: string) => {
    const { l, c, h } = rgbToOklch(rgb(hex))
    const radians = (h * Math.PI) / 180
    return [l, c * Math.cos(radians), c * Math.sin(radians)]
  }
  const [a, b] = [lab(first), lab(second)]
  return Math.hypot(a[0]! - b[0]!, a[1]! - b[1]!, a[2]! - b[2]!)
}

/** Below this distance two colours are hard to tell apart, especially in small areas such as lines or text. */
export const confusionDistance = 0.06

/** The pairs of the palette that are hard to tell apart in this view. */
export function confusablePairs(colors: PaletteColor[], view: View): [PaletteColor, PaletteColor][] {
  const pairs: [PaletteColor, PaletteColor][] = []
  for (let i = 0; i < colors.length; i++) {
    for (let j = i + 1; j < colors.length; j++) {
      if (colorDistance(simulate(colors[i]!.hex, view), simulate(colors[j]!.hex, view)) < confusionDistance) {
        pairs.push([colors[i]!, colors[j]!])
      }
    }
  }
  return pairs
}

/* ---- Sharing and export ---- */

/** The palette in the address: one `c` value per colour, `name:rrggbb` or `rrggbb`. */
export function encodePalette(colors: PaletteColor[]): string[] {
  return colors.map((color) => (color.name ? `${color.name}:${color.hex.slice(1)}` : color.hex.slice(1)))
}

export function decodePalette(values: (string | null)[]): PaletteColor[] {
  const colors: PaletteColor[] = []
  for (const value of values) {
    if (!value) continue
    const at = value.lastIndexOf(':')
    const name = at > 0 ? value.slice(0, at).slice(0, 64) : null
    const hex = normalizeHex('#' + (at >= 0 ? value.slice(at + 1) : value))
    if (hex && !colors.some((color) => color.hex === hex) && colors.length < maxColors) {
      colors.push({ name, hex })
    }
  }
  return colors
}

function propertyName(color: PaletteColor, index: number): string {
  if (color.name?.startsWith('--')) return color.name
  return `--color-${index + 1}`
}

export function exportCss(colors: PaletteColor[]): string {
  return `:root {\n${colors.map((color, index) => `  ${propertyName(color, index)}: ${color.hex};`).join('\n')}\n}\n`
}

export function exportJson(colors: PaletteColor[]): string {
  const pairs = colors.flatMap((foreground) =>
    colors
      .filter((background) => background !== foreground)
      .map((background) => {
        const result = pairResult(foreground, background)
        return {
          foreground: foreground.hex,
          background: background.hex,
          ratio: displayRatio(result.ratio),
          normalText: result.passes.normalText,
          largeText: result.passes.largeText,
          ui: result.passes.ui,
        }
      }),
  )
  return JSON.stringify({ colors: colors.map((color) => ({ name: color.name, value: color.hex })), pairs }, null, 2) + '\n'
}

/** A link that downloads the text as a file without any request: a `data:` address. */
export function dataUrl(text: string, type: string): string {
  return `data:${type};charset=utf-8,${encodeURIComponent(text)}`
}
