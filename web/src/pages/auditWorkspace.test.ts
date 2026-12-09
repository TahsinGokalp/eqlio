import { flushPromises } from '@vue/test-utils'
import { afterEach, describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { audit, fakeApi, mountApp, project, teammate, type FakeApi } from '@/test/app'
import { axeViolations } from '@/test/axe'
import { shortcutsStorageKey, stepCatalog } from '@/lib/workspace'

const pages = [
  { url: 'https://example.com/', title: 'Home', pageType: 'home' as const, reason: 'suggested' as const, note: null },
  { url: 'https://example.com/contact', title: 'Contact us', pageType: 'contact' as const, reason: 'suggested' as const, note: null },
]
const sample = { scanId: null, seed: null, randomCount: null, frozenAt: '2026-12-04T11:00:00Z', frozenBy: 'admin@example.com', pages, changes: [] }
const sampled = (overrides = {}) => audit({ status: 'inProgress', sample, ...overrides })
const workspacePath = (query = '') => `/projects/${project.id}/audits/${audit().id}/workspace${query}`
const calls = (api: FakeApi, method: string, part: string) => api.calls.filter((c) => c.method === method && c.path.split('?')[0]!.includes(part))

afterEach(() => {
  localStorage.removeItem(shortcutsStorageKey)
  setLocale('en')
})

describe('audit workspace', { timeout: 30_000 }, () => {
  it('is opened from the audit and lists the pages, the criteria and the test steps of the chosen one', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper, router } = await mountApp(`/projects/${project.id}/audits/${audit().id}`, api)
    await wrapper.find('[data-testid="audit-workspace-link"] a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('audit-workspace')
    expect(wrapper.find('h1').text()).toBe('Workspace: Spring audit')
    expect(wrapper.find('[data-testid="workspace-summary"]').text()).toContain('0 of 3 criteria have a result')

    const links = wrapper.findAll('[data-testid="workspace-criterion-link"]')
    expect(links).toHaveLength(3)
    expect(links[0]!.attributes('aria-current')).toBe('true')
    expect(links[0]!.text()).toContain('1.1.1 Non-text Content')
    expect(links[0]!.text()).toContain(`0 of ${stepCatalog.criteria['1.1.1']!.length} steps`)

    const steps = wrapper.findAll('[data-testid="workspace-step"]')
    expect(steps).toHaveLength(stepCatalog.criteria['1.1.1']!.length)
    expect(steps[0]!.text()).toContain('Find every image')
    expect(steps[0]!.text()).toContain('Expected')
    expect(wrapper.find('[data-testid="workspace-automated"]').text()).toContain('Images must have alternative text')
    expect(await axeViolations()).toEqual([])

    // Another criterion on a page of the sample.
    await links[2]!.trigger('click')
    await flushPromises()
    await wrapper.find('[data-testid="workspace-page"]').setValue('https://example.com/contact')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ criterion: '2.1.2', page: 'https://example.com/contact' })
    expect(wrapper.find('#workspace-criterion-heading').text()).toBe('2.1.2 No Keyboard Trap')
    expect(wrapper.find('[data-testid="workspace-steps"]').text()).toContain('Contact us')
    expect(await axeViolations()).toEqual([])
  })

  it.each(['tr', 'de'] as const)('has no axe violations in %s', async (language) => {
    setLocale(language)
    const api = fakeApi({ audits: { [project.id]: [sampled({ requireSecondReview: true })] } })
    const { wrapper } = await mountApp(workspacePath('?criterion=1.4.3'), api)
    expect(wrapper.findAll('[data-testid="workspace-step"]').length).toBeGreaterThan(1)
    expect(await axeViolations()).toEqual([])
  })

  it('saves a step as soon as its result is chosen and a note after typing, and suggests what the steps add up to', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(workspacePath('?criterion=2.1.2&page=https%3A%2F%2Fexample.com%2F'), api)
    const ids = stepCatalog.criteria['2.1.2']!.map((s) => s.id)

    await wrapper.find(`#step-${ids[0]}-outcome-2`).setValue(true)
    await flushPromises()
    const first = calls(api, 'PUT', `/criteria/2.1.2/steps/${ids[0]}`).at(-1)
    expect(first?.body).toEqual({ pageUrl: 'https://example.com/', outcome: 'fail', note: '', version: 0 })
    expect(wrapper.find('[data-testid="workspace-suggested"]').text()).toBe('The steps add up to: Failed. You decide the result.')

    // The note is saved after typing stops, with the version the first save returned.
    await wrapper.find(`#step-${ids[0]}-note`).setValue('Focus is trapped in the map')
    await wrapper.find(`#step-${ids[0]}-note`).trigger('blur')
    await flushPromises()
    expect(calls(api, 'PUT', `/criteria/2.1.2/steps/${ids[0]}`).at(-1)?.body).toEqual({
      pageUrl: 'https://example.com/',
      outcome: 'fail',
      note: 'Focus is trapped in the map',
      version: 1,
    })

    // The page result takes what the steps suggest.
    await wrapper.find('[data-testid="use-suggested"]').trigger('click')
    await wrapper.find('[data-testid="workspace-result"] form').trigger('submit')
    await flushPromises()
    expect(calls(api, 'PUT', '/criteria/2.1.2/result').at(-1)?.body).toEqual({ pageUrl: 'https://example.com/', outcome: 'fail', note: '', version: 0 })
    expect(wrapper.find('[data-testid="workspace-announcement"]').text()).toBe('Result saved.')
  })

  it('shows both versions when someone else saved the same step, and loses neither', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(workspacePath('?criterion=1.4.3'), api)
    const step = stepCatalog.criteria['1.4.3']![0]!.id

    // Someone else saves the step after this page loaded it.
    api.stepResults = {
      [audit().id]: [{ criterion: '1.4.3', pageUrl: null, step, outcome: 'pass', note: 'Checked with the colour tool', version: 1, updatedBy: 'dev@example.com', updatedAt: '2026-12-09T09:00:00Z' }],
    }
    await wrapper.find(`#step-${step}-outcome-2`).setValue(true)
    await flushPromises()
    const conflict = wrapper.find('[data-testid="step-conflict"]')
    expect(conflict.attributes('role')).toBe('alert')
    expect(conflict.text()).toContain('dev@example.com changed this after you opened it')
    expect(conflict.text()).toContain('Passed – Checked with the colour tool')
    expect(conflict.text()).toContain('Your version: Failed')
    expect(wrapper.find('[data-testid="workspace-announcement"]').text()).toBe('Step 1 was changed by someone else. Compare the two versions.')
    expect(api.stepResults[audit().id]![0]!.note).toBe('Checked with the colour tool')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="conflict-mine"]').trigger('click')
    await flushPromises()
    expect(calls(api, 'PUT', `/criteria/1.4.3/steps/${step}`).at(-1)?.body).toMatchObject({ outcome: 'fail', version: 1 })
    expect(wrapper.find('[data-testid="step-conflict"]').exists()).toBe(false)
    expect(api.stepResults[audit().id]![0]).toMatchObject({ outcome: 'fail', version: 2, updatedBy: 'admin@example.com' })
  })

  it('records a finding on several pages with whom it affects, and changes it', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(workspacePath('?criterion=1.1.1&page=https%3A%2F%2Fexample.com%2F'), api)
    await wrapper.find('[data-testid="finding-new"]').trigger('click')

    await wrapper.find('[data-testid="finding-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#finding-new-title-error').text()).toBe('Enter a description of at most 300 characters.')
    expect(document.activeElement?.id).toBe('finding-new-title')

    await wrapper.find('[data-testid="finding-title"]').setValue('Logo has no text alternative')
    await wrapper.find('[data-testid="finding-severity"]').setValue('critical')
    await wrapper.find('#finding-new-users').setValue(true)
    await wrapper.find('#finding-new-pages-1').setValue(true)
    await wrapper.find('#finding-new-recommendation').setValue('Name the organisation in the alt text.')
    expect(await axeViolations()).toEqual([])
    await wrapper.find('[data-testid="finding-form"]').trigger('submit')
    await flushPromises()
    expect(calls(api, 'POST', '/criteria/1.1.1/findings').at(-1)?.body).toEqual({
      title: 'Logo has no text alternative',
      severity: 'critical',
      affectedUsers: ['blind'],
      pages: ['https://example.com/', 'https://example.com/contact'],
      stepsToReproduce: '',
      recommendation: 'Name the organisation in the alt text.',
    })
    const finding = wrapper.find('[data-testid="workspace-finding"]')
    expect(finding.text()).toContain('Blind people')
    expect(finding.text()).toContain('Home, Contact us')
    expect(wrapper.find('[data-testid="workspace-announcement"]').text()).toBe('Finding “Logo has no text alternative” saved.')
  })

  it('gives criteria and pages to people and lets a second person confirm', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled({ requireSecondReview: true })] } })
    api.auditResults[audit().id] = [{ criterion: '2.1.2', pageUrl: null, outcome: 'pass', note: null, updatedBy: 'dev@example.com', updatedAt: '2026-12-09T09:00:00Z', version: 1 }]
    const { wrapper } = await mountApp(workspacePath('?criterion=2.1.2'), api)
    await wrapper.find('[data-testid="criterion-assignee"]').setValue(teammate.id)
    await flushPromises()
    expect(calls(api, 'PUT', '/assignments').at(-1)?.body).toEqual({ criterion: '2.1.2', userId: teammate.id })
    expect(wrapper.findAll('[data-testid="workspace-criterion-link"]')[2]!.text()).toContain('dev@example.com')

    expect(wrapper.find('[data-testid="workspace-review"]').text()).toContain('wait for a second person')
    await wrapper.find('[data-testid="review-confirm"]').trigger('click')
    await flushPromises()
    expect(calls(api, 'POST', '/criteria/2.1.2/review')).toHaveLength(1)
    expect(wrapper.find('[data-testid="workspace-review"]').text()).toContain('Confirmed by admin@example.com')
    expect(await axeViolations()).toEqual([])
  })

  it('uses single-key shortcuts only once turned on, and never while typing', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper, router } = await mountApp(workspacePath(), api)
    const press = async (key: string, target: EventTarget = document.body) => {
      target.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true }))
      await flushPromises()
    }

    await press('j')
    expect(router.currentRoute.value.query.criterion).toBeUndefined()

    await wrapper.find('[data-testid="shortcuts-toggle"]').setValue(true)
    expect(localStorage.getItem(shortcutsStorageKey)).toBe('on')
    await press('j')
    expect(router.currentRoute.value.query.criterion).toBe('1.4.3')
    expect(document.activeElement?.id).toBe('workspace-criterion-heading')
    await press('n')
    expect(router.currentRoute.value.query.page).toBe('https://example.com/')

    const note = wrapper.find('[data-testid="step-note"]').element
    await press('j', note)
    expect(router.currentRoute.value.query.criterion).toBe('1.4.3')

    await wrapper.find('[data-testid="shortcuts-toggle"]').setValue(false)
    await press('k')
    expect(router.currentRoute.value.query.criterion).toBe('1.4.3')
  })

  it('starts a retest round from a locked audit and marks each carried finding fixed or still there', async () => {
    const locked = sampled({ status: 'completed', lockedAt: '2026-12-08T10:00:00Z', lockedBy: 'admin@example.com' })
    const api = fakeApi({ audits: { [project.id]: [locked] } })
    api.findings = {
      [locked.id]: [
        {
          id: 1, criterion: '1.1.1', title: 'Logo has no text alternative', severity: 'serious', affectedUsers: ['blind'], stepsToReproduce: null,
          recommendation: null, pages: [], previousId: null, retest: null, version: 1, createdBy: null, createdAt: '2026-12-08T09:00:00Z',
          updatedBy: null, updatedAt: '2026-12-08T09:00:00Z',
        },
      ],
    }
    const { wrapper, router } = await mountApp(`/projects/${project.id}/audits/${locked.id}`, api)
    expect(wrapper.find('[data-testid="audit-workspace-link"]').text()).toContain('Criteria that passed keep their results')
    await wrapper.find('[data-testid="audit-start-retest"]').trigger('click')
    await flushPromises()
    const roundId = `${locked.id}-r2`
    expect(router.currentRoute.value.params.auditId).toBe(roundId)
    expect(wrapper.find('[data-testid="audit-round"]').text()).toContain('Retest round 2')

    await router.push(`/projects/${project.id}/audits/${roundId}/workspace?criterion=1.1.1`)
    await flushPromises()
    const select = wrapper.find('[data-testid="finding-retest"]')
    expect((select.element as HTMLSelectElement).value).toBe('pending')
    expect(wrapper.find(`label[for="${select.attributes('id')}"]`).text()).toBe('Retest of “Logo has no text alternative”')
    await select.setValue('fixed')
    await flushPromises()
    expect(calls(api, 'PUT', '/findings/700/retest').at(-1)?.body).toEqual({ retest: 'fixed', version: 1 })
    expect(wrapper.find('[data-testid="workspace-announcement"]').text()).toBe('“Logo has no text alternative”: Fixed.')
    expect(await axeViolations()).toEqual([])
  })

  it('saves audit settings as a template and starts an audit from it', async () => {
    const api = fakeApi({ audits: { [project.id]: [] } })
    const { wrapper } = await mountApp(`/projects/${project.id}/audits`, api)
    await wrapper.find('#audit-new-standard-2').setValue(true)
    await wrapper.find('[data-testid="audit-new-second-review"]').setValue(true)
    await wrapper.find('#audit-template-name').setValue('EN 301 549 with review')
    await wrapper.find('[data-testid="audit-template-form"]').trigger('submit')
    await flushPromises()
    expect(calls(api, 'POST', '/api/audit-templates').at(-1)?.body).toMatchObject({ name: 'EN 301 549 with review', standard: 'en301549', requireSecondReview: true })
    expect(wrapper.find('[data-testid="audit-templates"]').text()).toContain('EN 301 549 with review')
    expect(await axeViolations()).toEqual([])

    // A fresh form takes the template's settings.
    wrapper.unmount()
    const { wrapper: again } = await mountApp(`/projects/${project.id}/audits`, api)
    await again.find('[data-testid="audit-new-template"]').setValue('template-1')
    expect((again.find('#audit-new-standard-2').element as HTMLInputElement).checked).toBe(true)
    expect((again.find('[data-testid="audit-new-second-review"]').element as HTMLInputElement).checked).toBe(true)
    await again.find('#audit-new-name').setValue('Autumn audit')
    await again.find('[data-testid="audit-new-form"]').trigger('submit')
    await flushPromises()
    expect(calls(api, 'POST', `/api/projects/${project.id}/audits`).at(-1)?.body).toMatchObject({
      standard: 'en301549',
      requireSecondReview: true,
      templateId: 'template-1',
    })
  })
})
