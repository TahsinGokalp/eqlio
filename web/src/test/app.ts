import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { vi } from 'vitest'
import { createMemoryHistory, type Router } from 'vue-router'
import type { AccountUser, ProjectDetail, ProjectInput, ScanDetail, ScanSummary } from '@/api'
import App from '@/App.vue'
import { i18n, setLocale } from '@/i18n'
import { buildRouter } from '@/router'
import { loadSession } from '@/session'

export interface FakeApi {
  setupRequired: boolean
  user: AccountUser | null
  password: string
  projects: ProjectDetail[]
  scans: ScanSummary[]
  details: Record<string, ScanDetail>
  calls: { method: string; path: string; body?: unknown }[]
}

export const user: AccountUser = { id: '0193b0e0-0000-7000-8000-000000000001', email: 'admin@example.com' }

export const project: ProjectDetail = {
  id: '0193b0e0-0000-7000-8000-0000000000c1',
  name: 'Example site',
  baseUrl: 'https://example.com/',
  defaultLanguage: 'en',
  settings: {
    maxPages: 100,
    includePatterns: [],
    excludePatterns: ['/admin/*'],
    viewports: ['desktop'],
    wcagVersion: '2.2',
    wcagLevel: 'AA',
    concurrency: 2,
  },
  scanCount: 3,
  createdAt: '2026-11-30T10:00:00Z',
  updatedAt: '2026-11-30T10:00:00Z',
}

export const completedScan: ScanSummary = {
  id: '0193b0e0-0000-7000-8000-0000000000a1',
  projectId: project.id,
  projectName: project.name,
  url: 'https://example.com/',
  status: 'completed',
  pageTitle: 'Example Domain',
  error: null,
  issueCount: 2,
  createdAt: '2026-12-01T10:00:00Z',
  finishedAt: '2026-12-01T10:00:20Z',
}

export const failedScan: ScanSummary = {
  ...completedScan,
  id: '0193b0e0-0000-7000-8000-0000000000a2',
  url: 'https://unreachable.example/',
  status: 'failed',
  pageTitle: null,
  error: 'The page could not be opened.',
  issueCount: 0,
}

export const runningScan: ScanSummary = {
  ...completedScan,
  id: '0193b0e0-0000-7000-8000-0000000000a3',
  url: 'https://example.org/a/very/long/path/that/should/wrap/on/small/screens',
  status: 'running',
  pageTitle: null,
  issueCount: 0,
}

export const completedDetail: ScanDetail = {
  summary: completedScan,
  engineVersion: '4.11.0',
  issues: [
    {
      ruleId: 'image-alt',
      impact: 'critical',
      help: 'Images must have alternative text',
      description: 'Ensure <img> elements have alternative text or a role of none or presentation',
      helpUrl: 'https://example.com/rules/image-alt',
      tags: ['wcag2a', 'wcag111'],
      selector: 'img.logo',
      html: '<img class="logo" src="logo.png">',
    },
    {
      ruleId: 'region',
      impact: 'moderate',
      help: 'All page content should be contained by landmarks',
      description: null,
      helpUrl: null,
      tags: ['best-practice'],
      selector: 'body > p',
      html: '<p>Hello</p>',
    },
  ],
}

export function fakeApi(overrides: Partial<FakeApi> = {}): FakeApi {
  return {
    setupRequired: false,
    user,
    password: 'correct horse battery',
    projects: [structuredClone(project)],
    scans: [completedScan, failedScan, runningScan],
    details: {
      [completedScan.id]: completedDetail,
      [failedScan.id]: { summary: failedScan, engineVersion: null, issues: [] },
      [runningScan.id]: { summary: runningScan, engineVersion: null, issues: [] },
    },
    calls: [],
    ...overrides,
  }
}

