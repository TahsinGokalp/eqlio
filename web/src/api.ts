export type ScanStatus = 'pending' | 'running' | 'completed' | 'failed'

export interface ScanSummary {
  id: string
  url: string
  status: ScanStatus
  pageTitle: string | null
  error: string | null
  issueCount: number
  createdAt: string
  finishedAt: string | null
}

export interface ScanIssue {
  ruleId: string
  impact: 'critical' | 'serious' | 'moderate' | 'minor'
  help: string
  description: string | null
  helpUrl: string | null
  tags: string[]
  selector: string | null
  html: string | null
}

export interface ScanDetail {
  summary: ScanSummary
  engineVersion: string | null
  issues: ScanIssue[]
}

export class ValidationError extends Error {}

export class UnauthorizedError extends Error {}

/** The API hands out a request token in this cookie; changes must echo it in the header below. */
const requestTokenCookie = 'XSRF-TOKEN'
const requestTokenHeader = 'X-XSRF-TOKEN'

function requestToken(): string | undefined {
  const prefix = `${requestTokenCookie}=`
  const cookie = document.cookie.split('; ').find((part) => part.startsWith(prefix))
  return cookie ? decodeURIComponent(cookie.slice(prefix.length)) : undefined
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json', Accept: 'application/json' }
  const method = (init?.method ?? 'GET').toUpperCase()
  const token = requestToken()
  if (method !== 'GET' && method !== 'HEAD' && token) {
    headers[requestTokenHeader] = token
  }

  const response = await fetch(path, { ...init, credentials: 'same-origin', headers })

  if (response.status === 401) {
    throw new UnauthorizedError()
  }

  if (response.status === 400) {
    throw new ValidationError()
  }

  if (!response.ok) {
    throw new Error(`Request failed with status ${response.status}`)
  }

  return (await response.json()) as T
}

export const api = {
  listScans: () => request<ScanSummary[]>('/api/scans'),
  getScan: (id: string) => request<ScanDetail>(`/api/scans/${id}`),
  createScan: (url: string) =>
    request<ScanSummary>('/api/scans', { method: 'POST', body: JSON.stringify({ url }) }),
}
