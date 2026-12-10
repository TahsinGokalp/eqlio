import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { criterionLabel, isManualClause } from '@/lib/en301549'
import { readIssueQuery } from '@/lib/issueQuery'
import { findRgaa, rgaaCriteria, rgaaTextParts } from '@/lib/rgaa'
import { audit, fakeApi, issueGroups, mountApp, project, type StoredResult } from '@/test/app'
import { axeViolations } from '@/test/axe'

const pages = [
  { url: 'https://example.com/', title: 'Home', pageType: 'home' as const, reason: 'suggested' as const, note: null },
  { url: 'https://example.com/contact', title: 'Contact', pageType: 'contact' as const, reason: 'suggested' as const, note: null },
]
const rgaaAudit = (overrides: Parameters<typeof audit>[0] = {}) =>
  audit({
    standard: 'rgaa',
    checklistVersion: '4.1.2',
    wcagVersion: '2.1',
    status: 'inProgress',
    sample: { scanId: null, seed: null, randomCount: null, frozenAt: '2026-12-04T11:00:00Z', frozenBy: 'admin@example.com', pages, changes: [] },
    ...overrides,
  })
const base = `/projects/${project.id}/audits/${audit().id}`

/** Criterion 1.1 fails on the home page; 3.2 is met as a whole; 11.1 is met on the home page and does not apply to the contact page. */
function results(): StoredResult[] {
  const result = (criterion: string, pageUrl: string | null, outcome: StoredResult['outcome']): StoredResult => ({
    criterion,
    pageUrl,
    outcome,
    note: null,
    updatedBy: 'admin@example.com',
    updatedAt: '2026-12-05T10:00:00Z',
  })
  return [
    result('RGAA-1.1', pages[0]!.url, 'fail'),
    result('RGAA-1.1', pages[1]!.url, 'pass'),
    result('RGAA-3.2', null, 'pass'),
    result('RGAA-11.1', pages[0]!.url, 'pass'),
    result('RGAA-11.1', pages[1]!.url, 'notApplicable'),
  ]
}

