// Eqlio's Turkish translation of the rule engine, in the engine's own locale format, with Eqlio's keyboard rules.
import { rules } from '../locales/tr.json'
import { keyboardRuleTexts } from '../keyboardRules'
import { mergeRuleTexts } from '../ruleText'

export default mergeRuleTexts(rules, keyboardRuleTexts('tr'))
