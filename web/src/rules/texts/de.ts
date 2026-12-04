// The rule engine's German texts, with Eqlio's own where they are missing or differ from docs/glossary.md, and the
// texts of Eqlio's keyboard rules. The engine's file is a copy kept in the repository, so the reports read the same
// file (see locales/engine/README.md).
import { rules as engine } from '../locales/engine/de.json'
import { rules as eqlio } from '../locales/de.json'
import { keyboardRuleTexts } from '../keyboardRules'
import { mergeRuleTexts } from '../ruleText'

export default mergeRuleTexts(engine, eqlio, keyboardRuleTexts('de'))
