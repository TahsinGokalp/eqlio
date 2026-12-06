import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { completedScan, fakeApi, issueGroups, mountApp, project } from '@/test/app'

const listPath = `/projects/${project.id}/issues`

describe('issue priority', () => {
  it('lists issues in priority order by default and shows each priority', async () => {
    const shared = { ...issueGroups[0]!, id: 201, help: 'Shared header image', pageCount: 4, occurrenceCount: 4 }
    // More elements, but on one page only.
    const single = { ...issueGroups[0]!, id: 202, help: 'Single page image', pageCount: 1, occurrenceCount: 9 }
    const { wrapper, api } = await mountApp(listPath, fakeApi({ issues: [single, shared] }))

    const call = [...api.calls].reverse().find((c) => c.path.startsWith(`/api/projects/${project.id}/issues`))!
    expect(new URL(call.path, 'http://localhost').searchParams.get('sort')).toBeNull()
    expect(wrapper.find('[data-testid="sort-priority"]').element.closest('th')!.getAttribute('aria-sort')).toBe('descending')
    expect(wrapper.findAll('[data-testid="issue-row"] a').map((a) => a.text())).toEqual(['Shared header image', 'Single page image'])
    expect(wrapper.findAll('[data-testid="issue-row-priority"]').map((cell) => cell.text())).toEqual(['100', '40'])

    await wrapper.find('[data-testid="sort-priority"]').trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="issue-row"] a').map((a) => a.text())).toEqual(['Single page image', 'Shared header image'])
    expect(await axeViolations()).toEqual([])
  })

  it('explains the priority on the issue page', async () => {
    const { wrapper } = await mountApp(`/issues/101?scan=${completedScan.id}`)

    const panel = wrapper.find('[data-testid="issue-priority"]')
    expect(panel.find('h2').text()).toBe('Priority')
    expect(panel.find('[data-testid="issue-priority-value"]').text()).toBe('118')
    expect(panel.findAll('[data-testid="issue-priority-reasons"] li').map((li) => li.text())).toEqual([
      'Severity: Critical.',
      'Found on 2 of 2 checked pages: one fix covers all of them.',
      'Fails a level A success criterion, which comes before level AA.',
      'Mostly affects: blind and screen reader users, deaf and hard of hearing people, people with cognitive or learning disabilities.',
      'Found on a page marked as important in the project settings.',
    ])
    expect(panel.text()).toContain('version 1')
    expect(await axeViolations()).toEqual([])
  })

  it('explains the priority in Turkish and German', async () => {
    const { wrapper } = await mountApp(`/issues/101?scan=${completedScan.id}`)
    for (const [language, heading, first] of [
      ['tr', 'Öncelik', 'Önem derecesi: Kritik.'],
      ['de', 'Priorität', 'Schweregrad: Kritisch.'],
    ] as const) {
      await setLocale(language)
      await flushPromises()
      const panel = wrapper.find('[data-testid="issue-priority"]')
      expect(panel.find('h2').text()).toBe(heading)
      expect(panel.find('[data-testid="issue-priority-reasons"] li').text()).toBe(first)
    }
    await setLocale('en')
  })

  it('shows the five fixes that help most on the project page', async () => {
    const many = Array.from({ length: 8 }, (_, n) => ({ ...issueGroups[0]!, id: 300 + n, help: `Issue ${n}`, pageCount: 1 + n }))
    const { wrapper, api } = await mountApp(`/projects/${project.id}`, fakeApi({ issues: many }))

    const box = wrapper.find('[data-testid="top-fixes"]')
    expect(box.find('h2').text()).toBe('Fixes that help most')
    const items = box.findAll('[data-testid="top-fix"]')
    expect(items.map((item) => item.find('a').text())).toEqual(['Issue 7', 'Issue 6', 'Issue 5', 'Issue 4', 'Issue 3'])
    expect(items[0]!.find('a').attributes('href')).toBe('/issues/307')
    expect(items[0]!.text()).toContain('Severity: Critical.; Found on 8 of 8 checked pages')

    const call = api.calls.find((c) => c.path.startsWith(`/api/projects/${project.id}/issues`))!
    const query = new URL(call.path, 'http://localhost').searchParams
    expect(query.get('sort')).toBe('priority')
    expect(query.get('status')).toBe('open')
    expect(query.get('pageSize')).toBe('5')
    expect(await axeViolations()).toEqual([])
  })

  it('says so when there is no open issue', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ issues: [] }))

    expect(wrapper.find('[data-testid="top-fixes-empty"]').text()).toBe('No open issues found by the automated checks.')
  })

  it('saves important page patterns with the project', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}/edit`)

    await wrapper.find('#project-importantPatterns').setValue('/checkout/*\n\n /checkout/* \n/')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    const saved = api.calls.find((c) => c.method === 'PUT' && c.path === `/api/projects/${project.id}`)!
    expect((saved.body as { settings: { importantPatterns: string[] } }).settings.importantPatterns).toEqual(['/checkout/*', '/'])
  })

  it('checks important page patterns before saving', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}/edit`)

    await wrapper.find('#project-importantPatterns').setValue('checkout')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls.some((c) => c.method === 'PUT')).toBe(false)
    expect(wrapper.find('#project-importantPatterns').attributes('aria-invalid')).toBe('true')
  })
})
