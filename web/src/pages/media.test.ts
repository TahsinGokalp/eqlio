import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { completedScan, fakeApi, mediaList, mountApp, project } from '@/test/app'

const path = `/scans/${completedScan.id}/media`

describe('media of a scan', () => {
  it('are linked from the scan page when the scan found some', async () => {
    const none = await mountApp(`/scans/${completedScan.id}`, fakeApi())
    expect(none.wrapper.find('[data-testid="scan-media"]').exists()).toBe(false)

    const { wrapper } = await mountApp(`/scans/${completedScan.id}`, fakeApi({ media: { [completedScan.id]: mediaList() } }))
    const link = wrapper.find('[data-testid="scan-media"]')
    expect(link.text()).toBe('5 videos, audio and players on the pages')
    expect(link.attributes('href')).toBe(path)
  })

  it('are linked from the project page through its latest completed scan', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi())
    const section = wrapper.find('[data-testid="project-media"]')
    expect(section.find('h2').text()).toBe('Media')
    expect(section.find('[data-testid="project-media-link"]').attributes('href')).toBe(path)
  })

  it('are listed with what the page shows and what to check, failures apart from reviews', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ media: { [completedScan.id]: mediaList() } }))

    expect(wrapper.find('h1').text()).toBe('Media')
    expect(wrapper.find('[data-testid="media-notice"]').text()).toContain('A scan cannot watch or listen.')
    expect(wrapper.find('[data-testid="media-count"]').text()).toBe('Showing 4 of 4 media, 2 with a failure')

    const items = wrapper.findAll('[data-testid="media-item"]')
    expect(items).toHaveLength(4)
    const launch = items[0]!
    expect(launch.find('h2').text()).toBe('launch.mp4')
    expect(launch.find('[data-testid="media-verdict"]').text()).toBe('Failure')
    expect(launch.find('[data-testid="media-captions"]').text()).toBe('No')
    expect(launch.find('[data-testid="media-transcript"]').text()).toBe('Possibly: "Read the transcript"')
    const findings = launch.findAll('[data-testid="media-finding"]')
    expect(findings[0]!.text()).toContain('Failure: WCAG 1.2.2')
    expect(findings[0]!.text()).toContain('There is no caption or subtitle track. Add captions')
    expect(findings[1]!.text()).toContain('Needs review: WCAG 1.2.3, WCAG 1.2.5')
    expect(launch.findAll('[data-testid="media-page"]')).toHaveLength(2)
    expect(launch.text()).toContain('On 2 pages')

    expect(items[1]!.text()).toContain('Plays by itself, loops')
    expect(items[1]!.text()).toContain('Sound starts by itself, lasts more than three seconds')

    // An embedded player is never a failure: its captions cannot be seen from the page.
    const player = items[3]!
    expect(player.find('h2').text()).toBe('Interview with the team')
    expect(player.find('[data-testid="media-verdict"]').text()).toBe('Needs review')
    expect(player.find('[data-testid="media-provider"]').text()).toBe('YouTube')
    expect(player.find('[data-testid="media-captions"]').exists()).toBe(false)
    expect(player.text()).toContain('Open it and check them by hand.')
  })

  it('are filtered by kind', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ media: { [completedScan.id]: mediaList() } }))
    await wrapper.find('[data-testid="media-kind"]').setValue('embed')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="media-item"]')).toHaveLength(1)
    expect(wrapper.find('[data-testid="media-count"]').text()).toBe('Showing 1 of 4 media, 2 with a failure')
  })

  it('say so when the scan found none, and when the scan does not exist', async () => {
    const empty = mediaList({ counts: { video: 0, audio: 0, embed: 0 }, failures: 0, media: [] })
    const { wrapper } = await mountApp(path, fakeApi({ media: { [completedScan.id]: empty } }))
    expect(wrapper.find('[data-testid="media-empty"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="media-kind"]').exists()).toBe(false)

    const missing = await mountApp(path, fakeApi())
    expect(missing.wrapper.text()).toContain('This scan does not exist.')
  })

  it('has no accessibility violations and is translated', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ media: { [completedScan.id]: mediaList() } }))
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Medya')
    expect(wrapper.find('[data-testid="media-verdict"]').text()).toBe('İhlal')
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Medien')
    expect(wrapper.find('[data-testid="media-verdict"]').text()).toBe('Verstoß')
    expect(await axeViolations()).toEqual([])
    await setLocale('fr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Médias')
    expect(wrapper.find('[data-testid="media-finding"]').text()).toContain('Échec : WCAG 1.2.2')
    expect(await axeViolations()).toEqual([])
    await setLocale('en')
  })
})
