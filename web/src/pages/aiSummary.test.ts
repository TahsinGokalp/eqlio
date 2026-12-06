import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { resetAiStatus } from '@/composables/useAiStatus'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { aiSettings, aiSettingsWithSummary, completedScan, fakeApi, mountApp } from '@/test/app'

const path = `/scans/${completedScan.id}`

const english = [
  'Most important issues',
  'Text contrast is too low on 2 pages.',
  '**Who is affected most:**',
  'People with low vision.',
].join('\n')

describe('AI summary of a scan', () => {
  it('is not shown while the task has no model and nothing is stored', async () => {
    resetAiStatus()
    const api = fakeApi({ ai: aiSettings() })
    const { wrapper } = await mountApp(path, api)
    expect(wrapper.find('[data-testid="ai-summary"]').exists()).toBe(false)
    expect(api.calls.some((call) => call.method === 'POST' && call.path.endsWith('/summary'))).toBe(false)
  })

  it('is written on request in the interface language and labelled as AI-generated', async () => {
    resetAiStatus()
    const api = fakeApi({ ai: aiSettingsWithSummary(), summaryAnswer: english })
    const { wrapper } = await mountApp(path, api)

    const section = wrapper.find('[data-testid="ai-summary"]')
    expect(section.find('h2').text()).toBe('AI summary')
    expect(section.find('[data-testid="ai-summary-badge"]').text()).toBe('AI-generated')
    expect(section.text()).toContain('No summary in this language yet.')

    await section.find('[data-testid="ai-summary-create"]').trigger('click')
    await flushPromises()
    expect(api.calls.filter((call) => call.method === 'POST' && call.path.endsWith('/summary')).at(-1)?.body).toEqual({ lang: 'en' })

    const text = wrapper.find('[data-testid="ai-summary-text"]')
    expect(text.findAll('h3').map((h) => h.text())).toEqual(['Most important issues', 'Who is affected most'])
    expect(text.findAll('p').map((p) => p.text())).toEqual(['Text contrast is too low on 2 pages.', 'People with low vision.'])
    expect(wrapper.find('[data-testid="ai-summary-note"]').text()).toContain('Written by qwen3:4b-instruct')
    expect(wrapper.find('[data-testid="ai-summary-note"]').text()).toContain('not a statement of conformance')
    expect(wrapper.find('[data-testid="ai-summary-create"]').text()).toBe('Summarise again')
    expect(await axeViolations()).toEqual([])
  })

  it('explains when no answer passed the number check', async () => {
    resetAiStatus()
    const api = fakeApi({ ai: aiSettingsWithSummary(), summaryAnswer: { status: 502, code: 'unverified' } })
    const { wrapper } = await mountApp(path, api)
    await wrapper.find('[data-testid="ai-summary-create"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="ai-summary-error"]').text()).toContain('numbers that are not in the scan')
    expect(wrapper.find('[data-testid="ai-summary-text"]').exists()).toBe(false)
  })

  it('can start a report in the same language', async () => {
    resetAiStatus()
    const api = fakeApi({ ai: aiSettingsWithSummary(), summaryAnswer: 'En önemli sorunlar\nKontrast 2 sayfada düşük.' })
    const { wrapper } = await mountApp(path, api)
    await setLocale('tr')
    await flushPromises()
    try {
      expect(wrapper.find('[data-testid="report-include-summary"]').exists()).toBe(false)

      await wrapper.find('[data-testid="ai-summary-create"]').trigger('click')
      await flushPromises()
      expect(wrapper.find('[data-testid="ai-summary-text"] h3').text()).toBe('En önemli sorunlar')
      expect(wrapper.find('[data-testid="ai-summary-badge"]').text()).toBe('Yapay zekâ ürünü')

      // Offered once the report's language is one the summary is stored in.
      await wrapper.find('[data-testid="report-language"]').setValue('de')
      expect(wrapper.find('[data-testid="report-include-summary"]').exists()).toBe(false)
      await wrapper.find('[data-testid="report-language"]').setValue('tr')
      const include = wrapper.find('[data-testid="report-include-summary"]')
      expect(include.exists()).toBe(true)
      await include.setValue(true)
      await wrapper.find('[data-testid="create-report"]').trigger('click')
      await flushPromises()
      expect(api.calls.filter((call) => call.method === 'POST' && call.path.endsWith('/reports')).at(-1)?.body).toMatchObject({
        lang: 'tr',
        includeSummary: true,
      })
      expect(await axeViolations()).toEqual([])
    } finally {
      await setLocale('en')
    }
  })
})
