import { describe, expect, it, vi } from 'vitest'
import { ruleHelpIds } from '@/help/ruleHelp'
import { i18n, setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { completedScan, fakeApi, mountApp } from '@/test/app'

describe('rule help page', () => {
  it('opens from the issue page without leaving the installation', async () => {
    const { wrapper, router } = await mountApp('/issues/101')

    const link = wrapper.get('[data-testid="rule-help-link"]')
    expect(link.attributes('href')).toBe('/rules/image-alt/help')
    expect(link.attributes('target')).toBeUndefined()
    expect(link.text()).toBe('How to fix this: Images must have alternative text')

    await link.trigger('click')
    await vi.waitFor(() => expect(wrapper.find('[data-testid="rule-help"]').exists()).toBe(true))

    expect(router.currentRoute.value.name).toBe('rule-help')
    expect(wrapper.find('h1').text()).toBe('Rule help: Give every image a text alternative')
    expect(wrapper.find('[data-testid="help-criteria"]').text()).toContain('WCAG 1.1.1 Non-text Content, Level A')
    expect(wrapper.findAll('[data-testid="rule-help"] h2').map((h) => h.text())).toEqual([
      'What it means',
      'Who it affects',
      'How to fix it',
      'Examples',
    ])
    expect(wrapper.findAll('[data-testid="rule-help"] pre[role="group"]')).toHaveLength(2)
    wrapper.unmount()
  })

  it('links to the help page from the scan results', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)
    expect(wrapper.findAll('[data-testid="rule-help-link"]').map((l) => l.attributes('href'))).toContain('/rules/image-alt/help')
    wrapper.unmount()
  })

  it.each([
    ['tr', 'Kural yardımı', 'Ne anlama geliyor'],
    ['de', 'Regelhilfe', 'Was das bedeutet'],
  ] as const)('shows the page in %s when the interface is in that language', async (language, heading, firstSection) => {
    const { wrapper } = await mountApp('/rules/image-alt/help')
    setLocale(language)
    await vi.waitFor(() => expect(wrapper.find(`[data-testid="rule-help"][lang="${language}"]`).exists()).toBe(true))

    expect(wrapper.find('[data-testid="help-untranslated"]').exists()).toBe(false)
    expect(wrapper.find('h1').text()).toMatch(new RegExp(`^${heading}: `))
    expect(wrapper.find('h1 [lang]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="rule-help"] h2').text()).toBe(firstSection)
    expect(await axeViolations()).toEqual([])
    setLocale('en')
  })

  it('shows the English page with a note when there is no translation yet', async () => {
    const { wrapper } = await mountApp('/rules/image-alt/help')
    // Every page is translated into the interface languages, so a language without pages stands in for a gap.
    i18n.global.locale.value = 'ja' as never
    await vi.waitFor(() => expect(wrapper.find('[data-testid="help-untranslated"]').exists()).toBe(true), 5000)

    expect(wrapper.find('[data-testid="rule-help"]').attributes('lang')).toBe('en')
    expect(wrapper.find('h1 [lang="en"]').exists()).toBe(true)
    setLocale('en')
  })

  it('still shows the criterion numbers when the criteria cannot be read', async () => {
    const { wrapper } = await mountApp('/rules/image-alt/help', fakeApi({ failCriteria: true }))
    await vi.waitFor(() => expect(wrapper.find('[data-testid="help-criteria"]').exists()).toBe(true))
    expect(wrapper.find('[data-testid="help-criteria"]').text()).toContain('WCAG 1.1.1')
    wrapper.unmount()
  })

  it('reports a rule without a help page', async () => {
    const { wrapper } = await mountApp('/rules/no-such-rule/help')
    await vi.waitFor(() => expect(wrapper.find('[role="alert"], .text-destructive, h1').exists()).toBe(true))
    await vi.waitFor(() => expect(wrapper.text()).toContain('There is no help page'))
    expect(wrapper.text()).toContain('There is no help page for the rule no-such-rule.')
    wrapper.unmount()
  })
})

describe('rule help pages pass axe', () => {
  it.each(ruleHelpIds('en'))('%s', async (ruleId) => {
    const { wrapper } = await mountApp(`/rules/${ruleId}/help`)
    await vi.waitFor(() => expect(wrapper.find('[data-testid="rule-help"]').exists()).toBe(true))
    expect(await axeViolations()).toEqual([])
    wrapper.unmount()
  })
})
