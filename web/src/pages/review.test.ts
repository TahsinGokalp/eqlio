import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { audit, fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'
import { emptyReview } from '@/test/review'

const turkish = () =>
  audit({ wcagLevel: 'A', standard: 'turkeyLevelA', checklistVersion: 'V2.2.30.01', institution: 'Örnek Üniversitesi' })
const base = `/projects/${project.id}/audits/${audit().id}`

describe('the Turkish Level A checklist', { timeout: 30_000 }, () => {
  it('is chosen when an audit is started, with the platform and the institution', async () => {
    const api = fakeApi()
    const { wrapper, router } = await mountApp(`/projects/${project.id}/audits`, api)
    expect(wrapper.find('#audit-new-version').exists()).toBe(true)
    await wrapper.find('#audit-new-standard-1').setValue(true)
    expect(wrapper.find('#audit-new-version').exists()).toBe(false)
    expect(wrapper.find('[data-testid="audit-new-fixed-level"]').text()).toBe('The checklist is answered against WCAG 2.2, Level A.')
    await wrapper.find('#audit-new-name').setValue('Review 2026')
    await wrapper.find('#audit-new-platform-1').setValue(true)
    await wrapper.find('#audit-new-institution').setValue('Örnek Üniversitesi')
    expect(await axeViolations()).toEqual([])
    await wrapper.find('[data-testid="audit-new-form"]').trigger('submit')
    await flushPromises()

    const created = api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/audits'))
    expect(created?.body).toMatchObject({ standard: 'turkeyLevelA', platform: 'mobile', institution: 'Örnek Üniversitesi', wcagVersion: '2.2', wcagLevel: 'A' })
    expect(router.currentRoute.value.name).toBe('audit')
    expect(wrapper.find('[data-testid="audit-summary"]').text()).toContain('Level A checklist V2.2.30.01')
    expect(wrapper.find('[data-testid="audit-review-link"]').exists()).toBe(true)
  })

  it('shows the source, the status of each criterion and what the directive asks for', async () => {
    const api = fakeApi({ audits: { [project.id]: [turkish()] } })
    const { wrapper, router } = await mountApp(base, api)
    await wrapper.find('[data-testid="audit-review-link"] a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('audit-review')
    expect(wrapper.find('h1').text()).toBe('Level A checklist (Türkiye): Spring audit')
    expect(wrapper.find('[data-testid="review-notice"]').text()).toContain('not a statement of conformance')
    const link = wrapper.find('[data-testid="review-source-link"]')
    expect(link.attributes('href')).toBe('https://www.aile.gov.tr/media/325317/kontrol_listesi_a_seviyesi_web_siteleri_ve_mobil_uygulamalar.pdf')
    expect(wrapper.find('[data-testid="review-source"] [lang="tr"]').text()).toContain('Kontrol Listesi')
    expect(wrapper.findAll('[data-testid="review-criteria"] > li')).toHaveLength(31)
    expect(wrapper.find('[data-testid="review-count-open"]').text()).toBe('31')
    expect(wrapper.find('[data-testid="review-warnings"]').text()).toContain('Fewer than three commission members are recorded.')
    expect(wrapper.find('[data-testid="review-warnings"]').text()).toContain('visual, hearing, physical')
    expect(wrapper.find('[data-testid="review-reports"]').text()).toContain('Language: Turkish')
    expect(wrapper.find('[data-testid="review-reports"] select').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="review-reports"] form').trigger('submit')
    await flushPromises()
    const queued = api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/reports'))
    expect(queued?.body).toEqual({ lang: 'tr', kind: 'review' })
  })

  it('answers questions, skips the ones an answer sends past and asks why a question does not apply', async () => {
    const api = fakeApi({ audits: { [project.id]: [turkish()] } })
    const { wrapper } = await mountApp(`${base}/review/criteria/1`, api)
    expect(wrapper.find('h1').text()).toContain('Criterion 1: 1.1.1')
    const first = () => wrapper.find('[data-testid="question-1"]')
    const second = () => wrapper.find('[data-testid="question-2"]')
    expect(first().find('h3 [lang="tr"]').text()).toBe('Web sayfasında metin dışı içerik var mı?')
    expect(first().text()).toContain('No skips to question 3.')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#question-2-answer').setValue(true)
    await wrapper.find('#question-2-evidence').setValue('https://example.com/ #logo')
    await second().find('form').trigger('submit')
    await flushPromises()
    expect(api.calls.find((c) => c.method === 'PUT' && c.path.endsWith('/questions/2'))?.body).toEqual({
      answer: 'yes',
      note: '',
      evidence: 'https://example.com/ #logo',
    })
    expect(second().attributes('data-result')).toBe('met')

    // "No" to the precondition skips question 2; its answer stays.
    await wrapper.find('#question-1-answer-1').setValue(true)
    await first().find('form').trigger('submit')
    await flushPromises()
    expect(second().attributes('data-result')).toBe('skipped')
    expect(second().find('[data-testid="question-skipped"]').exists()).toBe(true)
    expect((wrapper.find('#question-2-evidence').element as HTMLTextAreaElement).value).toBe('https://example.com/ #logo')

    // Not applicable without a reason is refused before it is sent.
    await wrapper.find('#question-1-answer-2').setValue(true)
    await first().find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#question-1-note').attributes('aria-invalid')).toBe('true')
    expect(document.activeElement?.id).toBe('question-1-note')
    expect(await axeViolations()).toEqual([])
  })

  it('records the commission and a user test with its disability group', async () => {
    const api = fakeApi({ audits: { [project.id]: [turkish()] }, reviews: { [audit().id]: emptyReview() } })
    const { wrapper } = await mountApp(`${base}/review/team`, api)
    expect(wrapper.find('h1').text()).toBe('Commission and tests: Spring audit')
    await wrapper.find('[data-testid="member-add"]').trigger('click')
    await flushPromises()
    expect(document.activeElement?.id).toBe('member-0-name')
    await wrapper.find('[data-testid="commission-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#member-0-name').attributes('aria-invalid')).toBe('true')
    await wrapper.find('#member-0-name').setValue('Ayşe Yılmaz')
    await wrapper.find('#member-0-web').setValue(true)
    await wrapper.find('[data-testid="commission-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((c) => c.method === 'PUT' && c.path.endsWith('/commission'))?.body).toEqual({
      members: [{ name: 'Ayşe Yılmaz', title: null, unit: null, webMobileUnit: true }],
    })
    expect(wrapper.find('[data-testid="review-warnings"]').text()).not.toContain('No commission member from the unit')

    await wrapper.find('#test-stage-2').setValue(true)
    await wrapper.find('#test-performedBy').setValue('Participant 1')
    await wrapper.find('[data-testid="test-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#test-disabilityGroup').attributes('aria-invalid')).toBe('true')
    await wrapper.find('#test-disabilityGroup').setValue('visual')
    await wrapper.find('#test-assistiveTechnology').setValue('NVDA')
    await wrapper.find('[data-testid="test-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="review-test"]')).toHaveLength(1)
    expect(wrapper.find('[data-testid="review-test"]').text()).toContain('Visual (required)')
    expect(wrapper.find('[data-testid="review-warnings"]').text()).toContain('hearing, physical')
    expect(await axeViolations()).toEqual([])
  })

  it('cannot be changed once the audit is locked, and reads in Turkish and German', async () => {
    const api = fakeApi({ audits: { [project.id]: [turkish()] } })
    api.audits[project.id]![0]!.lockedAt = '2026-12-05T09:00:00Z'
    const { wrapper } = await mountApp(`${base}/review/criteria/1`, api)
    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toContain('BK 1: 1.1.1')
    expect(wrapper.find('[data-testid="review-locked"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="question-1-form"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toContain('Kriterium 1: 1.1.1')
  })
})
