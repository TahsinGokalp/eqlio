import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { vi } from 'vitest'
import { createMemoryHistory, type Router } from 'vue-router'
import type { AccountUser, ScanDetail, ScanSummary } from '@/api'
import App from '@/App.vue'
import { i18n, setLocale } from '@/i18n'
import { buildRouter } from '@/router'
import { loadSession } from '@/session'

export interface FakeApi {
  setupRequired: boolean
  user: AccountUser | null
  password: string
  scans: ScanSummary[]
  details: Record<string, ScanDetail>
  calls: { method: string; path: string; body?: unknown }[]
}

export const user: AccountUser = { id: '0193b0e0-0000-7000-8000-000000000001', email: 'admin@example.com' }

export const completedScan: ScanSummary = {
  id: '0193b0e0-0000-7000-8000-0000000000a1',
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

    if (path === '/api/scans' && method === 'POST') {
      if (!/^https?:\/\//.test(body.url)) {
        return respond(400, { errors: { url: ['Enter a full http or https address.'] } })
      }
      const scan: ScanSummary = { ...runningScan, id: '0193b0e0-0000-7000-8000-0000000000b1', url: body.url, status: 'pending' }
      state.scans = [scan, ...state.scans]
      state.details[scan.id] = { summary: scan, engineVersion: null, issues: [] }
      return respond(201, scan)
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