function respond(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

/** A small part of the API's checks, enough to exercise server-side field errors. */
function validateProject(body: ProjectInput): Record<string, string[]> | undefined {
  const errors: Record<string, string[]> = {}
  if (!body.name?.trim()) {
    errors.name = ['Enter a name.']
  }
  if (!/^https?:\/\/[^\s]+$/.test(body.baseUrl ?? '') || body.baseUrl.includes('@')) {
    errors.baseUrl = ['Enter a full http or https address.']
  }
  if (body.settings.maxPages > 10000) {
    errors['settings.maxPages'] = ['Enter a whole number from 1 to 10000.']
  }
  return Object.keys(errors).length > 0 ? errors : undefined
}

/** Replaces `fetch` with an in-memory version of the API. */
export function installFakeApi(state: FakeApi) {
  const handler = async (input: RequestInfo | URL, init?: RequestInit) => {
    const path = typeof input === 'string' ? input : input.toString()
    const method = (init?.method ?? 'GET').toUpperCase()
    const body = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined
    state.calls.push({ method, path, body })

    if (path === '/api/session') {
      return respond(200, { setupRequired: state.setupRequired, user: state.user })
    }

    if (path === '/api/setup' && method === 'POST') {
      if (!state.setupRequired) {
        return respond(409, { title: 'Setup has already been completed.' })
      }
      state.setupRequired = false
      state.user = { ...user, email: body.email }
      return respond(201, state.user)
    }

    if (path === '/api/auth/login' && method === 'POST') {
      if (body.email === user.email && body.password === state.password) {
        state.user = user
        return respond(200, user)
      }
      return respond(401, { title: 'Sign-in failed.' })
    }

    if (!state.user) {
      return respond(401)
    }

    if (path === '/api/auth/logout' && method === 'POST') {
      state.user = null
      return respond(204)
    }

    if (path === '/api/auth/password' && method === 'POST') {
      if (body.currentPassword !== state.password) {
        return respond(400, { errors: { currentPassword: ['Incorrect password.'] } })
      }
      state.password = body.newPassword
      return respond(204)
    }

    if (path === '/api/scans' && method === 'GET') {
      return respond(200, state.scans)
    }

    if (path === '/api/projects' && method === 'GET') {
      return respond(200, state.projects.map((p) => {
        const scans = state.scans.filter((scan) => scan.projectId === p.id)
        return { id: p.id, name: p.name, baseUrl: p.baseUrl, scanCount: scans.length, lastScan: scans[0] ?? null }
      }))
    }

    if (path === '/api/projects' && method === 'POST') {
      const invalid = validateProject(body)
      if (invalid) {
        return respond(400, { errors: invalid })
      }
      const created: ProjectDetail = {
        ...body,
        id: `0193b0e0-0000-7000-8000-0000000000c${state.projects.length + 2}`,
        scanCount: 0,
        createdAt: '2026-12-01T10:00:00Z',
        updatedAt: '2026-12-01T10:00:00Z',
      }
      state.projects = [...state.projects, created]
      return respond(201, created)
    }

    const projectPath = /^\/api\/projects\/([\w-]+)(\/scans)?$/.exec(path)
    if (projectPath) {
      const found = state.projects.find((p) => p.id === projectPath[1])
      if (!found) {
        return respond(404)
      }

      if (projectPath[2] && method === 'GET') {
        return respond(200, state.scans.filter((scan) => scan.projectId === found.id))
      }

      if (projectPath[2] && method === 'POST') {
        const url = body?.url ?? found.baseUrl
        if (new URL(url, 'http://invalid').host !== new URL(found.baseUrl).host) {
          return respond(400, { errors: { url: ['Enter an address on the project host.'] } })
        }
        const scan: ScanSummary = {
          ...runningScan,
          id: '0193b0e0-0000-7000-8000-0000000000b1',
          projectId: found.id,
          projectName: found.name,
          url,
          status: 'pending',
        }
        state.scans = [scan, ...state.scans]
        state.details[scan.id] = { summary: scan, engineVersion: null, issues: [] }
        return respond(201, scan)
      }

      if (method === 'GET') {
        return respond(200, found)
      }

      if (method === 'PUT') {
        const invalid = validateProject(body)
        if (invalid) {
          return respond(400, { errors: invalid })
        }
        Object.assign(found, body)
        return respond(200, found)
      }

      if (method === 'DELETE') {
        state.projects = state.projects.filter((p) => p.id !== found.id)
        state.scans = state.scans.filter((scan) => scan.projectId !== found.id)
        return respond(204)
      }
    }

    const detail = /^\/api\/scans\/([\w-]+)$/.exec(path)
    if (detail && method === 'GET') {
      const found = state.details[detail[1]!]
      return found ? respond(200, found) : respond(404)
    }

    return respond(404)
  }

  vi.stubGlobal('fetch', vi.fn(handler))
}

export interface MountedApp {
  wrapper: VueWrapper
  router: Router
  api: FakeApi
}

/** Mounts the whole app at `path` against a fake API, attached to the document so focus and axe work. */
export async function mountApp(path: string, api: FakeApi = fakeApi()): Promise<MountedApp> {
  installFakeApi(api)
  setLocale('en')
  await loadSession(true)

  const router = buildRouter(createMemoryHistory())
  await router.push(path)
  await router.isReady()

  const host = document.createElement('div')
  document.body.appendChild(host)

  const wrapper = mount(App, { attachTo: host, global: { plugins: [i18n, router] } })
  await flushPromises()

  return { wrapper, router, api }
}

export { i18n }
