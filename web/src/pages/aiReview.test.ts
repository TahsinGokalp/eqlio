import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { resetAiStatus } from '@/composables/useAiStatus'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { aiReviewOverview, aiSettings, aiSettingsWithReview, completedScan, fakeApi, mountApp } from '@/test/app'

const path = `/scans/${completedScan.id}/ai-review`

function sent(api: ReturnType<typeof fakeApi>) {
  return api.calls.filter((call) => call.method !== 'GET' && call.path.includes('ai-review'))
}

function button(testId: string): HTMLButtonElement {
  return document.body.querySelector(`[data-testid="${testId}"]`) as HTMLButtonElement
}

describe('AI review', () => {
  it('is offered on the scan page once the review task has a model', async () => {
    resetAiStatus()
    const off = await mountApp(`/scans/${completedScan.id}`, fakeApi({ ai: aiSettings() }))
    expect(off.wrapper.find('[data-testid="scan-ai-review"]').exists()).toBe(false)

    resetAiStatus()
    const on = await mountApp(`/scans/${completedScan.id}`, fakeApi({ ai: aiSettingsWithReview() }))
    const link = on.wrapper.find('[data-testid="scan-ai-review"]')
    expect(link.text()).toBe('AI review of wording: text alternatives, links, headings, plain language')
    expect(link.attributes('href')).toBe(path)
  })

  it('offers each review on its own and only those switched on with a model', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ ai: aiSettingsWithReview(), aiReview: { [completedScan.id]: aiReviewOverview() } }))
    expect(wrapper.find('h1').text()).toBe('AI review')
    const altText = wrapper.find('[data-testid="review-kind-altText"]')
    expect(altText.attributes('disabled')).toBeDefined()
    expect(wrapper.find('#review-kind-altText-hint').text()).toContain('Needs a model that can see images')
    expect(wrapper.find('[data-testid="review-kind-headings"]').attributes('disabled')).toBeDefined()
    expect(wrapper.find('#review-kind-headings-hint').text()).toBe('Switched off in the AI settings.')
    expect((wrapper.find('[data-testid="review-kind-links"]').element as HTMLInputElement).checked).toBe(true)
    expect(wrapper.find('#review-kind-plainLanguage-hint').text()).toContain('Only pages in English, Turkish, German')
  })

  it('shows the number of requests before anything is sent, then starts', async () => {
    const api = fakeApi({ ai: aiSettingsWithReview(), aiReview: { [completedScan.id]: aiReviewOverview() } })
    const { wrapper } = await mountApp(path, api)

    await wrapper.find('[data-testid="review-scope-sample"]').setValue(true)
    await wrapper.find('[data-testid="review-audit"]').setValue('0193a000-0000-7000-8000-0000000a0d17')
    await wrapper.find('[data-testid="review-plan"]').trigger('click')
    await flushPromises()

    // Only the plan was asked for: it sends nothing to a model.
    expect(sent(api)).toEqual([
      {
        method: 'POST',
        path: `/api/scans/${completedScan.id}/ai-review/plan`,
        body: { kinds: ['links', 'plainLanguage'], auditId: '0193a000-0000-7000-8000-0000000a0d17' },
      },
    ])
    const estimate = document.body.querySelector('[data-testid="review-estimate"]')!
    expect(document.body.querySelector('[data-testid="review-requests"]')!.textContent).toBe('4')
    expect(estimate.textContent).toContain('about 8,000')
    expect(document.body.textContent).toContain('go to Local models (qwen3:4b-instruct)')
    expect(button('review-start').textContent).toContain('Start (4 requests at most)')

    button('review-start').click()
    await flushPromises()
    expect(sent(api).at(-1)).toEqual({
      method: 'POST',
      path: `/api/scans/${completedScan.id}/ai-review`,
      body: { kinds: ['links', 'plainLanguage'], auditId: '0193a000-0000-7000-8000-0000000a0d17', lang: 'en', confirmSignedIn: false },
    })
    expect(wrapper.find('[data-testid="review-status"]').text()).toBe('The review started: 2 pages, at most 4 requests.')
    expect(wrapper.find('[data-testid="review-run"]').text()).toContain('Reading the pages.')
  })

  it('does not start a review of a site behind a sign-in without a separate confirmation', async () => {
    const api = fakeApi({ ai: aiSettingsWithReview(), aiReview: { [completedScan.id]: aiReviewOverview({ signInRequired: true }) } })
    const { wrapper } = await mountApp(path, api)
    await wrapper.find('[data-testid="review-plan"]').trigger('click')
    await flushPromises()

    button('review-start').click()
    await flushPromises()
    expect(sent(api).filter((call) => !call.path.endsWith('/plan'))).toEqual([])
    expect(document.body.querySelector('[data-testid="review-ask-error"]')!.textContent).toContain('Confirm that pages behind the sign-in may be sent')

    button('review-confirm-sign-in').click()
    await flushPromises()
    button('review-start').click()
    await flushPromises()
    expect(sent(api).at(-1)!.body).toMatchObject({ confirmSignedIn: true })
  })

  it('lists findings as suggestions apart from the issues, and records one as an issue', async () => {
    const api = fakeApi({ ai: aiSettingsWithReview(), aiReview: { [completedScan.id]: aiReviewOverview() } })
    const { wrapper } = await mountApp(path, api)
    expect(wrapper.text()).toContain('Suggestions, not failures')
    expect(wrapper.text()).toContain('do not change the score')

    const findings = wrapper.findAll('[data-testid="review-finding"]')
    expect(findings).toHaveLength(2)
    expect(findings[0]!.find('h3').text()).toBe('1. Link and button texts')
    expect(findings[0]!.text()).toContain('AI suggestion, needs a person')
    expect(findings[0]!.text()).toContain('High confidence')
    expect(findings[0]!.text()).toContain('Read more about opening hours')
    expect(findings[1]!.text()).toContain('Medium confidence')

    await wrapper.find('[data-testid="review-dismiss-1"]').trigger('click')
    await flushPromises()
    expect(sent(api).at(-1)).toEqual({ method: 'PUT', path: '/api/ai-review/findings/2/status', body: { status: 'dismissed' } })
    expect(wrapper.findAll('[data-testid="review-finding"]')).toHaveLength(1)

    await wrapper.find('[data-testid="review-record-0"]').trigger('click')
    await flushPromises()
    const title = document.body.querySelector('[data-testid="record-title"]') as HTMLInputElement
    expect(title.value).toBe('“Read more” does not say where it goes.')
    button('record-confirm').click()
    await flushPromises()
    expect(sent(api).at(-1)).toEqual({
      method: 'POST',
      path: '/api/ai-review/findings/1/issue',
      body: { title: '“Read more” does not say where it goes.', criterion: '2.4.4', impact: 'moderate' },
    })
    expect(wrapper.find('[data-testid="review-status"]').text()).toBe('Recorded as an issue.')

    await wrapper.find('[data-testid="review-status-filter"]').setValue('accepted')
    expect(wrapper.find('[data-testid="review-issue-0"]').attributes('href')).toBe('/issues/77')
  })

  it('has no accessibility violations and is translated', async () => {
    const api = fakeApi({ ai: aiSettingsWithReview(), aiReview: { [completedScan.id]: aiReviewOverview({ signInRequired: true }) } })
    const { wrapper } = await mountApp(path, api)
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Yapay zekâ incelemesi')
    expect(wrapper.text()).toContain('Yapay zekâ önerisi, insan bakmalı')
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('KI-Prüfung')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})
