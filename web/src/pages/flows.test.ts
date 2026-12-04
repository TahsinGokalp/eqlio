import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'

// The editor and the project page are large and every test runs axe, which takes more than the default 5 s under load.
const timeout = 30_000

const flowsPath = `/api/projects/${project.id}/flows`

describe('user flows', () => {
  it('lists the project’s flows and links to adding one', async () => {
    const api = fakeApi({
      flows: {
        [project.id]: [
          { id: 'f1', name: 'Sign in', kind: 'signIn', steps: [{ action: 'goto', url: '/login' }], secrets: { password: 'p' }, lastRun: null },
        ],
      },
    })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const section = wrapper.find('[data-testid="flows-section"]')
    expect(section.find('h2').text()).toBe('User flows')
    const item = section.find('[data-testid="flow-item"]')
    expect(item.text()).toContain('Sign in')
    expect(item.text()).toContain('Sign-in flow · 1 step')
    expect(item.text()).toContain('Not run yet')
    expect(section.find('[data-testid="flow-add"]').attributes('href')).toBe(`/projects/${project.id}/flows/new`)
    expect(wrapper.html()).not.toContain('"p"')
  }, timeout)

  it('builds a flow with the keyboard: steps added, moved and removed, a secret typed and never shown again', async () => {
    const api = fakeApi()
    const { wrapper, router } = await mountApp(`/projects/${project.id}/flows/new`, api)
    expect(wrapper.find('h1').text()).toBe('Add a user flow')
    expect(wrapper.find('[data-testid="flow-side-effects"]').text()).toContain('act on the real site')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#flow-name').setValue('Sign in and apply')
    let steps = wrapper.findAll('[data-testid="flow-step"]')
    expect(steps).toHaveLength(2)
    expect(steps[0]!.find('legend').text()).toBe('Step 1: Open an address')
    await steps[0]!.find('input[id$="-url"]').setValue('/login')

    // A new step gets the focus on its action.
    await wrapper.find('[data-testid="flow-add-step"]').trigger('click')
    await flushPromises()
    steps = wrapper.findAll('[data-testid="flow-step"]')
    const added = steps[2]!.find('select[id$="-action"]')
    expect(document.activeElement).toBe(added.element)
    await added.setValue('fill')
    await steps[2]!.find('input[type="radio"][value="label"]').setValue(true)
    await steps[2]!.find('input[id$="-label"]').setValue('Password')
    await steps[2]!.find('input[type="radio"][value="secret"]').setValue(true)
    expect(steps[2]!.text()).toContain('Add a secret below first.')

    await wrapper.find('[data-testid="flow-add-secret"]').trigger('click')
    await flushPromises()
    const secretName = wrapper.find('[data-testid="flow-secrets"] input[id$="-name"]')
    expect(document.activeElement).toBe(secretName.element)
    await secretName.setValue('password')
    await wrapper.find('[data-testid="flow-secrets"] input[id$="-value"]').setValue('flow-secret-41c7')
    await steps[2]!.find('select[id$="-secret"]').setValue('password')

    // Moving the fill step up keeps the focus on its button and says where it went.
    const up = steps[2]!.find('button[id$="-up"]')
    ;(up.element as HTMLButtonElement).focus()
    await up.trigger('click')
    await flushPromises()
    steps = wrapper.findAll('[data-testid="flow-step"]')
    expect(steps[1]!.find('legend').text()).toBe('Step 2: Type into a field')
    expect(document.activeElement).toBe(steps[1]!.find('button[id$="-up"]').element)
    expect(wrapper.find('[role="status"][aria-live="polite"]').text()).toBe('Step moved to position 2.')

    // The scan step needs a name.
    await wrapper.find('[data-testid="flow-form"]').trigger('submit')
    await flushPromises()
    const state = steps[2]!.find('input[id$="-state"]')
    expect(wrapper.find(`#${state.attributes('id')}-error`).text()).toBe('Name the page state; each scan step has a name of its own.')
    expect(document.activeElement).toBe(state.element)
    expect(await axeViolations()).toEqual([])

    await state.setValue('Signed in')
    await wrapper.find('[data-testid="flow-form"]').trigger('submit')
    await flushPromises()

    expect(api.calls.filter((call) => call.method === 'POST' && call.path === flowsPath).at(-1)?.body).toEqual({
      name: 'Sign in and apply',
      kind: 'journey',
      steps: [
        { action: 'goto', url: '/login' },
        { action: 'fill', target: { label: 'Password' }, secret: 'password' },
        { action: 'scan', state: 'Signed in' },
      ],
      secrets: [{ name: 'password', value: 'flow-secret-41c7' }],
    })
    expect(router.currentRoute.value.name).toBe('flow')
    expect(wrapper.find('h1').text()).toBe('Edit user flow')
    expect(wrapper.html()).not.toContain('flow-secret-41c7')
    expect(wrapper.find('[data-testid="flow-secrets"]').text()).toContain('Stored. Leave empty to keep it.')

    // Saving again keeps the stored secret without sending it.
    api.calls.length = 0
    await wrapper.find('[data-testid="flow-form"]').trigger('submit')
    await flushPromises()
    const update = api.calls.find((call) => call.method === 'PUT')
    expect((update?.body as { secrets: unknown }).secrets).toEqual([{ name: 'password', value: null }])
    expect(api.flows[project.id]![0]!.secrets).toEqual({ password: 'flow-secret-41c7' })

    // A removed step hands the focus to the next one.
    steps = wrapper.findAll('[data-testid="flow-step"]')
    await steps[1]!.findAll('button').at(-1)!.trigger('click')
    await flushPromises()
    steps = wrapper.findAll('[data-testid="flow-step"]')
    expect(steps).toHaveLength(2)
    expect(document.activeElement).toBe(steps[1]!.find('select[id$="-action"]').element)
  }, timeout)

  it('tries the saved flow and shows where it stopped, with the masked screenshot', async () => {
    const api = fakeApi({
      flows: {
        [project.id]: [
          {
            id: 'f2',
            name: 'Checkout',
            kind: 'journey',
            steps: [
              { action: 'goto', url: '/cart' },
              { action: 'click', target: { role: 'button', name: 'Pay' } },
              { action: 'scan', state: 'Paid' },
            ],
            secrets: {},
            lastRun: null,
          },
        ],
      },
      flowRun: () => ({
        scanId: 'scan-f2',
        status: 'failed',
        problem: { code: 'flowStepFailed', args: { flow: 'Checkout', step: '2', action: 'click' } },
        createdAt: '2026-12-04T11:00:00Z',
        finishedAt: '2026-12-04T11:00:20Z',
        steps: [
          { position: 0, flow: 'journey', index: 0, action: 'goto', description: '/cart', status: 'passed', url: 'https://example.com/cart', durationMs: 900, problem: null, hasScreenshot: false },
          {
            position: 1, flow: 'journey', index: 1, action: 'click', description: 'button "Pay"', status: 'failed', url: 'https://example.com/cart', durationMs: 15000,
            problem: { code: 'flowElementNotFound', args: { target: 'button "Pay"', seconds: '15' } }, hasScreenshot: true,
          },
          { position: 2, flow: 'journey', index: 2, action: 'scan', description: 'Paid', status: 'notRun', url: null, durationMs: 0, problem: null, hasScreenshot: false },
        ],
      }),
    })
    const { wrapper } = await mountApp(`/projects/${project.id}/flows/f2`, api)
    expect(wrapper.find('[data-testid="flow-last-run"]').text()).toContain('The flow has not run yet.')

    // Unsaved changes are not tried.
    await wrapper.find('#flow-name').setValue('Checkout 2')
    await wrapper.find('[data-testid="flow-run"]').trigger('click')
    await flushPromises()
    expect(wrapper.text()).toContain('Save the changes first')
    await wrapper.find('#flow-name').setValue('Checkout')

    await wrapper.find('[data-testid="flow-run"]').trigger('click')
    await flushPromises()
    const results = wrapper.find('[data-testid="flow-steps"]')
    const items = results.findAll('li')
    expect(items.map((item) => item.attributes('data-step-status'))).toEqual(['passed', 'failed', 'notRun'])
    expect(items[1]!.text().replace(/\s+/g, ' ')).toContain('Step 2: Click button "Pay"')
    expect(items[1]!.find('[data-testid="flow-step-problem"]').text()).toBe('No element was found for button "Pay" within 15 seconds.')
    const image = items[1]!.find('[data-testid="flow-step-screenshot"]')
    expect(image.attributes('src')).toBe('/api/scans/scan-f2/flow-steps/1/screenshot')
    expect(image.attributes('alt')).toBe('The page when step 2 failed. Password fields and fields holding a secret are covered.')
    expect(items[2]!.text()).toContain('Not run')
    expect(await axeViolations()).toEqual([])
  }, timeout)

  it('names the server’s errors in the interface language and deletes after asking', async () => {
    const api = fakeApi({
      flows: {
        [project.id]: [{ id: 'f3', name: 'Sign in', kind: 'signIn', steps: [{ action: 'goto', url: '/login' }], secrets: {}, lastRun: null }],
      },
    })
    const { wrapper, router } = await mountApp(`/projects/${project.id}/flows/new`, api)
    await wrapper.find('#flow-name').setValue('Second sign-in')
    await wrapper.find('#flow-kind-1').setValue(true)
    await wrapper.find('[data-testid="flow-step"] input[id$="-url"]').setValue('/login')
    await wrapper.findAll('[data-testid="flow-step"]')[1]!.find('select[id$="-action"]').setValue('click')
    await wrapper.find('[data-testid="flow-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#flow-kind-error').text()).toBe('The project has a sign-in flow already.')

    await router.push(`/projects/${project.id}/flows/f3`)
    await flushPromises()
    await wrapper.find('[data-testid="flow-delete"]').trigger('click')
    await flushPromises()
    document.querySelector<HTMLButtonElement>('[data-testid="flow-delete-confirm"]')!.click()
    await flushPromises()
    expect(api.flows[project.id]).toEqual([])
    expect(router.currentRoute.value.name).toBe('project')
  }, timeout)
})
