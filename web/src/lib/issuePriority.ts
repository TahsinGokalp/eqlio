import type { IssuePriority } from '@/api'

type Translate = (key: string, values?: Record<string, unknown> | number, plural?: number) => string

/**
 * Why an issue has its priority, one short sentence per factor of the formula (docs/issue-priority.md), in the order
 * the formula multiplies them.
 */
export function priorityReasons(priority: IssuePriority, t: Translate): string[] {
  const reasons = [t('issues.priority.reasons.impact', { impact: t(`results.impact.${priority.impact}`) })]

  if (priority.checkedPages === 0) {
    reasons.push(t('issues.priority.reasons.recorded'))
  } else if (priority.shared) {
    reasons.push(t('issues.priority.reasons.shared', { pages: priority.pages, checked: priority.checkedPages }))
  } else {
    reasons.push(t('issues.priority.reasons.onePage', { checked: priority.checkedPages }, priority.checkedPages))
  }

  reasons.push(priority.level ? t(`issues.priority.reasons.level${priority.level}`) : t('issues.priority.reasons.bestPractice'))

  if (priority.groups.length > 0) {
    reasons.push(
      t('issues.priority.reasons.groups', {
        groups: priority.groups.map((group) => t(`issues.priority.groups.${group}`)).join(', '),
      }),
    )
  }

  if (priority.important) {
    reasons.push(t('issues.priority.reasons.important'))
  }

  return reasons
}
