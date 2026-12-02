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

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(path, {
    ...init,
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
  })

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
