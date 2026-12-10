import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { locales, setLocale } from '@/i18n'
import { audit, fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'

const base = `/projects/${project.id}/audits/${audit().id}`

describe('assistive technology and user test sessions', { timeout: 30_000 }, () => {
  it('are reached from the audit and show the note on personal data', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] } })
    const { wrapper, router } = await mountApp(base, api)
    await wrapper.find('[data-testid="audit-user-tests-link"] a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('audit-user-tests')
    expect(wrapper.find('h1').text()).toBe('Tests with assistive technology and users: Spring audit')
    const privacy = wrapper.find('[data-testid="user-test-privacy"]').text()
    expect(privacy).toContain('health data')
    expect(privacy).toContain('explicit consent')
    expect(privacy).toContain('leave their names out')
    expect(wrapper.find('[data-testid="user-test-sessions"]').text()).toContain('No test sessions are recorded')
    expect(await axeViolations()).toEqual([])
  })

  it('records a session from a common combination with the ready-made tasks', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] } })
    const { wrapper, router } = await mountApp(`${base}/user-tests/new`, api)
    expect(wrapper.find('h1').text()).toBe('New test session')
    expect(await axeViolations()).toEqual([])

    // A missing tester is caught before anything is sent.
    await wrapper.find('[data-testid="user-test-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#session-tester').attributes('aria-invalid')).toBe('true')
    expect(document.activeElement?.id).toBe('session-tester')

    await wrapper.find('[data-testid="user-test-combination"]').setValue('nvdaFirefox')
    await wrapper.find('#session-tester').setValue('Tester A')
    expect((wrapper.find('#session-assistiveTechnologyName').element as HTMLInputElement).value).toBe('NVDA')
    expect((wrapper.find('#session-browser').element as HTMLInputElement).value).toBe('Firefox')
    await wrapper.find('[data-testid="user-test-templates"]').trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-testid^="user-test-task-"]').filter((task) => task.element.tagName === 'FIELDSET')).toHaveLength(4)
    await wrapper.find('#task-2-outcome').setValue('notCompleted')
    await wrapper.find('#task-2-observation').setValue('The error is not announced.')
    expect(await axeViolations()).toEqual([])
    await wrapper.find('[data-testid="user-test-form"]').trigger('submit')
    await flushPromises()

    const created = api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/user-tests'))
    expect(created?.body).toMatchObject({
      tester: 'Tester A',
      participant: false,
      disabilityCategory: null,
      consent: false,
      assistiveTechnology: 'screenReader',
      assistiveTechnologyName: 'NVDA',
      browser: 'Firefox',
      operatingSystem: 'Windows',
    })
    expect((created?.body as { tasks: { title: string; outcome: string | null }[] }).tasks.map((task) => task.outcome)).toEqual([null, null, 'notCompleted', null])
    expect(router.currentRoute.value.params.sessionId).toBe('1')
    expect(wrapper.find('[data-testid="user-test-files"]').exists()).toBe(true)

    // An issue from the observation, against a criterion of the audit.
    await wrapper.find('#issue-task').setValue('102')
    await wrapper.find('[data-testid="user-test-issue-criterion"]').setValue('2.1.2')
    await wrapper.find('#issue-title').setValue('Form errors are not announced')
    await wrapper.find('[data-testid="user-test-issue-form"]').trigger('submit')
    await flushPromises()
    const issue = api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/issues'))
    expect(issue?.body).toMatchObject({ taskId: 102, criterion: '2.1.2', title: 'Form errors are not announced', impact: 'serious' })
    expect(wrapper.find('[data-testid="user-test-issue"]').text()).toContain('Form errors are not announced')
    expect(await axeViolations()).toEqual([])
  })

  it('asks for consent before a disability category can be chosen and never sends one without it', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] } })
    const { wrapper } = await mountApp(`${base}/user-tests/new`, api)
    expect(wrapper.find('[data-testid="user-test-consent"]').exists()).toBe(false)
    await wrapper.find('#session-kind-1').setValue(true)
    expect(wrapper.find('[data-testid="user-test-category"]').attributes('disabled')).toBeDefined()

    await wrapper.find('#session-consent').setValue(true)
    expect(wrapper.find('[data-testid="user-test-category"]').attributes('disabled')).toBeUndefined()
    await wrapper.find('[data-testid="user-test-category"]').setValue('vision')
    // Withdrawing consent clears the category.
    await wrapper.find('#session-consent').setValue(false)
    expect((wrapper.find('[data-testid="user-test-category"]').element as HTMLSelectElement).value).toBe('')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#session-tester').setValue('Participant 1')
    await wrapper.find('[data-testid="user-test-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/user-tests'))?.body).toMatchObject({
      participant: true,
      consent: false,
      disabilityCategory: null,
    })
  })

  it('offers to name the testers in a results report, off by default', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] } })
    const { wrapper } = await mountApp(`${base}/results`, api)
    const box = wrapper.find('[data-testid="report-name-testers"]')
    expect((box.element as HTMLInputElement).checked).toBe(false)
    await wrapper.find('[data-testid="audit-reports"] form').trigger('submit')
    await flushPromises()
    expect(api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/reports'))?.body).not.toHaveProperty('nameTesters')
  })

  it('has the note on personal data in every interface language', async () => {
    for (const { code } of locales) {
      setLocale(code)
      const api = fakeApi({ audits: { [project.id]: [audit()] } })
      const { wrapper } = await mountApp(`${base}/user-tests`, api)
      const privacy = wrapper.find('[data-testid="user-test-privacy"]')
      expect(privacy.findAll('li')).toHaveLength(4)
      expect(privacy.text()).not.toContain('userTests.')
      wrapper.unmount()
    }
    setLocale('en')
  })
})
