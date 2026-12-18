import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { audit, fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'
import { setLocale } from '@/i18n'

const locked = () => audit({ status: 'completed', lockedAt: '2026-12-05T09:00:00Z', institution: 'Example Corp' })
const base = `/projects/${project.id}/audits/${audit().id}`

describe('accessibility conformance reports', { timeout: 30_000 }, () => {
  it('are drafted only from a completed audit', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] } })
    const { wrapper, router } = await mountApp(base, api)
    const link = wrapper.find('[data-testid="audit-conformance-link"]')
    expect(link.text()).toContain('Once the audit is completed and locked')
    await link.find('a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('audit-conformance-reports')
    expect(wrapper.find('h1').text()).toBe('Accessibility conformance reports: Spring audit')
    expect(wrapper.find('[data-testid="conformance-responsibility"]').text()).toContain('is not a certification')
    expect(wrapper.find('[data-testid="conformance-not-completed"]').text()).toContain('Complete the audit and lock it')
    expect(wrapper.find('[data-testid="conformance-create"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('drafts a report, takes the audit\'s suggestions only when asked and saves the levels', async () => {
    const api = fakeApi({ audits: { [project.id]: [locked()] } })
    const { wrapper, router } = await mountApp(`${base}/conformance-reports`, api)
    expect(wrapper.find('[data-testid="conformance-list"]').text()).toContain('No conformance report has been drafted')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#conformance-edition-1').setValue(true)
    expect(wrapper.find('[data-testid="conformance-edition-hint"]').text()).toContain('Revised Section 508')
    await wrapper.find('#conformance-language').setValue('de')
    await wrapper.find('[data-testid="conformance-create"]').trigger('submit')
    await flushPromises()
    const created = api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/conformance-reports'))
    expect(created?.body).toEqual({ edition: 'section508', language: 'de' })
    expect(router.currentRoute.value.name).toBe('audit-conformance-report')
    expect(wrapper.find('h1').text()).toBe('Conformance report: Section 508')

    // Nothing is chosen for the person: the levels are empty, the suggestion is shown.
    expect((wrapper.find('#row-success_criteria_level_a-1-1-1-level').element as HTMLSelectElement).value).toBe('')
    expect(wrapper.find('[data-testid="row-success_criteria_level_a-1-1-1"]').text()).toContain('Audit: failed on 1 of 2 pages checked. Suggested: Partially supports.')
    expect(wrapper.find('[data-testid="row-functional_performance_criteria-302-1"]').text()).toContain('Without Vision')
    expect(wrapper.find('[data-testid="row-functional_performance_criteria-302-1"] [lang="en"]').exists()).toBe(true)
    const missing = wrapper.find('[data-testid="conformance-missing"]')
    expect(missing.text()).toContain('Contact e-mail')
    expect(missing.text()).toContain('A level for 5 more criteria')
    expect(missing.find('a[href="#row-success_criteria_level_a-1-1-1-level"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="conformance-downloads"]').text()).toContain('Available once')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="conformance-use-suggestions"]').trigger('click')
    await flushPromises()
    expect((wrapper.find('#row-success_criteria_level_a-1-1-1-level').element as HTMLSelectElement).value).toBe('partiallySupports')
    expect((wrapper.find('#chapter-hardware-na').element as HTMLInputElement).checked).toBe(true)
    expect(wrapper.find('[data-testid="row-hardware-402-2-1"]').exists()).toBe(false)
    // 302.1 has no suggestion; it is decided by hand.
    await wrapper.find('#row-functional_performance_criteria-302-1-level').setValue('supports')
    await wrapper.find('#row-success_criteria_level_a-1-1-1-remarks').setValue('  The logo has no text alternative.  ')
    await wrapper.find('#conformance-contactEmail').setValue('access@example.com')
    await wrapper.find('#conformance-evaluationMethods').setValue('Manual audit.')
    expect(wrapper.find('[data-testid="conformance-incomplete"]').text()).toContain('While one criterion is marked not evaluated')
    await wrapper.find('[data-testid="conformance-form"]').trigger('submit')
    await flushPromises()

    const saved = api.calls.find((c) => c.method === 'PUT' && c.path.includes('/conformance-reports/'))
    expect(saved?.body).toMatchObject({
      content: {
        contactEmail: 'access@example.com',
        chapters: [{ chapter: 'hardware', notApplicable: true, notes: null }],
        entries: [
          { chapter: 'success_criteria_level_a', number: '1.1.1', level: 'partiallySupports', remarks: 'The logo has no text alternative.' },
          { chapter: 'success_criteria_level_a', number: '2.1.1', level: 'supports', remarks: null },
          { chapter: 'success_criteria_level_aa', number: '1.4.3', level: 'notEvaluated', remarks: null },
          { chapter: 'functional_performance_criteria', number: '302.1', level: 'supports', remarks: null },
        ],
      },
    })
    expect(wrapper.find('[data-testid="conformance-missing"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="conformance-download-openacr"]').attributes('href')).toMatch(/\/conformance-reports\/[\w-]+\/openacr$/)
    expect(wrapper.find('[data-testid="conformance-download-document"]').attributes('href')).toMatch(/\/document$/)

    await wrapper.find('[data-testid="conformance-files"] form').trigger('submit')
    await flushPromises()
    const files = api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/reports'))
    expect(files?.body).toEqual({ lang: 'de', kind: 'conformance', conformanceReportId: saved?.path.split('/').pop() })
    expect(wrapper.find('[data-testid="conformance-files"] [data-testid="report-html"]').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])
  })

  it('has no accessibility violations in Turkish and German', async () => {
    const api = fakeApi({ audits: { [project.id]: [locked()] } })
    const { wrapper } = await mountApp(`${base}/conformance-reports`, api)
    await wrapper.find('#conformance-edition-3').setValue(true)
    await wrapper.find('[data-testid="conformance-create"]').trigger('submit')
    await flushPromises()
    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Uygunluk raporu: Uluslararası')
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Konformitätsbericht: International')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})
