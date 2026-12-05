// The rule engine's French texts, with Eqlio's own where they are missing or differ from docs/glossary.md, and the
// texts of Eqlio's own rules. The engine's file is a copy kept in the repository, so the reports read the same
// file (see locales/engine/README.md).
import { rules as engine } from '../locales/engine/fr.json'
import { rules as eqlio } from '../locales/fr.json'
import { ownRuleTexts } from '../ownRules'
import { mergeRuleTexts } from '../ruleText'

export default mergeRuleTexts(engine, eqlio, ownRuleTexts('fr'))
