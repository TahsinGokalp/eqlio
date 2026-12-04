import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { audit, fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'

const pages = [
  { url: 'https://example.com/', title: 'Home', pageType: 'home' as const, reason: 'suggested' as const, note: null },
  { url: 'https://example.com/contact', title: 'Contact us', pageType: 'contact' as const, reason: 'suggested' as const, note: null },
]
const sampled = () =>
  audit({ status: 'inProgress', sample: { scanId: null, seed: null, randomCount: null, frozenAt: '2026-12-04T11:00:00Z', frozenBy: 'admin@example.com', pages, changes: [] } })
const resultsPath = `/projects/${project.id}/audits/${audit().id}/results`
const row = (wrapper: Awaited<ReturnType<typeof mountApp>>['wrapper'], index: number) => wrapper.findAll('[data-testid="audit-results-row"]')[index]!

describe('audit results by criterion', { timeout: 30_000 }, () => {
  it('is opened from the audit and shows the automated and manual result side by side', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper, router } = await mountApp(`/projects/${project.id}/audits/${audit().id}`, api)
    await wrapper.find('[data-testid="audit-results-link"] a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('audit-results')
    expect(wrapper.find('h1').text()).toBe('Results by criterion: Spring audit')
    expect(wrapper.find('[data-testid="audit-results-notice"]').text()).toContain('not a statement of conformance')

    const table = wrapper.find('[data-testid="audit-results-table"]')
    expect(table.find('caption').text()).toBe('Success criteria with automated result, manual result, status and evidence')
    expect(table.findAll('thead th').map((th) => th.text())).toEqual(['Success criterion', 'Automated result', 'Manual result', 'Status', 'Evidence'])
    expect(row(wrapper, 0).find('th[scope="row"]').text()).toContain('1.1.1 Non-text Content')
    expect(row(wrapper, 0).find('[data-testid="audit-results-automated"]').text()).toBe('2 failures found')
    expect(row(wrapper, 0).find('[data-testid="audit-results-manual"]').text()).toContain('Not checked')
    expect(row(wrapper, 2).find('[data-testid="audit-results-automated"]').text()).toBe('Not covered: no rule checks it')
    expect(wrapper.find('[data-testid="audit-results-met"]').text()).toBe(
      'No share of criteria met is given while 3 success criteria are not evaluated.',
    )
    expect(await axeViolations()).toEqual([])
  })

  it('never shows a criterion as passed without a manual result, even when the scan found nothing', async () => {
    const api = fakeApi({
      audits: { [project.id]: [sampled()] },
      auditResults: {
        [audit().id]: [
          { criterion: '1.4.3', pageUrl: 'https://example.com/', outcome: 'pass', note: null, updatedBy: 'admin@example.com', updatedAt: '2026-12-04T11:00:00Z' },
        ],
      },
    })
    const { wrapper } = await mountApp(resultsPath, api)
    // 1.4.3: no failure found by the rules, one page passed and one still open: not evaluated.
    const contrast = row(wrapper, 1)
    expect(contrast.find('[data-testid="audit-results-automated"]').text()).toContain('No failures found by the rules that check it')
    expect(contrast.find('[data-testid="criterion-status"]').text()).toBe('Not evaluated')
    expect(contrast.find('[data-testid="audit-results-manual"]').text()).toContain('Pages checked: 1 of 2; failed on 0')
    expect(wrapper.find('[data-testid="audit-results-count-passed"]').text()).toBe('0')
    expect(wrapper.find('[data-testid="audit-results-count-notEvaluated"]').text()).toBe('3')

    await wrapper.find('#audit-results-filter').setValue('passed')
    expect(wrapper.findAll('[data-testid="audit-results-row"]')).toHaveLength(0)
    expect(wrapper.find('[data-testid="audit-results-shown"]').text()).toBe('0 of 3 criteria shown')
  })

  it('gives the share of criteria met once every criterion is evaluated, and lists evidence', async () => {
    const at = '2026-12-04T11:00:00Z'
    const api = fakeApi({
      audits: { [project.id]: [sampled()] },
      auditResults: {
        [audit().id]: [
          { criterion: '1.1.1', pageUrl: 'https://example.com/', outcome: 'fail', note: null, updatedBy: null, updatedAt: at },
          { criterion: '1.4.3', pageUrl: null, outcome: 'pass', note: 'Checked with a contrast tool', updatedBy: null, updatedAt: at },
          { criterion: '2.1.2', pageUrl: null, outcome: 'notApplicable', note: null, updatedBy: null, updatedAt: at },
        ],
      },
      auditEvidence: {
        [audit().id]: [
          { id: 7, criterion: '1.1.1', kind: 'screenshot', pageUrl: 'https://example.com/', value: 'logo.png', note: 'No alt text', contentType: 'image/png', fileSize: 10, createdBy: null, createdAt: at },
          { id: 8, criterion: '1.1.1', kind: 'url', pageUrl: null, value: 'https://example.com/recording', note: null, contentType: null, fileSize: null, createdBy: null, createdAt: at },
        ] as never,
      },
    })
    const { wrapper } = await mountApp(resultsPath, api)
    expect(wrapper.find('[data-testid="audit-results-met"]').text()).toBe('In this audit 66 % of the success criteria passed or are not applicable.')
    expect(row(wrapper, 0).find('[data-testid="criterion-status"]').text()).toBe('Failed')
    expect(row(wrapper, 1).find('[data-testid="criterion-status"]').text()).toBe('Passed')
    expect(row(wrapper, 1).text()).toContain('Checked with a contrast tool')
    const links = row(wrapper, 0).findAll('a')
    expect(links[1]!.text()).toBe('Screenshot: logo.png')
    expect(links[1]!.attributes('href')).toBe(`/api/projects/${project.id}/audits/${audit().id}/evidence/7/file`)
    expect(links[2]!.attributes('href')).toBe('https://example.com/recording')
    expect(await axeViolations()).toEqual([])
  })

  it('offers CSV and JSON downloads and audit reports in any language', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(resultsPath, api)
    expect(wrapper.find('[data-testid="audit-results-csv"]').attributes('href')).toBe(
      `/api/projects/${project.id}/audits/${audit().id}/table/export?format=csv&lang=en`,
    )
    expect(wrapper.find('[data-testid="audit-results-json"]').attributes('href')).toContain('format=json')

    await wrapper.find('[data-testid="report-language"]').setValue('de')
    await wrapper.find('[data-testid="audit-reports"] form').trigger('submit')
    await flushPromises()
    const created = api.calls.filter((c) => c.method === 'POST' && c.path.endsWith('/reports')).at(-1)
    expect(created?.body).toEqual({ lang: 'de', kind: 'results' })
    expect(wrapper.find('[data-testid="report-pdf"]').attributes('href')).toBe('/api/audit-reports/0193b0e0-0000-7000-9000-000000000001/pdf')
    expect(await axeViolations()).toEqual([])
  })

  it('is written in Turkish and German too', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(resultsPath, api)
    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Ölçüte göre sonuçlar: Spring audit')
    expect(wrapper.find('thead').text()).toContain('Elle sonuç')
    expect(row(wrapper, 1).find('[data-testid="criterion-status"]').text()).toBe('Değerlendirilmedi')
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('thead').text()).toContain('Automatisches Ergebnis')
    expect(row(wrapper, 1).find('[data-testid="criterion-status"]').text()).toBe('Nicht bewertet')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})
