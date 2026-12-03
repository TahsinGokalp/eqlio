import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { cancelledScan, completedScan, mountApp, runningScan } from '@/test/app'

describe('scan results', () => {
  it('lists every page with its result and groups issues across pages', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)

    expect(wrapper.find('[data-testid="progress"]').text()).toBe('3 of 3 pages checked')
    expect(wrapper.text()).toContain('Whole site')
    expect(wrapper.text()).toContain('The page limit was reached')

    const rows = wrapper.findAll('tbody tr')
    expect(rows.map((row) => row.attributes('data-page-status'))).toEqual(['completed', 'completed', 'skipped', 'failed'])
    expect(rows[1]!.text()).toContain('Redirected to https://example.com/about/')
    expect(rows[2]!.text()).toContain('Not allowed by the site’s robots.txt')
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
      'The automated checks could not decide on 1 element; a person needs to check it.',
    )
    expect(await axeViolations()).toEqual([])
  })

  it('shows the issues of one page', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)

    const filter = wrapper.find('#page-filter')
    expect(filter.findAll('option').map((option) => option.text())).toEqual([
      'All pages (2)',
      'Example Domain (1)',
      'About us (1)',
    ])

    await filter.setValue('2')
    await flushPromises()

    expect(wrapper.find('#issues-heading').text()).toBe('1 issue')
    expect(wrapper.text()).toContain('All page content should be contained by landmarks')
    expect(wrapper.text()).not.toContain('Images must have alternative text')
    expect(await axeViolations()).toEqual([])
  })

  it('shows progress while running and stops the scan on request', async () => {
    const { wrapper, api } = await mountApp(`/scans/${runningScan.id}`)

    expect(wrapper.find('[data-testid="progress"]').text()).toBe('4 of 10 pages checked')
    expect(wrapper.text()).toContain('The scan is still running.')
    // Results of the pages checked so far are shown already.
    expect(wrapper.find('#issues-heading').text()).toBe('1 issue')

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
})
