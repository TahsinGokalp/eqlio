import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { aiSettings, audit, cancelledScan, cloudProvider, completedScan, exampleTrend, failedScan, fakeApi, mountApp, project, runningScan, trendPoint } from '@/test/app'

const pages = [
  { name: 'sign-in', path: '/login', api: () => fakeApi({ user: null }) },
  { name: 'first-run setup', path: '/setup', api: () => fakeApi({ user: null, setupRequired: true }) },
  { name: 'projects', path: '/', api: () => fakeApi() },
  { name: 'projects, empty', path: '/', api: () => fakeApi({ projects: [], scans: [] }) },
  { name: 'new project', path: '/projects/new', api: () => fakeApi() },
  { name: 'edit project', path: `/projects/${project.id}/edit`, api: () => fakeApi() },
  { name: 'project', path: `/projects/${project.id}`, api: () => fakeApi() },
  { name: 'project, no scans', path: `/projects/${project.id}`, api: () => fakeApi({ scans: [], trends: {} }) },
  { name: 'project, one scan in the trend', path: `/projects/${project.id}`, api: () => fakeApi({ trends: { [project.id]: exampleTrend([trendPoint(10, 42, [1, 0, 0, 0], null)]) } }) },
  {
    name: 'project, trend across formula versions',
    path: `/projects/${project.id}`,
    api: () => fakeApi({ trends: { [project.id]: exampleTrend([trendPoint(10, 42, [1, 0, 0, 0], null, { score: { value: 42, version: 1, issues: { critical: 1, serious: 0, moderate: 0, minor: 0 } } }), trendPoint(12, 60, [0, 1, 0, 0], [1, 0, 1], { score: { value: 60, version: 2, issues: { critical: 0, serious: 1, moderate: 0, minor: 0 } } })]) } }),
  },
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
  { name: 'audits', path: `/projects/${project.id}/audits`, api: () => fakeApi({ audits: { [project.id]: [audit()] } }) },
  {
    name: 'audit with a frozen sample',
    path: `/projects/${project.id}/audits/${audit().id}`,
    api: () =>
      fakeApi({
        audits: {
          [project.id]: [
            audit({
              status: 'inProgress',
              sample: {
                scanId: completedScan.id,
                seed: 7,
                randomCount: 1,
                frozenAt: '2026-12-04T11:00:00Z',
                frozenBy: 'admin@example.com',
                pages: [{ url: 'https://example.com/', title: 'Home', pageType: 'home', reason: 'suggested', note: 'Start' }],
                changes: [{ kind: 'added', url: 'https://example.com/', pageType: 'home', reason: 'suggested', user: null, changedAt: '2026-12-04T12:00:00Z' }],
              },
            }),
          ],
        },
      }),
  },
  {
    name: 'audit checklist',
    path: `/projects/${project.id}/audits/${audit().id}/checklist`,
    api: () => fakeApi({ audits: { [project.id]: [audit({ sample: { ...audit().sample, pages: [{ url: 'https://example.com/', title: 'Home', pageType: 'home', reason: 'suggested', note: null }] } })] } }),
  },
  {
    name: 'audit criterion',
    path: `/projects/${project.id}/audits/${audit().id}/criteria/1.1.1`,
    api: () => fakeApi({ audits: { [project.id]: [audit({ sample: { ...audit().sample, pages: [{ url: 'https://example.com/', title: 'Home', pageType: 'home', reason: 'suggested', note: null }] } })] } }),
  },
  { name: 'colour contrast tool', path: '/tools/colors?c=777777&c=ffffff&c=d32f2f&c=388e3c', api: () => fakeApi() },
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
