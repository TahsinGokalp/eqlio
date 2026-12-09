import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { fakeApi, issueDetail, issueTracker, mountApp, project, trackerLink, user } from '@/test/app'
import { axeViolations } from '@/test/axe'

describe('issue tracker connection', () => {
  it('connects a project without ever showing the token, and asks for it again for another address', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)

    const section = () => wrapper.find('[data-testid="tracker-section"]')
    expect(section().find('h2').text()).toBe('Issue tracker')
    expect(section().find('[data-testid="tracker-none"]').exists()).toBe(true)

    await section().find('[data-testid="tracker-connect"]').trigger('click')
    await flushPromises()
    expect(document.activeElement?.id).toBe('tracker-kind')

    // Required fields are named and focus goes to the first.
    await section().find('[data-testid="tracker-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#tracker-target-error').text()).toBe('Check the format shown below the field.')
    expect(wrapper.find('#tracker-token-error').text()).toBe('Enter the access token.')
    expect(document.activeElement?.id).toBe('tracker-target')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#tracker-kind-1').setValue(true) // GitLab
    expect(wrapper.find('#tracker-baseUrl-hint').text()).toContain('Leave empty for gitlab.com.')
    await wrapper.find('#tracker-baseUrl').setValue('https://gitlab.example.org')
    await wrapper.find('#tracker-target').setValue('web/site')
    await wrapper.find('#tracker-token').setValue('glpat-secret-value')
    await wrapper.find('#tracker-labels').setValue('accessibility, wcag')
    await wrapper.find('#tracker-severityLabels').setValue(true)
    await wrapper.find(`#tracker-assignee-${user.id}`).setValue('ada')
    await wrapper.find('#tracker-onFixed-1').setValue(true) // comment only

    await section().find('[data-testid="tracker-form-test"]').trigger('click')
    await flushPromises()
    expect(api.calls.find((call) => call.path === `/api/projects/${project.id}/issue-tracker/test`)?.body).toMatchObject({
      kind: 'gitLab',
      target: 'web/site',
      token: 'glpat-secret-value',
    })

    await section().find('[data-testid="tracker-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'PUT' && call.path === `/api/projects/${project.id}/issue-tracker`)?.body).toEqual({
      kind: 'gitLab',
      baseUrl: 'https://gitlab.example.org',
      target: 'web/site',
      userName: null,
      issueType: null,
      labels: ['accessibility', 'wcag'],
      severityLabels: true,
      assignees: [{ userId: user.id, external: 'ada' }],
      onFixed: 'comment',
      autoOpenCritical: false,
      enabled: true,
      token: 'glpat-secret-value',
    })
    expect(api.issueTrackerTokens[project.id]).toBe('glpat-secret-value')
    expect(wrapper.html()).not.toContain('glpat-secret-value')
    expect(section().find('[data-testid="tracker-summary"]').text()).toContain('GitLab')
    expect(section().find('[data-testid="tracker-summary"]').text()).toContain('Only write a comment')
    expect(document.activeElement?.id).toBe('tracker-edit')
    expect(await axeViolations()).toEqual([])

    // Changing the address without the token: the token is asked for again.
    await section().find('[data-testid="tracker-edit"]').trigger('click')
    await flushPromises()
    expect((wrapper.find('#tracker-token').element as HTMLInputElement).value).toBe('')
    expect(wrapper.find('#tracker-token-hint').text()).toContain('Leave empty to keep the stored token.')
    await wrapper.find('#tracker-baseUrl').setValue('https://gitlab.example.net')
    await section().find('[data-testid="tracker-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#tracker-token-error').text()).toBe('Enter the access token again: the tracker or its address changed.')
    expect(document.activeElement?.id).toBe('tracker-token')

    // An internal address is explained.
    await wrapper.find('#tracker-baseUrl').setValue('https://10.0.0.5')
    await wrapper.find('#tracker-token').setValue('glpat-other')
    await section().find('[data-testid="tracker-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#tracker-baseUrl-error').text()).toContain('Scanner:AllowedPrivateTargets')
  })

  it('removes the connection after asking', async () => {
    const api = fakeApi({ issueTrackers: { [project.id]: issueTracker() } })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)

    await wrapper.find('[data-testid="tracker-remove"]').trigger('click')
    await flushPromises()
    expect(document.body.textContent).toContain('Issues already opened stay there')
    ;(document.body.querySelector('[data-testid="tracker-remove-confirm"]') as HTMLElement).click()
    await flushPromises()
    expect(api.issueTrackers[project.id]).toBeUndefined()
    expect(wrapper.find('[data-testid="tracker-none"]').exists()).toBe(true)
  })

  it('reads in Turkish', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ issueTrackers: { [project.id]: issueTracker({ kind: 'jiraCloud' }) } }))
    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('[data-testid="tracker-section"] h2').text()).toBe('Sorun takip sistemi')
    expect(wrapper.find('[data-testid="tracker-summary"]').text()).toContain('Jira Cloud')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})

