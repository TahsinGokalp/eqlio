import type { ScanProblem } from '@/api'

type Translate = (key: string, values: Record<string, unknown>) => string
type HasTranslation = (key: string) => boolean

/**
 * A scan's or a page's problem in the interface language. A code this version does not know, or an older result
 * stored only as English text, is shown as a general message with the details.
 */
export function scanProblemText(
  problem: ScanProblem | null | undefined,
  error: string | null | undefined,
  t: Translate,
  te: HasTranslation,
): string {
  if (!problem && !error) {
    return ''
  }

  const args = { ...(problem?.args ?? {}) }
  if (problem && te(`results.problem.${problem.code}`)) {
    if (problem.code === 'privateAddress' && args.address) {
      args.host = `${args.host} (${args.address})`
    }
    if (problem.code === 'flowStepFailed' && args.action && te(`flows.action.${args.action}`)) {
      args.action = t(`flows.action.${args.action}`, {})
    }
    return t(`results.problem.${problem.code}`, args)
  }

  return t('results.problem.unknown', { detail: args.detail || error || problem?.code || '' })
}
