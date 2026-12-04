// Eqlio's own keyboard rules, which the scanner runs by pressing Tab through each page (docs/keyboard-checks.md).
// The same file gives the scanner their severity and criteria, so the interface and the scans agree.
import keyboard from './locales/keyboard.json'
import type { RuleTexts } from './ruleText'

interface KeyboardRule {
  impact: string
  tags: string[]
  help: Record<string, string>
  description: Record<string, string>
}

const rules = keyboard.rules as Record<string, KeyboardRule>

/** The ids of the keyboard rules, such as `keyboard-trap`. */
export const keyboardRuleIds = Object.keys(rules)

/** The rules' tags, in the rule engine's style (`wcag2a`, `wcag212`). */
export function keyboardRuleTags(ruleId: string): string[] {
  return rules[ruleId]?.tags ?? []
}

/** The rules' names and descriptions in a language, in the shape of the rule engine's texts. */
export function keyboardRuleTexts(language: string): RuleTexts {
  return Object.fromEntries(
    Object.entries(rules).map(([id, rule]) => [id, { help: rule.help[language], description: rule.description[language] }]),
  )
}
