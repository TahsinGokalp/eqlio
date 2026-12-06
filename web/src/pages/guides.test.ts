import { describe, expect, it, vi } from 'vitest'
import { guideIds } from '@/help/guides'
import { i18n, locales, setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp } from '@/test/app'

describe('guides by role', () => {
  it('lists the three guides from the main menu', async () => {
    const { wrapper, router } = await mountApp('/')
    const menuLink = wrapper.findAll('nav a').find((link) => link.text() === 'Guides')
    expect(menuLink, 'menu entry').toBeDefined()
    await menuLink!.trigger('click')
    await vi.waitFor(() => expect(wrapper.find('[data-testid="guide-list"]').exists()).toBe(true))

    expect(router.currentRoute.value.name).toBe('guides')
    expect(wrapper.findAll('[data-testid="guide-list"] h2').map((h) => h.text())).toEqual([
      'Accessibility for developers',
      'Accessibility for designers',
      'Accessibility for content editors',
    ])
    expect(await axeViolations()).toEqual([])
    wrapper.unmount()
  })

  it('shows a guide with examples and links to rule help and success criteria', async () => {
    const { wrapper, router } = await mountApp('/guides/designer')
    await vi.waitFor(() => expect(wrapper.find('[data-testid="guide"] .guide-related').exists()).toBe(true))

    expect(wrapper.find('h1').text()).toBe('Accessibility for designers')
    expect(wrapper.find('[data-testid="guide-summary"]').text()).toContain('Contrast')
    expect(wrapper.findAll('[data-testid="guide"] h2')[0]!.text()).toBe('Give text and controls enough contrast')
    expect(wrapper.findAll('[data-testid="guide"] pre[role="group"]').length).toBeGreaterThan(10)

    const ruleLink = wrapper.find('[data-testid="guide"] [data-related="rules"] a')
    expect(ruleLink.attributes('href')).toBe('/rules/color-contrast/help')
    expect(ruleLink.text()).toBe('Make text stand out clearly from its background')
    expect(ruleLink.attributes('target')).toBeUndefined()

    const criterion = wrapper.find('[data-testid="guide"] [data-related="criteria"] li')
    expect(criterion.text()).toContain('WCAG 1.4.3')

    await ruleLink.trigger('click')
    await vi.waitFor(() => expect(wrapper.find('[data-testid="rule-help"]').exists()).toBe(true), 5000)
    expect(router.currentRoute.value.fullPath).toBe('/rules/color-contrast/help')
    wrapper.unmount()
  })

  it('still shows the criterion numbers when the criteria cannot be read', async () => {
    const { wrapper } = await mountApp('/guides/developer', fakeApi({ failCriteria: true }))
    await vi.waitFor(() => expect(wrapper.find('[data-testid="guide"] .guide-related').exists()).toBe(true))
    expect(wrapper.find('[data-testid="guide"] [data-related="criteria"]').text()).toContain('WCAG 1.3.1')
    wrapper.unmount()
  })

  it('reports a guide that does not exist', async () => {
    const { wrapper } = await mountApp('/guides/no-such-guide')
    await vi.waitFor(() => expect(wrapper.text()).toContain('There is no guide called no-such-guide.'))
    wrapper.unmount()
  })

  it('shows the English guide with a note when there is no translation yet', async () => {
    const { wrapper } = await mountApp('/guides/developer')
    // Every guide is translated into the interface languages, so a language without guides stands in for a gap.
    i18n.global.locale.value = 'ja' as never
    await vi.waitFor(() => expect(wrapper.find('[data-testid="guide-untranslated"]').exists()).toBe(true), 5000)
    expect(wrapper.find('[data-testid="guide"]').attributes('lang')).toBe('en')
    expect(wrapper.find('h1 [lang="en"]').exists()).toBe(true)
    setLocale('en')
    wrapper.unmount()
  })

  it('leads from an issue to the guide of the role that usually fixes it', async () => {
    const { wrapper, router } = await mountApp('/issues/101')
    const hint = wrapper.get('[data-testid="guide-hint"]')
    expect(hint.text()).toContain('Whose job is this?')
    expect(hint.text()).toContain('by whoever writes or edits the page')
    const links = hint.findAll('[data-testid="guide-hint-link"]')
    expect(links.map((link) => link.attributes('href'))).toEqual(['/guides/content-editor', '/guides/developer'])

    await links[0]!.trigger('click')
    await vi.waitFor(() => expect(wrapper.find('[data-testid="guide"]').exists()).toBe(true))
    expect(router.currentRoute.value.fullPath).toBe('/guides/content-editor')
    expect(wrapper.find('h1').text()).toBe('Accessibility for content editors')
    wrapper.unmount()
  })
})

describe('guides pass axe', () => {
  it.each(locales.flatMap((locale) => guideIds.map((guideId) => [locale.code, guideId] as const)))('%s %s', async (language, guideId) => {
    const { wrapper } = await mountApp(`/guides/${guideId}`)
    setLocale(language)
    await vi.waitFor(() => expect(wrapper.find(`[data-testid="guide"][lang="${language}"] .guide-related`).exists()).toBe(true), 5000)
    expect(wrapper.find('[data-testid="guide-untranslated"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
    setLocale('en')
    wrapper.unmount()
  }, 20000)
})
