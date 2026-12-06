import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import axe from 'axe-core'
import { describe, expect, it } from 'vitest'
import { loadRuleTexts, mergeRuleTexts, ruleTextIn, ruleTextLanguages, type RuleTexts } from '@/rules/ruleText'
import de from '@/rules/texts/de'
import es from '@/rules/texts/es'
import fr from '@/rules/texts/fr'
import it_ from '@/rules/texts/it'
import nl from '@/rules/texts/nl'
import pl from '@/rules/texts/pl'
import pt from '@/rules/texts/pt'
import tr from '@/rules/texts/tr'
import { ownRuleIds } from './ownRules'
import eqlioDe from './locales/de.json'
import eqlioEs from './locales/es.json'
import eqlioFr from './locales/fr.json'
import eqlioIt from './locales/it.json'
import eqlioNl from './locales/nl.json'
import eqlioPl from './locales/pl.json'
import eqlioPt from './locales/pt.json'
import turkish from './locales/tr.json'

const texts: Record<string, RuleTexts> = { de, es, fr, it: it_, nl, pl, pt, tr }

/** The English texts of the rule engine, in its locale format. */
const template = JSON.parse(
  readFileSync(resolve(process.cwd(), 'node_modules/axe-core/locales/_template.json'), 'utf8'),
) as Record<string, unknown>

/** The rule engine's rules and Eqlio's own rules. */
const rules = [...axe.getRules(), ...ownRuleIds.map((ruleId) => ({ ruleId }))]

/** Every string of a locale object with its path, such as `checks.aria-valid-attr.fail.plural`. */
function strings(value: unknown, path = ''): Map<string, string> {
  const found = new Map<string, string>()
  if (typeof value === 'string') {
    found.set(path, value)
  } else if (value && typeof value === 'object') {
    for (const [key, child] of Object.entries(value)) {
      for (const [childPath, text] of strings(child, path ? `${path}.${key}` : key)) {
        found.set(childPath, text)
      }
    }
  }
  return found
}

/** The placeholders (`${data.values}`) and template expressions (`{{=it.x}}`) of a message, sorted. */
function placeholders(message: string): string[] {
  return [...message.matchAll(/\$\{[^}]*\}|\{\{[\s\S]*?\}\}/g)].map((match) => match[0]).sort()
}

describe('rule texts', () => {
  it('has a language for every interface language but English', () => {
    expect([...ruleTextLanguages].sort()).toEqual(['de', 'es', 'fr', 'it', 'nl', 'pl', 'pt', 'tr'])
  })

  it.each(ruleTextLanguages)('has a name and a description in %s for every rule of the engine', (language) => {
    // A missing text falls back to English in the interface; this lists every such text so none goes unnoticed.
    const missing = rules.flatMap((rule) =>
      (['help', 'description'] as const)
        .filter((field) => !texts[language]![rule.ruleId]?.[field]?.trim())
        .map((field) => `${rule.ruleId}.${field}`),
    )
    expect(missing).toEqual([])
  })

  it.each(ruleTextLanguages)('has no %s texts for rules the engine does not have', (language) => {
    const known = new Set(rules.map((rule) => rule.ruleId))
    expect(Object.keys(texts[language]!).filter((id) => !known.has(id))).toEqual([])
  })

  it.each([
    ['German', eqlioDe.rules],
    ['French', eqlioFr.rules],
    ['Spanish', eqlioEs.rules],
    ['Italian', eqlioIt.rules],
    ['Dutch', eqlioNl.rules],
    ['Portuguese', eqlioPt.rules],
    ['Polish', eqlioPl.rules],
  ] as const)('replaces the engine’s %s texts only for known rules and fields', (_, corrections) => {
    for (const [ruleId, text] of Object.entries(corrections)) {
      expect(rules.some((rule) => rule.ruleId === ruleId), ruleId).toBe(true)
      expect(Object.keys(text).every((field) => field === 'help' || field === 'description'), ruleId).toBe(true)
    }
  })

  it('shows a translation when there is one and English, marked as English, when there is none', async () => {
    await loadRuleTexts('tr')
    expect(ruleTextIn('tr', 'image-alt', 'help', 'Images must have alternative text')).toEqual({
      text: tr['image-alt']!.help,
      lang: undefined,
    })
    expect(ruleTextIn('tr', 'no-such-rule', 'help', 'Some rule')).toEqual({ text: 'Some rule', lang: 'en' })
    expect(ruleTextIn('en', 'image-alt', 'help', 'Images must have alternative text')).toEqual({
      text: 'Images must have alternative text',
      lang: undefined,
    })
  })

  it.each([
    ['de', 'de'],
    ['fr', 'fr'],
    ['es', 'es'],
    ['it', 'it'],
    ['nl', 'nl'],
    ['pl', 'pl'],
    ['pt', 'pt_PT'],
  ])('keeps an unchanged copy of the engine’s %s texts', (language, engineFile) => {
    // The reports read the copy too (they are built without node_modules); an engine upgrade must refresh it.
    // Portuguese is European Portuguese: the engine's pt_PT file.
    const installed = readFileSync(resolve(process.cwd(), `node_modules/axe-core/locales/${engineFile}.json`), 'utf8')
    const copy = readFileSync(resolve(process.cwd(), `src/rules/locales/engine/${language}.json`), 'utf8')
    expect(JSON.parse(copy)).toEqual(JSON.parse(installed))
  })

  it('merges texts field by field', () => {
    expect(mergeRuleTexts({ a: { help: 'h', description: 'd' } }, { a: { help: 'H' } })).toEqual({ a: { help: 'H', description: 'd' } })
  })
})

describe('Turkish rule engine translation', () => {
  // The file follows the engine's locale format so it can be offered to the engine project as it is.
  const english = strings(template)
  const translated = strings(turkish)

  it('is marked as Turkish', () => {
    expect(turkish.lang).toBe('tr')
  })

  it('has every message of the engine’s template', () => {
    const missing = [...english.entries()]
      .filter(([path, message]) => path !== 'lang' && message !== '' && !translated.get(path)?.trim())
      .map(([path]) => path)
    expect(missing).toEqual([])
  })

  it('has no messages the template does not have', () => {
    expect([...translated.keys()].filter((path) => !english.has(path))).toEqual([])
  })

  it('keeps every placeholder and template expression of the English messages', () => {
    const changed = [...english.entries()]
      .filter(([path, message]) => translated.has(path) && placeholders(translated.get(path)!).join('\n') !== placeholders(message).join('\n'))
      .map(([path]) => path)
    expect(changed).toEqual([])
  })
})
