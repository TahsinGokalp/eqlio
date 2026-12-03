import MarkdownIt from 'markdown-it'
import type { ExampleKind } from './ruleHelp'

/**
 * Renders a help body. Raw HTML in the Markdown is shown as text. Code examples become labelled, focusable groups,
 * so keyboard users can scroll them and screen readers announce which kind of example follows.
 */
export function renderRuleHelp(body: string, labels: Record<ExampleKind, string>, idPrefix = 'example'): string {
  const md = new MarkdownIt({ html: false, linkify: false, typographer: false })
  let count = 0
  md.renderer.rules.fence = (tokens, idx) => {
    const token = tokens[idx]!
    const [language, kind] = token.info.trim().split(/\s+/)
    const code = md.utils.escapeHtml(token.content)
    const id = `${idPrefix}-${++count}`
    if (kind === 'incorrect' || kind === 'correct') {
      const mark = kind === 'incorrect' ? '✗' : '✓'
      return (
        `<div class="code-example code-example-${kind}">` +
        `<p class="code-example-label" id="${id}"><span aria-hidden="true">${mark} </span>${md.utils.escapeHtml(labels[kind])}</p>` +
        `<pre tabindex="0" role="group" aria-labelledby="${id}"><code${language ? ` data-language="${md.utils.escapeHtml(language)}"` : ''}>${code}</code></pre>` +
        `</div>`
      )
    }
    return `<pre tabindex="0"><code>${code}</code></pre>`
  }
  return md.render(body)
}
