import { isRgaaKey } from '@/lib/rgaa'

/**
 * How the interface shows EN 301 549 clauses next to WCAG success criteria (see docs/en-301-549.md). The API sends the
 * clause with each item of an audit against the standard and with each criterion of an issue.
 */

/** An item of an audit's checklist or table, or a criterion of an issue. */
export interface ClauseItem {
  number: string
  name: string
  /** Empty for an EN 301 549 clause checked by hand. */
  level: string
  clause?: string | null
  en301549?: string | null
  /** For an audit under BITV 2.0, the test step. */
  step?: string | null
}

/** Clause numbers sort part by part: 9.1.4.3 before 9.1.4.10, 9.7 before 10, 10 before 12.1. */
export function compareClauses(left: string, right: string): number {
  const a = left.split('.').map(Number)
  const b = right.split('.').map(Number)
  for (let i = 0; i < Math.min(a.length, b.length); i++) {
    if (a[i] !== b[i]) {
      return a[i]! - b[i]!
    }
  }
  return a.length - b.length
}

/**
 * The heading of an audit item: the criterion's number and name, or for EN 301 549 the clause first, then the WCAG
 * criterion it requires; a clause checked by hand has only its number and name.
 */
export function itemTitle(item: ClauseItem): string {
  if (item.step) {
    // A test step under BITV 2.0: the step, its name, and the WCAG criterion it checks when it has one.
    // A whole clause is addressed by its criterion (1.4.3); a part of one by its own number, under clause 9 + criterion.
    const wcag = !item.level ? null : item.number !== item.step ? item.number : (item.clause?.slice(2) ?? null)
    return wcag ? `${item.step} ${item.name} · WCAG ${wcag}` : `${item.step} ${item.name}`
  }
  if (!item.clause) {
    return `${item.number} ${item.name}`
  }
  return item.level ? `${item.clause} · WCAG ${item.number} ${item.name}` : `${item.clause} ${item.name}`
}

/**
 * Whether the item is an EN 301 549 clause or a BITV 2.0 check, checked by hand, with no WCAG counterpart. An RGAA
 * criterion has no level either, but maps to WCAG criteria.
 */
export function isManualClause(item: ClauseItem): boolean {
  return !item.level && !isRgaaKey(item.number) && Boolean(item.clause ?? item.en301549 ?? item.step)
}

/** Whether a number is one of the checks BITV 2.0 adds for websites of public bodies, such as `BITV-4.1`. */
export function isBitvCheck(number: string): boolean {
  return number.startsWith('BITV-')
}

/**
 * A criterion of an issue in a list: `1.4.3 (AA) · EN 9.1.4.3`, for a clause checked by hand `EN 12.1.1`, for a check
 * of BITV 2.0 its number, and for an RGAA criterion `RGAA 1.1`.
 */
export function criterionLabel(criterion: ClauseItem): string {
  if (isBitvCheck(criterion.number)) {
    return criterion.number
  }
  if (isRgaaKey(criterion.number)) {
    return `RGAA ${criterion.number.slice('RGAA-'.length)}`
  }
  if (!criterion.level) {
    return `EN ${criterion.en301549 ?? criterion.number}`
  }
  return criterion.en301549 ? `${criterion.number} (${criterion.level}) · EN ${criterion.en301549}` : `${criterion.number} (${criterion.level})`
}
