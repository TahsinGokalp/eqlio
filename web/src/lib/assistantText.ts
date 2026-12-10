/** A piece of a line of an answer: text, or a link to a page in Eqlio. */
export type AssistantInline = { kind: 'text'; text: string } | { kind: 'link'; text: string; to: string }

/** A paragraph or a list of an answer. */
export type AssistantBlock =
  | { kind: 'paragraph'; content: AssistantInline[] }
  | { kind: 'list'; items: AssistantInline[][] }

// The pages of Eqlio an answer may link to. A link must also be one the tools offered for the conversation.
const internal = [
  /^\/issues\/\d+$/,
  /^\/scans\/[0-9a-f-]{36}$/i,
  /^\/scans\/[0-9a-f-]{36}\/issues\?url=[^\s]+$/i,
  /^\/projects\/[0-9a-f-]{36}\/issues(\?[^\s]*)?$/i,
  /^\/scans\/[0-9a-f-]{36}\/issues(\?[^\s]*)?$/i,
  /^\/rules\/[\w-]+\/help$/,
]

const linkPattern = /\[([^\]\n]{1,300})\]\(([^)\s]{1,800})\)/g

/** Whether an answer may show `target` as a link: an address in Eqlio that the tools offered. */
export function allowedLink(target: string, offered: readonly string[]): boolean {
  return offered.includes(target) && internal.some((pattern) => pattern.test(target))
}

/** The text of a line with its links; a link not allowed is left as its text. Markdown emphasis and code marks are dropped. */
export function parseInline(line: string, offered: readonly string[]): AssistantInline[] {
  const parts: AssistantInline[] = []
  const plain = (text: string) => {
    const cleaned = text.replace(/\*\*|__|`/g, '')
    if (!cleaned) {
      return
    }
    const last = parts.at(-1)
    if (last?.kind === 'text') {
      last.text += cleaned
    } else {
      parts.push({ kind: 'text', text: cleaned })
    }
  }

  let index = 0
  for (const match of line.matchAll(linkPattern)) {
    plain(line.slice(index, match.index))
    const [, text, target] = match
    if (allowedLink(target!, offered)) {
      parts.push({ kind: 'link', text: text!.replace(/\*\*|__|`/g, ''), to: target! })
    } else {
      plain(text!)
    }
    index = match.index + match[0].length
  }
  plain(line.slice(index))
  return parts
}

/**
 * Splits an answer into paragraphs and lists. Only links, paragraphs and lists are kept: the answer is shown as text,
 * never as HTML, so markup in it is displayed and not run.
 */
export function parseAnswer(text: string, offered: readonly string[]): AssistantBlock[] {
  const blocks: AssistantBlock[] = []
  let paragraph: string[] = []
  let list: string[] = []

  const flush = () => {
    if (paragraph.length) {
      blocks.push({ kind: 'paragraph', content: parseInline(paragraph.join(' '), offered) })
      paragraph = []
    }
    if (list.length) {
      blocks.push({ kind: 'list', items: list.map((item) => parseInline(item, offered)) })
      list = []
    }
  }

  for (const raw of text.replace(/\r\n/g, '\n').split('\n')) {
    const line = raw.trim().replace(/^#{1,6}\s+/, '')
    const item = /^(?:[-*•]|\d{1,2}[.)])\s+(.*)$/.exec(line)
    if (!line) {
      flush()
    } else if (item) {
      if (paragraph.length) {
        flush()
      }
      list.push(item[1]!)
    } else {
      if (list.length) {
        flush()
      }
      paragraph.push(line)
    }
  }
  flush()
  return blocks
}
