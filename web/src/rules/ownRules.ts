// Eqlio's own rules, which the scanner runs itself: the keyboard rules, by pressing Tab through each page
// (docs/keyboard-checks.md), the layout rules, by narrowing, zooming and re-spacing it (docs/layout-checks.md), and
// the mode rules, with reduced motion or forced colours emulated (docs/display-modes.md).
// The same files give the scanner their severity and criteria, so the interface and the scans agree.
import keyboard from './locales/keyboard.json'
import layout from './locales/layout.json'
import modes from './locales/modes.json'
import type { RuleTexts } from './ruleText'

interface OwnRule {
  impact: string
  tags: string[]
  help: Record<string, string>
  description: Record<string, string>
}

const rules = { ...keyboard.rules, ...layout.rules, ...modes.rules } as Record<string, OwnRule>

/** The ids of the rules, such as `keyboard-trap` or `layout-reflow`. */
export const ownRuleIds = Object.keys(rules)

/** The rules' tags, in the rule engine's style (`wcag2a`, `wcag212`). */
export function ownRuleTags(ruleId: string): string[] {
  return rules[ruleId]?.tags ?? []
}

/** The rules' names and descriptions in a language, in the shape of the rule engine's texts. */
export function ownRuleTexts(language: string): RuleTexts {
  return Object.fromEntries(
    Object.entries(rules).map(([id, rule]) => [id, { help: rule.help[language], description: rule.description[language] }]),
  )
}
