import type { LocationQuery, LocationQueryRaw } from 'vue-router'
import { rgaaCriteria } from '@/lib/rgaa'
import type { DisplayMode, FindingKind, Impact, IssueQuery, IssueReview, IssueReviewFilter, IssueSort, IssueStatus, Viewport } from '@/api'

export const impacts: Impact[] = ['critical', 'serious', 'moderate', 'minor']
export const levels = ['A', 'AA', 'AAA'] as const
export const viewports: Viewport[] = ['desktop', 'mobile']
/** The modes a finding can be found in, the default first (docs/display-modes.md). */
export const displayModes: DisplayMode[] = ['default', 'dark', 'reduced-motion', 'forced-colors']
export const kinds: FindingKind[] = ['violation', 'needsReview']
export const issueStatuses: IssueStatus[] = ['open', 'fixed', 'ignored', 'falsePositive']
export const reviews: IssueReview[] = ['problem', 'notProblem', 'later']
/** The decisions a person can give, and `pending` to take one back. */
export const reviewDecisions: IssueReviewFilter[] = [...reviews, 'pending']
/** The review filter values: undecided ones first. */
export const reviewFilters: IssueReviewFilter[] = ['pending', 'later', 'notProblem']
export const sharedValues = ['true', 'false'] as const
/** Changes since the scan before that a scan's issue list filters by. */
export const changeValues = ['new', 'reopened', 'recurring'] as const
export const sorts: IssueSort[] = ['priority', 'pages', 'impact', 'occurrences', 'rule', 'firstSeen', 'lastSeen']

/**
 * The filters that narrow the list; sort and page are not filters. The finding type is not one: the issue list shows
 * failures and the review list the results the engine could not decide on.
 */
export const filterKeys = ['impact', 'criterion', 'clause', 'rgaa', 'level', 'url', 'viewport', 'mode', 'status', 'review', 'shared', 'element', 'change', 'assignee'] as const

/** The assignee filter: `me`, `none` (unassigned) or a user's id. */
const assigneePattern = /^(me|none|[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$/i

function one(value: LocationQuery[string]): string | undefined {
  const first = Array.isArray(value) ? value[0] : value
  return typeof first === 'string' && first !== '' ? first : undefined
}

function pick<T extends string>(value: LocationQuery[string], allowed: readonly T[]): T | undefined {
  const text = one(value)
  return allowed.includes(text as T) ? (text as T) : undefined
}

/** The address bar value of the status filter that shows every status. */
export const allStatuses = 'all'

/**
 * Reads the list's filters, sort and page from the address bar, so a shared link opens the same view. Values the
 * list does not know are ignored rather than sent to the API.
 *
 * With `defaultStatus`, an address without a status shows that status, and `status=all` shows every status (an
 * undefined `status` in the result).
 */
export function readIssueQuery(query: LocationQuery, defaultStatus?: IssueStatus): IssueQuery {
  const statusName = one(query.status)
  const criterion = one(query.criterion)
  const clause = one(query.clause)
  const rgaa = one(query.rgaa)
  const assignee = one(query.assignee)
  const page = Number(one(query.page))
  return {
    impact: pick(query.impact, impacts),
    criterion: criterion && /^\d\.\d{1,2}\.\d{1,2}$/.test(criterion) ? criterion : undefined,
    clause: clause && /^\d{1,2}(\.\d{1,2}){0,4}$/.test(clause) ? clause : undefined,
    // RGAA criteria, `1.1` or `1.1,3.2`: only numbers the referential has, which the API takes.
    rgaa: rgaa && rgaa.split(',').every((number) => rgaaCriteria.some((c) => c.number === number)) ? rgaa : undefined,
    level: pick(query.level, levels),
    url: one(query.url)?.slice(0, 500),
    viewport: pick(query.viewport, viewports),
    mode: pick(query.mode, displayModes),
    status: defaultStatus && statusName === allStatuses ? undefined : (pick(query.status, issueStatuses) ?? defaultStatus),
    review: pick(query.review, reviewFilters),
    shared: pick(query.shared, sharedValues),
    element: one(query.element)?.slice(0, 500),
    change: pick(query.change, changeValues),
    assignee: assignee && assigneePattern.test(assignee) ? assignee : undefined,
    sort: pick(query.sort, sorts),
    dir: pick(query.dir, ['asc', 'desc'] as const),
    page: Number.isInteger(page) && page > 1 ? page : undefined,
  }
}

/**
 * The address bar query for `query`, without empty values. With `defaultStatus`, that status is left out and every
 * status is written as `status=all` (see {@link readIssueQuery}).
 */
export function writeIssueQuery(query: IssueQuery, defaultStatus?: IssueStatus): LocationQueryRaw {
  const status = !defaultStatus ? query.status : query.status === defaultStatus ? undefined : (query.status ?? allStatuses)
  return Object.fromEntries(
    Object.entries({ ...query, status }).filter(([, value]) => value !== undefined && value !== '').map(([key, value]) => [key, String(value)]),
  )
}

/** Rules read A to Z by default; everything else most severe, largest or newest first. */
export function defaultDirection(sort: IssueSort): 'asc' | 'desc' {
  return sort === 'rule' ? 'asc' : 'desc'
}
