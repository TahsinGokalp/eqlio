// Visitor preferences and their storage. They are kept only in the visitor's own browser
// (localStorage); nothing is sent anywhere.

import type { Feature } from './config'

export const LANGS = ['en', 'tr', 'de', 'fr', 'es', 'it', 'nl', 'pt', 'pl'] as const
export type Lang = (typeof LANGS)[number]

export const COLOR_MODES = ['default', 'contrast', 'dark', 'grayscale'] as const
export type ColorMode = (typeof COLOR_MODES)[number]

/** Text size steps, as a factor of the size the site sets. */
export const TEXT_SIZES = [1, 1.2, 1.4, 1.6, 1.8, 2]

/** Spacing steps: index 0 leaves the site's own value. */
export const LETTER_SPACING = ['', '0.06em', '0.12em', '0.2em']
export const WORD_SPACING = ['', '0.08em', '0.16em', '0.32em']
export const LINE_HEIGHT = ['', '1.5', '1.8', '2.2']

/** Read-aloud speeds, as a factor of the voice's normal speed. */
export const RATES = [0.5, 0.75, 1, 1.25, 1.5, 2]

export interface Prefs {
  /** Index into TEXT_SIZES. */
  text: number
  /** Indexes into LETTER_SPACING, WORD_SPACING and LINE_HEIGHT. */
  letter: number
  word: number
  line: number
  font: boolean
  color: ColorMode
  links: boolean
  motion: boolean
  guide: boolean
  /** Index into RATES. */
  rate: number
  /** The toolbar's language when the visitor picked one; empty follows the page. */
  lang: Lang | ''
}

export const DEFAULTS: Readonly<Prefs> = {
  text: 0,
  letter: 0,
  word: 0,
  line: 0,
  font: false,
  color: 'default',
  links: false,
  motion: false,
  guide: false,
  rate: 2,
  lang: '',
}

export const STORAGE_KEY = 'eqlio-toolbar'

function step(value: unknown, count: number, fallback = 0): number {
  return typeof value === 'number' && Number.isInteger(value) && value >= 0 && value < count ? value : fallback
}

/** Turns stored data of any shape into valid preferences; unknown or broken values fall back to the defaults. */
export function sanitize(data: unknown): Prefs {
  const d = (data && typeof data === 'object' ? data : {}) as Record<string, unknown>
  return {
    text: step(d.text, TEXT_SIZES.length),
    letter: step(d.letter, LETTER_SPACING.length),
    word: step(d.word, WORD_SPACING.length),
    line: step(d.line, LINE_HEIGHT.length),
    font: d.font === true,
    color: COLOR_MODES.includes(d.color as ColorMode) ? (d.color as ColorMode) : 'default',
    links: d.links === true,
    motion: d.motion === true,
    guide: d.guide === true,
    rate: step(d.rate, RATES.length, DEFAULTS.rate),
    lang: LANGS.includes(d.lang as Lang) ? (d.lang as Lang) : '',
  }
}

export function load(): Prefs {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    return sanitize(raw ? JSON.parse(raw) : null)
  } catch {
    // Storage can be switched off or full; the toolbar then works for this page only.
    return { ...DEFAULTS }
  }
}

export function save(prefs: Prefs): void {
  try {
    if (isDefault(prefs)) {
      localStorage.removeItem(STORAGE_KEY)
    } else {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(prefs))
    }
  } catch {
    // See load().
  }
}

/** Puts the settings the site left out of the panel back to their defaults, so none stays on unseen. */
export function restrict(prefs: Prefs, features: ReadonlySet<Feature>): Prefs {
  const off = (feature: Feature) => !features.has(feature)
  return {
    ...prefs,
    text: off('text') ? DEFAULTS.text : prefs.text,
    letter: off('spacing') ? DEFAULTS.letter : prefs.letter,
    word: off('spacing') ? DEFAULTS.word : prefs.word,
    line: off('spacing') ? DEFAULTS.line : prefs.line,
    font: off('font') ? DEFAULTS.font : prefs.font,
    color: off('colors') ? DEFAULTS.color : prefs.color,
    links: off('links') ? DEFAULTS.links : prefs.links,
    motion: off('motion') ? DEFAULTS.motion : prefs.motion,
    guide: off('guide') ? DEFAULTS.guide : prefs.guide,
  }
}

export function isDefault(prefs: Prefs): boolean {
  return (Object.keys(DEFAULTS) as (keyof Prefs)[]).every((key) => prefs[key] === DEFAULTS[key])
}

/** The language to show: the visitor's choice, else the page's lang attribute, else English. */
export function pickLang(prefs: Prefs, pageLang: string | null | undefined, override?: string | null): Lang {
  if (prefs.lang) return prefs.lang
  for (const candidate of [override, pageLang]) {
    const primary = (candidate ?? '').trim().toLowerCase().split('-')[0]
    if (LANGS.includes(primary as Lang)) return primary as Lang
  }
  return 'en'
}
