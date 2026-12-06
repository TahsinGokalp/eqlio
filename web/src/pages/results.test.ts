import { flushPromises, type VueWrapper } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { setLocale } from '@/i18n'
import { loadRuleTexts } from '@/rules/ruleText'
import de from '@/rules/texts/de'
import tr from '@/rules/texts/tr'
import {
  cancelledScan,
  completedDetail,
  completedScan,
  failedScan,
  fakeApi,
  mountApp,
  runningScan,
  scanComparison,
  type ScanFixture,
} from '@/test/app'

describe('scan results', () => {
  it('lists every page with its result and groups issues across pages', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)

    expect(wrapper.find('[data-testid="progress"]').text()).toBe('3 of 3 pages checked')
    expect(wrapper.text()).toContain('Whole site')
    expect(wrapper.text()).toContain('The page limit was reached')

    const rows = wrapper.findAll('tbody tr')
    expect(rows.map((row) => row.attributes('data-page-status'))).toEqual(['completed', 'completed', 'skipped', 'failed'])
    expect(rows[1]!.text()).toContain('Redirected to https://example.com/about/')
    expect(rows[2]!.text()).toContain('The site’s robots.txt does not allow this address.')
    expect(rows[3]!.text()).toContain('The site answered with HTTP status 404')

    expect(wrapper.find('#issues-heading').text()).toBe('2 issues')
    expect(wrapper.text()).toContain('On 1 page')
  })

  it('names the success criteria of each issue and counts undecided results apart', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)

    expect(wrapper.text()).toContain('WCAG 1.1.1 Non-text Content, Level A')
    expect(wrapper.text()).toContain('Best practice: no WCAG success criterion requires this')
    // The undecided contrast result is not listed as an issue.
    expect(wrapper.text()).not.toContain('Elements must meet minimum color contrast ratio thresholds')
    expect(wrapper.find('[data-testid="needs-review"]').text()).toBe(
      'The automated checks could not decide on 1 element; a person needs to check it. Review them',
    )
    expect(await axeViolations()).toEqual([])
  })

  it('shows the scan score with the note on what it means', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)

    const score = wrapper.find('[data-testid="score"]')
    expect(score.find('h2').text()).toBe('Accessibility score')
    expect(score.find('[data-testid="score-value"]').text()).toBe('62 out of 100')
    expect(score.find('[data-testid="score-note"]').text()).toBe(
      'The score reflects only the automated checks. It is not a statement of conformance: automated checks cover only part of WCAG, and a person needs to check the rest.',
    )
  })

  it('shows what changed since the scan before, with the new and fixed issues', async () => {
    const api = fakeApi()
    api.details[completedScan.id] = { ...completedDetail, comparison: scanComparison }
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)

    const changes = wrapper.find('[data-testid="scan-changes"]')
    expect(changes.find('h2').text()).toBe('What changed in this scan')
    expect(changes.find('[data-testid="changes-against"]').text()).toMatch(/^Compared on the 2 pages both scans checked with the scan of /)
    expect(changes.find('[data-testid="changes-against"] a').attributes('href')).toBe(`/scans/${cancelledScan.id}`)
    expect(changes.text()).toContain('An issue on a page that was not checked this time, or could not be loaded, is not counted as fixed.')
    expect(['new', 'reopened', 'fixed', 'recurring'].map((kind) => changes.find(`[data-testid="changes-count-${kind}"]`).text())).toEqual([
      '3',
      '0',
      '1',
      '4',
    ])

    const added = changes.find('[data-testid="changes-new"]')
    expect(added.find('h3').text()).toBe('3 new issues')
    expect(added.find('li').text()).toContain('Images must have alternative text')
    expect(added.find('[data-testid="changes-all-new"]').attributes('href')).toBe(
      `/scans/${completedScan.id}/issues?change=new&status=all`,
    )
    expect(changes.find('[data-testid="changes-fixed"] h3').text()).toBe('1 fixed issue')
    expect(changes.find('[data-testid="changes-reopened"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('[data-testid="scan-changes"] h2').text()).toBe('Bu taramada ne değişti')
    expect(wrapper.find('[data-testid="changes-new"] h3').text()).toBe('3 yeni sorun')
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('[data-testid="scan-changes"] h2').text()).toBe('Was sich in diesem Scan geändert hat')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })

  it('says when there was no scan before to compare with', async () => {
    const api = fakeApi()
    api.details[completedScan.id] = {
      ...completedDetail,
      comparison: {
        ...scanComparison,
        earlierScanId: null,
        earlierCreatedAt: null,
        laterScanId: null,
        laterCreatedAt: null,
        commonPageCount: 0,
        new: { count: 0, items: [] },
        fixed: { count: 0, items: [] },
        recurring: { count: 0, items: [] },
      },
    }
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)

    expect(wrapper.find('[data-testid="changes-none"]').text()).toBe(
      'There is no earlier completed scan of this project to compare with.',
    )
    expect(wrapper.find('[data-testid="changes-counts"]').exists()).toBe(false)
  })

  it('shows no score while the scan runs', async () => {
    const { wrapper } = await mountApp(`/scans/${runningScan.id}`)
    expect(wrapper.find('[data-testid="score"]').exists()).toBe(false)
  })

  it('shows the issues of one page', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)

    // Checked pages offer their issues; pages that were not checked do not.
    const buttons = wrapper.findAll('[data-testid="show-page-issues"]')
    expect(buttons.map((button) => button.text())).toEqual([
      'Show this page’s issues: Example Domain',
      'Show this page’s issues: About us',
    ])

    await buttons[1]!.trigger('click')
    await flushPromises()

    expect(wrapper.find('#issues-heading').text()).toBe('1 issue')
    expect(document.activeElement?.id).toBe('issues-heading')
    expect(wrapper.find('[data-testid="page-filter"]').text()).toContain('Showing the issues of one page: About us')
    expect(wrapper.text()).toContain('All page content should be contained by landmarks')
    expect(wrapper.text()).not.toContain('Images must have alternative text')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="all-pages"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('#issues-heading').text()).toBe('2 issues')
    expect(wrapper.find('[data-testid="page-filter"]').exists()).toBe(false)
  })

  it('keeps the page and screen size filters in the address bar', async () => {
    const { wrapper, router } = await mountApp(`/scans/${completedScan.id}`)

    await wrapper.findAll('[data-testid="show-page-issues"]')[1]!.trigger('click')
    await flushPromises()
    const aboutId = String(completedDetail.pages[1]!.id)
    expect(router.currentRoute.value.query).toEqual({ pageId: aboutId })

    await wrapper.find('#viewport-filter').setValue('mobile')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ pageId: aboutId, viewport: 'mobile' })

    await wrapper.find('[data-testid="all-pages"]').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ viewport: 'mobile' })
  })

  it('opens a shared link with the same page filter, even for a page not in the shown part of the table', async () => {
    const detail: ScanFixture = structuredClone(completedDetail)
    detail.pages = [
      ...Array.from({ length: 60 }, (_, index) =>
        ({ ...completedDetail.pages[2]!, id: 100 + index, url: `https://example.com/other/${index}`, title: null })),
      ...completedDetail.pages,
    ]
    const api = fakeApi({ details: { [completedScan.id]: detail } })
    const aboutId = completedDetail.pages[1]!.id
    const { wrapper } = await mountApp(`/scans/${completedScan.id}?pageId=${aboutId}`, api)

    expect(wrapper.find('[data-testid="page-filter"]').text()).toContain('Showing the issues of one page: About us')
    expect(wrapper.find('#issues-heading').text()).toBe('1 issue')
    expect(wrapper.text()).toContain('All page content should be contained by landmarks')
    expect(wrapper.text()).not.toContain('Images must have alternative text')
  })

  it('shows all pages when the linked page is not in the scan, and ignores an unknown screen size', async () => {
    const { wrapper, router } = await mountApp(`/scans/${completedScan.id}?pageId=999999&viewport=tv`)

    expect(router.currentRoute.value.query.pageId).toBeUndefined()
    expect(wrapper.find('[data-testid="page-filter"]').exists()).toBe(false)
    expect(wrapper.find('#issues-heading').text()).toBe('2 issues')
    expect((wrapper.find('#viewport-filter').element as HTMLSelectElement).value).toBe('')
  })

  it('shows issues by mode, names the modes and says how many pages have no dark colour scheme', async () => {
    const detail: ScanFixture = structuredClone(completedDetail)
    detail.modes = [
      { mode: 'dark', skippedPageCount: 1 },
      { mode: 'reduced-motion', skippedPageCount: 0 },
    ]
    detail.issues[0]!.modes = ['default', 'dark']
    detail.issues[1]!.modes = ['dark']
    const api = fakeApi({ details: { [completedScan.id]: detail } })
    const { wrapper, router } = await mountApp(`/scans/${completedScan.id}`, api)

    expect(wrapper.find('[data-testid="dark-skipped"]').text()).toBe(
      'Dark colour scheme: 1 of 2 checked pages looks the same in it and was not checked again in it.',
    )
    const filter = wrapper.find('#mode-filter')
    expect(filter.findAll('option').map((option) => option.text())).toEqual([
      'All modes (2)',
      'Default (1)',
      'Dark colour scheme (2)',
      'Reduced motion (0)',
    ])
    await openElementLists(wrapper)
    expect(wrapper.findAll('[data-testid="element-modes"]').map((el) => el.text())).toEqual([
      'Found in: Default, Dark colour scheme',
      'Found in: Dark colour scheme',
    ])

    await filter.setValue('default')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ mode: 'default' })
    expect(wrapper.find('#issues-heading').text()).toBe('1 issue')
    expect(await axeViolations()).toEqual([])
  })

  it('offers no mode filter for a scan without extra modes', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)
    expect(wrapper.find('#mode-filter').exists()).toBe(false)
    expect(wrapper.find('[data-testid="dark-skipped"]').exists()).toBe(false)
  })

  it('shows issues by screen size and names the sizes each was found at', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)

    const filter = wrapper.find('#viewport-filter')
    expect(filter.findAll('option').map((option) => option.text())).toEqual([
      'All screen sizes (2)',
      'Desktop (1)',
      'Mobile (2)',
    ])
    await openElementLists(wrapper)
    // An image missing its text alternative at both sizes is one issue.
    expect(wrapper.findAll('[data-testid="element-viewports"]').map((el) => el.text())).toEqual([
      'Found at: Desktop, Mobile',
      'Found at: Mobile',
    ])

    expect(wrapper.findAll('[data-testid="page-issue-count"]').map((cell) => cell.text())).toEqual(['1', '1', '–', '–'])

    await filter.setValue('desktop')
    await flushPromises()

    expect(wrapper.find('#issues-heading').text()).toBe('1 issue')
    // The page table counts the issues at the chosen size too.
    expect(wrapper.find('[data-testid="page-issues-heading"]').text()).toBe('Issues at Desktop')
    expect(wrapper.findAll('[data-testid="page-issue-count"]').map((cell) => cell.text())).toEqual(['1', '0', '–', '–'])
    expect(wrapper.text()).toContain('Images must have alternative text')
    expect(wrapper.text()).not.toContain('All page content should be contained by landmarks')

    // Both filters together: the about page has no desktop issues.
    await wrapper.findAll('[data-testid="show-page-issues"]')[1]!.trigger('click')
    await flushPromises()
    expect(wrapper.find('#issues-heading').text()).toBe('No issues')
    expect(await axeViolations()).toEqual([])
  })

  it('reads a long page list a page at a time', async () => {
    const detail: ScanFixture = structuredClone(completedDetail)
    detail.pages = Array.from({ length: 120 }, (_, index) =>
      ({ ...completedDetail.pages[0]!, id: index + 1, url: `https://example.com/${index + 1}`, title: `Page ${index + 1}`, hasScreenshot: false }))
    const api = fakeApi({ details: { [completedScan.id]: detail } })
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)

    expect(wrapper.find('#pages-heading').text()).toBe('Pages (120)')
    expect(wrapper.findAll('tbody tr')).toHaveLength(50)
    const pager = wrapper.find('[data-testid="list-pager"]')
    expect(pager.attributes('aria-label')).toBe('Browse the page list')
    expect(pager.find('[data-testid="pager-status"]').text()).toBe('Page 1 of 3')
    expect(pager.find('[data-testid="pager-previous"]').attributes('aria-disabled')).toBe('true')

    const next = pager.find('[data-testid="pager-next"]')
    await next.trigger('click')
    await flushPromises()
    await next.trigger('click')
    await flushPromises()

    expect(wrapper.find('[data-testid="pager-status"]').text()).toBe('Page 3 of 3')
    expect(wrapper.findAll('tbody tr').map((row) => row.find('.font-medium').text())).toEqual(
      Array.from({ length: 20 }, (_, index) => `Page ${index + 101}`),
    )
    // The next button stays in place, marked unavailable, so focus is not lost.
    expect(next.attributes('aria-disabled')).toBe('true')
    expect(api.calls.filter((call) => call.path.startsWith(`/api/scans/${completedScan.id}/pages`)).length).toBeGreaterThanOrEqual(3)
    // The browser check runs axe on this state (results-long).
  })

  it('reads the elements of a rule when its list opens, and more on request', async () => {
    const detail: ScanFixture = structuredClone(completedDetail)
    detail.issues = Array.from({ length: 60 }, (_, index) => ({ ...completedDetail.issues[0]!, id: 100 + index, selector: `img.n${index}` }))
    const api = fakeApi({ details: { [completedScan.id]: detail } })
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)

    expect(wrapper.find('summary').text()).toBe('Elements (60)')
    expect(api.calls.some((call) => call.path.startsWith(`/api/scans/${completedScan.id}/findings`))).toBe(false)

    await openElementLists(wrapper)
    expect(wrapper.findAll('[data-element-index]')).toHaveLength(50)
    expect(wrapper.text()).toContain('50 of 60 shown')

    await wrapper.find('[data-testid="more-elements"]').trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-element-index]')).toHaveLength(60)
    expect(wrapper.find('[data-testid="more-elements"]').exists()).toBe(false)
    // Focus moves to the first element read.
    expect(document.activeElement?.getAttribute('data-element-index')).toBe('50')
  })

  it('has no screen size filter when the scan checked one size', async () => {
    const { wrapper } = await mountApp(`/scans/${cancelledScan.id}`)

    expect(wrapper.find('#viewport-filter').exists()).toBe(false)
    expect(wrapper.find('[data-testid="element-viewports"]').exists()).toBe(false)
  })

  it('shows progress while running and stops the scan on request', async () => {
    const { wrapper, api } = await mountApp(`/scans/${runningScan.id}`)

    expect(wrapper.find('[data-testid="progress"]').text()).toBe('4 of 10 pages checked')
    expect(wrapper.text()).toContain('The scan is still running.')
    // Results of the pages checked so far are shown already.
    expect(wrapper.find('#issues-heading').text()).toBe('1 issue')
    expect(wrapper.find('[data-testid="viewport-problem"]').text()).toBe(
      'Not checked at Mobile: The page did not finish loading within 45 seconds.',
    )

    await wrapper.find('[data-testid="cancel-scan"]').trigger('click')
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'POST', path: `/api/scans/${runningScan.id}/cancel`, body: undefined })
    expect(wrapper.find('[data-testid="cancel-scan"]').exists()).toBe(false)
    expect(wrapper.text()).toContain('Stopping the scan…')
  })

  it('explains that a stopped scan covers the pages checked until then', async () => {
    const { wrapper } = await mountApp(`/scans/${cancelledScan.id}`)

    expect(wrapper.find('[data-status="cancelled"]').text()).toBe('Stopped')
    expect(wrapper.text()).toContain('This scan was stopped.')
    expect(wrapper.find('[data-testid="cancel-scan"]').exists()).toBe(false)
  })

  it('shows each element with its framed screenshot, or why it has none', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)
    await openElementLists(wrapper)

    const image = wrapper.find('[data-testid="element-screenshot"]')
    expect(image.attributes('src')).toBe(`/api/scans/${completedScan.id}/issues/11/screenshot`)
    expect(image.attributes('alt')).toBe(
      'Screenshot of the page with the element img.logo framed. It fails: Images must have alternative text',
    )
    expect(image.attributes('loading')).toBe('lazy')
    expect(wrapper.find('[data-testid="screenshot-skip"]').text()).toBe(
      'No screenshot: the element is not visible on the page.',
    )

    // A page with a whole-page screenshot links to it.
    const link = wrapper.find('[data-testid="page-screenshot"]')
    expect(link.attributes('href')).toBe(`/api/scans/${completedScan.id}/pages/1/screenshot`)
    expect(link.text()).toContain('Whole-page screenshot')
    expect(link.text()).toContain('of Example Domain')
    expect(wrapper.findAll('[data-testid="page-screenshot"]')).toHaveLength(1)

    for (const details of wrapper.findAll('details')) {
      details.element.setAttribute('open', '')
    }
    expect(await axeViolations()).toEqual([])
  })

  it('deletes a finished scan after confirmation', async () => {
    const { wrapper, api, router } = await mountApp(`/scans/${completedScan.id}`)

    await wrapper.find('[data-testid="delete-scan"]').trigger('click')
    await flushPromises()
    ;(document.querySelector('[data-testid="delete-confirm"]') as HTMLElement).click()
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'DELETE', path: `/api/scans/${completedScan.id}`, body: undefined })
    expect(router.currentRoute.value.name).toBe('project')
    expect(api.scans.some((scan) => scan.id === completedScan.id)).toBe(false)
  })

  it('refuses to delete the scan of a completed audit', async () => {
    const { wrapper, api } = await mountApp(`/scans/${completedScan.id}`, fakeApi({ auditLockedScans: [completedScan.id] }))

    await wrapper.find('[data-testid="delete-scan"]').trigger('click')
    await flushPromises()
    ;(document.querySelector('[data-testid="delete-confirm"]') as HTMLElement).click()
    await flushPromises()

    expect(document.querySelector('[role="alertdialog"] [role="alert"]')?.textContent).toContain('a completed audit\'s sample was drawn from it')
    expect(api.scans.some((scan) => scan.id === completedScan.id)).toBe(true)
  })

  it('says when the results of a scan were removed under the retention rule', async () => {
    const api = fakeApi()
    api.details[completedScan.id]!.summary.prunedAt = '2026-12-05T03:30:00Z'
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, api)

    expect(wrapper.find('[data-testid="scan-pruned"]').text()).toContain('The results of this scan were removed on Dec 5, 2026 under the retention rule.')
    expect(await axeViolations()).toEqual([])
  })

  it('offers no delete button while a scan runs', async () => {
    const { wrapper } = await mountApp(`/scans/${runningScan.id}`)
    expect(wrapper.find('[data-testid="delete-scan"]').exists()).toBe(false)
  })

  it.each([
    ['tr', tr],
    ['de', de],
  ] as const)('shows the rule names and descriptions in %s, with no English rule text left', async (language, texts) => {
    await loadRuleTexts(language)
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)
    setLocale(language)
    await flushPromises()
    await openElementLists(wrapper)

    const names = wrapper.findAll('[data-testid="rule-help-text"]')
    expect(names.map((name) => name.text())).toEqual([texts['image-alt']!.help, texts.region!.help])
    expect(names.every((name) => name.attributes('lang') === undefined)).toBe(true)
    expect(wrapper.find('[data-testid="rule-description"]').text()).toBe(texts['image-alt']!.description)
    for (const issue of completedDetail.issues) {
      expect(wrapper.text()).not.toContain(issue.help)
      if (issue.description) {
        expect(wrapper.text()).not.toContain(issue.description)
      }
    }
    expect(wrapper.find('[data-testid="element-screenshot"]').attributes('alt')).toContain(texts['image-alt']!.help)
    expect(await axeViolations()).toEqual([])
  })

  it.each([
    ['en', 'The host name unreachable.example could not be found.'],
    ['tr', 'unreachable.example sunucu adı bulunamadı.'],
    ['de', 'Der Hostname unreachable.example wurde nicht gefunden.'],
  ] as const)('shows why a scan failed in %s', async (language, text) => {
    const { wrapper } = await mountApp(`/scans/${failedScan.id}`)
    setLocale(language)
    await flushPromises()

    expect(wrapper.find('[data-testid="scan-problem"]').text()).toBe(text)
    expect(await axeViolations()).toEqual([])
  })

  it.each([
    ['en', 'Not checked at Mobile: The page did not finish loading within 45 seconds.'],
    ['tr', 'Mobil boyutunda denetlenemedi: Sayfanın yüklenmesi 45 saniye içinde bitmedi.'],
    ['de', 'Nicht geprüft bei Mobil: Die Seite war nicht innerhalb von 45 Sekunden fertig geladen.'],
  ] as const)('shows in %s why a page was not checked at a screen size', async (language, text) => {
    const { wrapper } = await mountApp(`/scans/${runningScan.id}`)
    setLocale(language)
    await flushPromises()

    expect(wrapper.find('[data-testid="viewport-problem"]').text()).toBe(text)
  })

  it('names the address a private network block refers to', async () => {
    const detail: ScanFixture = structuredClone(completedDetail)
    detail.pages[3] = {
      ...detail.pages[3]!,
      reason: 'blocked',
      problem: { code: 'privateAddress', args: { host: 'intranet.example', address: '10.0.0.5', setting: 'Scanner:AllowedPrivateTargets' } },
    }
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, fakeApi({ details: { [completedScan.id]: detail } }))
    setLocale('tr')
    await flushPromises()

    expect(wrapper.findAll('[data-testid="page-problem"]')[1]!.text()).toBe(
      'intranet.example (10.0.0.5) özel ya da iç ağ adresi olduğu için taranamaz. Yönetici bu adrese Scanner:AllowedPrivateTargets ayarıyla izin verebilir.',
    )
  })

  it('shows a problem this version does not know, or one stored only in English, as a general message with the details', async () => {
    const detail: ScanFixture = structuredClone(completedDetail)
    detail.pages[2] = { ...detail.pages[2]!, problem: { code: 'somethingNew', args: { detail: 'The proxy refused the request.' } } }
    detail.pages[3] = { ...detail.pages[3]!, problem: { code: 'otherThing' }, error: 'Old English text.' }
    detail.summary = { ...detail.summary, status: 'failed', problem: null, error: 'No page could be opened.' }
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, fakeApi({ details: { [completedScan.id]: detail } }))
    setLocale('de')
    await flushPromises()

    expect(wrapper.findAll('[data-testid="page-problem"]').map((el) => el.text())).toEqual([
      'Etwas ist schiefgelaufen. Details: The proxy refused the request.',
      'Etwas ist schiefgelaufen. Details: Old English text.',
    ])
    expect(wrapper.find('[data-testid="scan-problem"]').text()).toBe('Etwas ist schiefgelaufen. Details: No page could be opened.')
  })

  it('shows a rule without a translation in English, marked as English', async () => {
    await loadRuleTexts('tr')
    const detail = structuredClone(completedDetail)
    detail.issues[0]!.ruleId = 'some-new-rule'
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, fakeApi({ details: { [completedScan.id]: detail } }))
    setLocale('tr')
    await flushPromises()

    const name = wrapper.findAll('[data-testid="rule-help-text"]')[0]!
    expect(name.text()).toBe('Images must have alternative text')
    expect(name.attributes('lang')).toBe('en')
    expect(wrapper.find('[data-testid="rule-description"]').attributes('lang')).toBe('en')
  })
})

/** Opens every element list and waits for its elements. */
async function openElementLists(wrapper: VueWrapper) {
  for (const details of wrapper.findAll('details')) {
    ;(details.element as HTMLDetailsElement).open = true
    await details.trigger('toggle')
  }
  await flushPromises()
}
