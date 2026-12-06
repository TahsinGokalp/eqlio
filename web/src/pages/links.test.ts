import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { completedScan, fakeApi, linkList, mountApp, project } from '@/test/app'

const path = `/scans/${completedScan.id}/links`

describe('links of a scan', () => {
  it('are linked from the scan page with the number of broken links', async () => {
    const none = await mountApp(`/scans/${completedScan.id}`, fakeApi())
    expect(none.wrapper.find('[data-testid="scan-links"]').exists()).toBe(false)

    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, fakeApi({ links: { [completedScan.id]: linkList() } }))
    const link = wrapper.find('[data-testid="scan-links"]')
    expect(link.text()).toBe('5 links checked, 2 broken')
    expect(link.attributes('href')).toBe(path)
  })

  it('are linked from the project page through its latest completed site scan', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi())
    const section = wrapper.find('[data-testid="project-links"]')
    expect(section.find('h2').text()).toBe('Links')
    expect(section.find('[data-testid="project-links-link"]').attributes('href')).toBe(path)
  })

  it('show the broken links first, with their pages, link texts and the skip-link criterion', async () => {
    const api = fakeApi({ links: { [completedScan.id]: linkList() } })
    const { wrapper } = await mountApp(path, api)

    expect(wrapper.find('h1').text()).toBe('Links')
    expect(wrapper.find('[data-testid="links-notice"]').text()).toContain('Broken links do not count in the score')
    expect(api.calls.some((call) => call.path === `/api/scans/${completedScan.id}/links?status=broken`)).toBe(true)
    expect(wrapper.find('[data-testid="links-count"]').text()).toBe('2 links')

    const items = wrapper.findAll('[data-testid="link-item"]')
    expect(items).toHaveLength(2)
    expect(items[0]!.find('h2').text()).toBe('https://example.com/#content')
    expect(items[0]!.find('[data-testid="link-criterion"]').text()).toBe('WCAG 2.4.1')
    expect(items[0]!.find('[data-testid="link-result"]').text()).toBe('Broken: the page has no place with this name (id)')
    expect(items[0]!.find('[data-testid="link-skip"]').exists()).toBe(true)
    expect(items[1]!.find('[data-testid="link-criterion"]').exists()).toBe(false)
    expect(items[1]!.find('[data-testid="link-result"]').text()).toBe('Broken: the server answered with status 404')
    const occurrences = items[1]!.findAll('[data-testid="link-occurrence"]')
    expect(occurrences).toHaveLength(2)
    expect(occurrences[0]!.text()).toContain('Example Domain – https://example.com/')
    expect(occurrences[0]!.text()).toContain('Link text: Old page')
    expect(occurrences[1]!.text()).toContain('The link has no text.')
    expect(items[1]!.find('h3').text()).toBe('On 2 pages')

    expect(wrapper.find('[data-testid="links-export"]').attributes('href')).toBe(
      `/api/scans/${completedScan.id}/links/export?status=broken&lang=en`,
    )
  })

  it('are filtered by result and place, and the export follows the filters', async () => {
    const api = fakeApi({ links: { [completedScan.id]: linkList() } })
    const { wrapper } = await mountApp(path, api)

    const status = wrapper.find('[data-testid="links-status"]')
    expect(status.findAll('option').map((option) => option.text())).toEqual([
      'Broken (2)',
      'Not verified (1)',
      'Redirect chain (1)',
      'Works (1)',
      'Not checked (0)',
      'Waiting (0)',
      'All results (5)',
    ])

    await status.setValue('unverified')
    await flushPromises()
    const unverified = wrapper.findAll('[data-testid="link-item"]')
    expect(unverified).toHaveLength(1)
    expect(unverified[0]!.find('[data-testid="link-result"]').text()).toBe(
      'Not verified: the server turned the automated request away (status 429); open the link yourself',
    )

    await status.setValue('warning')
    await flushPromises()
    expect(wrapper.find('[data-testid="link-redirects"]').text()).toBe('2 redirects, ending at https://example.com/new')

    await status.setValue('')
    await wrapper.find('[data-testid="links-scope"]').setValue('external')
    await flushPromises()
    expect(api.calls.some((call) => call.path === `/api/scans/${completedScan.id}/links?scope=external`)).toBe(true)
    expect(wrapper.findAll('[data-testid="link-item"]')).toHaveLength(1)
    expect(wrapper.find('[data-testid="links-export"]').attributes('href')).toBe(
      `/api/scans/${completedScan.id}/links/export?scope=external&lang=en`,
    )
  })

  it('says so when a scan checked none, found none broken, or is still checking', async () => {
    const empty = linkList({ counts: { pending: 0, ok: 0, warning: 0, broken: 0, unverified: 0, skipped: 0 }, total: 0, links: [] })
    const { wrapper } = await mountApp(path, fakeApi({ links: { [completedScan.id]: empty } }))
    expect(wrapper.find('[data-testid="links-empty"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="links-export"]').exists()).toBe(false)

    const fine = linkList({ counts: { pending: 0, ok: 3, warning: 0, broken: 0, unverified: 0, skipped: 0 }, links: [] })
    const noneBroken = await mountApp(path, fakeApi({ links: { [completedScan.id]: fine } }))
    expect(noneBroken.wrapper.find('[data-testid="links-none"]').text()).toBe('No links with this result.')

    const pending = await mountApp(path, fakeApi({ links: { [completedScan.id]: linkList({ pending: true }) } }))
    expect(pending.wrapper.find('[data-testid="links-pending"]').text()).toContain('still being checked')

    const missing = await mountApp(`/scans/unknown/links`, fakeApi())
    expect(missing.wrapper.text()).toContain('This scan does not exist.')
  })

  it('has no accessibility violations and is translated', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ links: { [completedScan.id]: linkList() } }))
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Bağlantılar')
    expect(wrapper.text()).toContain('Kırık bağlantılar puana girmez')
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Links')
    expect(wrapper.find('[data-testid="link-result"]').text()).toContain('Defekt')
    expect(await axeViolations()).toEqual([])
    await setLocale('fr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Liens')
    expect(await axeViolations()).toEqual([])
    await setLocale('es')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Enlaces')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})
