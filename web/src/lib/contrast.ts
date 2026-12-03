/**
 * Colour contrast helpers used by the theme tests. Colours are parsed from the
 * `oklch(L C H / A)` values in the theme, converted to sRGB and compared with
 * the WCAG relative luminance formula.
 */

export interface Rgba {
  r: number
  g: number
  b: number
  a: number
}

export function parseOklch(value: string): Rgba {
  const match = /^oklch\(\s*([\d.]+%?)\s+([\d.]+)\s+([\d.]+)\s*(?:\/\s*([\d.]+%?))?\s*\)$/.exec(value.trim())
  if (!match) {
    throw new Error(`Not an oklch colour: ${value}`)
  }

  const [, lText, cText, hText, aText] = match
  const l = lText!.endsWith('%') ? parseFloat(lText!) / 100 : parseFloat(lText!)
  const c = parseFloat(cText!)
  const h = (parseFloat(hText!) * Math.PI) / 180
  const alpha = aText === undefined ? 1 : aText.endsWith('%') ? parseFloat(aText) / 100 : parseFloat(aText)

  const a = c * Math.cos(h)
  const b = c * Math.sin(h)

  const l_ = l + 0.3963377774 * a + 0.2158037573 * b
  const m_ = l - 0.1055613458 * a - 0.0638541728 * b
  const s_ = l - 0.0894841775 * a - 1.291485548 * b

  const lc = l_ ** 3
  const mc = m_ ** 3
  const sc = s_ ** 3

  const linear = [
    4.0767416621 * lc - 3.3077115913 * mc + 0.2309699292 * sc,
    -1.2684380046 * lc + 2.6097574011 * mc - 0.3413193965 * sc,
    -0.0041960863 * lc - 0.7034186147 * mc + 1.707614701 * sc,
  ].map((channel) => Math.min(1, Math.max(0, channel)))

  const encode = (channel: number) =>
    channel <= 0.0031308 ? 12.92 * channel : 1.055 * channel ** (1 / 2.4) - 0.055

  return { r: encode(linear[0]!), g: encode(linear[1]!), b: encode(linear[2]!), a: alpha }
}

/** Paints `top` (which may be translucent) over an opaque `bottom`. */
export function composite(top: Rgba, bottom: Rgba): Rgba {
  return {
    r: top.r * top.a + bottom.r * (1 - top.a),
    g: top.g * top.a + bottom.g * (1 - top.a),
    b: top.b * top.a + bottom.b * (1 - top.a),
    a: 1,
  }
}

export function withAlpha(colour: Rgba, alpha: number): Rgba {
  return { ...colour, a: colour.a * alpha }
}

function luminance({ r, g, b }: Rgba): number {
  const linear = (channel: number) => (channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4)
  return 0.2126 * linear(r) + 0.7152 * linear(g) + 0.0722 * linear(b)
}

export function contrastRatio(foreground: Rgba, background: Rgba): number {
  const front = composite(foreground, background)
  const [light, dark] = [luminance(front), luminance(background)].sort((x, y) => y - x)
  return (light! + 0.05) / (dark! + 0.05)
}

/** Reads `#rgb` or `#rrggbb`; null for anything else. */
export function parseHex(value: string): Rgba | null {
  let text = value.trim().toLowerCase()
  if (/^#[0-9a-f]{3}$/.test(text)) {
    text = '#' + [...text.slice(1)].map((c) => c + c).join('')
  }
  if (!/^#[0-9a-f]{6}$/.test(text)) {
    return null
  }
  const channel = (index: number) => parseInt(text.slice(index, index + 2), 16) / 255
  return { r: channel(1), g: channel(3), b: channel(5), a: 1 }
}
