import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { completedScan, documentList, fakeApi, mountApp, project } from '@/test/app'

const path = `/scans/${completedScan.id}/documents`

describe('documents of a scan', () => {
  it('are linked from the scan page when the scan found some', async () => {
    const none = await mountApp(`/scans/${completedScan.id}`, fakeApi())
    expect(none.wrapper.find('[data-testid="scan-documents"]').exists()).toBe(false)

    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, fakeApi({ documents: { [completedScan.id]: documentList() } }))
    const link = wrapper.find('[data-testid="scan-documents"]')
    expect(link.text()).toBe('3 documents linked from the pages')
    expect(link.attributes('href')).toBe(path)
  })

  it('are linked from the project page through its latest completed site scan', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi())
    const section = wrapper.find('[data-testid="project-documents"]')
    expect(section.find('h2').text()).toBe('Documents')
    const link = section.find('[data-testid="project-documents-link"]')
    expect(link.attributes('href')).toBe(path)
  })

  it('are listed with their pages, a first look at each PDF and suggestions for link texts', async () => {
    const api = fakeApi({ documents: { [completedScan.id]: documentList() } })
    const { wrapper } = await mountApp(path, api)

    expect(wrapper.find('h1').text()).toBe('Documents')
    expect(wrapper.find('[data-testid="documents-notice"]').text()).toContain('Documents do not count in the score.')
    expect(wrapper.find('[data-testid="documents-count"]').text()).toBe('Showing 3 of 3 documents')

    const items = wrapper.findAll('[data-testid="document-item"]')
    expect(items).toHaveLength(3)
    const report = items[0]!
    expect(report.find('h2').text()).toBe('annual-report.pdf')
    expect(report.find('[data-testid="document-size"]').text()).toBe('1.2 MB')
    expect(report.find('[data-testid="document-tagged"]').text()).toBe('Yes')
    expect(report.find('[data-testid="document-title"]').text()).toBe('Unknown')
    expect(report.find('[data-testid="document-language"]').text()).toBe('British English (en-GB)')
    const links = report.findAll('[data-testid="document-link"]')
    expect(links).toHaveLength(2)
    expect(links[0]!.text()).toContain('Example Domain – https://example.com/')
    expect(links[0]!.text()).toContain('Link text: Annual report (PDF, 1.2 MB)')
    expect(links[0]!.find('[data-testid="document-suggestion"]').exists()).toBe(false)
    expect(links[1]!.find('[data-testid="document-suggestion"]').text()).toBe(
      'Suggestion: say the file type and size in the link text, for example "Annual report (PDF, 1.2 MB)".',
    )

    expect(items[1]!.find('[data-testid="document-status"]').text()).toBe('The server answered with status 404')
    expect(items[1]!.find('[data-testid="document-tagged"]').exists()).toBe(false)
    expect(items[1]!.text()).toContain('The link has no text.')
    expect(items[2]!.find('[data-testid="document-size"]').text()).toBe('800 bytes')
    expect(items[2]!.find('[data-testid="document-suggestion"]').text()).toBe(
      'Suggestion: say the file size in the link text, for example "(1.2 MB)".',
    )

    expect(wrapper.find('[data-testid="documents-export"]').attributes('href')).toBe(
      `/api/scans/${completedScan.id}/documents/export?lang=en`,
    )
  })

  it('are filtered by type, and the export follows the filter', async () => {
    const api = fakeApi({ documents: { [completedScan.id]: documentList() } })
    const { wrapper } = await mountApp(path, api)

    const select = wrapper.find('[data-testid="documents-type"]')
    expect(select.findAll('option').map((option) => option.text())).toEqual([
      'All types (3)',
      'PDF (2)',
      'Word (1)',
      'Excel (0)',
      'PowerPoint (0)',
    ])
    await select.setValue('word')
    await flushPromises()

    expect(api.calls.some((call) => call.path === `/api/scans/${completedScan.id}/documents?type=word`)).toBe(true)
    expect(wrapper.findAll('[data-testid="document-item"]')).toHaveLength(1)
    expect(wrapper.find('[data-testid="documents-count"]').text()).toBe('Showing 1 of 3 documents')
    expect(wrapper.find('[data-testid="documents-export"]').attributes('href')).toBe(
      `/api/scans/${completedScan.id}/documents/export?type=word&lang=en`,
    )
  })

  it('says so when a scan found none, or is still looking', async () => {
    const empty = documentList({ counts: { pdf: 0, word: 0, excel: 0, powerPoint: 0 }, documents: [] })
    const { wrapper } = await mountApp(path, fakeApi({ documents: { [completedScan.id]: empty } }))
    expect(wrapper.find('[data-testid="documents-empty"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="documents-export"]').exists()).toBe(false)

    const pending = await mountApp(path, fakeApi({ documents: { [completedScan.id]: documentList({ pending: true }) } }))
    expect(pending.wrapper.find('[data-testid="documents-pending"]').text()).toContain('still being looked at')

    const missing = await mountApp(`/scans/unknown/documents`, fakeApi())
    expect(missing.wrapper.text()).toContain('This scan does not exist.')
  })

  it('has no accessibility violations and is translated', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ documents: { [completedScan.id]: documentList() } }))
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Belgeler')
    expect(wrapper.text()).toContain('Belgeler ayrıca denetlenmelidir')
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Dokumente')
    expect(wrapper.find('[data-testid="document-tagged"]').text()).toBe('Ja')
    expect(await axeViolations()).toEqual([])
    await setLocale('fr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Documents')
    expect(wrapper.text()).toContain('Les documents doivent être vérifiés à part')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})
