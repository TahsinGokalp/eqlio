import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { cancelledScan, completedScan, fakeApi, issueDetail, issueGroups, mountApp, project, project as project_ } from '@/test/app'

const reviewPath = `/projects/${project.id}/review`

const listPath = `/projects/${project.id}/issues`

function rowTitles(wrapper: Awaited<ReturnType<typeof mountApp>>['wrapper']): string[] {
  return wrapper.findAll('[data-testid="issue-row"] a').map((link) => link.text())
}

function lastListCall(api: ReturnType<typeof fakeApi>): URLSearchParams {
  const call = [...api.calls].reverse().find((c) => c.method === 'GET' && c.path.startsWith(`/api/projects/${project.id}/issues`))
  return new URL(call!.path, 'http://localhost').searchParams
}

describe('issue list', () => {
  it('filters by mode when the project checks extra modes', async () => {
    const withModes = { ...structuredClone(project), settings: { ...structuredClone(project.settings), modes: ['dark' as const] } }
    const groups = structuredClone(issueGroups)
    groups[0]!.modes = ['default', 'dark']
    groups[1]!.modes = ['default']
    const api = fakeApi({ projects: [withModes], issues: groups })
    const { wrapper, router } = await mountApp(listPath, api)

    const filter = wrapper.find('#filter-mode')
    expect(filter.findAll('option').map((option) => option.text())).toEqual([
      'All modes',
      'Default',
      'Dark colour scheme',
      'Reduced motion',
      'Forced colours',
    ])
    await filter.setValue('dark')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ mode: 'dark' })
    expect(lastListCall(api).get('mode')).toBe('dark')
    expect(rowTitles(wrapper)).toEqual(['Images must have alternative text'])
    expect(await axeViolations()).toEqual([])
  })

  it('offers no mode filter for a project without extra modes', async () => {
    const { wrapper } = await mountApp(listPath)
    expect(wrapper.find('#filter-mode').exists()).toBe(false)
  })

  it('names the modes an issue was found in when an extra mode is among them', async () => {
    const detail = structuredClone(issueDetail)
    detail.modes = ['default', 'dark']
    detail.pages.items[0]!.elements[0]!.modes = ['dark']
    const api = fakeApi({ issueDetails: { [detail.id]: detail } })
    const { wrapper } = await mountApp(`/issues/${detail.id}`, api)

    expect(wrapper.find('[data-testid="issue-modes"]').text()).toBe('Default, Dark colour scheme')
    expect(wrapper.text()).toContain('Found in: Dark colour scheme')

    const plain = await mountApp(`/issues/${issueDetail.id}`)
    expect(plain.wrapper.find('[data-testid="issue-modes"]').exists()).toBe(false)
  })

  it('lists the project issues with their severity, criteria and pages, without the undecided results', async () => {
    const { wrapper, api } = await mountApp(listPath)

    expect(wrapper.find('h1').text()).toBe('Issues')
    expect(wrapper.text()).toContain('Project Example site: each issue as the latest scan that found it')
    expect(wrapper.find('[data-testid="issue-count"]').attributes('role')).toBe('status')
    expect(wrapper.find('[data-testid="issue-count"]').text()).toBe('2 issues match the filters.')
    expect(lastListCall(api).get('kind')).toBe('violation')
    expect(rowTitles(wrapper)).toEqual([
      'Images must have alternative text',
      'All page content should be contained by landmarks',
    ])
    expect(wrapper.find('#filter-kind').exists()).toBe(false)

    const first = wrapper.findAll('[data-testid="issue-row"]')[0]!
    expect(first.text()).toContain('Critical')
    expect(first.text()).toContain('1.1.1 (A)')
    expect(first.text()).toContain('Desktop, Mobile')
    expect(first.find('a').attributes('href')).toBe(`/issues/101?scan=${completedScan.id}`)
    expect(wrapper.findAll('[data-testid="issue-row"]')[1]!.text()).toContain('Best practice')

    // The criteria found in the project are offered as filters.
    expect(wrapper.find('#filter-criterion').findAll('option').map((o) => o.text())).toEqual([
      'All success criteria',
      '1.1.1 Non-text Content (A)',
      '1.4.3 Contrast (Minimum) (AA)',
    ])
    expect(await axeViolations()).toEqual([])
  })

  it('keeps each filter in the address bar and announces the number of issues', async () => {
    const { wrapper, router, api } = await mountApp(listPath)

    await wrapper.find('#filter-impact').setValue('critical')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ impact: 'critical' })
    expect(lastListCall(api).get('impact')).toBe('critical')
    expect(rowTitles(wrapper)).toEqual(['Images must have alternative text'])
    expect(wrapper.find('[data-testid="issue-count"]').text()).toBe('1 issue matches the filters.')

    await wrapper.find('#filter-impact').setValue('')
    await flushPromises()
    await wrapper.find('#filter-viewport').setValue('mobile')
    await flushPromises()
    expect(rowTitles(wrapper)).toEqual(['Images must have alternative text', 'All page content should be contained by landmarks'])

    // Levels are cumulative: AA shows the level A issue too, and the best practice without a criterion goes.
    await wrapper.find('#filter-level').setValue('AA')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ viewport: 'mobile', level: 'AA' })
    expect(lastListCall(api).get('level')).toBe('AA')
    expect(rowTitles(wrapper)).toEqual(['Images must have alternative text'])
    expect(wrapper.find('#filter-level option[value="AA"]').text()).toBe('Levels A and AA')

    await wrapper.find('#filter-impact').setValue('minor')
    await flushPromises()
    expect(wrapper.find('[data-testid="issue-count"]').text()).toBe('No issues match the filters.')
    expect(wrapper.text()).toContain('No issues match these filters.')
    expect(wrapper.find('table').exists()).toBe(false)

    await wrapper.find('[data-testid="clear-filters"]').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({})
    expect(rowTitles(wrapper)).toHaveLength(2)

    await wrapper.find('#filter-criterion').setValue('1.1.1')
    await flushPromises()
    expect(lastListCall(api).get('criterion')).toBe('1.1.1')
    expect(rowTitles(wrapper)).toEqual(['Images must have alternative text'])
  })

  it('filters by page address when the search is submitted', async () => {
    const { wrapper, router, api } = await mountApp(listPath)

    await wrapper.find('#filter-url').setValue('/about')
    expect(router.currentRoute.value.query).toEqual({})
    await wrapper.find('form[role="search"]').trigger('submit')
    await flushPromises()

    expect(router.currentRoute.value.query).toEqual({ url: '/about' })
    expect(lastListCall(api).get('url')).toBe('/about')
    expect(rowTitles(wrapper)).toEqual(['Images must have alternative text', 'All page content should be contained by landmarks'])
  })

  it('filters by shared elements and by element text, also in the export links', async () => {
    const { wrapper, router, api } = await mountApp(listPath)

    await wrapper.find('#filter-shared').setValue('true')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ shared: 'true' })
    expect(lastListCall(api).get('shared')).toBe('true')
    const shared = rowTitles(wrapper)
    expect(shared.length).toBeGreaterThan(0)

    await wrapper.find('#filter-shared').setValue('false')
    await flushPromises()
    expect(rowTitles(wrapper).some((title) => shared.includes(title))).toBe(false)

    await wrapper.find('#filter-element').setValue('header')
    expect(lastListCall(api).get('element')).toBeNull()
    await wrapper.findAll('form[role="search"]')[1]!.trigger('submit')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ shared: 'false', element: 'header' })
    expect(lastListCall(api).get('element')).toBe('header')

    const link = wrapper.findAll('a').find((a) => a.attributes('href')?.includes('/export?'))!
    const url = new URL(link.attributes('href')!, 'http://localhost')
    expect(url.searchParams.get('shared')).toBe('false')
    expect(url.searchParams.get('element')).toBe('header')

    await wrapper.find('[data-testid="clear-filters"]').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({})
    expect((wrapper.find('#filter-element').element as HTMLInputElement).value).toBe('')
  })

  it('opens a shared link with the same filters, sort order and results', async () => {
    const first = await mountApp(listPath)
    await first.wrapper.find('#filter-viewport').setValue('desktop')
    await flushPromises()
    await first.wrapper.find('[data-testid="sort-rule"]').trigger('click')
    await flushPromises()
    const link = first.router.currentRoute.value.fullPath
    const titles = rowTitles(first.wrapper)
    first.wrapper.unmount()

    expect(link).toBe(`${listPath}?viewport=desktop&sort=rule&dir=asc`)
    const { wrapper, api } = await mountApp(link)

    expect((wrapper.find('#filter-viewport').element as HTMLSelectElement).value).toBe('desktop')
    expect(wrapper.find('[data-testid="sort-rule"]').element.closest('th')!.getAttribute('aria-sort')).toBe('ascending')
    expect(rowTitles(wrapper)).toEqual(titles)
    expect(titles).toEqual(['Images must have alternative text'])
    expect(Object.fromEntries(lastListCall(api))).toEqual({ viewport: 'desktop', status: 'open', kind: 'violation', sort: 'rule', dir: 'asc', lang: 'en' })
  })

  it('sorts by a column and reverses on a second press', async () => {
    const { wrapper, router } = await mountApp(listPath)

    // The list is in priority order until another column is chosen.
    const priorityHeader = wrapper.find('[data-testid="sort-priority"]').element.closest('th')!
    expect(priorityHeader.getAttribute('aria-sort')).toBe('descending')

    await wrapper.find('[data-testid="sort-impact"]').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ sort: 'impact', dir: 'desc' })
    expect(wrapper.find('[data-testid="sort-impact"]').element.closest('th')!.getAttribute('aria-sort')).toBe('descending')
    expect(wrapper.find('[data-testid="sort-priority"]').element.closest('th')!.hasAttribute('aria-sort')).toBe(false)
    expect(rowTitles(wrapper)[0]).toBe('Images must have alternative text')

    const button = wrapper.find('[data-testid="sort-impact"]')
    ;(button.element as HTMLElement).focus()
    await button.trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ sort: 'impact', dir: 'asc' })
    expect(rowTitles(wrapper)[0]).toBe('All page content should be contained by landmarks')
    // Sorting keeps focus on the button pressed.
    expect(document.activeElement?.getAttribute('data-testid')).toBe('sort-impact')
  })

  it('comes in pages and a filter change starts at the first', async () => {
    const many = Array.from({ length: 60 }, (_, n) => ({ ...issueGroups[0]!, id: 1000 + n, help: `Issue ${n}`, pageCount: 100 - n }))
    const { wrapper, router } = await mountApp(listPath, fakeApi({ issues: many }))

    expect(wrapper.findAll('[data-testid="issue-row"]')).toHaveLength(50)
    expect(wrapper.find('[data-testid="page-of"]').text()).toBe('Page 1 of 2')
    expect(wrapper.find('[data-testid="previous-page"]').exists()).toBe(false)

    await wrapper.find('[data-testid="next-page"]').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ page: '2' })
    expect(wrapper.findAll('[data-testid="issue-row"]')).toHaveLength(10)
    expect(wrapper.find('[data-testid="page-of"]').text()).toBe('Page 2 of 2')
    expect(wrapper.find('nav[aria-label="Pages of the list"]').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#filter-impact').setValue('critical')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ impact: 'critical' })
  })

  it('filters a scan list by what is new in the scan, and offers no such filter for a project', async () => {
    const api = fakeApi({ issueChanges: { 101: 'recurring', 102: 'new' } })
    const { wrapper, router } = await mountApp(`/scans/${completedScan.id}/issues`, api)

    expect(wrapper.find('label[for="filter-change"]').text()).toBe('In this scan')
    await wrapper.find('#filter-change').setValue('new')
    await flushPromises()

    expect(router.currentRoute.value.query.change).toBe('new')
    const call = [...api.calls].reverse().find((c) => c.path.startsWith(`/api/scans/${completedScan.id}/issue-groups?`))
    expect(new URL(call!.path, 'http://localhost').searchParams.get('change')).toBe('new')
    expect(rowTitles(wrapper)).toEqual(['All page content should be contained by landmarks'])
    expect(await axeViolations()).toEqual([])

    const projectList = await mountApp(`${listPath}?change=new`)
    expect(projectList.wrapper.find('#filter-change').exists()).toBe(false)
    expect(lastListCall(projectList.api).get('change')).toBeNull()
  })

  it('ignores values it does not know in a link', async () => {
    const { wrapper, api } = await mountApp(`${listPath}?impact=urgent&kind=open&status=closed&page=x&sort=rule`)

    expect(Object.fromEntries(lastListCall(api))).toEqual({ status: 'open', kind: 'violation', sort: 'rule', lang: 'en' })
    expect(rowTitles(wrapper)).toHaveLength(2)
  })

  it('lists the issues of one scan, reached from its results', async () => {
    const { wrapper, router } = await mountApp(`/scans/${completedScan.id}`)

    await wrapper.find('[data-testid="scan-issues"]').trigger('click')
    await flushPromises()

    expect(router.currentRoute.value.path).toBe(`/scans/${completedScan.id}/issues`)
    expect(wrapper.text()).toContain('Issues of one scan')
    expect(wrapper.text()).toContain('Back to the scan results')
    expect(rowTitles(wrapper)).toHaveLength(2)
    // The document title names the scan: its project and when it ran.
    const date = new Intl.DateTimeFormat('en', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(completedScan.createdAt))
    expect(document.title).toBe(`${completedScan.projectName}, scan of ${date} – Issues – Eqlio`)
  })

  it('is reached from the project page', async () => {
    const { wrapper, router } = await mountApp(`/projects/${project.id}`)

    await wrapper.find('[data-testid="project-issues"]').trigger('click')
    await flushPromises()

    expect(router.currentRoute.value.path).toBe(listPath)
    expect(document.activeElement?.tagName).toBe('H1')
  })

  it('offers the whole filtered list, in its order, as CSV and JSON downloads', async () => {
    const { wrapper } = await mountApp(`${listPath}?impact=critical&sort=rule&page=2`)

    const links = wrapper.findAll('[data-testid="issue-export"] a')
    expect(links.map((link) => link.text())).toEqual([
      'Download as CSV (the issue matching the filters)',
      'Download as JSON (the issue matching the filters)',
    ])
    for (const [index, format] of (['csv', 'json'] as const).entries()) {
      const url = new URL(links[index]!.attributes('href')!, 'http://localhost')
      expect(url.pathname).toBe(`/api/projects/${project.id}/issues/export`)
      expect(Object.fromEntries(url.searchParams)).toEqual({ impact: 'critical', status: 'open', sort: 'rule', kind: 'violation', format, lang: 'en' })
      expect(links[index]!.attributes('download')).toBeDefined()
    }
    expect(await axeViolations()).toEqual([])
  })

  it('offers no download when no issue matches', async () => {
    const { wrapper } = await mountApp(`${listPath}?impact=minor`)
    expect(wrapper.find('[data-testid="issue-export"]').exists()).toBe(false)
  })

  it('offers the undecided results of one scan as downloads in the interface language', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}/review`)

    const link = wrapper.find('[data-testid="export-csv"]')
    expect(link.text()).toBe('Download as CSV (the result matching the filters)')
    const url = new URL(link.attributes('href')!, 'http://localhost')
    expect(url.pathname).toBe(`/api/scans/${completedScan.id}/issue-groups/export`)
    expect(url.searchParams.get('kind')).toBe('needsReview')
  })

  it('says so when the project does not exist', async () => {
    const { wrapper } = await mountApp('/projects/0193b0e0-0000-7000-8000-00000000ffff/issues')
    expect(wrapper.text()).toContain('This list does not exist.')
  })
})

describe('issue status in the list', () => {
  it('shows only open issues unless another status is chosen', async () => {
    const issues = structuredClone(issueGroups)
    issues[1]!.status = 'ignored'
    const { wrapper, router, api } = await mountApp(listPath, fakeApi({ issues }))

    expect((wrapper.find('#filter-status').element as HTMLSelectElement).value).toBe('open')
    expect(lastListCall(api).get('status')).toBe('open')
    expect(rowTitles(wrapper)).toEqual(['Images must have alternative text'])
    expect(wrapper.find('[data-testid="clear-filters"]').exists()).toBe(false)

    await wrapper.find('#filter-status').setValue('all')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ status: 'all' })
    expect(lastListCall(api).has('status')).toBe(false)
    const rows = wrapper.findAll('[data-testid="issue-row"]')
    expect(rows[0]!.find('[data-testid="issue-status"]').text()).toBe('Open')
    expect(rows[1]!.find('[data-testid="issue-status"]').text()).toBe('Ignored')

    await wrapper.find('[data-testid="clear-filters"]').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({})
    expect(lastListCall(api).get('status')).toBe('open')

    await wrapper.find('#filter-status').setValue('ignored')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ status: 'ignored' })
    expect(lastListCall(api).get('status')).toBe('ignored')
    expect(rowTitles(wrapper)).toEqual(['All page content should be contained by landmarks'])
  })

  it('changes the status of the selected issues together', async () => {
    const { wrapper, api } = await mountApp(`${listPath}?status=all`)

    const apply = wrapper.find('[data-testid="bulk-form"] button[type="submit"]')
    expect(apply.attributes('disabled')).toBeDefined()
    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('New status for the selected issues (none selected)')

    const boxes = wrapper.findAll('[data-testid="select-issue"]')
    expect(boxes[0]!.attributes('aria-label')).toBe('Select: Images must have alternative text')
    await boxes[0]!.setValue(true)
    await boxes[1]!.setValue(true)
    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('New status for the 2 selected issues')
    await wrapper.find('#bulk-status').setValue('falsePositive')
    await wrapper.find('[data-testid="bulk-form"]').trigger('submit')
    await flushPromises()

    const call = api.calls.find((c) => c.path === '/api/issues/status')!
    expect(call.body).toEqual({ ids: [101, 102], status: 'falsePositive' })
    expect(wrapper.find('[data-testid="bulk-message"]').text()).toBe('2 issues changed.')
    const statuses = wrapper.findAll('[data-testid="issue-row"] [data-testid="issue-status"]').map((b) => b.text())
    expect(statuses).toEqual(['False positive', 'False positive'])
    expect(wrapper.findAll('[data-testid="select-issue"]').every((box) => !(box.element as HTMLInputElement).checked)).toBe(true)

    // Select all on the page.
    await wrapper.find('[data-testid="select-all"]').setValue(true)
    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('New status for the 2 selected issues')
    await wrapper.find('[data-testid="select-all"]').setValue(false)
    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('New status for the selected issues (none selected)')
    expect(await axeViolations()).toEqual([])
  })
})

describe('changing every issue that matches the filters', () => {
  const many = () =>
    Array.from({ length: 60 }, (_, n) => ({ ...issueGroups[0]!, id: 1000 + n, help: `Issue ${n}`, pageCount: 100 - n, impact: 'serious' as const, status: 'open' as const }))

  // Two accessibility checks of a page of 50 rows take a while when every test file runs at once.
  it('is offered once the whole page is ticked, and confirms the number before changing them all', async () => {
    const api = fakeApi({ issues: many() })
    const { wrapper } = await mountApp(`${listPath}?impact=serious`, api)

    expect(wrapper.find('[data-testid="select-matching"]').exists()).toBe(false)
    await wrapper.find('[data-testid="select-all"]').setValue(true)
    expect(wrapper.find('[data-testid="select-matching"]').text()).toContain('All 50 issues on this page are selected.')

    await wrapper.find('[data-testid="select-all-matching"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="select-matching"] [role="status"]').text()).toBe(
      'All 60 issues that match the filters are selected, on every page of the list.',
    )
    // The button that takes the place of the pressed one gets the focus.
    expect(document.activeElement).toBe(wrapper.find('[data-testid="select-page-only"]').element)
    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('New status for all 60 matching issues')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#bulk-status').setValue('ignored')
    await wrapper.find('[data-testid="bulk-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.some((c) => c.path.includes('/status'))).toBe(false)

    const dialog = document.querySelector('[data-testid="bulk-confirm"]')!
    expect(dialog.textContent).toContain('Change the status of 60 issues?')
    expect(dialog.textContent).toContain('All 60 issues that match the filters, on every page of the list, will get the status “Ignored”.')
    expect(await axeViolations()).toEqual([])
    ;(document.querySelector('[data-testid="bulk-confirm-apply"]') as HTMLButtonElement).click()
    await flushPromises()

    const call = api.calls.find((c) => c.method === 'POST' && c.path.startsWith(`/api/projects/${project.id}/issues/status`))!
    expect(new URL(call.path, 'http://localhost').searchParams.toString()).toBe('impact=serious&status=open&kind=violation')
    expect(call.body).toEqual({ status: 'ignored', expected: 60 })
    expect(api.issues.every((issue) => issue.status === 'ignored')).toBe(true)
    expect(wrapper.find('[data-testid="bulk-message"]').text()).toBe('60 issues changed.')
    expect(document.querySelector('[data-testid="bulk-confirm"]')).toBeNull()
    expect(wrapper.find('[data-testid="select-matching"]').exists()).toBe(false)
  }, 20_000)

  it('asks again with the new number when the list changed meanwhile', async () => {
    const api = fakeApi({ issues: many() })
    const { wrapper } = await mountApp(listPath, api)

    await wrapper.find('[data-testid="select-all"]').setValue(true)
    await wrapper.find('[data-testid="select-all-matching"]').trigger('click')
    await wrapper.find('#bulk-status').setValue('fixed')
    await wrapper.find('[data-testid="bulk-form"]').trigger('submit')
    await flushPromises()

    // Another scan found two more issues meanwhile.
    api.issues = [...api.issues, { ...issueGroups[0]!, id: 2000 }, { ...issueGroups[0]!, id: 2001 }]
    ;(document.querySelector('[data-testid="bulk-confirm-apply"]') as HTMLButtonElement).click()
    await flushPromises()

    expect(api.issues.some((issue) => issue.status === 'fixed')).toBe(false)
    expect(document.querySelector('[data-testid="bulk-confirm-changed"]')!.textContent).toContain(
      'The list changed meanwhile: the filters now match 62 issues.',
    )
    expect(document.querySelector('[data-testid="bulk-confirm"]')!.textContent).toContain('Change the status of 62 issues?')

    ;(document.querySelector('[data-testid="bulk-confirm-apply"]') as HTMLButtonElement).click()
    await flushPromises()
    expect(api.issues.every((issue) => issue.status === 'fixed')).toBe(true)
    expect(wrapper.find('[data-testid="bulk-message"]').text()).toBe('62 issues changed.')
  })

  it('goes back to the ticked issues when one is unticked or the filters change', async () => {
    const { wrapper } = await mountApp(listPath, fakeApi({ issues: many() }))

    await wrapper.find('[data-testid="select-all"]').setValue(true)
    await wrapper.find('[data-testid="select-all-matching"]').trigger('click')
    await wrapper.find('[data-testid="select-page-only"]').trigger('click')
    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('New status for the 50 selected issues')

    await wrapper.find('[data-testid="select-all-matching"]').trigger('click')
    await wrapper.findAll('[data-testid="select-issue"]')[0]!.setValue(false)
    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('New status for the 49 selected issues')
    expect(wrapper.find('[data-testid="select-matching"]').exists()).toBe(false)

    await wrapper.find('[data-testid="select-all"]').setValue(true)
    await wrapper.find('[data-testid="select-all-matching"]').trigger('click')
    await wrapper.find('#filter-status').setValue('all')
    await flushPromises()
    expect(wrapper.find('label[for="bulk-status"]').text()).not.toContain('matching')
  })

  it('gives the decision to every matching result in the review list', async () => {
    const results = Array.from({ length: 55 }, (_, n) => ({
      ...issueGroups[0]!, id: 3000 + n, help: `Result ${n}`, kind: 'needsReview' as const, review: null,
    }))
    const api = fakeApi({ issues: results })
    const { wrapper } = await mountApp(reviewPath, api)

    await wrapper.find('[data-testid="select-all"]').setValue(true)
    expect(wrapper.find('[data-testid="select-all-matching"]').text()).toBe('Select all 55 results that match the filters')
    await wrapper.find('[data-testid="select-all-matching"]').trigger('click')
    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('Decision for all 55 matching results')
    await wrapper.find('#bulk-status').setValue('notProblem')
    await wrapper.find('[data-testid="bulk-form"]').trigger('submit')
    await flushPromises()
    expect(document.querySelector('[data-testid="bulk-confirm"]')!.textContent).toContain('Save the decision for 55 results?')
    ;(document.querySelector('[data-testid="bulk-confirm-apply"]') as HTMLButtonElement).click()
    await flushPromises()

    const call = api.calls.find((c) => c.method === 'POST' && c.path.includes('/issues/status'))!
    expect(new URL(call.path, 'http://localhost').searchParams.get('kind')).toBe('needsReview')
    expect(call.body).toEqual({ review: 'notProblem', expected: 55 })
    expect(api.issues.every((issue) => issue.review === 'notProblem')).toBe(true)
    expect(wrapper.find('[data-testid="bulk-message"]').text()).toBe('55 results changed.')
  })
})

describe('issue detail', () => {
  it('shows the rule, criteria, affected pages, elements and screenshots', async () => {
    const { wrapper } = await mountApp(`/issues/101?scan=${completedScan.id}`)

    expect(wrapper.find('h1').text()).toBe('Issue: Images must have alternative text')
    expect(wrapper.text()).toContain('Critical')
    expect(wrapper.text()).toContain('Failure')
    expect(wrapper.text()).toContain('Ensure <img> elements have alternative text')
    expect(wrapper.find('[data-testid="issue-criteria"]').text()).toBe('WCAG 1.1.1 Non-text Content, Level A (EN 301 549 clause 9.1.1.1)')
    expect(wrapper.find('[data-testid="issue-pages"]').text()).toBe('2')
    expect(wrapper.find('#affected-heading').text()).toBe('Affected pages (2)')

    const pages = wrapper.findAll('[data-testid="affected-page"]')
    expect(pages).toHaveLength(2)
    expect(pages[0]!.text()).toContain('Example Domain')
    expect(pages[0]!.text()).toContain('img.logo')
    expect(pages[0]!.text()).toContain('<img class="logo" src="logo.png">')
    expect(pages[0]!.text()).toContain('No screenshot: the element is not visible on the page.')
    const image = wrapper.find('[data-testid="element-screenshot"]')
    expect(image.attributes('src')).toBe(`/api/scans/${completedScan.id}/issues/11/screenshot`)
    expect(image.attributes('alt')).toBe(
      'Screenshot of the page with the element img.logo framed. It fails: Images must have alternative text',
    )
    expect(wrapper.text()).toContain('Issues of Example site')
    expect(await axeViolations()).toEqual([])
  })

  it('shows the issue as another scan found it', async () => {
    const { wrapper, router, api } = await mountApp('/issues/101')

    await wrapper.find('#issue-scan').setValue(cancelledScan.id)
    await flushPromises()

    expect(router.currentRoute.value.query).toEqual({ scan: cancelledScan.id })
    expect(api.calls.at(-1)!.path).toBe(`/api/issues/101?scan=${cancelledScan.id}&lang=en`)
    expect((wrapper.find('#issue-scan').element as HTMLSelectElement).value).toBe(cancelledScan.id)
  })

  it('shows the status, says when a scan found the issue again, and lists the changes oldest first', async () => {
    const { wrapper } = await mountApp('/issues/101')

    expect(wrapper.find('#status-heading').text()).toBe('Status')
    expect(wrapper.find('[data-testid="reopened"]').text()).toContain('A scan found this issue again')
    expect((wrapper.find('#issue-status').element as HTMLInputElement).checked).toBe(true)
    const history = wrapper.findAll('[data-testid="issue-activity"] li')
    expect(history).toHaveLength(2)
    expect(history[1]!.text()).toContain('Found again by a scan: Fixed → Open')
    expect(history[1]!.find('a').attributes('href')).toBe('/scans/scan-1')
    expect(history[0]!.text()).toContain('Open → Fixed')
    expect(history[0]!.text()).toContain('Change by admin@example.org')
    expect(history[0]!.text()).toContain('Note: Alt text added')
    expect(await axeViolations()).toEqual([])
  })

  it('changes the status and the note and records who changed them', async () => {
    const { wrapper, api } = await mountApp('/issues/101')

    const save = wrapper.find('form button[type="submit"]')
    expect(save.attributes('disabled')).toBeDefined()

    await wrapper.find('input[name="issue-status"][value="falsePositive"]').setValue(true)
    await wrapper.find('#issue-note').setValue('  Decorative image  ')
    await wrapper.find('#issue-note').element.closest('form')!.dispatchEvent(new Event('submit'))
    await flushPromises()

    const call = api.calls.find((c) => c.method === 'PATCH')!
    expect(call.path).toBe('/api/issues/101')
    expect(call.body).toEqual({ status: 'falsePositive', note: 'Decorative image' })
    expect(wrapper.find('[role="status"]').exists()).toBe(true)
    expect(wrapper.text()).toContain('Saved.')
    expect(wrapper.findAll('[data-testid="issue-status"]').map((b) => b.text())).toContain('False positive')
    expect(wrapper.find('[data-testid="reopened"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="issue-note"]').text()).toContain('Decorative image')
    const latest = wrapper.findAll('[data-testid="issue-activity"] li').at(-1)!
    expect(latest.text()).toContain('Open → False positive')
    expect(latest.text()).toContain('admin@example.com')
    expect(await axeViolations()).toEqual([])
  })

  it('says so when the issue does not exist', async () => {
    const { wrapper } = await mountApp('/issues/999')
    expect(wrapper.text()).toContain('This issue does not exist, or the chosen scan did not find it.')
  })
})

describe('needs review list', () => {
  it('lists the undecided results apart from the issues and says they are not counted', async () => {
    const { wrapper, api } = await mountApp(reviewPath)

    expect(wrapper.find('h1').text()).toBe('Needs review')
    expect(document.title).toContain('Needs review')
    expect(wrapper.find('[data-testid="review-intro"]').text()).toContain('They are not counted as failures.')
    expect(lastListCall(api).get('kind')).toBe('needsReview')
    expect(wrapper.find('[data-testid="issue-count"]').text()).toBe('1 result matches the filters.')
    expect(rowTitles(wrapper)).toEqual(['Elements must meet minimum color contrast ratio thresholds'])
    expect(wrapper.find('[data-testid="review-decision"]').text()).toBe('Not decided')
    expect(wrapper.find('#filter-status').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('filters by decision and keeps it in the address bar', async () => {
    const { wrapper, router, api } = await mountApp(reviewPath)

    await wrapper.find('#filter-review').setValue('later')
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ review: 'later' })
    expect(lastListCall(api).get('review')).toBe('later')
    expect(wrapper.find('[data-testid="issue-count"]').text()).toBe('No results match the filters.')

    await wrapper.find('#filter-review').setValue('pending')
    await flushPromises()
    expect(rowTitles(wrapper)).toHaveLength(1)
  })

  it('turns a result called a problem into an issue of the issue list', async () => {
    const { wrapper, api } = await mountApp(reviewPath)

    expect(wrapper.find('label[for="bulk-status"]').text()).toBe('Decision for the selected results (none selected)')
    expect(wrapper.find('#bulk-status').findAll('option').map((o) => o.text())).toEqual([
      'Choose a decision',
      'Problem',
      'Not a problem',
      'Later',
      'Not decided',
    ])
    await wrapper.find('[data-testid="select-issue"]').setValue(true)
    await wrapper.find('#bulk-status').setValue('problem')
    await wrapper.find('[data-testid="bulk-form"]').trigger('submit')
    await flushPromises()

    expect(api.calls.find((c) => c.path === '/api/issues/status')!.body).toEqual({ ids: [103], review: 'problem' })
    expect(wrapper.find('[data-testid="issue-count"]').text()).toBe('No results match the filters.')
    wrapper.unmount()

    const list = await mountApp(listPath, api)
    expect(rowTitles(list.wrapper)).toContain('Elements must meet minimum color contrast ratio thresholds')
    expect(list.wrapper.find('[data-testid="issue-count"]').text()).toBe('3 issues match the filters.')
  })

  it('decides on several results at once', async () => {
    const { wrapper, api } = await mountApp(reviewPath)

    await wrapper.find('[data-testid="select-all"]').setValue(true)
    await wrapper.find('#bulk-status').setValue('later')
    await wrapper.find('[data-testid="bulk-form"]').trigger('submit')
    await flushPromises()

    const call = api.calls.find((c) => c.path === '/api/issues/status')!
    expect(call.body).toEqual({ ids: [103], review: 'later' })
    expect(wrapper.find('[data-testid="bulk-message"]').text()).toBe('1 result changed.')
    expect(wrapper.find('[data-testid="review-decision"]').text()).toBe('Later')
  })

  it('is reached from the project page and from the scan results', async () => {
    const project = await mountApp(`/projects/${project_.id}`)
    await project.wrapper.find('[data-testid="project-review"]').trigger('click')
    await flushPromises()
    expect(project.router.currentRoute.value.path).toBe(reviewPath)
    project.wrapper.unmount()

    const scan = await mountApp(`/scans/${completedScan.id}`)
    await scan.wrapper.find('[data-testid="scan-review"]').trigger('click')
    await flushPromises()
    expect(scan.router.currentRoute.value.path).toBe(`/scans/${completedScan.id}/review`)
    expect(scan.wrapper.text()).toContain('Results of one scan that need review')
  })
})

describe('review decision on the issue page', () => {
  it('calls an undecided result a problem, which then counts as a failure', async () => {
    const { wrapper, api } = await mountApp('/issues/103')

    expect(wrapper.find('#review-heading').text()).toBe('Review')
    expect(wrapper.find('[data-testid="review-current"]').text()).toBe('Not decided')
    expect(wrapper.text()).toContain('Results to review in Example site')
    expect(wrapper.text()).toContain('Needs review')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('input[name="issue-review"][value="problem"]').setValue(true)
    await wrapper.find('[data-testid="review-panel"] form').trigger('submit')
    await flushPromises()

    const call = api.calls.find((c) => c.method === 'PATCH')!
    expect(call.body).toEqual({ review: 'problem' })
    expect(wrapper.find('[data-testid="review-current"]').text()).toBe('Problem')
    expect(wrapper.text()).toContain('Failure')
    expect(wrapper.text()).toContain('Issues of Example site')
    expect(wrapper.findAll('[data-testid="issue-activity"] li').at(-1)!.text()).toContain('Decision: Problem')

    // The issue list shows it now.
    const list = await mountApp(listPath, api)
    expect(rowTitles(list.wrapper)).toContain('Elements must meet minimum color contrast ratio thresholds')
  })

  it('is not offered for failures', async () => {
    const { wrapper } = await mountApp('/issues/101')
    expect(wrapper.find('[data-testid="review-panel"]').exists()).toBe(false)
  })
})
