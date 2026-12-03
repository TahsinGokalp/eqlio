import { createI18n } from 'vue-i18n'

export const locales = [
  { code: 'en', name: 'English' },
  { code: 'tr', name: 'Türkçe' },
  { code: 'de', name: 'Deutsch' },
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

export const i18n = createI18n({
  legacy: false,
  locale: initialLocale(),
  fallbackLocale: 'en',
  messages: collectMessages(),
})

export function setLocale(code: LocaleCode) {
  i18n.global.locale.value = code
  localStorage.setItem(storageKey, code)
  document.documentElement.lang = code
}

document.documentElement.lang = i18n.global.locale.value
