import type { IssueStatusChange } from '@/api'

type Translate = (key: string, values?: Record<string, unknown>) => string

/** What one recorded change did, one sentence per part (status, review decision, note, assignee). */
export function describeChange(change: IssueStatusChange, t: Translate): string[] {
  if (change.cause === 'foundAgain') {
    return [t('issues.history.foundAgain')]
  }
  if (change.cause === 'notFound') {
    return [t('issues.history.notFound')]
  }
  const gone = t('issues.history.deletedUser')
  if (change.cause === 'accountDisabled') {
    return [t('issues.activity.accountDisabled', { from: change.fromAssignee ?? gone })]
  }
  if (change.cause === 'accountDeleted') {
    return [t('issues.activity.accountDeleted')]
  }
  if (change.cause === 'accessRemoved') {
    return [t('issues.activity.accessRemoved', { from: change.fromAssignee ?? gone })]
  }

  const lines: string[] = []
  if (change.fromStatus !== change.toStatus) {
    lines.push(t('issues.history.changed', {
      from: t(`issues.status.${change.fromStatus}`),
      to: t(`issues.status.${change.toStatus}`),
    }))
  }
  if (change.reviewChanged) {
    lines.push(change.review
      ? t('issues.review.history.changed', { decision: t(`issues.review.decisions.${change.review}`) })
      : t('issues.review.history.removed'))
  }
  if (change.noteChanged) {
    lines.push(change.note ? t('issues.history.noteChanged') : t('issues.history.noteRemoved'))
  }
  if (change.assignmentChanged) {
    if (change.toAssignee) {
      lines.push(change.fromAssignee
        ? t('issues.activity.reassigned', { to: change.toAssignee, from: change.fromAssignee })
        : t('issues.activity.assigned', { to: change.toAssignee }))
    } else {
      lines.push(t('issues.activity.unassigned', { from: change.fromAssignee ?? gone }))
    }
  }
  return lines
}

/** Who made a change: a scan, a person, or an account that no longer exists. */
export function changedBy(change: IssueStatusChange, t: Translate): string {
  if (change.cause === 'foundAgain' || change.cause === 'notFound') {
    return t('issues.history.byScan')
  }
  return change.changedBy ?? t('issues.history.deletedUser')
}
