import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { completedScan, mountApp } from '@/test/app'

describe('app shell', () => {
  it('starts with a skip link that moves focus to the main content', async () => {
    const { wrapper } = await mountApp('/')

    const focusable = document.querySelectorAll('a[href], button, input, [tabindex="0"]')
    const skip = wrapper.find('a[href="#main"]')
    expect(focusable[0]).toBe(skip.element)
    expect(skip.text()).toBe('Skip to content')

    await skip.trigger('click')
    expect(document.activeElement?.id).toBe('main')
  })

  it('has named landmarks and marks the current menu entry', async () => {
    const { wrapper } = await mountApp('/')

    expect(wrapper.find('nav[aria-label="Main"]').exists()).toBe(true)
    expect(wrapper.findAll('main')).toHaveLength(1)
    expect(wrapper.find('nav a[aria-current="page"]').text()).toBe('Scans')
    expect(wrapper.find('[data-sidebar="trigger"]').text()).toBe('Show or hide the menu')
  })

  it('sets the document title and moves focus to the heading after navigation', async () => {
    const { wrapper, router } = await mountApp('/')
    expect(document.title).toBe('Scans – Eqlio')

    await wrapper.find(`a[href="/scans/${completedScan.id}"]`).trigger('click')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('scan')
    expect(document.title).toBe('Scan results – Eqlio')
    expect(document.activeElement?.tagName).toBe('H1')
  })

  it('names the account menu after the user', async () => {
    const { wrapper } = await mountApp('/')
    expect(wrapper.find('[data-testid="user-menu"]').text()).toContain('Account menu for admin@example.com')
  })
})

describe('scans page', () => {
  it('lists scans with their status as text', async () => {
    const { wrapper } = await mountApp('/')

    const rows = wrapper.findAll('tbody tr')
    expect(rows).toHaveLength(3)
    expect(rows[0]!.text()).toContain('Example Domain')
    expect(rows[0]!.find('[data-status]').text()).toBe('Done')
    expect(rows[1]!.find('[data-status]').text()).toBe('Failed')
  })

  it('reports an invalid address on the field and keeps focus there', async () => {
    const { wrapper } = await mountApp('/')

    await wrapper.find('#scan-url').setValue('not a url')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#scan-url-error').text()).toBe('Enter a full http or https address.')
    expect(document.activeElement?.id).toBe('scan-url')
  })

  it('starts a scan and opens its results', async () => {
    const { wrapper, router } = await mountApp('/')

    await wrapper.find('#scan-url').setValue('https://example.net/')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('scan')
    expect(wrapper.text()).toContain('https://example.net/')
  })
})
