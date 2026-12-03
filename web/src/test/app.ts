import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { vi } from 'vitest'
import { createMemoryHistory, type Router } from 'vue-router'
import type { AccountUser, ProjectDetail, ProjectInput, ScanDetail, ScanPage, ScanSummary } from '@/api'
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
    useSitemap: true,
    followLinks: true,
    maxDepth: 10,
    respectRobotsTxt: true,
    requestDelayMs: 500,
    includePatterns: [],
    excludePatterns: ['/admin/*'],
    viewports: ['desktop'],
    wcagVersion: '2.2',
    wcagLevel: 'AA',
    concurrency: 2,
    fullPageScreenshots: false,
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
  mode: 'site',
  status: 'completed',
  pageTitle: 'Example Domain',
  error: null,
  issueCount: 2,
  needsReviewCount: 1,
  pageCount: 3,
  pagesDone: 3,
  limitReached: true,
  cancelRequested: false,
  createdAt: '2026-12-01T10:00:00Z',
  finishedAt: '2026-12-01T10:00:20Z',
}

export const failedScan: ScanSummary = {
  ...completedScan,
  id: '0193b0e0-0000-7000-8000-0000000000a2',
  url: 'https://unreachable.example/',
  mode: 'page',
  status: 'failed',
  pageTitle: null,
  error: 'The page could not be opened.',
  issueCount: 0,
  needsReviewCount: 0,
  pageCount: 1,
  pagesDone: 1,
  limitReached: false,
}

export const runningScan: ScanSummary = {
  ...completedScan,
  id: '0193b0e0-0000-7000-8000-0000000000a3',
  url: 'https://example.org/a/very/long/path/that/should/wrap/on/small/screens',
  status: 'running',
  pageTitle: null,
  issueCount: 1,
  needsReviewCount: 0,
  pageCount: 10,
  pagesDone: 4,
  limitReached: false,
}

export const cancelledScan: ScanSummary = {
  ...completedScan,
  id: '0193b0e0-0000-7000-8000-0000000000a4',
  status: 'cancelled',
  pageCount: 2,
  pagesDone: 2,
  limitReached: false,
}

const page = (id: number, url: string, extra: Partial<ScanPage> = {}): ScanPage => ({
  id,
  url,
  finalUrl: null,
  status: 'completed',
  reason: null,
  httpStatus: 200,
  title: null,
  error: null,
  depth: id === 1 ? 0 : 1,
  viewports: (extra.status ?? 'completed') === 'completed' ? ['desktop', 'mobile'] : [],
  issueCount: 0,
  hasScreenshot: false,
  ...extra,
})

export const completedDetail: ScanDetail = {
  summary: completedScan,
  engineVersion: '4.11.0',
  viewports: ['desktop', 'mobile'],
  pages: [
    page(1, 'https://example.com/', { title: 'Example Domain', issueCount: 1, hasScreenshot: true }),
    page(2, 'https://example.com/about', { title: 'About us', issueCount: 1, finalUrl: 'https://example.com/about/' }),
    page(3, 'https://example.com/private/', { status: 'skipped', reason: 'robots', httpStatus: null, error: 'The site’s robots.txt does not allow this address.' }),
    page(4, 'https://example.com/missing', { status: 'failed', reason: 'httpError', httpStatus: 404, error: 'The page answered with HTTP status 404.' }),
  ],
  issues: [
    {
      id: 11,
      pageId: 1,
      ruleId: 'image-alt',
      impact: 'critical',
      help: 'Images must have alternative text',
      description: 'Ensure <img> elements have alternative text or a role of none or presentation',
      helpUrl: 'https://example.com/rules/image-alt',
      kind: 'violation',
      bestPractice: false,
      criteria: [{ number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0' }],
      viewports: ['desktop', 'mobile'],
      selector: 'img.logo',
      html: '<img class="logo" src="logo.png">',
      hasScreenshot: true,
      screenshotSkip: null,
    },
    {
      id: 12,
      pageId: 2,
      ruleId: 'region',
      impact: 'moderate',
      help: 'All page content should be contained by landmarks',
      description: null,
      helpUrl: null,
      kind: 'violation',
      bestPractice: true,
      criteria: [],
      viewports: ['mobile'],
      selector: 'body > p',
      html: '<p>Hello</p>',
      hasScreenshot: false,
      screenshotSkip: 'hidden',
    },
    {
      id: 13,
      pageId: 1,
      kind: 'needsReview',
      ruleId: 'color-contrast',
      impact: 'serious',
      help: 'Elements must meet minimum color contrast ratio thresholds',
      description: null,
      helpUrl: null,
      bestPractice: false,
      criteria: [{ number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', version: '2.0' }],
      viewports: ['desktop'],
      selector: 'header > p',
      html: '<p>On a picture</p>',
      hasScreenshot: false,
      screenshotSkip: null,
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
      [failedScan.id]: {
        summary: failedScan,
        engineVersion: null,
        viewports: ['desktop'],
        pages: [page(1, failedScan.url, { status: 'failed', reason: 'loadFailed', httpStatus: null, error: failedScan.error })],
        issues: [],
      },
      [runningScan.id]: {
        summary: runningScan,
        engineVersion: '4.11.0',
        viewports: ['desktop', 'mobile'],
        pages: [
          // The start page did not load at the mobile size.
          page(1, 'https://example.org/', { title: 'Start', issueCount: 1, viewports: ['desktop'] }),
          page(2, 'https://example.org/a', { status: 'running', httpStatus: null }),
          page(3, 'https://example.org/b', { status: 'queued', httpStatus: null }),
        ],
        issues: [{ ...completedDetail.issues[0]!, pageId: 1, viewports: ['desktop'] }],
      },
      [cancelledScan.id]: {
        summary: cancelledScan,
        engineVersion: '4.11.0',
        viewports: ['desktop'],
        pages: [
          page(1, 'https://example.com/', { title: 'Example Domain' }),
          page(2, 'https://example.com/a', { status: 'cancelled', httpStatus: null }),
        ],
        issues: [],
      },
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
    const path = (typeof input === 'string' ? input : input.toString()).split('?')[0]!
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
          mode: body?.url ? 'page' : 'site',
          status: 'pending',
          issueCount: 0,
          pageCount: 0,
          pagesDone: 0,
        }
        state.scans = [scan, ...state.scans]
        state.details[scan.id] = { summary: scan, engineVersion: null, viewports: ['desktop', 'mobile'], pages: [], issues: [] }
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

    const cancel = /^\/api\/scans\/([\w-]+)\/cancel$/.exec(path)
    if (cancel && method === 'POST') {
      const found = state.details[cancel[1]!]
      if (!found) {
        return respond(404)
      }
      if (found.summary.status !== 'pending' && found.summary.status !== 'running') {
        return respond(409)
      }
      found.summary =
        found.summary.status === 'pending'
          ? { ...found.summary, status: 'cancelled', cancelRequested: true }
          : { ...found.summary, cancelRequested: true }
      return respond(202, found.summary)
    }

    const detail = /^\/api\/scans\/([\w-]+)$/.exec(path)
    if (detail && method === 'GET') {
      const found = state.details[detail[1]!]
      return found ? respond(200, found) : respond(404)
    }

    if (detail && method === 'DELETE') {
      const found = state.details[detail[1]!]
      if (!found) {
        return respond(404)
      }

      delete state.details[detail[1]!]
      state.scans = state.scans.filter((scan) => scan.id !== detail[1])
      return respond(204)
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
