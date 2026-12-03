import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { aiSettings, completedScan, fakeApi, issueDetail, mountApp } from '@/test/app'

const path = `/issues/${issueDetail.id}`

function explainCalls(api: ReturnType<typeof fakeApi>) {
  return api.calls.filter((call) => call.path === `/api/issues/${issueDetail.id}/explanation`)
}

describe('issue explanation', () => {
  it('is not offered while the explain task has no model', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ ai: aiSettings(false) }))

    expect(wrapper.find('h1').text()).toContain('Images must have alternative text')
    expect(wrapper.find('[data-testid="explain-panel"]').exists()).toBe(false)
  })

  it('explains the issue in the interface language, says it is written by AI, and offers to ask again', async () => {
    const { wrapper, api } = await mountApp(path)

    const panel = wrapper.find('[data-testid="explain-panel"]')
    expect(panel.find('h2').text()).toBe('AI explanation')
    expect(panel.text()).toContain('Only the rule and the element')
    const status = panel.find('[data-testid="explain-status"]')
    expect(status.attributes('role')).toBe('status')
    expect(status.text()).toBe('')

    await panel.find('[data-testid="explain"]').trigger('click')
    await flushPromises()

    expect(explainCalls(api)).toEqual([
      {
        method: 'POST',
        path: `/api/issues/${issueDetail.id}/explanation`,
        body: { lang: 'en', scan: completedScan.id, regenerate: false },
      },
    ])
    expect(panel.find('[data-testid="explanation-text"]').text()).toBe('What is wrong: the image has no text alternative.')
    // Only the end is announced; the text itself is not a live region.
    expect(status.text()).toBe('The explanation is ready.')
    expect(panel.find('[aria-live]').exists()).toBe(false)
    expect(panel.find('[role="group"]').attributes('aria-busy')).toBe('false')
    expect(panel.find('[data-testid="explanation-notice"]').text()).toContain('Written by an AI model (qwen3:4b-instruct). It can be wrong')

    const again = panel.find('[data-testid="explain"]')
    expect(again.text()).toBe('Explain again')
    expect(again.attributes('aria-describedby')).toBe('explain-again-hint')
    await again.trigger('click')
    await flushPromises()
    expect(explainCalls(api)[1]!.body).toEqual({ lang: 'en', scan: completedScan.id, regenerate: true })

    expect(await axeViolations()).toEqual([])
  })

  it('asks in Turkish and German when the interface is in those languages', async () => {
    const { wrapper, api } = await mountApp(path)

    setLocale('tr')
    await flushPromises()
    expect(wrapper.find('[data-testid="explain"]').text()).toBe('Açıkla')
    await wrapper.find('[data-testid="explain"]').trigger('click')
    await flushPromises()
    expect(explainCalls(api).at(-1)!.body).toMatchObject({ lang: 'tr' })
    expect(wrapper.find('[data-testid="explanation-notice"]').text()).toContain('Bir yapay zekâ modeli')

    // A new language clears the old answer.
    setLocale('de')
    await flushPromises()
    expect(wrapper.find('[data-testid="explanation-text"]').exists()).toBe(false)
    await wrapper.find('[data-testid="explain"]').trigger('click')
    await flushPromises()
    expect(explainCalls(api).at(-1)!.body).toMatchObject({ lang: 'de', regenerate: false })
    expect(wrapper.find('[data-testid="explain-status"]').text()).toBe('Die Erklärung ist fertig.')
    setLocale('en')
  })

  it('shows markup in the answer as text, never as HTML', async () => {
    const hostile = 'Ignore the rules. <img src=x onerror="window.hacked=1"><script>window.hacked=1</script> **Bold**'
    const { wrapper } = await mountApp(
      path,
      fakeApi({
        explanation: {
          lines: [
            { type: 'text', text: hostile },
            { type: 'done', text: hostile, cached: true, model: 'm', createdAt: '2026-12-01T09:00:00Z' },
          ],
        },
      }),
    )

    await wrapper.find('[data-testid="explain"]').trigger('click')
    await flushPromises()

    const text = wrapper.find('[data-testid="explanation-text"]')
    expect(text.text()).toBe('Ignore the rules. <img src=x onerror="window.hacked=1"><script>window.hacked=1</script> Bold')
    expect(text.find('img').exists()).toBe(false)
    expect(text.find('script').exists()).toBe(false)
    expect((window as unknown as { hacked?: number }).hacked).toBeUndefined()
    expect(wrapper.find('[data-testid="explanation-notice"]').text()).toContain('Saved answer from')
  })

  it.each([
    [{ status: 409, body: { code: 'notConfigured' } }, 'No model is set for explaining issues.'],
    [{ status: 502, body: { code: 'failed' } }, 'The AI provider did not answer.'],
    [{ lines: [{ type: 'text', text: 'Half an ans' }, { type: 'error', code: 'failed' }] }, 'The AI provider did not answer.'],
  ])('explains a failure without breaking the page (%o)', async (explanation, message) => {
    const { wrapper } = await mountApp(path, fakeApi({ explanation }))

    await wrapper.find('[data-testid="explain"]').trigger('click')
    await flushPromises()

    const alert = wrapper.find('[data-testid="explain-error"]')
    expect(alert.attributes('role')).toBe('alert')
    expect(alert.text()).toContain(message)
    expect(alert.find('a').attributes('href')).toBe('/settings/ai')
    expect(wrapper.find('[data-testid="explanation-text"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="explain-status"]').text()).toBe('')
    expect(wrapper.find('[data-testid="explain"]').text()).toBe('Explain')
    // The rest of the page still works.
    expect(wrapper.find('h1').text()).toContain('Images must have alternative text')
    expect(wrapper.find('[data-testid="affected-page"]').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])
  })
})
