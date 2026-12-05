import { flushPromises } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import type { ReportShare } from '@/api'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { completedScan, fakeApi, mountApp, project, user } from '@/test/app'

const reportId = '0193b0e0-0000-7000-8000-0000000000e1'

function share(overrides: Partial<ReportShare> = {}): ReportShare {
  return {
    id: '0193b0e0-0000-7000-8000-0000000005a1',
    projectId: project.id,
    kind: 'scan',
    reportId,
    scanId: completedScan.id,
    auditId: null,
    title: 'https://example.com/',
    language: 'tr',
    reportCreatedAt: '2026-12-01T10:05:00Z',
    createdBy: 'admin@example.org',
    createdAt: '2026-12-02T09:00:00Z',
    expiresAt: '2027-01-01T09:00:00Z',
    lastAccessedAt: '2026-12-03T12:30:00Z',
    accessCount: 4,
    hasPassword: true,
    ...overrides,
  }
}

describe('sharing a report by link', () => {
  it('creates a link with a lifetime and a password and shows it once', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)
    const writeText = vi.fn().mockResolvedValue(undefined)
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true })

    const button = wrapper.find(`[data-testid="share-report-${reportId}"]`)
    expect(button.text()).toContain('Share')
    expect(button.text()).toContain('the Türkçe report from')
    await button.trigger('click')
    await flushPromises()

    const dialog = document.querySelector('[data-testid="share-report-dialog"]') as HTMLElement
    expect(dialog.textContent).toContain('Share this report by link')
    expect(dialog.textContent).toContain('It gives no access to anything else in Eqlio')
    const days = dialog.querySelector('[data-testid="share-days"]') as HTMLInputElement
    expect(days.value).toBe('30')
    expect(await axeViolations()).toEqual([])

    days.value = '7'
    days.dispatchEvent(new Event('input'))
    const password = dialog.querySelector('[data-testid="share-password"]') as HTMLInputElement
    password.value = 'a shared password'
    password.dispatchEvent(new Event('input'))
    await flushPromises()
    ;(dialog.querySelector('[data-testid="share-create"]') as HTMLElement).click()
    await flushPromises()

    const post = api.calls.find((call) => call.method === 'POST' && call.path === `/api/reports/${reportId}/shares`)
    expect(post?.body).toEqual({ expiresInDays: 7, password: 'a shared password' })
    const link = document.querySelector('[data-testid="share-link"]') as HTMLInputElement
    expect(link.value).toBe(`https://eqlio.example.org/shared/${'q'.repeat(43)}`)
    expect(document.activeElement).toBe(link)
    expect(document.querySelector('[data-testid="created-share"]')?.textContent).toContain('it is shown only once')
    expect(document.querySelector('[data-testid="created-share"]')?.textContent).toContain('send it separately')
    expect(await axeViolations()).toEqual([])

    ;(document.querySelector('[data-testid="copy-share-link"]') as HTMLElement).click()
    await flushPromises()
    expect(writeText).toHaveBeenCalledWith(link.value)
  })

  it('checks the lifetime and the password before asking the server', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)
    await wrapper.find(`[data-testid="share-report-${reportId}"]`).trigger('click')
    await flushPromises()

    const dialog = document.querySelector('[data-testid="share-report-dialog"]') as HTMLElement
    const days = dialog.querySelector('[data-testid="share-days"]') as HTMLInputElement
    days.value = '400'
    days.dispatchEvent(new Event('input'))
    const password = dialog.querySelector('[data-testid="share-password"]') as HTMLInputElement
    password.value = 'short'
    password.dispatchEvent(new Event('input'))
    await flushPromises()
    ;(dialog.querySelector('[data-testid="share-create"]') as HTMLElement).click()
    await flushPromises()

    expect(days.getAttribute('aria-invalid')).toBe('true')
    expect(dialog.textContent).toContain('Enter a whole number of days from 1 to 365.')
    expect(password.getAttribute('aria-invalid')).toBe('true')
    expect(dialog.textContent).toContain('Use at least 8 characters')
    expect(document.activeElement).toBe(days)
    expect(api.calls.some((call) => call.path.endsWith('/shares'))).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('is not offered to viewers or when the installation turned it off', async () => {
    const viewer = await mountApp(`/scans/${completedScan.id}`, fakeApi({ user: { ...user, role: 'viewer' } }))
    expect(viewer.wrapper.find(`[data-testid="share-report-${reportId}"]`).exists()).toBe(false)
    viewer.wrapper.unmount()

    const off = await mountApp(`/scans/${completedScan.id}`, fakeApi({ reportSharing: { enabled: false, defaultDays: 30, maxDays: 365 } }))
    expect(off.wrapper.find(`[data-testid="share-report-${reportId}"]`).exists()).toBe(false)
  })

  it('lists the project\'s active links with who made them and how often they were opened, and revokes one', async () => {
    const api = fakeApi({ reportShares: [share()] })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)

    const section = wrapper.find('[data-testid="report-shares"]')
    expect(section.find('h2').text()).toBe('Shared report links')
    const item = section.find('[data-testid="report-share"]')
    expect(item.text()).toContain('Scan report: https://example.com/ (Türkçe,')
    expect(item.text()).toContain('admin@example.org')
    expect(item.text()).toContain('4 times')
    expect(item.text()).toContain('Required')
    expect(await axeViolations()).toEqual([])

    await item.find(`[data-testid="revoke-share-${share().id}"]`).trigger('click')
    await flushPromises()
    expect(document.querySelector('[data-testid="revoke-share-dialog"]')?.textContent).toContain('stops working at once')
    expect(await axeViolations()).toEqual([])
    ;(document.querySelector('[data-testid="revoke-share-confirm"]') as HTMLElement).click()
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'DELETE', path: `/api/report-shares/${share().id}`, body: undefined })
    expect(wrapper.find('[data-testid="report-share"]').exists()).toBe(false)
    expect(section.text()).toContain('No report of this project is shared.')
    expect(section.find('[role="status"]').text()).toBe('The link has been revoked.')
  })

  it('says on the project page when sharing is turned off', async () => {
    const { wrapper } = await mountApp(
      `/projects/${project.id}`,
      fakeApi({ reportSharing: { enabled: false, defaultDays: 30, maxDays: 365 }, reportShares: [share()] }),
    )
    expect(wrapper.find('[data-testid="report-shares-disabled"]').text()).toContain('turned off in this installation')
    expect(await axeViolations()).toEqual([])
  })

  it('reads in Turkish and German', async () => {
    for (const [code, heading, opened, button] of [
      ['tr', 'Paylaşılan rapor bağlantıları', '4 kez', 'Paylaş'],
      ['de', 'Geteilte Berichtslinks', '4-mal', 'Teilen'],
    ] as const) {
      const projectPage = await mountApp(`/projects/${project.id}`, fakeApi({ reportShares: [share()] }))
      setLocale(code)
      await flushPromises()
      const section = projectPage.wrapper.find('[data-testid="report-shares"]')
      expect(section.find('h2').text()).toBe(heading)
      expect(section.text()).toContain(opened)
      expect(await axeViolations()).toEqual([])
      projectPage.wrapper.unmount()

      const scanPage = await mountApp(`/scans/${completedScan.id}`)
      setLocale(code)
      await flushPromises()
      expect(scanPage.wrapper.find(`[data-testid="share-report-${reportId}"]`).text()).toContain(button)
      scanPage.wrapper.unmount()
    }
  })
})
