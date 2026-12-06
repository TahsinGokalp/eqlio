// Eqlio's Turkish translation of the rule engine, in the engine's own locale format, with Eqlio's own rules.
import { rules } from '../locales/tr.json'
import { ownRuleTexts } from '../ownRules'
import { mergeRuleTexts } from '../ruleText'

export default mergeRuleTexts(rules, ownRuleTexts('tr'))
