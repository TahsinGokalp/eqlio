import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { compareClauses, criterionLabel, itemTitle } from '@/lib/en301549'
import { audit, fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'

const pages = [{ url: 'https://example.com/', title: 'Home', pageType: 'home' as const, reason: 'suggested' as const, note: null }]
const enAudit = (version = '3.2.1') =>
  audit({
    standard: 'en301549',
    checklistVersion: version,
    wcagVersion: version === '3.2.1' ? '2.1' : '2.2',
    status: 'inProgress',
    sample: { scanId: null, seed: null, randomCount: null, frozenAt: '2026-12-04T11:00:00Z', frozenBy: 'admin@example.com', pages, changes: [] },
  })
const base = `/projects/${project.id}/audits/${audit().id}`

describe('EN 301 549', { timeout: 30_000 }, () => {
  it('names clauses and orders them part by part', () => {
    expect(['12.1', '9.1.4.10', '10', '9.1.4.3', '9.7'].sort(compareClauses)).toEqual(['9.1.4.3', '9.1.4.10', '9.7', '10', '12.1'])
    expect(itemTitle({ number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', clause: '9.1.4.3' })).toBe('9.1.4.3 · WCAG 1.4.3 Contrast (Minimum)')
    expect(itemTitle({ number: '12.1.1', name: 'Accessibility and compatibility features', level: '', clause: '12.1.1' })).toBe(
      '12.1.1 Accessibility and compatibility features',
    )
    expect(itemTitle({ number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', clause: null })).toBe('1.4.3 Contrast (Minimum)')
    expect(criterionLabel({ number: '1.4.3', name: 'Contrast', level: 'AA', en301549: '9.1.4.3' })).toBe('1.4.3 (AA) · EN 9.1.4.3')
    expect(criterionLabel({ number: '1.4.6', name: 'Contrast (Enhanced)', level: 'AAA', en301549: null })).toBe('1.4.6 (AAA)')
    expect(criterionLabel({ number: '12.1.1', name: 'Features', level: '', en301549: '12.1.1' })).toBe('EN 12.1.1')
  })

  it('is chosen when an audit is started, with its version deciding the WCAG version', async () => {
    const api = fakeApi()
    const { wrapper, router } = await mountApp(`/projects/${project.id}/audits`, api)
    await wrapper.find('#audit-new-name').setValue('European audit')
    await wrapper.find('#audit-new-standard-2').setValue(true)
    await flushPromises()
    expect(wrapper.find('#audit-new-version').exists()).toBe(false)
    expect(wrapper.find('[data-testid="audit-new-en-fixed-level"]').exists()).toBe(true)
    const versions = wrapper.findAll('input[name="audit-new-en-version"]')
    expect(versions.map((input) => input.attributes('value'))).toEqual(['3.2.1', '4.1.1'])
    expect((versions[0]!.element as HTMLInputElement).checked).toBe(true)
    expect(wrapper.text()).toContain('V3.2.1 (WCAG 2.1) – cited in the Official Journal of the EU')
    expect(wrapper.text()).toContain('V4.1.1 (WCAG 2.2) – not yet cited in the Official Journal of the EU')
    expect(await axeViolations()).toEqual([])

    await versions[1]!.setValue(true)
    await wrapper.find('[data-testid="audit-new-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'POST' && call.path === `/api/projects/${project.id}/audits`)?.body).toMatchObject({
      name: 'European audit',
      standard: 'en301549',
      checklistVersion: '4.1.1',
      wcagVersion: '2.2',
      wcagLevel: 'AA',
    })
    expect(router.currentRoute.value.name).toBe('audit')
    expect(wrapper.find('[data-testid="audit-summary"]').text()).toContain('EN 301 549 V4.1.1')
    expect(wrapper.find('[data-testid="audit-en-fixed-level"]').text()).toContain('WCAG 2.2 Level AA')
  })

  it('shows the checklist and the results table in clause order with the clauses checked by hand', async () => {
    const api = fakeApi({ audits: { [project.id]: [enAudit()] } })
    const { wrapper } = await mountApp(`${base}/checklist`, api)
    const items = wrapper.findAll('[data-testid="checklist-item"]')
    expect(items.map((item) => item.find('h3 a').text())).toEqual([
      '9.1.1.1 · WCAG 1.1.1 Non-text Content',
      '9.1.4.3 · WCAG 1.4.3 Contrast (Minimum)',
      '9.2.1.2 · WCAG 2.1.2 No Keyboard Trap',
      '12.1.1 Accessibility and compatibility features',
    ])
    expect(items[3]!.text()).toContain('Checked by hand only, no WCAG counterpart')
    expect(await axeViolations()).toEqual([])

    await items[3]!.find('h3 a').trigger('click')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('12.1.1 Accessibility and compatibility features')
    expect(wrapper.find('[data-testid="criterion-guide"]').text()).toContain('has no WCAG counterpart')
    expect(await axeViolations()).toEqual([])
    wrapper.unmount()

    const results = await mountApp(`${base}/results`, fakeApi({ audits: { [project.id]: [enAudit()] } }))
    const table = results.wrapper.find('[data-testid="audit-results-table"]')
    expect(table.find('thead th').text()).toBe('EN 301 549 clause')
    expect(results.wrapper.text()).toContain('EN 301 549 V3.2.1 · WCAG 2.1 AA')
    expect(results.wrapper.findAll('[data-testid="audit-results-row"]').at(-1)!.find('th').text()).toContain('12.1.1 Accessibility and compatibility features')
    expect(await axeViolations()).toEqual([])
  })

  it('reads in Turkish and German', async () => {
    const { wrapper } = await mountApp(`${base}/results`, fakeApi({ audits: { [project.id]: [enAudit()] } }))
    for (const [locale, clause, manual] of [
      ['tr', 'EN 301 549 maddesi', 'Yalnızca elle denetlenir, WCAG karşılığı yok'],
      ['de', 'Abschnitt der EN 301 549', 'Nur manuell geprüft, keine Entsprechung in WCAG'],
    ] as const) {
      await setLocale(locale)
      await flushPromises()
      expect(wrapper.find('[data-testid="audit-results-table"] thead th').text()).toBe(clause)
      expect(wrapper.text()).toContain(manual)
      expect(await axeViolations()).toEqual([])
    }
    await setLocale('en')
  })

  it('shows the clause of each issue and filters the issue list by clause', async () => {
    const { wrapper, api, router } = await mountApp(`/projects/${project.id}/issues`)
    expect(wrapper.findAll('[data-testid="issue-row"]')[0]!.text()).toContain('1.1.1 (A) · EN 9.1.1.1')
    expect(wrapper.find('#filter-clause').findAll('option').map((o) => o.text())).toEqual([
      'All clauses',
      '9.1.1.1 (WCAG 1.1.1 Non-text Content)',
      '9.1.4.3 (WCAG 1.4.3 Contrast (Minimum))',
    ])
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#filter-clause').setValue('9.1.1.1')
    await flushPromises()
    expect(router.currentRoute.value.query).toMatchObject({ clause: '9.1.1.1' })
    const call = [...api.calls].reverse().find((c) => c.method === 'GET' && c.path.startsWith(`/api/projects/${project.id}/issues`))!
    expect(new URL(call.path, 'http://localhost').searchParams.get('clause')).toBe('9.1.1.1')
    expect(wrapper.findAll('[data-testid="issue-row"] a').map((a) => a.text())).toEqual(['Images must have alternative text'])
  })
})
