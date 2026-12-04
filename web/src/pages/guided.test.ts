import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { audit, fakeApi, mountApp, project, type FakeApi } from '@/test/app'
import { axeViolations } from '@/test/axe'

const pages = [
  { url: 'https://example.com/', title: 'Home', pageType: 'home' as const, reason: 'suggested' as const, note: null },
  { url: 'https://example.com/contact', title: 'Contact us', pageType: 'contact' as const, reason: 'suggested' as const, note: null },
]
const sampled = (overrides = {}) =>
  audit({
    status: 'inProgress',
    sample: { scanId: null, seed: null, randomCount: null, frozenAt: '2026-12-04T11:00:00Z', frozenBy: 'admin@example.com', pages, changes: [] },
    ...overrides,
  })
const base = `/projects/${project.id}/audits/${audit().id}/guided`
const home = encodeURIComponent('https://example.com/')
const homeLink = 'https://example.com/'
const call = (api: FakeApi, method: string, end: string) => api.calls.filter((c) => c.method === method && c.path.split('?')[0]!.endsWith(end)).at(-1)

describe('guided tests', { timeout: 30_000 }, () => {
  it('are opened from the audit and list the five tests for a sample page', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper, router } = await mountApp(`/projects/${project.id}/audits/${audit().id}`, api)
    await wrapper.find('[data-testid="audit-guided-link"] a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('audit-guided')
    expect(wrapper.find('h1').text()).toBe('Guided tests: Spring audit')
    expect(router.currentRoute.value.query.page).toBe('https://example.com/')

    const tests = wrapper.findAll('[data-testid="guided-test"]')
    expect(tests.map((t) => t.find('h3').text())).toEqual(['Keyboard', 'Forms', 'Images', 'Headings and page structure', 'Media'])
    expect(tests[0]!.text()).toContain('8 steps')
    expect(tests[0]!.find('[data-testid="guided-test-progress"]').text()).toBe('Not started')
    expect(tests[0]!.find('[data-testid="guided-test-link"]').text()).toBe('Start Keyboard')
    expect(tests[0]!.find('[data-testid="guided-test-link"]').attributes('href')).toBe(`${base}/keyboard?page=${homeLink}`)
    expect(await axeViolations()).toEqual([])

    // The whole site is a choice too.
    await wrapper.find('#guided-page').setValue('')
    await flushPromises()
    expect(wrapper.find('[data-testid="guided-test-link"]').attributes('href')).toBe(`${base}/keyboard`)
  })

  it('walks through a test step by step, saves each answer and resumes where it stopped', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper, router } = await mountApp(`${base}/keyboard?page=${home}`, api)
    expect(wrapper.find('h1').text()).toBe('Keyboard')
    expect(wrapper.find('#guided-step-heading').text()).toBe('Can the repeated content at the top be skipped?')
    expect(wrapper.find('[data-testid="guided-step"]').text()).toContain('What to do')
    expect(wrapper.find('[data-testid="guided-step-criteria"]').text()).toBe('Checks: 2.4.1')
    // The skip link the scan found is shown.
    expect(wrapper.find('[data-testid="guided-skip-links"]').text()).toContain('Skip to content')
    expect(wrapper.find('[data-testid="guided-steps"] [aria-current="step"]').text()).toContain('Not answered')
    expect(await axeViolations()).toEqual([])

    // Saving without an answer asks for one.
    await wrapper.find('[data-testid="guided-answer-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#guided-answer-error').text()).toBe('Choose an answer.')
    expect(document.activeElement?.id).toBe('guided-answer')

    await wrapper.find('#guided-answer').setValue(true)
    await wrapper.find('[data-testid="guided-answer-form"]').trigger('submit')
    await flushPromises()
    expect(call(api, 'PUT', '/guided/keyboard/answers')?.body).toEqual({ pageUrl: 'https://example.com/', step: 'skipLink', answer: 'yes', note: '' })
    expect(router.currentRoute.value.query.step).toBe('reach')
    expect(document.activeElement?.id).toBe('guided-step-heading')
    expect(wrapper.find('#guided-step-heading').text()).toBe('Can every control be reached and used with the keyboard?')

    // A failure with a note.
    await wrapper.find('#guided-answer-1').setValue(true)
    await wrapper.find('#guided-note').setValue('The menu cannot be opened')
    await wrapper.find('[data-testid="guided-answer-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="guided-progress-text"]').text()).toBe('2 of 8 steps answered')
    wrapper.unmount()

    // Opened again, the test resumes at the first step not answered.
    const { wrapper: again } = await mountApp(`${base}/keyboard?page=${home}`, api)
    expect(again.find('#guided-step-heading').text()).toBe('Can focus always move on?')
    await again.findAll('[data-testid="guided-steps"] a')[1]!.trigger('click')
    await flushPromises()
    expect((again.find('#guided-answer-1').element as HTMLInputElement).checked).toBe(true)
    expect((again.find('#guided-note').element as HTMLTextAreaElement).value).toBe('The menu cannot be opened')
  })

  it('lists the scanned images to judge one by one and records the results in the checklist', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(`${base}/images?page=${home}&step=alt`, api)
    expect(wrapper.find('[data-testid="guided-scan"]').text()).toContain('Listed from the scan of')
    const items = wrapper.findAll('[data-testid="guided-item"]')
    expect(items).toHaveLength(2)
    expect(items[0]!.find('legend').text()).toBe('1. Is this text alternative right for this image?')
    expect(items[0]!.text()).toContain('“Example”')
    expect(items[0]!.text()).toContain('Inside a link or button')
    expect(items[1]!.text()).toContain('none: the image has no alt attribute')
    expect(await axeViolations()).toEqual([])

    await items[0]!.findAll('input[type="radio"]')[0]!.setValue(true)
    await flushPromises()
    expect(call(api, 'PUT', '/guided/images/answers')?.body).toEqual({ pageUrl: 'https://example.com/', step: 'alt', item: '#logo', answer: 'yes' })
    await wrapper.findAll('[data-testid="guided-item"]')[1]!.findAll('input[type="radio"]')[1]!.setValue(true)
    await flushPromises()
    expect(wrapper.find('[data-testid="guided-steps"] [aria-current="step"]').text()).toContain('No')

    await wrapper.find('[data-testid="guided-summary-link"]').trigger('click')
    await flushPromises()
    const row = wrapper.findAll('[data-testid="guided-criterion"]').find((r) => r.text().startsWith('1.1.1'))!
    expect(row.findAll('[data-testid="audit-outcome"]').map((b) => b.text())).toEqual(['Failed', 'Failed', 'Not checked'])
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="guided-apply"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="guided-applied"]').text()).toBe('1 result recorded in the checklist.')
    expect(wrapper.find('[data-testid="guided-applied"]').attributes('role')).toBe('status')
    const after = wrapper.findAll('[data-testid="guided-criterion"]').find((r) => r.text().startsWith('1.1.1'))!
    expect(after.findAll('[data-testid="audit-outcome"]')[2]!.text()).toBe('Failed')
    expect(api.auditResults[audit().id]!.find((r) => r.criterion === '1.1.1')).toMatchObject({ pageUrl: 'https://example.com/', outcome: 'fail' })
  })

  it('shows the heading outline and says when the page has no scanned contents', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(`${base}/headings?page=${home}&step=structure`, api)
    const outline = wrapper.findAll('[data-testid="guided-items"] li')
    expect(outline.map((li) => li.text())).toEqual(['Level 1: Welcome', 'Level 2: News'])
    expect(await axeViolations()).toEqual([])
    wrapper.unmount()

    const contact = encodeURIComponent('https://example.com/contact')
    const { wrapper: other } = await mountApp(`${base}/headings?page=${contact}&step=structure`, api)
    expect(other.find('[data-testid="guided-scan"]').text()).toContain('No scan of this page lists its contents yet.')
    expect(other.find('[data-testid="guided-inventory"]').exists()).toBe(false)
  })

  it('skips the rest of a test when its content is not on the page', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper, router } = await mountApp(`${base}/forms?page=${home}`, api)
    // A precondition takes yes or no only.
    expect(wrapper.findAll('#guided-answer, [id^="guided-answer-"]').filter((e) => e.element.tagName === 'INPUT')).toHaveLength(2)
    await wrapper.find('#guided-answer-1').setValue(true)
    await wrapper.find('[data-testid="guided-answer-form"]').trigger('submit')
    await flushPromises()
    expect(router.currentRoute.value.query.step).toBe('summary')
    expect(wrapper.find('[data-testid="guided-progress-text"]').text()).toBe('8 of 8 steps answered')
    await wrapper.findAll('[data-testid="guided-steps"] a')[2]!.trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="guided-skipped"]').exists()).toBe(true)
  })

  it('can be read but not changed once the audit is locked, in Turkish', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled({ status: 'completed', lockedAt: '2026-12-04T12:00:00Z' })] } })
    const { wrapper } = await mountApp(`${base}/media?page=${home}`, api)
    setLocale('tr')
    await flushPromises()
    try {
      expect(wrapper.find('h1').text()).toBe('Medya')
      expect(wrapper.find('[data-testid="guided-locked"]').text()).toContain('kilitli')
      expect(wrapper.find('[data-testid="guided-save"]').exists()).toBe(false)
      expect(wrapper.find('[data-testid="guided-answer-form"] fieldset').attributes('disabled')).toBeDefined()
      expect(await axeViolations()).toEqual([])
    } finally {
      setLocale('en')
    }
  })
})
