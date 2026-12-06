/**
 * Rule help pages are Markdown files in `help/rules/<language>/<rule id>.md`, bundled with the interface so they
 * open without internet access. Each file is loaded only when its page is shown.
 */
const files = import.meta.glob<string>('./rules/*/*.md', { query: '?raw', import: 'default' })

const index = new Map<string, Map<string, () => Promise<string>>>()
for (const [path, load] of Object.entries(files)) {
  const match = /\/rules\/([\w-]+)\/([\w-]+)\.md$/.exec(path)
  if (match) {
    const [, language, ruleId] = match
    if (!index.has(ruleId!)) {
      index.set(ruleId!, new Map())
    }
    index.get(ruleId!)!.set(language!, load)
  }
}

/** The kinds of code example a help page can show, taken from the fence's info string (` ```html incorrect `). */
export type ExampleKind = 'incorrect' | 'correct'

export interface RuleHelpSource {
  title: string
  /** WCAG success criterion numbers, such as `1.1.1`. */
  criteria: string[]
  /** The Markdown after the front matter. */
  body: string
}

export interface RuleHelp extends RuleHelpSource {
  ruleId: string
  /** The language the page is written in; English when there is no translation yet. */
  language: string
  html: string
}

/** Whether the rule has a help page (in English, which every page has first). */
export function hasRuleHelp(ruleId: string): boolean {
  return index.get(ruleId)?.has('en') ?? false
}

/** The rules with a help page in the language. */
export function ruleHelpIds(language = 'en'): string[] {
  return [...index.entries()].filter(([, languages]) => languages.has(language)).map(([ruleId]) => ruleId).sort()
}

/** Splits a help file into its front matter and Markdown body. */
export function parseRuleHelp(source: string): RuleHelpSource {
  const match = /^---\r?\n([\s\S]*?)\r?\n---\r?\n?([\s\S]*)$/.exec(source)
  if (!match) {
    throw new Error('A rule help file must start with front matter between --- lines.')
  }

  const fields = new Map<string, string>()
  for (const line of match[1]!.split(/\r?\n/)) {
    const field = /^(\w+):\s*(.*)$/.exec(line)
    if (field) {
      fields.set(field[1]!, field[2]!.trim())
    }
  }

  return {
    title: fields.get('title') ?? '',
    criteria: (fields.get('criteria') ?? '').split(',').map((c) => c.trim()).filter(Boolean),
    body: match[2]!.trim(),
  }
}

/** Loads the help page in the language, or in English when it has not been translated. Null when there is none. */
export async function loadRuleHelp(ruleId: string, language: string, labels: Record<ExampleKind, string>): Promise<RuleHelp | null> {
  const languages = index.get(ruleId)
  const chosen = languages?.has(language) ? language : 'en'
  const load = languages?.get(chosen)
  if (!load) {
    return null
  }

  // The renderer is loaded with the first page, so the rest of the interface does not carry it.
  const [text, { renderRuleHelp }] = await Promise.all([load(), import('./renderRuleHelp')])
  const source = parseRuleHelp(text)
  return { ...source, ruleId, language: chosen, html: renderRuleHelp(source.body, labels) }
}

/** The title of a rule's help page in the language, or the English title when it has not been translated. */
export async function loadRuleHelpTitle(ruleId: string, language: string): Promise<{ title: string; language: string } | null> {
  const languages = index.get(ruleId)
  const chosen = languages?.has(language) ? language : 'en'
  const load = languages?.get(chosen)
  return load ? { title: parseRuleHelp(await load()).title, language: chosen } : null
}
