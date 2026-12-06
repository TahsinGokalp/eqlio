import MarkdownIt from 'markdown-it'
import { parseRelated } from './guides'
import type { ExampleKind } from './ruleHelp'

/** A text to show and, when it is not in the interface language, the language it is in. */
export interface LinkText {
  text: string
  lang?: string
}

/** What a guide's ` ```related ` block needs to become links: labels and the text and address of each target. */
export interface RelatedLinks {
  labels: { rules: string; criteria: string; newTab: string }
  rule(ruleId: string): LinkText & { href: string }
  criterion(number: string): LinkText & { href: string | null }
}

function renderer(labels: Record<ExampleKind, string>, idPrefix: string, related?: RelatedLinks) {
  const md = new MarkdownIt({ html: false, linkify: false, typographer: false })
  const escape = md.utils.escapeHtml
  const langAttribute = (lang?: string) => (lang ? ` lang="${escape(lang)}"` : '')
  let count = 0
  md.renderer.rules.fence = (tokens, idx) => {
    const token = tokens[idx]!
    const [language, kind] = token.info.trim().split(/\s+/)
    const code = escape(token.content)
    const id = `${idPrefix}-${++count}`
    if (kind === 'incorrect' || kind === 'correct') {
      const mark = kind === 'incorrect' ? '✗' : '✓'
      return (
        `<div class="code-example code-example-${kind}">` +
        `<p class="code-example-label" id="${id}"><span aria-hidden="true">${mark} </span>${escape(labels[kind])}</p>` +
        `<pre tabindex="0" role="group" aria-labelledby="${id}"><code${language ? ` data-language="${escape(language)}"` : ''}>${code}</code></pre>` +
        `</div>`
      )
    }
    if (language === 'related' && related) {
      const { rules, criteria } = parseRelated(token.content)
      const ruleItems = rules.map((ruleId) => {
        const link = related.rule(ruleId)
        return `<li><a href="${escape(link.href)}" data-internal${langAttribute(link.lang)}>${escape(link.text)}</a></li>`
      })
      const criterionItems = criteria.map((number) => {
        const link = related.criterion(number)
        const text = `<span${langAttribute(link.lang)}>${escape(link.text)}</span>`
        return link.href
          ? `<li><a href="${escape(link.href)}" target="_blank" rel="noopener noreferrer">${text}<span class="sr-only"> ${escape(related.labels.newTab)}</span></a></li>`
          : `<li>${text}</li>`
      })
      return (
        `<div class="guide-related">` +
        `<p class="guide-related-label" id="${id}-rules">${escape(related.labels.rules)}</p>` +
        `<ul aria-labelledby="${id}-rules" data-related="rules">${ruleItems.join('')}</ul>` +
        `<p class="guide-related-label" id="${id}-criteria">${escape(related.labels.criteria)}</p>` +
        `<ul aria-labelledby="${id}-criteria" data-related="criteria">${criterionItems.join('')}</ul>` +
        `</div>`
      )
    }
    return `<pre tabindex="0"><code>${code}</code></pre>`
  }
  return md
}

/**
 * Renders a help body. Raw HTML in the Markdown is shown as text. Code examples become labelled, focusable groups,
 * so keyboard users can scroll them and screen readers announce which kind of example follows.
 */
export function renderRuleHelp(body: string, labels: Record<ExampleKind, string>, idPrefix = 'example'): string {
  return renderer(labels, idPrefix).render(body)
}

/**
 * Renders a guide body like a help body; each ` ```related ` block becomes two lists: the rules' help pages, opened
 * inside the installation, and the success criteria's Understanding documents.
 */
export function renderGuide(body: string, labels: Record<ExampleKind, string>, related: RelatedLinks, idPrefix = 'example'): string {
  return renderer(labels, idPrefix, related).render(body)
}
