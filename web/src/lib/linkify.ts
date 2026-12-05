/** A run of plain text, or a web address to show as a link. */
export type TextPart = { text: string; href?: undefined } | { text: string; href: string }

const address = /\bhttps?:\/\/[^\s<>"'`]+/gi
/** Punctuation that usually ends the sentence rather than the address. */
const trailing = /[.,;:!?)\]}'"]+$/

/**
 * Splits text a person wrote into plain runs and web addresses. Only `http` and `https` addresses become links; the
 * text is never read as markup, so whatever it holds is shown as it was written.
 */
export function linkify(text: string): TextPart[] {
  const parts: TextPart[] = []
  let last = 0
  for (const match of text.matchAll(address)) {
    const start = match.index
    let url = match[0]
    const cut = trailing.exec(url)
    if (cut) {
      url = url.slice(0, url.length - cut[0].length)
    }
    if (!URL.canParse(url)) {
      continue
    }
    if (start > last) {
      parts.push({ text: text.slice(last, start) })
    }
    parts.push({ text: url, href: url })
    last = start + url.length
  }
  if (last < text.length) {
    parts.push({ text: text.slice(last) })
  }
  return parts
}
