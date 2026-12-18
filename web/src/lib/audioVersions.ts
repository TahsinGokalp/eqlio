import { locales } from '@/i18n'

/** The languages offered first for an audio version: the interface's. Any other BCP 47 tag can be entered. */
export const audioLanguages: string[] = locales.map((l) => l.code)

/** Whether the text is a BCP 47 language tag of the usual shape (`tr`, `de-CH`, `sr-Latn`). */
export function isLanguageTag(text: string): boolean {
  return /^[a-z]{2,3}([-_][a-z0-9]{2,8}){0,3}$/i.test(text.trim())
}

/** A language tag's name in the interface's language ("Deutsch (Schweiz)" for `de-CH` in German), or the tag itself. */
export function audioLanguageName(tag: string, interfaceLanguage: string): string {
  try {
    const name = new Intl.DisplayNames([interfaceLanguage], { type: 'language' }).of(tag)
    return name && name !== tag ? name : tag
  } catch {
    return tag
  }
}
