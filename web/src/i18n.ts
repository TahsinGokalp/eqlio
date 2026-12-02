import { createI18n } from 'vue-i18n'
import de from './locales/de.json'
import en from './locales/en.json'
import tr from './locales/tr.json'

export const locales = [
  { code: 'en', name: 'English' },
  { code: 'tr', name: 'Türkçe' },
  { code: 'de', name: 'Deutsch' },
] as const

export type LocaleCode = (typeof locales)[number]['code']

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
  messages: { en, tr, de },
})

export function setLocale(code: LocaleCode) {
  i18n.global.locale.value = code
  localStorage.setItem(storageKey, code)
  document.documentElement.lang = code
}

document.documentElement.lang = i18n.global.locale.value
