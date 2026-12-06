import axe from 'axe-core'
import MarkdownIt from 'markdown-it'
import { describe, expect, it } from 'vitest'
import { guideIds, guideLanguages, parseGuide, parseRelated } from '@/help/guides'
import { guidesForRule, rulesWithRoles } from '@/help/guideRoles'
import { hasRuleHelp, ruleHelpIds } from '@/help/ruleHelp'
import { locales } from '@/i18n'
import { ownRuleIds } from '@/rules/ownRules'

const sources = import.meta.glob<string>('./guides/*/*.md', { query: '?raw', import: 'default', eager: true })

function source(language: string, guideId: string): string | undefined {
  return sources[`./guides/${language}/${guideId}.md`]
}

const languages = [...new Set(Object.keys(sources).map((path) => /\/guides\/([\w-]+)\//.exec(path)![1]!))]

interface Section {
  heading: string
  examples: string[]
  related: { rules: string[]; criteria: string[] }[]
}

/** The `##` sections of a guide with their code examples and related blocks; the text before the first is the intro. */
function sections(body: string): { headings: string[]; rawHtml: boolean; intro: boolean; sections: Section[] } {
  const tokens = new MarkdownIt().parse(body, {})
  const result: Section[] = []
  let intro = false
  for (const [index, token] of tokens.entries()) {
    if (token.type === 'heading_open') {
      result.push({ heading: token.tag, examples: [], related: [] })
    } else if (token.type === 'fence') {
      const [language, kind] = token.info.trim().split(/\s+/)
      const section = result.at(-1)
      if (!section) continue
      if (language === 'related') section.related.push(parseRelated(token.content))
      else section.examples.push(kind ?? '')
    } else if (token.type === 'paragraph_open' && result.length === 0 && tokens[index + 1]?.content) {
      intro = true
    }
  }
  return {
    headings: tokens.filter((token) => token.type === 'heading_open').map((token) => token.tag),
    rawHtml: tokens.some((token) => token.type === 'html_block' || token.children?.some((child) => child.type === 'html_inline')),
    intro,
    sections: result,
  }
}

const knownRules = new Set([...axe.getRules().map((rule) => rule.ruleId), ...ownRuleIds])

describe('guides by role', () => {
  it.each(guideIds)('%s has an English guide in the layout guides follow', (guideId) => {
    const text = source('en', guideId)
    expect(text, `add src/help/guides/en/${guideId}.md`).toBeDefined()
    const guide = parseGuide(text!)
    expect(guide.title).not.toBe('')
    expect(guide.summary).not.toBe('')

    const outline = sections(guide.body)
    expect(outline.intro).toBe(true)
    expect(outline.rawHtml).toBe(false)
    expect(outline.headings.length).toBeGreaterThanOrEqual(4)
    expect(outline.headings.every((tag) => tag === 'h2')).toBe(true)
    for (const section of outline.sections) {
      // every section shows what to avoid and what to do, and links to the rules and criteria behind it
      expect(section.examples).toContain('incorrect')
      expect(section.examples).toContain('correct')
      expect(section.examples.every((kind) => kind === 'incorrect' || kind === 'correct')).toBe(true)
      expect(section.related).toHaveLength(1)
      expect(section.related[0]!.rules.length).toBeGreaterThan(0)
      expect(section.related[0]!.criteria.length).toBeGreaterThan(0)
    }
  })

  it.each(guideIds)('%s links only to rules with a help page and to real success criteria', (guideId) => {
    const related = sections(parseGuide(source('en', guideId)!).body).sections.flatMap((section) => section.related)
    for (const { rules, criteria } of related) {
      for (const ruleId of rules) {
        expect(knownRules.has(ruleId), ruleId).toBe(true)
        expect(hasRuleHelp(ruleId), `${ruleId} has no help page`).toBe(true)
      }
      for (const number of criteria) {
        expect(number).toMatch(/^[1-4]\.\d{1,2}\.\d{1,2}$/)
      }
    }
  })

  it.each(guideIds)('the issue hint of every rule %s links to leads to it', (guideId) => {
    const rules = sections(parseGuide(source('en', guideId)!).body).sections.flatMap((section) => section.related.flatMap((r) => r.rules))
    expect(rules.filter((ruleId) => !guidesForRule(ruleId).includes(guideId))).toEqual([])
  })

  it('names a guide for every rule with a help page', () => {
    for (const ruleId of ruleHelpIds('en')) {
      expect(guidesForRule(ruleId).length, ruleId).toBeGreaterThan(0)
      expect(guidesForRule(ruleId).every((id) => (guideIds as readonly string[]).includes(id)), ruleId).toBe(true)
    }
    expect(rulesWithRoles.filter((ruleId) => !knownRules.has(ruleId))).toEqual([])
  })

  it.each(locales.map((locale) => locale.code).filter((code) => code !== 'en'))('has every guide in %s', (language) => {
    // An untranslated guide falls back to English in the interface; this lists every such guide so none goes unnoticed.
    expect(guideIds.filter((guideId) => source(language, guideId) === undefined)).toEqual([])
  })

  it('has no guides other than the known ones', () => {
    for (const path of Object.keys(sources)) {
      expect((guideIds as readonly string[]).includes(/\/([\w-]+)\.md$/.exec(path)![1]!), path).toBe(true)
    }
    expect(guideLanguages('developer')).toEqual([...languages].sort())
  })

  it.each(languages.filter((language) => language !== 'en'))('translations into %s match their English guide', (language) => {
    for (const guideId of guideIds) {
      const text = source(language, guideId)
      if (!text) continue
      const english = parseGuide(source('en', guideId)!)
      const translated = parseGuide(text)
      expect(translated.title, guideId).not.toBe('')
      expect(translated.summary, guideId).not.toBe('')
      expect(translated.title, guideId).not.toBe(english.title)
      expect(sections(translated.body), guideId).toEqual(sections(english.body))
    }
  })
})
