import { useI18n } from 'vue-i18n'

export function formatLocale(language: string): string {
  return language === 'pt' ? 'pt-PT' : language
}

/** Keep the application's two-letter language codes and select the regional format separately. */
export function useLocaleFormats() {
  const i18n = useI18n()
  return {
    ...i18n,
    d: (value: Date, options?: Intl.DateTimeFormatOptions) =>
      i18n.d(value, { ...options, locale: formatLocale(i18n.locale.value) }),
    n: (value: number, options?: Intl.NumberFormatOptions) =>
      i18n.n(value, { ...options, locale: formatLocale(i18n.locale.value) }),
  }
}
