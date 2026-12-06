import { parseRuleHelp } from './ruleHelp'

/**
 * Guides by role are Markdown files in `help/guides/<language>/<guide>.md`, bundled with the interface like the
 * rule help pages, so they open without internet access. Each file is loaded only when it is needed.
 */
const files = import.meta.glob<string>('./guides/*/*.md', { query: '?raw', import: 'default' })

export const guideIds = ['developer', 'designer', 'content-editor'] as const
export type GuideId = (typeof guideIds)[number]

const index = new Map<string, Map<string, () => Promise<string>>>()
for (const [path, load] of Object.entries(files)) {
  const match = /\/guides\/([\w-]+)\/([\w-]+)\.md$/.exec(path)
  if (match) {
    const [, language, guideId] = match
    if (!index.has(guideId!)) {
      index.set(guideId!, new Map())
    }
    index.get(guideId!)!.set(language!, load)
  }
}

export function isGuideId(value: string): value is GuideId {
  return (guideIds as readonly string[]).includes(value)
}

/** The rules and success criteria a guide section links to, from its ` ```related ` block. */
export interface GuideRelated {
  rules: string[]
  criteria: string[]
}

/** Reads a ` ```related ` block: a `rules:` and a `criteria:` line, each a comma-separated list. */
export function parseRelated(content: string): GuideRelated {
  const list = (key: string) =>
    (new RegExp(`^${key}:(.*)$`, 'm').exec(content)?.[1] ?? '')
      .split(',')
      .map((item) => item.trim())
      .filter(Boolean)
  return { rules: list('rules'), criteria: list('criteria') }
}

export interface GuideSource {
  title: string
  summary: string
  /** The Markdown after the front matter. */
  body: string
}

/** Splits a guide file into its front matter (`title`, `summary`) and Markdown body. */
export function parseGuide(source: string): GuideSource {
  const { title, body } = parseRuleHelp(source)
  const summary = /^summary:\s*(.*)$/m.exec(source.split(/\r?\n---\r?\n/)[0] ?? '')?.[1]?.trim() ?? ''
  return { title, summary, body }
}

export interface Guide extends GuideSource {
  guideId: GuideId
  /** The language the guide is written in; English when there is no translation yet. */
  language: string
}

/** The languages a guide is written in. */
export function guideLanguages(guideId: GuideId): string[] {
  return [...(index.get(guideId)?.keys() ?? [])].sort()
}

/** Loads a guide in the language, or in English when it has not been translated. Null when there is none. */
export async function loadGuide(guideId: string, language: string): Promise<Guide | null> {
  if (!isGuideId(guideId)) {
    return null
  }
  const languages = index.get(guideId)
  const chosen = languages?.has(language) ? language : 'en'
  const load = languages?.get(chosen)
  if (!load) {
    return null
  }
  return { ...parseGuide(await load()), guideId, language: chosen }
}
