import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { aiProvider, aiSettings, cloudProvider, fakeApi, mountApp } from '@/test/app'

describe('AI settings', () => {
  it('says AI is optional and offers to add a provider when there is none', async () => {
    const { wrapper, api } = await mountApp('/settings/ai', fakeApi({ ai: aiSettings(false), aiUsage: { since: '', totals: [] } }))

    expect(wrapper.find('h1').text()).toBe('AI assistance')
    expect(wrapper.text()).toContain('Eqlio works fully without it')
    expect(wrapper.text()).toContain('No providers yet.')
    expect(wrapper.text()).toContain('Add a provider first.')
    expect(wrapper.text()).toContain('No requests yet.')
    expect(wrapper.find('[data-testid="add-provider"]').attributes('href')).toBe('/settings/ai/providers/new')
    expect(api.calls.filter((call) => call.method !== 'GET')).toEqual([])
    expect(await axeViolations()).toEqual([])
  })

  it('lists providers without their keys, with usage', async () => {
    const { wrapper } = await mountApp('/settings/ai')

    const rows = wrapper.findAll('tbody tr')
    const cloud = wrapper.find(`[data-provider="${cloudProvider.id}"]`)
    expect(cloud.text()).toContain('Cloud')
    expect(cloud.text()).toContain('Anthropic')
    expect(cloud.text()).toContain('Stored')
    expect(wrapper.find(`[data-provider="${aiProvider.id}"]`).text()).toContain('None')
    expect(rows.length).toBe(4)
    expect(wrapper.text()).toContain('1,200')
    expect(wrapper.text()).toContain('Connection test')
    expect(wrapper.find('a[aria-label="Edit Cloud"]').attributes('href')).toBe(`/settings/ai/providers/${cloudProvider.id}/edit`)
  })

  it('tests a connection and announces the result', async () => {
    const { wrapper, api } = await mountApp('/settings/ai')

    await wrapper.find(`[data-provider="${aiProvider.id}"] [data-testid="test-provider"]`).trigger('click')
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'POST', path: `/api/ai/providers/${aiProvider.id}/test`, body: {} })
    const status = wrapper.find('[data-testid="test-result"]')
    expect(status.attributes('role')).toBe('status')
    expect(status.text()).toBe('The connection to Local models works. Models it offers: bge-m3:latest, qwen3:4b-instruct.')

    await wrapper.find(`[data-provider="${cloudProvider.id}"] [data-testid="test-provider"]`).trigger('click')
    await flushPromises()
    expect(status.text()).toBe('The connection to Cloud failed: HTTP 401: invalid x-api-key')
  })

  it('suggests the models a connection test listed, and still takes any other id', async () => {
    const { wrapper } = await mountApp('/settings/ai')

    const model = wrapper.find('#ai-task-explain-model')
    expect(model.attributes('list')).toBeUndefined()
    expect(document.getElementById(model.attributes('aria-describedby')!.split(' ')[0]!)?.textContent).toContain('For example the id listed by Test connection.')

    await wrapper.find(`[data-provider="${aiProvider.id}"] [data-testid="test-provider"]`).trigger('click')
    await flushPromises()

    const list = document.getElementById(model.attributes('list')!)
    expect(list?.tagName).toBe('DATALIST')
    expect([...list!.querySelectorAll('option')].map((option) => option.value)).toEqual(['bge-m3:latest', 'qwen3:4b-instruct'])
    expect(wrapper.text()).toContain('Choose one of the models listed by Test connection, or type another id.')
    // The list belongs to the provider tested: a task using another provider gets no suggestions.
    await wrapper.find('#ai-task-fix-providerId').setValue(cloudProvider.id)
    expect(wrapper.find('#ai-task-fix-model').attributes('list')).toBeUndefined()

    await model.setValue('my-own-model')
    expect((model.element as HTMLInputElement).value).toBe('my-own-model')
    expect(await axeViolations()).toEqual([])
  })

  it('chooses a model for each task', async () => {
    const { wrapper, api } = await mountApp('/settings/ai')

    expect((wrapper.find('#ai-task-explain-providerId').element as HTMLSelectElement).value).toBe(aiProvider.id)
    expect((wrapper.find('#ai-task-explain-model').element as HTMLInputElement).value).toBe('qwen3:4b-instruct')
    expect(wrapper.find('#ai-task-fix-model').attributes('disabled')).toBeDefined()

    await wrapper.find('#ai-task-fix-providerId').setValue(cloudProvider.id)
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#ai-task-fix-model-error').text()).toBe('Enter a model.')
    expect(document.activeElement?.id).toBe('ai-task-fix-model')
    expect(api.calls.some((call) => call.method === 'PUT')).toBe(false)

    await wrapper.find('#ai-task-fix-model').setValue('  large-model ')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(api.calls).toContainEqual({
      method: 'PUT',
      path: '/api/ai/tasks',
      body: {
        explain: { providerId: aiProvider.id, model: 'qwen3:4b-instruct' },
        fix: { providerId: cloudProvider.id, model: 'large-model' },
        altText: null,
        summary: null,
        assistant: null,
        review: null,
      },
    })
    expect(api.ai.tasks.find((task) => task.task === 'fix')?.model).toBe('large-model')

    // Switching a task off sends null for it.
    await wrapper.find('#ai-task-explain-providerId').setValue('')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(api.calls.filter((call) => call.method === 'PUT').at(-1)?.body).toEqual({
      explain: null,
      fix: { providerId: cloudProvider.id, model: 'large-model' },
      altText: null,
      summary: null,
      assistant: null,
      review: null,
    })
  })

  it('sets how long assistant conversations are kept and the daily limit per person', async () => {
    const { wrapper, api } = await mountApp('/settings/ai')

    const card = wrapper.find('[data-testid="assistant-settings"]')
    expect(wrapper.find('#ai-assistant-heading').text()).toBe('Assistant conversations')
    const days = card.find('#assistant-keep-days')
    const daily = card.find('#assistant-daily')
    expect((days.element as HTMLInputElement).value).toBe('90')
    expect((daily.element as HTMLInputElement).value).toBe('')

    await days.setValue('0')
    await daily.setValue('abc')
    await card.trigger('submit')
    await flushPromises()
    expect(days.attributes('aria-invalid')).toBe('true')
    expect(daily.attributes('aria-invalid')).toBe('true')
    expect(document.activeElement?.id).toBe('assistant-keep-days')
    expect(api.calls.some((call) => call.method === 'PUT' && call.path === '/api/ai/assistant')).toBe(false)

    await days.setValue('30')
    await daily.setValue('50')
    await card.trigger('submit')
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'PUT', path: '/api/ai/assistant', body: { keepDays: 30, dailyRequestsPerUser: 50 } })

    await daily.setValue('')
    await card.trigger('submit')
    await flushPromises()
    expect(api.calls.filter((call) => call.path === '/api/ai/assistant').at(-1)?.body).toEqual({ keepDays: 30, dailyRequestsPerUser: null })
    expect(await axeViolations()).toEqual([])
  })

  it('switches each kind of AI review on or off on its own', async () => {
    const { wrapper, api } = await mountApp('/settings/ai')
    await flushPromises()

    expect(wrapper.find('#ai-review-heading').text()).toBe('AI review')
    const links = wrapper.find('[data-testid="ai-review-links"]')
    expect((links.element as HTMLInputElement).checked).toBe(true)
    await links.setValue(false)
    await wrapper.find('[data-testid="review-settings"]').trigger('submit')
    await flushPromises()
    expect(api.calls).toContainEqual({
      method: 'PUT',
      path: '/api/ai/review',
      body: { altText: true, links: false, headings: true, plainLanguage: true },
    })
    expect(await axeViolations()).toEqual([])
  })

  it('deletes a provider after confirmation', async () => {
    const { wrapper, api } = await mountApp('/settings/ai')

    await wrapper.find(`[data-provider="${aiProvider.id}"] [data-testid="delete-provider"]`).trigger('click')
    await flushPromises()
    const confirm = document.querySelector<HTMLButtonElement>('[data-testid="delete-confirm"]')!
    expect(document.body.textContent).toContain('Delete Local models?')
    confirm.click()
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'DELETE', path: `/api/ai/providers/${aiProvider.id}`, body: undefined })
    expect(wrapper.find(`[data-provider="${aiProvider.id}"]`).exists()).toBe(false)
    expect(api.ai.tasks.every((task) => task.providerId === null)).toBe(true)
  })
})

