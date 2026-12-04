import { describe, expect, it, vi } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { completedScan, fakeApi, mountApp } from '@/test/app'

const path = `/scans/${completedScan.id}/pages/1/keyboard`

describe('tab order page', () => {
  it('opens from the scan’s page list', async () => {
    const { wrapper, router } = await mountApp(`/scans/${completedScan.id}`)
    await vi.waitFor(() => expect(wrapper.find('[data-testid="page-keyboard"]').exists()).toBe(true))

    // Only the page with a keyboard walk links to it.
    const links = wrapper.findAll('[data-testid="page-keyboard"]')
    expect(links).toHaveLength(1)
    expect(links[0]!.attributes('href')).toBe(path)
    expect(links[0]!.text()).toBe('Tab order: Example Domain')

    await links[0]!.trigger('click')
    await vi.waitFor(() => expect(wrapper.find('[data-testid="keyboard-stops"]').exists()).toBe(true))
    expect(router.currentRoute.value.name).toBe('scan-keyboard')
    wrapper.unmount()
  })

  it('lists the stops in order with what was seen, and numbers them on the page screenshot', async () => {
    const { wrapper } = await mountApp(path)
    await vi.waitFor(() => expect(wrapper.find('[data-testid="keyboard-stops"]').exists()).toBe(true))

    expect(wrapper.find('h1').text()).toBe('Tab order: Example Domain')
    expect(document.title).toContain('Tab order: Example Domain')
    const summary = wrapper.get('[data-testid="keyboard-summary"]').text()
    expect(summary).toContain('4 of 4 elements that Tab could reach')
    expect(summary).toContain('Every stop was reached')
    expect(summary).toContain('2 stops')
    expect(summary).toContain('Skip link to #main; following it moves focus there.')

    // The list is the text alternative of the picture: an ordered list with every stop.
    const items = wrapper.findAll('[data-testid="keyboard-stops"] > li')
    expect(items.map((item) => item.find('span').text())).toEqual([
      'Stop 1 Skip to main content (a)',
      'Stop 2 Home (a)',
      'Stop 3 More information (a)',
      'Stop 4 Contact (a)',
    ])
    expect(items[1]!.text()).toContain('in fixed content')
    expect(items[2]!.attributes('data-problem')).toBe('true')
    expect(items[2]!.text()).toContain('Nothing on screen changes when this element gets focus.')
    expect(items[3]!.text()).toContain('Fixed content covers this element entirely when it has focus.')
    expect(items[0]!.attributes('data-problem')).toBeUndefined()

    const picture = wrapper.get('[data-testid="keyboard-picture"]')
    const image = picture.get('img')
    expect(image.attributes('src')).toBe(`/api/scans/${completedScan.id}/pages/1/keyboard/screenshot`)
    expect(image.attributes('alt')).toContain('4 Tab stops framed and numbered in order')
    const markers = picture.findAll('[aria-hidden="true"] > div')
    expect(markers.map((m) => m.text())).toEqual(['1', '2', '3', '4'])
    expect(markers[2]!.attributes('style')).toContain('top: 25%')
    expect(markers.filter((m) => m.classes().includes('keyboard-box-problem'))).toHaveLength(2)

    expect(await axeViolations()).toEqual([])
    wrapper.unmount()
  })

  it.each([
    ['tr', 'Tab sırası: Example Domain', '1. durak'],
    ['de', 'Tab-Reihenfolge: Example Domain', 'Halt 1'],
  ] as const)('reads in %s', async (language, heading, first) => {
    const { wrapper } = await mountApp(path)
    setLocale(language)
    await vi.waitFor(() => expect(wrapper.find('h1').text()).toBe(heading))
    expect(wrapper.get('[data-testid="keyboard-stops"] > li').text()).toContain(first)
    expect(await axeViolations()).toEqual([])
    setLocale('en')
    wrapper.unmount()
  })

  it('says when a page has no keyboard walk', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}/pages/2/keyboard`, fakeApi())
    await vi.waitFor(() => expect(wrapper.text()).toContain('This page has no keyboard walk.'))
    wrapper.unmount()
  })
})
