import axe from 'axe-core'

/**
 * Runs axe-core over the whole document with the WCAG 2.0–2.2 A/AA rules and best practices.
 * jsdom has no layout, so colour contrast is measured in theme.test.ts and in the browser check instead.
 */
export async function axeViolations(): Promise<string[]> {
  const results = await axe.run(document, {
    runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice'] },
    resultTypes: ['violations'],
  })

  return results.violations.map(
    (violation) => `${violation.id}: ${violation.help} — ${violation.nodes.map((node) => node.target.join(' ')).join(', ')}`,
  )
}
