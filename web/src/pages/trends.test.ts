import { flushPromises, type DOMWrapper } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { exampleTrend, fakeApi, mountApp, project, trendPoint } from '@/test/app'
import { axeViolations } from '@/test/axe'
import { niceMax, rangeStart, shapePath, ticks } from '@/lib/charts'

/** The rows of a chart's table: the row header and each cell, as text. */
function rows(chart: DOMWrapper<Element>) {
  return chart.findAll('tbody tr').map((row) => [row.find('th').text(), ...row.findAll('td').map((cell) => cell.text())])
}

describe('project trends', () => {
  it('shows the score, the counted issues by severity and the changes of five scans, each with its data table', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}`)

    expect(api.calls.some((call) => call.path === `/api/projects/${project.id}/trend`)).toBe(true)
    const section = wrapper.find('[data-testid="trends"]')
    expect(section.find('h2').text()).toBe('Trends')
    expect(section.text()).toContain('The 5 finished scans')

    const score = section.find('[data-testid="trend-score"]')
    expect(score.find('figcaption').text()).toBe('Score over time')
    expect(score.find('caption').text()).toBe('Score over time')
    expect(score.findAll('thead th').map((cell) => cell.text())).toEqual(['Scan started', 'Score', 'Formula version', 'Scan'])
    expect(rows(score).map((row) => row[1])).toEqual(['42', '50', '55', '58', '62'])
    expect(rows(score)[2]![3]).toBe('Whole site, 1 page checked, Stopped')
    expect(rows(score)[3]![3]).toBe('Whole site, 3 pages checked, Scheduled')
    expect(rows(score)[4]![3]).toBe('One page, 1 page checked')
    // Wherever a score is shown, so is the note that it is not a statement of conformance.
    expect(score.find('[data-testid="score-note"]').text()).toContain('not a statement of conformance')
    expect(score.find('[data-testid="chart-mark"]').exists()).toBe(false)

    const severity = section.find('[data-testid="trend-severity"]')
    expect(severity.findAll('thead th').map((cell) => cell.text())).toEqual(['Scan started', 'Critical', 'Serious', 'Moderate', 'Minor', 'Scan'])
    expect(rows(severity).map((row) => row.slice(1, 5).join(' '))).toEqual(['2 1 3 1', '1 2 2 1', '1 1 2 1', '1 1 1 0', '0 1 1 0'])
    // Series are told apart by marker and line style too, and named in a legend.
    expect(severity.findAll('li').map((item) => item.text())).toEqual(['Critical', 'Serious', 'Moderate', 'Minor'])
    const markers = severity.findAll('svg[role="group"] path[fill^="var(--severity"]')
    expect(new Set(markers.map((marker) => marker.attributes('fill')))).toEqual(
      new Set(['var(--severity-critical)', 'var(--severity-serious)', 'var(--severity-moderate)', 'var(--severity-minor)']),
    )
    const dashes = severity.findAll('svg[role="group"] path[fill="none"]').map((line) => line.attributes('stroke-dasharray') ?? 'solid')
    expect(new Set(dashes).size).toBe(4)

    const changes = section.find('[data-testid="trend-changes"]')
    expect(changes.findAll('thead th').map((cell) => cell.text())).toEqual(['Scan started', 'New', 'Back again', 'Fixed', 'Scan'])
    expect(rows(changes).map((row) => row.slice(1, 4).join(' / '))).toEqual([
      'not compared / not compared / not compared',
      '1 / 0 / 2',
      'not compared / not compared / not compared',
      '0 / 1 / 3',
      '0 / 0 / 1',
    ])
    // Bars use a pattern as well as a colour.
    expect(changes.findAll('pattern')).toHaveLength(2)

    expect(await axeViolations()).toEqual([])
    // axe over the whole project page takes a few seconds when every test file runs at once.
  }, 20_000)

  it('reaches every scan with the keyboard and reads out its values', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`)
    const chart = wrapper.find('[data-testid="trend-severity"]')
    const points = chart.findAll('[data-testid="chart-point"]')
    expect(points).toHaveLength(5)
    expect(points.map((point) => point.attributes('tabindex'))).toEqual(['0', '-1', '-1', '-1', '-1'])
    expect(points[0]!.attributes('role')).toBe('img')
    expect(points[0]!.attributes('aria-label')).toMatch(/^Nov 10, 2026, .+, Critical: 2, Serious: 1, Moderate: 3, Minor: 1$/)
    expect(chart.find('svg[role="group"]').attributes('aria-describedby')).toBeTruthy()

    await points[0]!.trigger('focus')
    await points[0]!.trigger('keydown', { key: 'ArrowRight' })
    await flushPromises()
    expect(document.activeElement).toBe(points[1]!.element)
    expect(points.map((point) => point.attributes('tabindex'))).toEqual(['-1', '0', '-1', '-1', '-1'])
    expect(chart.find('[data-testid="chart-readout"]').text()).toContain('Critical: 1, Serious: 2')

    await points[1]!.trigger('keydown', { key: 'End' })
    await flushPromises()
    expect(document.activeElement).toBe(points[4]!.element)
    await points[4]!.trigger('keydown', { key: 'ArrowRight' })
    await flushPromises()
    expect(document.activeElement).toBe(points[4]!.element)
    await points[4]!.trigger('keydown', { key: 'Home' })
    await flushPromises()
    expect(document.activeElement).toBe(points[0]!.element)

    const changePoint = wrapper.find('[data-testid="trend-changes"] [data-testid="chart-point"]')
    expect(changePoint.attributes('aria-label')).toContain('New: not compared, Back again: not compared, Fixed: not compared')
  })

  it('marks where the score formula changes', async () => {
    const points = [
      trendPoint(10, 42, [1, 0, 0, 0], null),
      trendPoint(12, 60, [0, 1, 0, 0], [1, 0, 1], { score: { value: 60, version: 2, issues: { critical: 0, serious: 1, moderate: 0, minor: 0 } } }),
    ]
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ trends: { [project.id]: exampleTrend(points) } }))
    const score = wrapper.find('[data-testid="trend-score"]')

    expect(score.find('[data-testid="chart-mark"]').text()).toBe('Formula 2')
    expect(score.find('[data-testid="trend-versions"]').text()).toContain('different formula versions (1, 2)')
    expect(rows(score).map((row) => row[2])).toEqual(['1', '2'])
  })

  it('explains why there is no trend without scans or with only one', async () => {
    let mounted = await mountApp(`/projects/${project.id}`, fakeApi({ scans: [], trends: {} }))
    expect(mounted.wrapper.find('[data-testid="trends-empty"]').text()).toContain('once two scans have checked pages')
    expect(mounted.wrapper.find('[data-testid="chart-point"]').exists()).toBe(false)
    mounted.wrapper.unmount()

    mounted = await mountApp(`/projects/${project.id}`, fakeApi({ trends: { [project.id]: exampleTrend([trendPoint(10, 42, [1, 0, 0, 0], null)]) } }))
    expect(mounted.wrapper.find('[data-testid="trends-one"]').text()).toContain('Only one scan so far')
    expect(mounted.wrapper.find('figure').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('loads a shorter period and says when it has no scans', async () => {
    const old = [
      trendPoint(10, 42, [1, 0, 0, 0], null, { createdAt: '2020-01-10T10:00:00Z' }),
      trendPoint(12, 60, [0, 1, 0, 0], [1, 0, 1], { createdAt: '2020-01-12T10:00:00Z' }),
    ]
    const { wrapper, api } = await mountApp(`/projects/${project.id}`, fakeApi({ trends: { [project.id]: exampleTrend(old) } }))
    expect(wrapper.findAll('figure')).toHaveLength(3)

    await wrapper.find('#trend-range').setValue('30d')
    await flushPromises()

    const call = api.calls.filter((c) => c.path.startsWith(`/api/projects/${project.id}/trend`)).at(-1)!
    expect(call.path).toMatch(/\?from=\d{4}-\d{2}-\d{2}T/)
    expect(wrapper.find('[data-testid="trends-empty"]').text()).toContain('No finished scan in this period')
  })

  it('says when the trend could not be loaded', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ failTrend: true }))
    expect(wrapper.find('[data-testid="trends"]').text()).toContain('The trends could not be loaded')
  })
})

describe('chart helpers', () => {
  it('rounds the top of the axis and spaces the ticks evenly', () => {
    expect([0, 3, 7, 12, 30, 61, 240].map(niceMax)).toEqual([4, 4, 10, 20, 50, 100, 250])
    expect(ticks(100)).toEqual([0, 25, 50, 75, 100])
    expect(ticks(4)).toEqual([0, 1, 2, 3, 4])
    expect(ticks(250)).toEqual([0, 50, 100, 150, 200, 250])
  })

  it('draws a different marker for each shape and starts a period at the right time', () => {
    const paths = (['circle', 'square', 'triangle', 'diamond'] as const).map((marker) => shapePath(marker, 10, 10, 4))
    expect(new Set(paths).size).toBe(4)

    const now = new Date('2026-12-04T12:00:00Z')
    expect(rangeStart('30d', now)).toBe('2026-11-04T12:00:00.000Z')
    expect(rangeStart('12m', now)).toBe('2025-12-04T12:00:00.000Z')
    expect(rangeStart('all', now)).toBeUndefined()
  })
})