describe('issue tracker on an issue', () => {
  it('is hidden while the project has no tracker', async () => {
    const { wrapper } = await mountApp(`/issues/${issueDetail.id}`, fakeApi())
    expect(wrapper.find('[data-testid="tracker-panel"]').exists()).toBe(false)
  })

  it('opens the issue once, with the screenshot only when ticked, and shows its state', async () => {
    const api = fakeApi({ issueTrackers: { [issueDetail.projectId]: issueTracker() } })
    const { wrapper } = await mountApp(`/issues/${issueDetail.id}`, api)

    const panel = () => wrapper.find('[data-testid="tracker-panel"]')
    expect(panel().find('h2').text()).toBe('Issue tracker')
    expect(panel().text()).toContain('This issue has not been opened in GitLab.')
    const screenshot = panel().find('[data-testid="tracker-screenshot"]')
    expect((screenshot.element as HTMLInputElement).checked).toBe(false)
    expect(panel().find('#tracker-screenshot-hint').text()).toContain('may show a page that needs signing in')
    expect(await axeViolations()).toEqual([])

    await screenshot.setValue(true)
    await panel().find('[data-testid="tracker-open-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'POST' && call.path === `/api/issues/${issueDetail.id}/tracker`)?.body).toEqual({ includeScreenshot: true })
    expect(panel().find('[data-testid="tracker-pending"]').text()).toBe('Being opened in GitLab.')
    expect(panel().find('[role="status"]').text()).toBe('The issue is being opened in GitLab.')

    // Opened in the tracker and told it is fixed.
    Object.assign(api.trackerLinks[issueDetail.id]!, {
      status: 'open',
      externalId: '17',
      url: 'https://gitlab.example.org/web/site/-/issues/17',
      externalClosed: false,
      stateCheckedAt: '2026-12-07T10:05:00Z',
      fixStatus: 'done',
      fixedSentAt: '2026-12-07T11:00:00Z',
    })
    wrapper.unmount()
    const again = await mountApp(`/issues/${issueDetail.id}`, api)
    const opened = again.wrapper.find('[data-testid="tracker-opened"] a')
    expect(opened.text()).toContain('Opened in GitLab as #17')
    expect(opened.attributes('href')).toBe('https://gitlab.example.org/web/site/-/issues/17')
    expect(again.wrapper.find('[data-testid="tracker-external-state"]').text()).toContain('Open')
    expect(again.wrapper.find('[data-testid="tracker-fix-state"]').text()).toContain('The tracker was told on')
    expect(again.wrapper.text()).toContain('does not change its status in Eqlio')
    expect(await axeViolations()).toEqual([])

    await again.wrapper.find('[data-testid="tracker-refresh"]').trigger('click')
    await flushPromises()
    expect(again.wrapper.find('[data-testid="tracker-external-state"]').text()).toContain('Closed')
  })

  it('says why opening failed and tries again, and offers no screenshot on GitHub', async () => {
    const api = fakeApi({
      issueTrackers: { [issueDetail.projectId]: issueTracker({ kind: 'gitHub', supportsAttachments: false }) },
      trackerLinks: {
        [issueDetail.id]: trackerLink(issueDetail.id, 'gitHub', { status: 'failed', attempts: 1, error: 'Failed opening the issue: the token was not accepted (401).' }),
      },
    })
    const { wrapper } = await mountApp(`/issues/${issueDetail.id}`, api)

    expect(wrapper.find('[data-testid="tracker-failed"]').text()).toBe('Opening the issue in GitHub failed.')
    const error = wrapper.find('[data-testid="tracker-error"]')
    expect(error.text()).toContain('Reason (in English):')
    expect(error.find('span').attributes('lang')).toBe('en')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="tracker-retry"]').trigger('click')
    await flushPromises()
    expect(api.calls.some((call) => call.path === `/api/issues/${issueDetail.id}/tracker/retry`)).toBe(true)
    expect(wrapper.find('[data-testid="tracker-pending"]').exists()).toBe(true)

    delete api.trackerLinks[issueDetail.id]
    wrapper.unmount()
    const fresh = await mountApp(`/issues/${issueDetail.id}`, api)
    expect(fresh.wrapper.find('[data-testid="tracker-screenshot"]').exists()).toBe(false)
    expect(fresh.wrapper.find('[data-testid="tracker-panel"]').text()).toContain('GitHub does not take screenshots through its API')
  })

  it('lets viewers see the link but not open issues', async () => {
    const api = fakeApi({ user: { ...user, role: 'viewer' }, issueTrackers: { [issueDetail.projectId]: issueTracker() } })
    const { wrapper } = await mountApp(`/issues/${issueDetail.id}`, api)
    expect(wrapper.find('[data-testid="tracker-panel"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="tracker-open"]').exists()).toBe(false)
  })
})

describe('opening ticked issues in the tracker', () => {
  it('opens the ticked issues and says how many were skipped', async () => {
    const api = fakeApi({ issueTrackers: { [project.id]: issueTracker() } })
    const { wrapper } = await mountApp(`/projects/${project.id}/issues`, api)

    const form = wrapper.find('[data-testid="bulk-tracker-form"]')
    expect(form.exists()).toBe(true)
    const boxes = wrapper.findAll('tbody input[type="checkbox"]')
    await boxes[0]!.setValue(true)
    await boxes[1]!.setValue(true)
    await form.trigger('submit')
    await flushPromises()

    const call = api.calls.find((c) => c.path === `/api/projects/${project.id}/issue-tracker/issues`)
    expect((call?.body as { ids: number[] }).ids).toHaveLength(2)
    expect((call?.body as { includeScreenshot: boolean }).includeScreenshot).toBe(false)
    expect(wrapper.text()).toContain('2 issues are being opened; 0 were already opened.')
    expect(await axeViolations()).toEqual([])
  })

  it('is not offered without a tracker', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}/issues`, fakeApi())
    expect(wrapper.find('[data-testid="bulk-tracker-form"]').exists()).toBe(false)
  })
})
