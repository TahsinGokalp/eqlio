import { shallowReactive, watchEffect } from 'vue'
import { useI18n } from 'vue-i18n'

/**
 * Rule names and descriptions in the interface language. Scans store the rule engine's English texts; the
 * translations are looked up by rule id when they are shown, so a scan reads the same in every language and a
 * new translation applies to old scans too. A text without a translation is shown in English, marked as such.
 */
export interface RuleText {
  help: string
  description: string
}

export type RuleTexts = Readonly<Record<string, Partial<RuleText>>>

/** A text to show and, when it is not in the interface language, the language it is in. */
export interface ShownText {
  text: string
  lang: string | undefined
}

const loaders: Record<string, () => Promise<RuleTexts>> = {
  de: () => import('./texts/de').then((module) => module.default),
  es: () => import('./texts/es').then((module) => module.default),
  fr: () => import('./texts/fr').then((module) => module.default),
  it: () => import('./texts/it').then((module) => module.default),
  nl: () => import('./texts/nl').then((module) => module.default),
  pl: () => import('./texts/pl').then((module) => module.default),
  pt: () => import('./texts/pt').then((module) => module.default),
  tr: () => import('./texts/tr').then((module) => module.default),
}

/** The languages that have rule texts, apart from English. */
export const ruleTextLanguages = Object.keys(loaders)

const loaded = shallowReactive(new Map<string, RuleTexts>())
const loading = new Map<string, Promise<void>>()

/** Loads the rule texts of a language once. English needs none; a language without texts is a no-op. */
export function loadRuleTexts(language: string): Promise<void> {
  const load = loaders[language]
  if (!load || loaded.has(language)) {
    return Promise.resolve()
  }

  let promise = loading.get(language)
  if (!promise) {
    promise = load()
      .then((texts) => {
        loaded.set(language, texts)
      })
      .catch(() => {
        // The English texts stay in place; the next page load tries again.
        loading.delete(language)
      })
    loading.set(language, promise)
  }
  return promise
}

/** Combines rule texts, later sources replacing earlier ones field by field. */
export function mergeRuleTexts(...sources: RuleTexts[]): RuleTexts {
  const merged: Record<string, Partial<RuleText>> = {}
  for (const source of sources) {
    for (const [ruleId, text] of Object.entries(source)) {
      merged[ruleId] = { ...merged[ruleId], ...text }
    }
  }
  return merged
}

/** The text of one field of a rule in the language, or the English one when there is no translation (yet). */
export function ruleTextIn(language: string, ruleId: string, field: keyof RuleText, english: string): ShownText {
  if (language === 'en') {
    return { text: english, lang: undefined }
  }

  const translated = loaded.get(language)?.[ruleId]?.[field]
  return translated ? { text: translated, lang: undefined } : { text: english, lang: 'en' }
}

/** Rule texts in the interface language; loads them when the language changes. */
export function useRuleText() {
  const { locale } = useI18n()
  watchEffect(() => {
    void loadRuleTexts(locale.value)
  })

  return {
    /** The rule's short name, such as "Images must have alternative text". */
    ruleHelp: (rule: { ruleId: string; help: string }): ShownText => ruleTextIn(locale.value, rule.ruleId, 'help', rule.help),
    /** What the rule checks. */
    ruleDescription: (rule: { ruleId: string; description: string | null }): ShownText | null =>
      rule.description ? ruleTextIn(locale.value, rule.ruleId, 'description', rule.description) : null,
  }
}
