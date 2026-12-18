// What the site sets on the script tag: where the button sits, its colour, the fallback language
// and which settings the panel offers. Every value is checked; anything invalid is ignored.

/** The settings a site can leave out of the panel. The language choice and reset are always there. */
export const FEATURES = ['text', 'spacing', 'font', 'colors', 'links', 'motion', 'guide', 'read'] as const
export type Feature = (typeof FEATURES)[number]

export const DEFAULT_COLOR = '#1d4ed8'

/** White text on the colour, and the colour as text on white, need this ratio (WCAG 1.4.3). */
export const MIN_CONTRAST = 4.5

export interface Config {
  position: 'left' | 'right'
  lang: string | null
  /** The accent colour, already checked against white. */
  color: string
  /** The darker colour for hover. */
  hover: string
  features: ReadonlySet<Feature>
  /** The address of the list of sign-language videos (data-sign-language), or null. */
  signLanguage: string | null
  /** False with data-toolbar="off": only the sign-language players on the page are shown. */
  toolbar: boolean
}

function channels(hex: string): [number, number, number] {
  return [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16)) as [number, number, number]
}

function luminance(hex: string): number {
  const [r, g, b] = channels(hex).map((value) => {
    const c = value / 255
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
  })
  return 0.2126 * r + 0.7152 * g + 0.0722 * b
}

/** The WCAG contrast ratio of two #rrggbb colours. */
export function contrast(a: string, b: string): number {
  const [light, dark] = [luminance(a), luminance(b)].sort((x, y) => y - x)
  return (light + 0.05) / (dark + 0.05)
}

/** Reads #rgb or #rrggbb in any case; null for anything else. */
export function parseColor(value: string | null | undefined): string | null {
  const text = (value ?? '').trim().toLowerCase()
  if (/^#[0-9a-f]{6}$/.test(text)) return text
  if (/^#[0-9a-f]{3}$/.test(text)) return '#' + [...text.slice(1)].map((c) => c + c).join('')
  return null
}

/** The colour mixed with black: darker, so its contrast with white only grows. */
export function darken(hex: string, amount = 0.18): string {
  return '#' + channels(hex).map((c) => Math.round(c * (1 - amount)).toString(16).padStart(2, '0')).join('')
}

/**
 * The accent colour to use. A colour that does not reach MIN_CONTRAST against white would make the
 * buttons hard to read, so the default colour is used instead.
 */
export function accent(value: string | null | undefined): string {
  const color = parseColor(value)
  return color && contrast(color, '#ffffff') >= MIN_CONTRAST ? color : DEFAULT_COLOR
}

/** A space or comma separated list of features; every feature when the attribute is missing or names none. */
export function parseFeatures(value: string | null | undefined): Set<Feature> {
  const named = (value ?? '')
    .toLowerCase()
    .split(/[\s,]+/)
    .filter((name): name is Feature => (FEATURES as readonly string[]).includes(name))
  return new Set(named.length > 0 ? named : FEATURES)
}

export function readConfig(data: DOMStringMap | undefined): Config {
  const color = accent(data?.color)
  return {
    position: data?.position === 'left' ? 'left' : 'right',
    lang: data?.lang ?? null,
    color,
    hover: darken(color),
    features: parseFeatures(data?.features),
    signLanguage: data?.signLanguage?.trim() || null,
    toolbar: data?.toolbar !== 'off',
  }
}
