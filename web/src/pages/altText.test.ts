import { flushPromises } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { resetAiStatus } from '@/composables/useAiStatus'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { aiSettingsWithAltText, aiSettingsWithFix, altTextList, completedScan, fakeApi, mountApp } from '@/test/app'

const path = `/scans/${completedScan.id}/alt-text`

function requests(api: ReturnType<typeof fakeApi>) {
  return api.calls.filter((call) => call.method !== 'GET' && call.path.includes('alt-text'))
}

describe('alternative-text suggestions', () => {
  it('are not offered on the scan page while the task has no vision model', async () => {
    resetAiStatus()
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, fakeApi({ ai: aiSettingsWithFix() }))
    expect(wrapper.find('[data-testid="scan-alt-text"]').exists()).toBe(false)
  })

  it('are offered on the scan page once the task has a model', async () => {
    resetAiStatus()
    const enabled = await mountApp(`/scans/${completedScan.id}`, fakeApi({ ai: aiSettingsWithAltText() }))
    const link = enabled.wrapper.find('[data-testid="scan-alt-text"]')
    expect(link.text()).toBe('Suggest text alternatives for images')
    expect(link.attributes('href')).toBe(path)
  })

  it('says the feature is off when opened without a model, and offers nothing to send', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ altText: { [completedScan.id]: altTextList({ enabled: false }) } }))
    expect(wrapper.text()).toContain('Alternative-text suggestions are switched off')
    expect(wrapper.find('[data-testid="alt-suggest-all"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="alt-suggest-0"]').exists()).toBe(false)
  })

  it('shows the cost before sending and labels each suggestion as a draft in the page language', async () => {
    const api = fakeApi({ ai: aiSettingsWithAltText(), altText: { [completedScan.id]: altTextList() } })
    const { wrapper } = await mountApp(path, api)

    expect(wrapper.find('h1').text()).toBe('Alternative text suggestions')
    expect(wrapper.text()).toContain('Drafts that need a person\'s approval')
    const items = wrapper.findAll('[data-testid="alt-item"]')
    expect(items).toHaveLength(2)
    expect(items[0]!.find('h2').text()).toBe('Image 1: logo.png')
    expect(items[0]!.text()).toContain('It has no text alternative.')

    const draft = items[1]!.find('[data-testid="alt-suggestion"]')
    expect(draft.text()).toContain('Draft, needs approval')
    expect(draft.text()).toContain('Complex (chart or diagram)')
    expect(draft.text()).toContain('Written by the AI model qwen2.5vl:3b')
    const input = draft.find('textarea')
    expect((input.element as HTMLTextAreaElement).value).toBe('Aylara göre satışlar artıyor')
    expect(input.attributes('lang')).toBe('tr')
    expect(draft.find('img').attributes('alt')).toBe('The image IMG_2041.jpg as it was taken from the page')

    await wrapper.find('[data-testid="alt-suggest-all"]').trigger('click')
    await flushPromises()
    const estimate = document.body.querySelector('[data-testid="alt-estimate"]')!
    expect(estimate.textContent).toContain('1')
    expect(estimate.textContent).toContain('about 1,500')
    expect(document.body.textContent).toContain('Send the image for a suggestion?')
    expect(requests(api)).toEqual([])

    ;(document.body.querySelector('[data-testid="alt-ask-confirm"]') as HTMLButtonElement).click()
    await flushPromises()
    expect(requests(api)).toEqual([
      { method: 'POST', path: `/api/scans/${completedScan.id}/alt-text`, body: { all: true, lang: 'en', confirmSignedIn: false } },
    ])
    expect(wrapper.find('[data-testid="alt-status"]').text()).toBe('1 suggestion is being written.')
    expect(wrapper.find('[data-testid="alt-working"]').text()).toBe('Waiting to take the image from the page…')
  })

  it('asks for a separate confirmation before images of a site behind a sign-in are sent', async () => {
    const api = fakeApi({ ai: aiSettingsWithAltText(), altText: { [completedScan.id]: altTextList({ signInRequired: true }) } })
    const { wrapper } = await mountApp(path, api)
    expect(wrapper.find('[data-testid="alt-sign-in"]').text()).toContain('This project signs in to its site')

    await wrapper.find('[data-testid="alt-suggest-0"]').trigger('click')
    await flushPromises()
    ;(document.body.querySelector('[data-testid="alt-ask-confirm"]') as HTMLButtonElement).click()
    await flushPromises()
    expect(requests(api)).toEqual([])
    expect(document.body.querySelector('[data-testid="alt-ask-error"]')!.textContent).toContain('Confirm that images of pages behind the sign-in may be sent.')

    ;(document.body.querySelector('[data-testid="alt-confirm-sign-in"]') as HTMLInputElement).click()
    await flushPromises()
    ;(document.body.querySelector('[data-testid="alt-ask-confirm"]') as HTMLButtonElement).click()
    await flushPromises()
    expect(requests(api)).toEqual([
      {
        method: 'POST',
        path: `/api/scans/${completedScan.id}/alt-text`,
        body: { items: [{ pageId: 1, selector: '#logo' }], lang: 'en', confirmSignedIn: true },
      },
    ])
  })

  it('approves a changed suggestion, copies it, and can take it back or reject it', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined)
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true })
    const api = fakeApi({ ai: aiSettingsWithAltText(), altText: { [completedScan.id]: altTextList() } })
    const { wrapper } = await mountApp(path, api)

    await wrapper.find('[data-testid="alt-input-1"]').setValue('Aylık satışlar')
    await wrapper.find('[data-testid="alt-approve-1"]').trigger('click')
    await flushPromises()
    expect(requests(api).at(-1)).toEqual({
      method: 'PUT',
      path: '/api/alt-text/0193a000-0000-7000-8000-00000000a171/review',
      body: { review: 'approved', alt: 'Aylık satışlar' },
    })
    expect(wrapper.find('[data-testid="alt-status"]').text()).toBe('Approved.')
    expect(wrapper.find('[data-testid="alt-export"]').text()).toContain('Download approved (CSV)')

    await wrapper.find('[data-testid="alt-copy-1"]').trigger('click')
    await flushPromises()
    expect(writeText).toHaveBeenCalledWith('Aylık satışlar')

    await wrapper.find('[data-testid="alt-undo-1"]').trigger('click')
    await flushPromises()
    await wrapper.find('[data-testid="alt-reject-1"]').trigger('click')
    await flushPromises()
    expect(requests(api).slice(-2).map((call) => (call.body as { review: string }).review)).toEqual(['draft', 'rejected'])
    expect(wrapper.find('[data-testid="alt-export"]').exists()).toBe(false)
  })

  it('has no accessibility violations and is translated', async () => {
    const api = fakeApi({ ai: aiSettingsWithAltText(), altText: { [completedScan.id]: altTextList({ signInRequired: true }) } })
    const { wrapper } = await mountApp(path, api)
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Alt metin önerileri')
    expect(wrapper.text()).toContain('Taslak, onay gerekir')
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Vorschläge für Alternativtexte')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})
