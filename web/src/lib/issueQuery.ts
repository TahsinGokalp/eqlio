import type { LocationQuery, LocationQueryRaw } from 'vue-router'
import type { FindingKind, Impact, IssueQuery, IssueSort, IssueStatus, Viewport } from '@/api'

export const impacts: Impact[] = ['critical', 'serious', 'moderate', 'minor']
export const levels = ['A', 'AA', 'AAA'] as const
export const viewports: Viewport[] = ['desktop', 'mobile']
export const kinds: FindingKind[] = ['violation', 'needsReview']
export const issueStatuses: IssueStatus[] = ['open', 'fixed', 'ignored', 'falsePositive']
export const sorts: IssueSort[] = ['pages', 'impact', 'occurrences', 'rule', 'firstSeen', 'lastSeen']

/** The filters that narrow the list; sort and page are not filters. */
export const filterKeys = ['impact', 'criterion', 'level', 'url', 'viewport', 'kind', 'status'] as const

function one(value: LocationQuery[string]): string | undefined {
  const first = Array.isArray(value) ? value[0] : value
  return typeof first === 'string' && first !== '' ? first : undefined
}

function pick<T extends string>(value: LocationQuery[string], allowed: readonly T[]): T | undefined {
  const text = one(value)
  return allowed.includes(text as T) ? (text as T) : undefined
}

/**
 * Reads the list's filters, sort and page from the address bar, so a shared link opens the same view. Values the
 * list does not know are ignored rather than sent to the API.
 */
export function readIssueQuery(query: LocationQuery): IssueQuery {
  const criterion = one(query.criterion)
  const page = Number(one(query.page))
  return {
    impact: pick(query.impact, impacts),
    criterion: criterion && /^\d\.\d{1,2}\.\d{1,2}$/.test(criterion) ? criterion : undefined,
    level: pick(query.level, levels),
    url: one(query.url)?.slice(0, 500),
    viewport: pick(query.viewport, viewports),
    kind: pick(query.kind, kinds),
    status: pick(query.status, issueStatuses),
    sort: pick(query.sort, sorts),
    dir: pick(query.dir, ['asc', 'desc'] as const),
    page: Number.isInteger(page) && page > 1 ? page : undefined,
  }
}

/** The address bar query for `query`, without empty values. */
export function writeIssueQuery(query: IssueQuery): LocationQueryRaw {
  return Object.fromEntries(
    Object.entries(query).filter(([, value]) => value !== undefined && value !== '').map(([key, value]) => [key, String(value)]),
  )
}

/** Rules read A to Z by default; everything else most severe, largest or newest first. */
export function defaultDirection(sort: IssueSort): 'asc' | 'desc' {
  return sort === 'rule' ? 'asc' : 'desc'
}
