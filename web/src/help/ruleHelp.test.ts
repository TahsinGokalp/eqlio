import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import axe from 'axe-core'
import MarkdownIt from 'markdown-it'
import { describe, expect, it } from 'vitest'
import { renderRuleHelp } from '@/help/renderRuleHelp'
import { hasRuleHelp, parseRuleHelp, ruleHelpIds } from '@/help/ruleHelp'
import { locales } from '@/i18n'
import { keyboardRuleIds, keyboardRuleTags } from '@/rules/keyboardRules'

const sources = import.meta.glob<string>('./rules/*/*.md', { query: '?raw', import: 'default', eager: true })

function source(language: string, ruleId: string): string | undefined {
  return sources[`./rules/${language}/${ruleId}.md`]
}

const languages = [...new Set(Object.keys(sources).map((path) => /\/rules\/([\w-]+)\//.exec(path)![1]!))]

/** WCAG A and AA level tags of the rule engine (`wcag2a`, `wcag21aa`, `wcag22aa` …). */
const levelTag = /^wcag2[12]?a{1,2}$/

/** The rules a scan can run for a WCAG A or AA project: not experimental, not deprecated; with Eqlio's keyboard rules. */
const wcagRules = [
  ...axe.getRules(),
  ...keyboardRuleIds.map((ruleId) => ({ ruleId, tags: keyboardRuleTags(ruleId) })),
]
  .filter((rule) => !rule.tags.includes('experimental') && !rule.tags.includes('deprecated'))
  .filter((rule) => rule.tags.some((tag) => levelTag.test(tag)))

/** The success criteria a rule checks, from its `wcag111`-style tags. */
function criteriaOf(tags: string[]): string[] {
  return tags
    .map((tag) => /^wcag(\d)(\d)(\d+)$/.exec(tag))
    .filter((match) => match !== null)
    .map((match) => `${match[1]}.${match[2]}.${match[3]}`)
    .sort()
}

/** The headings and the kinds of code example of a help body. */
function outline(body: string) {
  const tokens = new MarkdownIt().parse(body, {})
  return {
    headings: tokens.filter((token) => token.type === 'heading_open').map((token) => token.tag),
    examples: tokens.filter((token) => token.type === 'fence').map((token) => token.info.trim().split(/\s+/)[1] ?? ''),
    rawHtml: tokens.some((token) => token.type === 'html_block' || token.children?.some((child) => child.type === 'html_inline')),
  }
}

describe('rule help content', () => {
  it('uses the rule engine version the scanner bundles', () => {
    const project = readFileSync(resolve(process.cwd(), '../src/Eqlio.Scanner/Eqlio.Scanner.csproj'), 'utf8')
    const scanner = /Include="Deque\.AxeCore\.Playwright" Version="(\d+\.\d+)/.exec(project)?.[1]
    expect(axe.version.split('.').slice(0, 2).join('.')).toBe(scanner)
  })

  it.each(wcagRules.map((rule) => [rule.ruleId, rule] as const))('%s has an English help page', (ruleId, rule) => {
    const text = source('en', ruleId)
    expect(text, `add src/help/rules/en/${ruleId}.md`).toBeDefined()
    const help = parseRuleHelp(text!)
    expect(help.title).not.toBe('')
    expect([...help.criteria].sort()).toEqual(criteriaOf(rule.tags))
    expect(hasRuleHelp(ruleId)).toBe(true)
  })

  it('has no help pages for rules the engine does not have', () => {
    const known = new Set([...axe.getRules().map((rule) => rule.ruleId), ...keyboardRuleIds])
    for (const language of languages) {
      expect(ruleHelpIds(language).filter((id) => !known.has(id)), language).toEqual([])
    }
  })

  it.each(ruleHelpIds('en'))('%s follows the page layout', (ruleId) => {
    const { body } = parseRuleHelp(source('en', ruleId)!)
    const { headings, examples, rawHtml } = outline(body)
    expect(headings).toEqual(['h2', 'h2', 'h2', 'h2'])
    expect(examples).toContain('incorrect')
    expect(examples).toContain('correct')
    expect(examples.every((kind) => kind === 'incorrect' || kind === 'correct')).toBe(true)
    expect(rawHtml).toBe(false)
  })

  it.each(locales.map((locale) => locale.code).filter((code) => code !== 'en'))('has every help page in %s', (language) => {
    // An untranslated page falls back to English in the interface; this lists every such page so none goes unnoticed.
    expect(ruleHelpIds('en').filter((ruleId) => source(language, ruleId) === undefined)).toEqual([])
  })

  it.each(languages.filter((l) => l !== 'en'))('translations into %s match their English page', (language) => {
    for (const ruleId of ruleHelpIds(language)) {
      const english = parseRuleHelp(source('en', ruleId)!)
      const translated = parseRuleHelp(source(language, ruleId)!)
      expect(translated.title, ruleId).not.toBe('')
      expect(translated.criteria, ruleId).toEqual(english.criteria)
      const { rawHtml, ...shape } = outline(translated.body)
      const { rawHtml: _, ...englishShape } = outline(english.body)
      expect(shape, ruleId).toEqual(englishShape)
      expect(rawHtml, ruleId).toBe(false)
    }
  })
})

describe('rule help rendering', () => {
  const labels = { incorrect: 'Incorrect example', correct: 'Correct example' }

  it('turns code examples into labelled groups that can be scrolled with the keyboard', () => {
    const html = renderRuleHelp('```html incorrect\n<img src="a.png">\n```\n\n```html correct\n<img src="a.png" alt="A">\n```', labels)
    const host = document.createElement('div')
    host.innerHTML = html
    const regions = [...host.querySelectorAll('pre')]
    expect(regions).toHaveLength(2)
    for (const pre of regions) {
      expect(pre.getAttribute('tabindex')).toBe('0')
      expect(pre.getAttribute('role')).toBe('group')
      expect(host.querySelector(`#${pre.getAttribute('aria-labelledby')}`)!.textContent).toMatch(/(Incorrect|Correct) example$/)
    }
    expect(regions[0]!.textContent).toBe('<img src="a.png">\n')
    expect(host.querySelector('img')).toBeNull()
  })

  it('shows raw HTML in the text as text', () => {
    const html = renderRuleHelp('Use <script>alert(1)</script> never', labels)
    expect(html).not.toContain('<script>')
    expect(html).toContain('&lt;script&gt;')
  })
})