describe('AI provider form', () => {
  it('checks the fields and moves focus to the first error', async () => {
    const { wrapper, api } = await mountApp('/settings/ai/providers/new')

    await wrapper.find('#ai-provider-timeoutSeconds').setValue('2')
    await wrapper.find('#ai-provider-maxRetries').setValue('9')
    await wrapper.find('#ai-provider-maxConcurrency').setValue('0')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#ai-provider-name-error').text()).toBe('Enter a name.')
    expect(wrapper.find('#ai-provider-baseUrl-error').text()).toContain('Enter a full http or https address')
    expect(wrapper.find('#ai-provider-timeoutSeconds-error').text()).toBe('Enter a whole number from 5 to 600.')
    expect(wrapper.find('#ai-provider-maxRetries-error').text()).toBe('Enter a whole number from 0 to 5.')
    expect(wrapper.find('#ai-provider-maxConcurrency-error').text()).toBe('Enter a whole number from 1 to 20.')
    expect(document.activeElement?.id).toBe('ai-provider-name')
    expect(api.calls.some((call) => call.method === 'POST')).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('adds a provider with its key and never shows the key again', async () => {
    const { wrapper, router, api } = await mountApp('/settings/ai/providers/new')

    await wrapper.find('#ai-provider-name').setValue('Hosted')
    await wrapper.find('#ai-provider-kind-1').setValue(true)
    expect(wrapper.find('#ai-provider-baseUrl-hint').text()).toBe('Leave empty for the public API.')
    expect(wrapper.find('#ai-provider-apiKey').attributes('type')).toBe('password')
    await wrapper.find('#ai-provider-apiKey').setValue('sk-secret-value')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({
      method: 'POST',
      path: '/api/ai/providers',
      body: { name: 'Hosted', kind: 'anthropic', baseUrl: '', apiKey: 'sk-secret-value', timeoutSeconds: 60, maxRetries: 2, maxConcurrency: 2 },
    })
    expect(router.currentRoute.value.name).toBe('ai-settings')
    expect(wrapper.html()).not.toContain('sk-secret-value')
    expect(wrapper.text()).toContain('Hosted')
  })

  it('keeps the stored key unless a new one is entered or removal is ticked', async () => {
    const { wrapper, api } = await mountApp(`/settings/ai/providers/${cloudProvider.id}/edit`)

    expect((wrapper.find('#ai-provider-name').element as HTMLInputElement).value).toBe('Cloud')
    expect((wrapper.find('#ai-provider-apiKey').element as HTMLInputElement).value).toBe('')
    expect(wrapper.find('#ai-provider-apiKey-hint').text()).toContain('A key is stored.')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    const kept = api.calls.find((call) => call.method === 'PUT')!.body as Record<string, unknown>
    expect('apiKey' in kept).toBe(false)

    const second = await mountApp(`/settings/ai/providers/${cloudProvider.id}/edit`)
    await second.wrapper.find('#ai-provider-removeKey').setValue(true)
    await second.wrapper.find('form').trigger('submit')
    await flushPromises()
    expect((second.api.calls.find((call) => call.method === 'PUT')!.body as Record<string, unknown>).apiKey).toBe('')
  })

  it('asks for the stored key again when the address changes', async () => {
    const { wrapper, api } = await mountApp(`/settings/ai/providers/${cloudProvider.id}/edit`)

    await wrapper.find('#ai-provider-baseUrl').setValue('https://elsewhere.example.org')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(api.calls.some((call) => call.method === 'PUT')).toBe(false)
    expect(wrapper.find('#ai-provider-apiKey-error').text()).toContain('Enter it again, or remove it')
    expect(document.activeElement?.id).toBe('ai-provider-apiKey')

    await wrapper.find('#ai-provider-apiKey').setValue('a-new-key')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect((api.calls.find((call) => call.method === 'PUT')!.body as Record<string, unknown>).apiKey).toBe('a-new-key')
  })

  it('shows a server name clash on the name field', async () => {
    const { wrapper } = await mountApp('/settings/ai/providers/new')

    await wrapper.find('#ai-provider-name').setValue('cloud')
    await wrapper.find('#ai-provider-baseUrl').setValue('http://localhost:8000/v1')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#ai-provider-name-error').text()).toBe('Another provider has this name.')
    expect(document.activeElement?.id).toBe('ai-provider-name')
  })

  it('says when the provider does not exist', async () => {
    const { wrapper } = await mountApp('/settings/ai/providers/0193b0e0-0000-7000-8000-00000000ffff/edit')
    expect(wrapper.text()).toContain('This provider does not exist.')
  })
})
