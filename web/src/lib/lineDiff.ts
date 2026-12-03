/** One line of a diff: kept as it was, removed from the original, or added by the fix. */
export interface DiffLine {
  kind: 'same' | 'removed' | 'added'
  text: string
}

/**
 * Splits HTML into lines for comparing, one tag per line where tags follow each other, so a change to one attribute
 * of a one-line element shows as that tag changing rather than the whole line.
 */
export function htmlLines(html: string): string[] {
  return html
    .replace(/\r\n?/g, '\n')
    .replace(/>\s*</g, '>\n<')
    .split('\n')
    .map((line) => line.trimEnd())
    .filter((line) => line.trim() !== '')
}

/** The line-by-line difference between two texts, from their longest common sequence of lines. */
export function lineDiff(before: string[], after: string[]): DiffLine[] {
  const rows = before.length
  const columns = after.length
  // lengths[i][j]: the longest common sequence of before[i..] and after[j..].
  const lengths = Array.from({ length: rows + 1 }, () => new Array<number>(columns + 1).fill(0))
  for (let i = rows - 1; i >= 0; i--) {
    for (let j = columns - 1; j >= 0; j--) {
      lengths[i]![j] =
        before[i] === after[j] ? lengths[i + 1]![j + 1]! + 1 : Math.max(lengths[i + 1]![j]!, lengths[i]![j + 1]!)
    }
  }

  const lines: DiffLine[] = []
  let i = 0
  let j = 0
  while (i < rows && j < columns) {
    if (before[i] === after[j]) {
      lines.push({ kind: 'same', text: before[i]! })
      i++
      j++
    } else if (lengths[i + 1]![j]! >= lengths[i]![j + 1]!) {
      lines.push({ kind: 'removed', text: before[i]! })
      i++
    } else {
      lines.push({ kind: 'added', text: after[j]! })
      j++
    }
  }
  for (; i < rows; i++) lines.push({ kind: 'removed', text: before[i]! })
  for (; j < columns; j++) lines.push({ kind: 'added', text: after[j]! })
  return lines
}

/** The difference between two pieces of HTML, line by line (see {@link htmlLines}). */
export function htmlDiff(before: string, after: string): DiffLine[] {
  return lineDiff(htmlLines(before), htmlLines(after))
}
