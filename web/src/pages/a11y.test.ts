import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { aiSettings, cancelledScan, cloudProvider, completedScan, failedScan, fakeApi, mountApp, project, runningScan } from '@/test/app'

const pages = [
  { name: 'sign-in', path: '/login', api: () => fakeApi({ user: null }) },
  { name: 'first-run setup', path: '/setup', api: () => fakeApi({ user: null, setupRequired: true }) },
  { name: 'projects', path: '/', api: () => fakeApi() },
  { name: 'projects, empty', path: '/', api: () => fakeApi({ projects: [], scans: [] }) },
  { name: 'new project', path: '/projects/new', api: () => fakeApi() },
  { name: 'edit project', path: `/projects/${project.id}/edit`, api: () => fakeApi() },
  { name: 'project', path: `/projects/${project.id}`, api: () => fakeApi() },
  { name: 'project, no scans', path: `/projects/${project.id}`, api: () => fakeApi({ scans: [] }) },
  { name: 'unknown project', path: '/projects/0193b0e0-0000-7000-8000-00000000ffff', api: () => fakeApi() },
  { name: 'scans', path: '/scans', api: () => fakeApi() },
  { name: 'scans, empty', path: '/scans', api: () => fakeApi({ scans: [] }) },
  { name: 'results with issues', path: `/scans/${completedScan.id}`, api: () => fakeApi() },
  { name: 'failed scan', path: `/scans/${failedScan.id}`, api: () => fakeApi() },
  { name: 'running scan', path: `/scans/${runningScan.id}`, api: () => fakeApi() },
  { name: 'cancelled scan', path: `/scans/${cancelledScan.id}`, api: () => fakeApi() },
  { name: 'unknown scan', path: '/scans/0193b0e0-0000-7000-8000-00000000ffff', api: () => fakeApi() },
  { name: 'project issues', path: `/projects/${project.id}/issues`, api: () => fakeApi() },
  { name: 'project issues, filtered to none', path: `/projects/${project.id}/issues?level=AAA&sort=rule&dir=asc`, api: () => fakeApi() },
  { name: 'project issues, none', path: `/projects/${project.id}/issues`, api: () => fakeApi({ issues: [] }) },
  { name: 'scan issues', path: `/scans/${completedScan.id}/issues`, api: () => fakeApi() },
  { name: 'unknown issue list', path: '/projects/0193b0e0-0000-7000-8000-00000000ffff/issues', api: () => fakeApi() },
  { name: 'issue', path: '/issues/101', api: () => fakeApi() },
  { name: 'unknown issue', path: '/issues/999', api: () => fakeApi() },
  { name: 'AI settings', path: '/settings/ai', api: () => fakeApi() },
  { name: 'AI settings, no providers', path: '/settings/ai', api: () => fakeApi({ ai: aiSettings(false), aiUsage: { since: '', totals: [] } }) },
  { name: 'new AI provider', path: '/settings/ai/providers/new', api: () => fakeApi() },
  { name: 'edit AI provider', path: `/settings/ai/providers/${cloudProvider.id}/edit`, api: () => fakeApi() },
  { name: 'appearance', path: '/settings/appearance', api: () => fakeApi() },
  { name: 'appearance, own colour', path: '/settings/appearance', api: () => fakeApi({ appearance: { palette: 'custom', customColor: '#7a1fa2' } }) },
  { name: 'page not found', path: '/no/such/page', api: () => fakeApi() },
]

describe.each(['light', 'dark'] as const)('axe in the %s theme', (theme) => {
  it.each(pages)('$name has no violations', async ({ path, api }) => {
    localStorage.setItem('eqlio.theme', theme)
    document.documentElement.classList.toggle('dark', theme === 'dark')

    const { wrapper } = await mountApp(path, api())
    await flushPromises()

    expect(await axeViolations()).toEqual([])
    wrapper.unmount()
  })
})
