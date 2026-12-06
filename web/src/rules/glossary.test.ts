import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import de from '@/rules/texts/de'
import es from '@/rules/texts/es'
import fr from '@/rules/texts/fr'
import it_ from '@/rules/texts/it'
import nl from '@/rules/texts/nl'
import pl from '@/rules/texts/pl'
import pt from '@/rules/texts/pt'
import turkish from './locales/tr.json'

/**
 * The translations follow docs/glossary.md: its "Words to avoid" table lists, per language, terms that must not
 * appear in the rule texts, the rule help pages and the guides (outside code).
 */
const glossary = readFileSync(resolve(process.cwd(), '../docs/glossary.md'), 'utf8')
const avoidSection = glossary.split(/^## Words to avoid$/m)[1]!.split(/^## /m)[0]!
const avoid = [...avoidSection.matchAll(/^\| (\w+) \| `([^`]+)` \| ([^|]+) \|$/gm)].map((match) => ({
  language: match[1]!,
  pattern: new RegExp(match[2]!, 'iu'),
  use: match[3]!.trim(),
}))

const helpPages = import.meta.glob<string>(['../help/rules/*/*.md', '../help/guides/*/*.md'], { query: '?raw', import: 'default', eager: true })

/** The text of a help page without its code: fenced blocks and code spans are not checked. */
function prose(markdown: string): string {
  return markdown.replace(/^```[\s\S]*?^```$/gm, '').replace(/`[^`]*`/g, '')
}

/** A message without its placeholders, template expressions, element names and quoted values (`role="link"`). */
function message(text: string): string {
  return text.replace(/\$\{[^}]*\}|\{\{[\s\S]*?\}\}|<[^>]*>|&lt;.*?&gt;|"[^"]*"|`[^`]*`/g, '')
}

function strings(value: unknown): string[] {
  if (typeof value === 'string') return [value]
  if (value && typeof value === 'object') return Object.values(value).flatMap(strings)
  return []
}

const sources: Record<string, { name: string; text: string }[]> = {
  tr: [
    ...strings(turkish).map((text) => ({ name: 'rules/locales/tr.json', text: message(text) })),
  ],
  de: Object.entries(de).flatMap(([ruleId, text]) =>
    Object.values(text).map((value) => ({ name: `rule text ${ruleId}`, text: value })),
  ),
  fr: Object.entries(fr).flatMap(([ruleId, text]) =>
    Object.values(text).map((value) => ({ name: `rule text ${ruleId}`, text: value })),
  ),
  es: Object.entries(es).flatMap(([ruleId, text]) =>
    Object.values(text).map((value) => ({ name: `rule text ${ruleId}`, text: value })),
  ),
  it: Object.entries(it_).flatMap(([ruleId, text]) =>
    Object.values(text).map((value) => ({ name: `rule text ${ruleId}`, text: value })),
  ),
  nl: Object.entries(nl).flatMap(([ruleId, text]) =>
    Object.values(text).map((value) => ({ name: `rule text ${ruleId}`, text: value })),
  ),
  pt: Object.entries(pt).flatMap(([ruleId, text]) =>
    Object.values(text).map((value) => ({ name: `rule text ${ruleId}`, text: value })),
  ),
  pl: Object.entries(pl).flatMap(([ruleId, text]) =>
    Object.values(text).map((value) => ({ name: `rule text ${ruleId}`, text: value })),
  ),
}
for (const [path, markdown] of Object.entries(helpPages)) {
  const language = /\/(?:rules|guides)\/([\w-]+)\//.exec(path)![1]!
  ;(sources[language] ??= []).push({ name: path, text: prose(markdown) })
}

describe('glossary', () => {
  it.each(['tr', 'de', 'fr', 'es', 'it', 'nl', 'pt', 'pl'])('lists words to avoid for %s', (language) => {
    expect(avoid.some((entry) => entry.language === language)).toBe(true)
  })

  it.each(['tr', 'de', 'fr', 'es', 'it', 'nl', 'pt', 'pl'])('is followed by the %s rule texts and help pages', (language) => {
    const found = avoid
      .filter((entry) => entry.language === language)
      .flatMap((entry) =>
        (sources[language] ?? [])
          .filter((source) => entry.pattern.test(source.text))
          .map((source) => `${source.name}: "${entry.pattern.source}" (use "${entry.use}")`),
      )
    expect(found).toEqual([])
  })
})
