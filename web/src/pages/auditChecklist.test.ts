import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { audit, fakeApi, manualIssueDetail, mountApp, project, type FakeApi } from '@/test/app'
import { axeViolations } from '@/test/axe'

const pages = [
  { url: 'https://example.com/', title: 'Home', pageType: 'home' as const, reason: 'suggested' as const, note: null },
  { url: 'https://example.com/contact', title: 'Contact us', pageType: 'contact' as const, reason: 'suggested' as const, note: null },
]
const sampled = () =>
  audit({ status: 'inProgress', sample: { scanId: null, seed: null, randomCount: null, frozenAt: '2026-12-04T11:00:00Z', frozenBy: 'admin@example.com', pages, changes: [] } })
const checklistPath = `/projects/${project.id}/audits/${audit().id}/checklist`
const criterionPath = (number: string) => `/projects/${project.id}/audits/${audit().id}/criteria/${number}`
const call = (api: FakeApi, method: string, end: string) => api.calls.filter((c) => c.method === method && c.path.split('?')[0]!.endsWith(end)).at(-1)

describe('audit checklist', { timeout: 30_000 }, () => {
  it('is opened from the audit and shows progress, results and what the scan suggests', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper, router } = await mountApp(`/projects/${project.id}/audits/${audit().id}`, api)
    await wrapper.find('[data-testid="audit-checklist-link"] a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('audit-checklist')
    expect(wrapper.find('h1').text()).toBe('Checklist: Spring audit')
    expect(wrapper.find('[data-testid="checklist-progress-text"]').text()).toBe('0 of 3 criteria checked')
    const progress = wrapper.find('progress')
    expect(progress.attributes('value')).toBe('0')
    expect(progress.attributes('max')).toBe('3')

    const items = wrapper.findAll('[data-testid="checklist-item"]')
    expect(items).toHaveLength(3)
    expect(items[0]!.find('h3 a').text()).toBe('1.1.1 Non-text Content')
    expect(items[0]!.text()).toContain('The scan found 2 failures and no results to review.')
    expect(items[0]!.find('[data-testid="checklist-suggested"]').text()).toBe('Suggested: Failed')
    expect(items[0]!.find('[data-testid="audit-outcome"]').text()).toBe('Not checked')
    expect(items[2]!.text()).toContain('Checked by a person only')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#checklist-filter').setValue('suggested')
    expect(wrapper.findAll('[data-testid="checklist-item"]')).toHaveLength(1)
    expect(wrapper.find('[data-testid="checklist-shown"]').attributes('role')).toBe('status')
    expect(wrapper.find('[data-testid="checklist-shown"]').text()).toBe('1 of 3 criteria shown')
  })

  it('records a result for the whole criterion and page by page; a page that fails fails the criterion', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(criterionPath('2.1.2'), api)
    expect(wrapper.find('h1').text()).toBe('2.1.2 No Keyboard Trap')
    expect(wrapper.find('[data-testid="criterion-guide"]').text()).toContain('focus never gets stuck')
    expect(await axeViolations()).toEqual([])

    // The whole criterion passes, with a note.
    await wrapper.find('#own-outcome-1').setValue(true)
    await wrapper.find('#own-note').setValue('Checked the map and the video player')
    await wrapper.find('[data-testid="own-form"]').trigger('submit')
    await flushPromises()
    expect(call(api, 'PUT', '/criteria/2.1.2/result')?.body).toEqual({ pageUrl: null, outcome: 'pass', note: 'Checked the map and the video player' })
    expect(wrapper.find('[data-testid="criterion-summary"] [data-testid="audit-outcome"]').text()).toBe('Passed')
    expect(wrapper.find('[data-testid="criterion-own"]').text()).toContain('admin@example.com')

    // The contact page fails: the criterion fails.
    await wrapper.find('#page-outcome-1').setValue('fail')
    await wrapper.find('#page-note-1').setValue('Focus is trapped in the map')
    await wrapper.findAll('[data-testid="page-form"]')[1]!.trigger('submit')
    await flushPromises()
    expect(call(api, 'PUT', '/criteria/2.1.2/result')?.body).toEqual({ pageUrl: 'https://example.com/contact', outcome: 'fail', note: 'Focus is trapped in the map' })
    expect(wrapper.find('[data-testid="criterion-summary"] [data-testid="audit-outcome"]').text()).toBe('Failed')
    expect(wrapper.find('[data-testid="criterion-announcement"]').text()).toBe('The result for Contact us is saved.')
    expect(wrapper.findAll('[data-testid="history-item"]')[0]!.text()).toContain('Contact us: Failed, note changed')
    expect(await axeViolations()).toEqual([])

    wrapper.unmount()
    const { wrapper: list } = await mountApp(checklistPath, api)
    expect(list.findAll('[data-testid="checklist-item"]')[2]!.find('[data-testid="audit-outcome"]').text()).toBe('Failed')
    expect(list.find('[data-testid="checklist-progress-text"]').text()).toBe('1 of 3 criteria checked')
  })

  it('shows the scan findings and suggests a failure, but the decision stays with a person', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(criterionPath('1.1.1'), api)
    expect(wrapper.find('[data-testid="criterion-automated"]').text()).toContain('2 failures')
    expect(wrapper.find('[data-testid="criterion-suggested"]').text()).toContain('The decision is yours')
    expect(wrapper.find('[data-testid="criterion-automated"] a').attributes('href')).toBe('/issues/101')
    expect((wrapper.find('#own-outcome').element as HTMLInputElement).checked).toBe(true)

    await wrapper.find('#own-outcome-1').setValue(true)
    await wrapper.find('[data-testid="own-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="criterion-suggested"]').exists()).toBe(false)
  })

  it('adds evidence: an address, an element selector and a screenshot; other files are refused', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(criterionPath('1.4.3'), api)

    // A screenshot needs an image.
    await wrapper.find('[data-testid="evidence-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#evidence-file-error').text()).toBe('Choose an image file.')
    expect(document.activeElement?.id).toBe('evidence-file')

    const input = wrapper.find('[data-testid="evidence-file"]')
    Object.defineProperty(input.element, 'files', { value: [new File(['%PDF'], 'report.pdf', { type: 'application/pdf' })], configurable: true })
    await input.trigger('change')
    await wrapper.find('[data-testid="evidence-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#evidence-file-error').text()).toBe('Choose a PNG, JPEG or WebP image.')
    expect(await axeViolations()).toEqual([])

    Object.defineProperty(input.element, 'files', { value: [new File([new Uint8Array([0x89, 0x50])], 'contrast.png', { type: 'image/png' })], configurable: true })
    await input.trigger('change')
    await wrapper.find('#evidence-page').setValue('https://example.com/')
    await wrapper.find('#evidence-note').setValue('Grey text on white')
    await wrapper.find('[data-testid="evidence-form"]').trigger('submit')
    await flushPromises()
    const upload = api.calls.filter((c) => c.method === 'POST' && c.path.includes('/criteria/1.4.3/evidence'))
    expect(upload).toHaveLength(1)
    const image = wrapper.find('[data-testid="evidence-image"]')
    expect(image.attributes('src')).toBe(`/api/projects/${project.id}/audits/${audit().id}/evidence/1/file`)
    expect(image.attributes('alt')).toBe('Screenshot contrast.png: Grey text on white')
    expect(wrapper.find('[data-testid="evidence-item"]').text()).toContain('Home')

    await wrapper.find('#evidence-kind-2').setValue(true)
    await wrapper.find('[data-testid="evidence-value"]').setValue('#main > p')
    await wrapper.find('[data-testid="evidence-form"]').trigger('submit')
    await flushPromises()
    await wrapper.find('#evidence-kind-1').setValue(true)
    await wrapper.find('[data-testid="evidence-value"]').setValue('not an address')
    await wrapper.find('[data-testid="evidence-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#evidence-value-error').text()).toBe('Enter a full address starting with http:// or https://.')
    await wrapper.find('[data-testid="evidence-value"]').setValue('https://example.com/video')
    await wrapper.find('[data-testid="evidence-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="evidence-item"]').map((item) => item.find('p').text())).toEqual([
      'Screenshot · Home',
      'Element selector · Home',
      'Address · Home',
    ])
    expect(await axeViolations()).toEqual([])

    await wrapper.findAll('[data-testid="evidence-remove"]')[1]!.trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="evidence-item"]')).toHaveLength(2)
    expect(document.activeElement?.id).toBe('evidence-heading')
    expect(wrapper.find('[data-testid="criterion-announcement"]').text()).toBe('#main > p is removed.')
  })

  it('records an issue from a failed criterion, listed as found by hand', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(criterionPath('2.1.2'), api)
    expect(wrapper.find('[data-testid="issue-form"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="criterion-issues"]').text()).toContain('once the criterion has failed')

    await wrapper.find('#page-outcome-0').setValue('fail')
    await wrapper.findAll('[data-testid="page-form"]')[0]!.trigger('submit')
    await flushPromises()

    await wrapper.find('[data-testid="issue-form"]').trigger('submit')
    await flushPromises()
    expect(document.activeElement?.id).toBe('issue-title')
    expect(wrapper.find('#issue-title-error').text()).toBe('Enter a description of at most 300 characters.')

    // Only the page that failed can be named.
    expect(wrapper.findAll('#issue-page option').map((option) => option.text())).toEqual(['No single page', 'Home'])
    await wrapper.find('#issue-title').setValue('Focus is trapped in the map')
    await wrapper.find('#issue-page').setValue('https://example.com/')
    await wrapper.find('#issue-impact').setValue('critical')
    await wrapper.find('#issue-selector').setValue('#map')
    await wrapper.find('[data-testid="issue-form"]').trigger('submit')
    await flushPromises()
    expect(call(api, 'POST', '/criteria/2.1.2/issues')?.body).toEqual({
      title: 'Focus is trapped in the map',
      pageUrl: 'https://example.com/',
      selector: '#map',
      impact: 'critical',
      note: '',
    })
    expect(wrapper.find('[data-testid="manual-issue"]').text()).toContain('Focus is trapped in the map')
    expect(await axeViolations()).toEqual([])

    wrapper.unmount()
    const { wrapper: issues } = await mountApp(`/projects/${project.id}/issues`, api)
    const row = issues.findAll('[data-testid="issue-row"]').find((r) => r.text().includes('Focus is trapped in the map'))!
    expect(row.find('[data-testid="issue-source-manual"]').text()).toBe('Found by hand')
    expect(row.find('a').attributes('href')).toBe('/issues/900')
    expect(await axeViolations()).toEqual([])
  })

  it('shows a manual issue with its criterion, page and audit', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] }, issueDetails: { 900: manualIssueDetail() } })
    const { wrapper } = await mountApp('/issues/900', api)
    expect(wrapper.find('h1').text()).toContain('Focus is trapped in the map')
    const detail = wrapper.find('[data-testid="manual-issue-detail"]')
    expect(detail.text()).toContain('2.1.2')
    expect(detail.text()).toContain('#map')
    expect(detail.find(`a[href="/projects/${project.id}/audits/${audit().id}/criteria/2.1.2"]`).text()).toBe('Spring audit')
    expect(wrapper.find('#issue-scan').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('is locked as completed after a confirmation, and then cannot be changed', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(checklistPath, api)
    expect(wrapper.find('[data-testid="checklist-lock-open"]').text()).toBe('3 criteria are not checked yet.')
    await wrapper.find('[data-testid="checklist-lock-open-dialog"]').trigger('click')
    await flushPromises()
    const dialog = document.querySelector('[data-testid="checklist-lock-confirm"]')!
    expect(dialog.getAttribute('role')).toBe('alertdialog')
    expect(dialog.textContent).toContain('This cannot be undone.')
    ;(document.querySelector('[data-testid="checklist-lock-apply"]') as HTMLButtonElement).click()
    await flushPromises()
    expect(call(api, 'POST', '/lock')).toBeDefined()
    expect(wrapper.find('[data-testid="checklist-locked"]').text()).toContain('Locked as completed on')
    expect(wrapper.find('[data-testid="checklist-lock-open-dialog"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    wrapper.unmount()
    const { wrapper: criterion } = await mountApp(criterionPath('1.4.3'), api)
    expect(criterion.find('[data-testid="criterion-locked"]').exists()).toBe(true)
    expect(criterion.find('[data-testid="own-form"]').exists()).toBe(false)
    expect(criterion.find('[data-testid="page-form"]').exists()).toBe(false)
    expect(criterion.find('[data-testid="evidence-form"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    criterion.unmount()
    const { wrapper: details } = await mountApp(`/projects/${project.id}/audits/${audit().id}`, api)
    expect(details.find('[data-testid="audit-locked"]').exists()).toBe(true)
    expect(details.find('[data-testid="audit-details-form"]').exists()).toBe(false)
    expect(details.find('[data-testid="sample-add-form"]').exists()).toBe(false)
    expect(details.find('[data-testid="sample-save"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('offers completing only through locking, not as a status of the details form', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}/audits/${audit().id}`, fakeApi({ audits: { [project.id]: [sampled()] } }))
    const options = wrapper.findAll('[data-testid="audit-details-form"] input[type="radio"]')
    expect(options.map((option) => wrapper.find(`label[for="${option.attributes('id')}"]`).text())).toEqual(['Draft', 'In progress'])
  })

  it('reads in Turkish and German', async () => {
    const api = fakeApi({ audits: { [project.id]: [sampled()] } })
    const { wrapper } = await mountApp(criterionPath('2.1.2'), api)
    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('#guide-heading').text()).toBe('Nasıl denetlenir')
    expect(wrapper.find('[data-testid="criterion-guide"]').text()).toContain('klavye')
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('#guide-heading').text()).toBe('So wird geprüft')
    expect(wrapper.find('[data-testid="criterion-guide"]').text()).toContain('Tastatur')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})
