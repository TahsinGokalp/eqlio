import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { completedScan, issueDetail, mountApp, project } from '@/test/app'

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
    expect(wrapper.find('nav a[aria-current="page"]').text()).toBe('Projects')
    expect(wrapper.find('[data-sidebar="trigger"]').text()).toBe('Show or hide the menu')
  })

  it('sets the document title and moves focus to the heading after navigation', async () => {
    const { wrapper, router } = await mountApp('/scans')
    expect(document.title).toBe('Scans – Eqlio')

    await wrapper.find(`a[href="/scans/${completedScan.id}"]`).trigger('click')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('scan')
    expect(document.title).toBe('Example Domain – Scan results – Eqlio')
    expect(document.activeElement?.tagName).toBe('H1')
  })

  it('puts the name of the shown project, issue or rule into the document title', async () => {
    const { router } = await mountApp(`/projects/${project.id}`)
    expect(document.title).toBe('Example site – Project – Eqlio')

    await router.push(`/projects/${project.id}/edit`)
    await flushPromises()
    expect(document.title).toBe('Example site – Edit project – Eqlio')

    await router.push(`/issues/${issueDetail.id}`)
    await flushPromises()
    expect(document.title).toMatch(/^.+ – Issue – Eqlio$/)
    expect(document.title).not.toBe('Issue – Eqlio')

    // A page without content of its own goes back to the page name alone.
    await router.push('/scans')
    await flushPromises()
    expect(document.title).toBe('Scans – Eqlio')
  })

  it('names the account menu after the user', async () => {
    const { wrapper } = await mountApp('/')
    expect(wrapper.find('[data-testid="user-menu"]').text()).toContain('Account menu for admin@example.com')
  })

  it('keeps the side menu state in this browser only, not in a cookie', async () => {
    const first = await mountApp('/')
    const wrapperState = () => document.querySelector('[data-slot="sidebar"][data-state]')?.getAttribute('data-state')
    expect(wrapperState()).toBe('expanded')

    await first.wrapper.find('[data-sidebar="trigger"]').trigger('click')
    expect(wrapperState()).toBe('collapsed')
    expect(localStorage.getItem('eqlio.sidebar')).toBe('false')
    expect(document.cookie).not.toContain('sidebar')
    first.wrapper.unmount()

    await mountApp('/')
    expect(wrapperState()).toBe('collapsed')
  })
})

describe('scans page', () => {
  it('lists scans with their status and project', async () => {
    const { wrapper } = await mountApp('/scans')

    const rows = wrapper.findAll('tbody tr')
    expect(rows).toHaveLength(3)
    expect(rows[0]!.text()).toContain('Example Domain')
    expect(rows[0]!.find(`a[href="/projects/${project.id}"]`).text()).toBe('Example site')
    expect(rows[0]!.find('[data-status]').text()).toBe('Done')
    expect(rows[1]!.find('[data-status]').text()).toBe('Failed')
  })
})
