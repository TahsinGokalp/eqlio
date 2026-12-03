// The rule engine's German texts, with Eqlio's own where they are missing or differ from docs/glossary.md.
import { rules as engine } from 'axe-core/locales/de.json'
import { rules as eqlio } from '../locales/de.json'
import { mergeRuleTexts } from '../ruleText'

export default mergeRuleTexts(engine, eqlio)
