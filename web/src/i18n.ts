import { createI18n } from 'vue-i18n'

export const locales = [
  { code: 'en', name: 'English' },
  { code: 'tr', name: 'Türkçe' },
  { code: 'de', name: 'Deutsch' },
  { code: 'fr', name: 'Français' },
  { code: 'es', name: 'Español' },
] as const

export type LocaleCode = (typeof locales)[number]['code']

type Messages = Record<string, unknown>

/**
 * Messages are split by area: `locales/<language>/<area>.json`. Each file becomes
 * the top-level key named after it, so `locales/en/auth.json` holds `auth.*`.
 */
const files = import.meta.glob<Messages>('./locales/*/*.json', { eager: true, import: 'default' })

export function collectMessages(source: Record<string, Messages> = files): Record<string, Record<string, Messages>> {
  const messages: Record<string, Record<string, Messages>> = {}

  for (const [path, content] of Object.entries(source)) {
    const match = /\/locales\/([\w-]+)\/([\w-]+)\.json$/.exec(path)
    if (!match) {
      continue
    }

    const [, language, area] = match
    messages[language!] ??= {}
    messages[language!]![area!] = content
  }

  return messages
}

const storageKey = 'eqlio.locale'

function initialLocale(): LocaleCode {
  const saved = localStorage.getItem(storageKey)
  const preferred = saved ?? navigator.language.slice(0, 2)

  return locales.find((locale) => locale.code === preferred)?.code ?? 'en'
}

/**
 * Plural forms. A message lists its forms separated by `|`: two forms are "one | other", three are
 * "zero | one | other". English, Turkish and German use the default rule (1 is singular, 0 is plural); in French
 * 0 and 1 are both singular ("0 problème", "1 problème", "2 problèmes").
 */
export function frenchPlural(choice: number, choicesLength: number): number {
  const count = Math.abs(choice)
  if (choicesLength === 3) {
    return count === 0 ? 0 : count === 1 ? 1 : 2
  }
  return count < 2 ? 0 : 1
}

export const i18n = createI18n({
  legacy: false,
  locale: initialLocale(),
  fallbackLocale: 'en',
  messages: collectMessages(),
  pluralRules: { fr: frenchPlural },
})

export function setLocale(code: LocaleCode) {
  i18n.global.locale.value = code
  localStorage.setItem(storageKey, code)
  document.documentElement.lang = code
}

document.documentElement.lang = i18n.global.locale.value
