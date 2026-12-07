import { flushPromises } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { axeViolations } from '@/test/axe'
import { completedScan, fakeApi, mountApp, runningScan } from '@/test/app'
import { setLocale } from '@/i18n'

describe('scan reports', () => {
  it('offers the ready reports of a finished scan for download as HTML and PDF', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)

    const section = wrapper.find('[data-testid="reports"]')
    expect(section.find('h2').text()).toBe('Report')
    expect(section.text()).toContain('not a statement of conformance')

    const item = section.find('[data-report-status="ready"]')
    expect(item.find('[lang="tr"]').text()).toBe('Türkçe')
    expect(item.text()).toContain('2 issues listed')

    const html = item.find('[data-testid="report-html"]')
    expect(html.attributes('href')).toBe('/api/reports/0193b0e0-0000-7000-8000-0000000000e1/html')
    expect(html.attributes('download')).toBeDefined()
    expect(html.text()).toContain('Download HTML')
    expect(html.text()).toContain('of the Türkçe report from')
    expect(html.text()).toContain('(30 KB)')
    const pdf = item.find('[data-testid="report-pdf"]')
    expect(pdf.attributes('href')).toBe('/api/reports/0193b0e0-0000-7000-8000-0000000000e1/pdf')
    expect(pdf.text()).toContain('(2.5 MB)')

    expect(await axeViolations()).toEqual([])
  })

  it('deletes a report after confirmation, keeping the scan', async () => {
    const { wrapper, api } = await mountApp(`/scans/${completedScan.id}`)
    const reportId = '0193b0e0-0000-7000-8000-0000000000e1'

    const button = wrapper.find(`[data-testid="delete-report-${reportId}"]`)
    expect(button.text()).toContain('Delete')
    expect(button.text()).toContain('the Türkçe report from')
    await button.trigger('click')
    await flushPromises()

    const dialog = document.querySelector('[role="alertdialog"]')
    expect(dialog?.textContent).toContain('Delete this report?')
    expect(dialog?.textContent).toContain('The scan and its results stay.')
    expect(await axeViolations()).toEqual([])
    ;(document.querySelector('[data-testid="delete-report-confirm"]') as HTMLElement).click()
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'DELETE', path: `/api/reports/${reportId}`, body: undefined })
    expect(wrapper.find(`[data-testid="delete-report-${reportId}"]`).exists()).toBe(false)
    expect(wrapper.find('[data-testid="reports"] [role="status"]').text()).toBe('The Türkçe report has been deleted.')
    expect(api.scans.some((scan) => scan.id === completedScan.id)).toBe(true)
  })

  it('offers no delete button for a report being prepared', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)
    await wrapper.find('[data-testid="reports"] form').trigger('submit')
    await flushPromises()
    const pending = wrapper.find('[data-report-status="pending"]')
    expect(pending.exists()).toBe(true)
    expect(pending.find('[data-testid^="delete-report-"]').exists()).toBe(false)
  })

  it('creates a report in a language other than the interface language and says when it is ready', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)

    const select = wrapper.find<HTMLSelectElement>('[data-testid="report-language"]')
    // The project's report language is suggested.
    expect(select.element.value).toBe('en')
    expect(select.findAll('option').map((option) => option.attributes('lang'))).toEqual(['en', 'tr', 'de', 'fr', 'es', 'it', 'nl', 'pt', 'pl'])
    await select.setValue('de')

    await wrapper.find('[data-testid="reports"] form').trigger('submit')
    await flushPromises()

    const posts = api.calls.filter((call) => call.method === 'POST' && call.path === `/api/scans/${completedScan.id}/reports`)
    expect(posts.at(-1)!.body).toEqual({ lang: 'de', detail: 'full', includeSummary: false })
    const status = wrapper.find('[data-testid="reports"] [role="status"]')
    expect(status.text()).toBe('The Deutsch report is being prepared.')
    expect(wrapper.find('[data-report-status="pending"]').text()).toContain('Being prepared…')
    // The interface stays in English.
    expect(document.documentElement.lang).toBe('en')
    expect(await axeViolations()).toEqual([])

    api.reports[completedScan.id]![0]!.status = 'ready'
    await vi.waitFor(
      async () => {
        await flushPromises()
        expect(status.text()).toBe('The Deutsch report is ready to download.')
      },
      { timeout: 5000, interval: 200 },
    )
    expect(wrapper.findAll('[data-report-status="ready"]')).toHaveLength(2)
  })

  it('creates a summary report for large scans', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)

    const detail = wrapper.find<HTMLSelectElement>('[data-testid="report-detail"]')
    expect(detail.element.value).toBe('full')
    // The hint says what a summary leaves out.
    const hint = document.getElementById(detail.attributes('aria-describedby')!)
    expect(hint?.textContent).toContain('one table row')
    await detail.setValue('summary')

    await wrapper.find('[data-testid="reports"] form').trigger('submit')
    await flushPromises()

    const posts = api.calls.filter((call) => call.method === 'POST' && call.path === `/api/scans/${completedScan.id}/reports`)
    expect(posts.at(-1)!.body).toEqual({ lang: 'en', detail: 'summary', includeSummary: false })
    expect(wrapper.find('[data-report-status="pending"]').text()).toContain('Summary')
    expect(wrapper.find('[data-report-status="ready"]').text()).toContain('Full report')
    expect(await axeViolations()).toEqual([])
  })

  it('is not offered while the scan runs', async () => {
    const { wrapper } = await mountApp(`/scans/${runningScan.id}`)
    expect(wrapper.find('[data-testid="reports"]').exists()).toBe(false)
  })

  it('is shown in Turkish and German', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)
    for (const [language, heading, create] of [
      ['tr', 'Rapor', 'Rapor oluştur'],
      ['de', 'Bericht', 'Bericht erstellen'],
    ] as const) {
      setLocale(language)
      await flushPromises()
      const section = wrapper.find('[data-testid="reports"]')
      expect(section.find('h2').text()).toBe(heading)
      expect(section.find('[data-testid="create-report"]').text()).toBe(create)
      expect(await axeViolations()).toEqual([])
    }
  })
})