describe('RGAA', { timeout: 30_000 }, () => {
  it('reads its criteria and tests from the referential', () => {
    expect(rgaaCriteria).toHaveLength(106)
    expect(findRgaa('RGAA-1.1')?.wcag).toEqual(['1.1.1'])
    expect(findRgaa('13.12')).toBeDefined()
    expect(findRgaa('14.1')).toBeUndefined()
    expect(rgaaTextParts('Chaque image (balise `<img>`) a-t-elle une alternative ?')).toEqual([
      { code: false, text: 'Chaque image (balise ' },
      { code: true, text: '<img>' },
      { code: false, text: ') a-t-elle une alternative ?' },
    ])
    expect(isManualClause({ number: 'RGAA-1.1', name: 'Question', level: '', clause: null, step: '1.1' })).toBe(false)
    expect(criterionLabel({ number: 'RGAA-1.1', name: 'Question', level: '' })).toBe('RGAA 1.1')
    expect(readIssueQuery({ rgaa: '1.1,3.2' }).rgaa).toBe('1.1,3.2')
    expect(readIssueQuery({ rgaa: '1.1,14.1' }).rgaa).toBeUndefined()
  })

  it('is chosen when an audit is started, with WCAG 2.1 A and AA and no version to choose', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/projects/${project.id}/audits`, api)
    await wrapper.find('#audit-new-name').setValue('RGAA audit')
    await wrapper.find('#audit-new-standard-4').setValue(true)
    await flushPromises()
    expect(wrapper.find('label[for="audit-new-standard-4"]').text()).toContain('RGAA (France')
    expect(wrapper.find('#audit-new-version').exists()).toBe(false)
    expect(wrapper.find('#audit-new-level').exists()).toBe(false)
    expect(wrapper.find('input[name="audit-new-en-version"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="audit-new-rgaa-fixed-level"]').text()).toBe('The RGAA 4.1.2 is audited against WCAG 2.1, Levels A and AA.')
    expect(wrapper.find('[data-testid="audit-new-rgaa-note"]').text()).toContain('no certification or label')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="audit-new-form"]').trigger('submit')
    await flushPromises()
    const body = api.calls.find((call) => call.method === 'POST' && call.path === `/api/projects/${project.id}/audits`)?.body
    expect(body).toMatchObject({ standard: 'rgaa', wcagVersion: '2.1', wcagLevel: 'AA' })
    expect(body).not.toHaveProperty('checklistVersion')
    expect(wrapper.find('[data-testid="audit-summary"]').text()).toContain('RGAA 4.1.2 (France)')
    expect(wrapper.find('[data-testid="audit-rgaa-fixed-level"]').text()).toBe('The RGAA 4.1.2 is audited against WCAG 2.1, Levels A and AA.')
    expect(await axeViolations()).toEqual([])
  })

  it('lists the criteria with their French question and shows a criterion’s tests', async () => {
    const { wrapper } = await mountApp(`${base}/checklist`, fakeApi({ audits: { [project.id]: [rgaaAudit()] } }))
    const items = wrapper.findAll('[data-testid="checklist-item"]')
    expect(items.map((item) => item.find('h3 a').text())).toEqual([
      `1.1 ${findRgaa('1.1')!.title}`,
      `3.2 ${findRgaa('3.2')!.title}`,
      `11.1 ${findRgaa('11.1')!.title}`,
    ])
    // The questions are French; the interface is not.
    expect(items[0]!.find('[data-testid="rgaa-name"]').attributes('lang')).toBe('fr')
    expect(items[0]!.text()).toContain('WCAG 1.1.1')
    expect(items[0]!.text()).not.toContain('Checked by hand only')
    expect(await axeViolations()).toEqual([])

    await items[0]!.find('h3 a').trigger('click')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe(`1.1 ${findRgaa('1.1')!.title}`)
    expect(wrapper.find('h1 [lang="fr"]').exists()).toBe(true)
    const section = wrapper.find('[data-testid="criterion-rgaa"]')
    expect(section.find('[data-testid="criterion-rgaa-topic"]').text()).toBe('Topic 1: Images')
    const tests = section.findAll('[data-testid="criterion-rgaa-tests"] > li')
    expect(tests).toHaveLength(findRgaa('1.1')!.tests.length)
    expect(tests[0]!.text()).toContain('Test 1.1.1')
    expect(tests[0]!.find('[lang="fr"] code').text()).toBe('<img>')
    // Test 1.1.5 lists the conditions an image has to meet.
    expect(tests[4]!.findAll('ul[lang="fr"] li')).toHaveLength(2)
    expect(section.find('[data-testid="criterion-rgaa-wcag"]').text()).toBe('WCAG 1.1.1')
    expect(section.text()).toContain('Licence Ouverte 2.0')
    expect(wrapper.find('[data-testid="criterion-guide"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('shows the RGAA rates once every result is in, and a French report only', async () => {
    const open = await mountApp(`${base}/results`, fakeApi({ audits: { [project.id]: [rgaaAudit()] } }))
    expect(open.wrapper.find('[data-testid="audit-results-rgaa-open"]').text()).toContain('6 results (criterion and page) are still open')
    expect(open.wrapper.find('[data-testid="audit-results-met"]').exists()).toBe(false)
    expect(open.wrapper.find('[data-testid="audit-results-rgaa-count-notTested"]').text()).toBe('3')
    open.wrapper.unmount()

    const api = fakeApi({ audits: { [project.id]: [rgaaAudit()] }, auditResults: { [audit().id]: results() } })
    const { wrapper } = await mountApp(`${base}/results`, api)
    expect(wrapper.text()).toContain('RGAA 4.1.2 (France) · WCAG 2.1 AA')
    expect(wrapper.find('[data-testid="audit-results-table"] thead th').text()).toBe('RGAA criterion')
    expect(wrapper.find('[data-testid="audit-results-rgaa-percentage"]').text()).toBe('Share of RGAA criteria met: 66.67%')
    expect(wrapper.find('[data-testid="audit-results-rgaa-average"]').text()).toBe('Average conformance rate: 83.3%')
    expect(wrapper.find('[data-testid="audit-results-rgaa-count-conforming"]').text()).toBe('2')
    expect(wrapper.find('[data-testid="audit-results-rgaa-count-nonConforming"]').text()).toBe('1')
    expect(wrapper.findAll('[data-testid="audit-results-rgaa-pages"] li').map((li) => li.text())).toEqual([
      'https://example.com/: 66.67%: 2 conforming, 1 non-conforming, 0 not applicable, 0 not tested',
      'https://example.com/contact: 100%: 2 conforming, 0 non-conforming, 1 not applicable, 0 not tested',
    ])
    const row = wrapper.findAll('[data-testid="audit-results-row"]')[0]!
    expect(row.find('th [lang="fr"]').text()).toBe(findRgaa('1.1')!.title)
    expect(row.find('th').text()).toContain('WCAG 1.1.1')

    // The report follows the RGAA's French audit report: no language to choose.
    expect(wrapper.find('[data-testid="report-language"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="report-language-french"]').text()).toContain('written in French')
    expect(await axeViolations()).toEqual([])
    await wrapper.find('[data-testid="audit-reports"] form').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'POST' && call.path.endsWith('/reports'))?.body).toMatchObject({ lang: 'fr' })
  })

  it('reads in Turkish, German and French', async () => {
    const { wrapper } = await mountApp(
      `${base}/results`,
      fakeApi({ audits: { [project.id]: [rgaaAudit()] }, auditResults: { [audit().id]: results() } }),
    )
    for (const [locale, column, percentage] of [
      ['tr', 'RGAA ölçütü', 'Karşılanan RGAA ölçütlerinin payı'],
      ['de', 'RGAA-Kriterium', 'Anteil der erfüllten RGAA-Kriterien'],
      ['fr', 'Critère RGAA', 'Pourcentage de critères RGAA respectés'],
    ] as const) {
      await setLocale(locale)
      await flushPromises()
      expect(wrapper.find('[data-testid="audit-results-table"] thead th').text()).toBe(column)
      expect(wrapper.find('[data-testid="audit-results-rgaa-percentage"]').text()).toContain(percentage)
      expect(await axeViolations()).toEqual([])
    }
    // In a French interface the questions need no language of their own.
    expect(wrapper.find('[data-testid="rgaa-name"]').attributes('lang')).toBeUndefined()
    await setLocale('en')
  })

  it('shows the RGAA criteria of issues and filters the issue list by one', async () => {
    const issues = [{ ...issueGroups[0]!, rgaa: ['1.1'] }, issueGroups[1]!, { ...issueGroups[2]!, rgaa: ['3.2'] }]
    const { wrapper, api, router } = await mountApp(`/projects/${project.id}/issues`, fakeApi({ issues }))
    expect(wrapper.findAll('[data-testid="issue-row"]')[0]!.find('[data-testid="issue-row-rgaa"]').text()).toBe('RGAA 1.1')
    const options = wrapper.find('#filter-rgaa').findAll('option')
    expect(options).toHaveLength(107)
    expect(options[0]!.text()).toBe('All RGAA criteria')
    expect(options[1]!.text()).toBe(`1.1 ${findRgaa('1.1')!.title}`)
    expect(options[1]!.attributes('lang')).toBe('fr')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#filter-rgaa').setValue('1.1')
    await flushPromises()
    expect(router.currentRoute.value.query).toMatchObject({ rgaa: '1.1' })
    const call = [...api.calls].reverse().find((c) => c.method === 'GET' && c.path.startsWith(`/api/projects/${project.id}/issues`))!
    expect(new URL(call.path, 'http://localhost').searchParams.get('rgaa')).toBe('1.1')
    expect(wrapper.findAll('[data-testid="issue-row"] a').map((a) => a.text())).toEqual(['Images must have alternative text'])
    expect(await axeViolations()).toEqual([])
  })

  it('is declared with the French statement only, which other audits do not offer', async () => {
    const other = await mountApp(
      `${base}/statements`,
      fakeApi({ audits: { [project.id]: [audit({ status: 'completed', lockedAt: '2026-12-05T09:00:00Z' })] } }),
    )
    expect(other.wrapper.findAll('input[name="statement-template"]').map((input) => input.attributes('value'))).toEqual(['eu', 'germany', 'unitedKingdom'])
    other.wrapper.unmount()

    const locked = rgaaAudit({ status: 'completed', lockedAt: '2026-12-05T09:00:00Z', institution: 'Ville d’Exemple' })
    const api = fakeApi({ audits: { [project.id]: [locked] } })
    const { wrapper, router } = await mountApp(`${base}/statements`, api)
    expect(wrapper.find('#statement-template').exists()).toBe(false)
    expect(wrapper.find('[data-testid="statement-only-template"]').text()).toContain('France (RGAA)')
    expect(wrapper.find('[data-testid="statement-template-hint"]').text()).toContain('Only for an audit under the RGAA')
    expect(wrapper.text()).toContain('This template is written in Français.')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="statement-create"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/statements'))?.body).toEqual({ template: 'france', language: 'fr', basis: null })
    expect(router.currentRoute.value.name).toBe('audit-statement')
    expect(wrapper.find('h1').text()).toBe('Accessibility statement: France (RGAA)')
    expect(wrapper.find('[data-testid="statement-rgaa-rates"]').text()).toBe('Share of RGAA criteria met: 66.67% · Average conformance rate: 75%')
    expect(wrapper.find('[data-testid="statement-audit"]').text()).toContain('at least 50 % of the criteria are met')
    // The recourse is fixed wording: no enforcement body to enter.
    expect(wrapper.find('#statement-enforcementBody').exists()).toBe(false)
    expect(wrapper.find('[data-testid="statement-recourse"]').text()).toContain('Défenseur des droits')
    expect(wrapper.find('#statement-siteName').exists()).toBe(true)
    expect((wrapper.find('#statement-tools').element as HTMLTextAreaElement).value).toContain('Eqlio')
    expect(wrapper.find('[data-testid="statement-pages"]').text()).toContain(': 2.')
    const missing = wrapper.find('[data-testid="statement-missing"]')
    expect(missing.text()).toContain('The address of the multi-year plan')
    expect(missing.text()).toContain('The technologies used')
    expect(missing.text()).toContain('The test environment')
    expect(missing.text()).not.toContain('enforcement')
    expect(missing.find('a[href="#statement-multiYearPlanUrl"]').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])

    // A plan's address must be a web address.
    await wrapper.find('#statement-multiYearPlanUrl').setValue('plan')
    await wrapper.find('[data-testid="statement-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#statement-multiYearPlanUrl').attributes('aria-invalid')).toBe('true')
    expect(document.activeElement?.id).toBe('statement-multiYearPlanUrl')

    await wrapper.find('#statement-multiYearPlanUrl').setValue('https://example.com/schema')
    await wrapper.find('#statement-actionPlanUrl').setValue('https://example.com/plan-2026')
    await wrapper.find('#statement-technologies').setValue('HTML, CSS, JavaScript')
    await wrapper.find('#statement-testEnvironment').setValue('NVDA 2026.1 et Firefox')
    await wrapper.find('#statement-contactEmail').setValue('accessibilite@example.com')
    await wrapper.find('[data-testid="statement-form"]').trigger('submit')
    await flushPromises()
    const saved = [...api.calls].reverse().find((c) => c.method === 'PUT' && c.path.includes('/statements/'))
    expect(saved?.body).toMatchObject({
      content: {
        multiYearPlanUrl: 'https://example.com/schema',
        actionPlanUrl: 'https://example.com/plan-2026',
        technologies: 'HTML, CSS, JavaScript',
        testEnvironment: 'NVDA 2026.1 et Firefox',
        enforcementBody: null,
      },
    })
    expect(wrapper.find('[data-testid="statement-missing"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })
})
