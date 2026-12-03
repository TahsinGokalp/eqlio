import { flushPromises } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { setLocale } from '@/i18n'
import { htmlDiff } from '@/lib/lineDiff'
import { axeViolations } from '@/test/axe'
import { aiSettingsWithFix, completedScan, fakeApi, fixSuggestion, issueDetail, mountApp } from '@/test/app'

const path = `/issues/${issueDetail.id}`

function fixCalls(api: ReturnType<typeof fakeApi>) {
  return api.calls.filter((call) => call.path === `/api/issues/${issueDetail.id}/fix`)
}

function answer(fix: ReturnType<typeof fixSuggestion>) {
  return { lines: [{ type: 'status', stage: 'writing', attempt: 1 }, { type: 'done', fix }] }
}

describe('line diff', () => {
  it('puts each tag on its own line and marks removed and added lines', () => {
    expect(htmlDiff('<button class="x"><svg></svg></button>', '<button class="x" aria-label="Close"><svg aria-hidden="true"></svg></button>')).toEqual([
      { kind: 'removed', text: '<button class="x">' },
      { kind: 'removed', text: '<svg>' },
      { kind: 'added', text: '<button class="x" aria-label="Close">' },
      { kind: 'added', text: '<svg aria-hidden="true">' },
      { kind: 'same', text: '</svg>' },
      { kind: 'same', text: '</button>' },
    ])
    expect(htmlDiff('<p>Hi</p>', '<p>Hi</p>').every((line) => line.kind === 'same')).toBe(true)
  })
})

describe('fix suggestion', () => {
  it('is not offered while the fix task has no model', async () => {
    const { wrapper } = await mountApp(path)

    expect(wrapper.find('[data-testid="explain-panel"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="fix-panel"]').exists()).toBe(false)
  })

  it('shows a verified fix as a diff that does not rely on colour, with its reason, draft label and copy button', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined)
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true })
    const { wrapper, api } = await mountApp(path, fakeApi({ ai: aiSettingsWithFix() }))

    const panel = wrapper.find('[data-testid="fix-panel"]')
    expect(panel.find('h2').text()).toBe('AI fix suggestion')
    expect(panel.text()).toContain('Nothing is changed on your site')
    const status = panel.find('[data-testid="fix-status"]')
    expect(status.attributes('role')).toBe('status')

    await panel.find('[data-testid="suggest-fix"]').trigger('click')
    await flushPromises()

    expect(fixCalls(api)).toEqual([
      { method: 'POST', path: `/api/issues/${issueDetail.id}/fix`, body: { lang: 'en', scan: completedScan.id, regenerate: false } },
    ])
    expect(status.text()).toBe('The fix is ready. Verified: the fix passes the rule.')
    expect(panel.find('[data-testid="fix-verification"]').text()).toBe('Verified: the fix passes the rule.')
    expect(panel.find('[data-testid="fix-verification-detail"]').text()).toContain('fails the rule "image-alt" on its own')
    expect(panel.find('[data-testid="fix-limit"]').exists()).toBe(false)
    expect(panel.find('[data-testid="fix-draft"]').text()).toContain('Draft: needs human approval')
    expect(panel.find('[data-testid="fix-rationale"]').text()).toBe('Added a text alternative that names the logo.')

    // Each changed line says in words whether it was removed or added, and uses del and ins.
    const lines = panel.findAll('[data-testid="fix-diff"] li')
    expect(lines.map((line) => line.text())).toEqual([
      'Removed: <img class="logo" src="logo.png">',
      'Added: <img class="logo" src="logo.png" alt="Example company">',
    ])
    expect(lines[0]!.find('del').exists()).toBe(true)
    expect(lines[1]!.find('ins').exists()).toBe(true)
    expect(panel.find('figcaption').text()).toContain('(2 lines changed)')
    expect(panel.find('[data-testid="fix-diff"]').attributes('aria-labelledby')).toBe('fix-diff-caption')

    expect(panel.find('[data-testid="fix-code"]').text()).toBe('<img class="logo" src="logo.png" alt="Example company">')
    await panel.find('[data-testid="copy-fix"]').trigger('click')
    await flushPromises()
    expect(writeText).toHaveBeenCalledWith('<img class="logo" src="logo.png" alt="Example company">')
    expect(status.text()).toBe('The fixed HTML was copied.')
    expect(panel.find('[data-testid="fix-notice"]').text()).toContain('it is not applied anywhere')

    const again = panel.find('[data-testid="suggest-fix"]')
    expect(again.text()).toBe('Suggest again')
    await again.trigger('click')
    await flushPromises()
    expect(fixCalls(api)[1]!.body).toEqual({ lang: 'en', scan: completedScan.id, regenerate: true })

    expect(await axeViolations()).toEqual([])
  })

  it('shows a fix that did not pass as not verified, with the reason and the engine message', async () => {
    const fix = fixSuggestion({
      verification: 'notVerified',
      check: 'failed',
      checkMessage: 'Element does not have an alt attribute',
      attempt: 2,
      draft: false,
      fixed: '<img class="logo" src="logo.png" title="Logo">',
    })
    const { wrapper } = await mountApp(path, fakeApi({ ai: aiSettingsWithFix(), fix: answer(fix) }))

    await wrapper.find('[data-testid="suggest-fix"]').trigger('click')
    await flushPromises()

    const panel = wrapper.find('[data-testid="fix-panel"]')
    expect(panel.find('[data-testid="fix-verification"]').text()).toBe('Not verified: do not rely on this fix without checking it.')
    expect(panel.find('[data-testid="fix-verification"]').text()).not.toContain('Verified:')
    expect(panel.find('[data-testid="fix-verification-detail"]').text()).toBe('The fixed element still fails the rule when checked on its own.')
    const message = panel.find('[data-testid="fix-check-message"]')
    expect(message.text()).toContain('Element does not have an alt attribute')
    expect(message.find('[lang="en"]').exists()).toBe(true)
    expect(panel.text()).toContain("this is the model's second suggestion")
    expect(panel.find('[data-testid="fix-draft"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="fix-status"]').text()).toBe('The fix is ready. Not verified: do not rely on this fix without checking it.')
    expect(await axeViolations()).toEqual([])
  })

  it('states the limit of the check for rules that depend on the page', async () => {
    const fix = fixSuggestion({ ruleId: 'color-contrast', verification: 'limited', contextDependent: true, draft: false })
    const { wrapper } = await mountApp(path, fakeApi({ ai: aiSettingsWithFix(), fix: answer(fix) }))

    await wrapper.find('[data-testid="suggest-fix"]').trigger('click')
    await flushPromises()

    const panel = wrapper.find('[data-testid="fix-panel"]')
    expect(panel.find('[data-testid="fix-verification"]').text()).toContain('not verified for the page')
    expect(panel.find('[data-testid="fix-limit"]').text()).toContain('Limit of this check')
  })

  it.each([
    ['notReproduced', 'The original element passes the rule when checked on its own'],
    ['notChecked', 'The fix could not be checked.'],
    ['notApplicable', 'The rule no longer applies to the fixed element'],
    ['inconclusive', 'could not decide'],
  ] as const)('explains why a fix is not verified (%s)', async (check, text) => {
    const fix = fixSuggestion({ verification: 'notVerified', check })
    const { wrapper } = await mountApp(path, fakeApi({ ai: aiSettingsWithFix(), fix: answer(fix) }))

    await wrapper.find('[data-testid="suggest-fix"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="fix-verification-detail"]').text()).toContain(text)
  })

  it('asks in Turkish and German and labels the lines in that language', async () => {
    const { wrapper, api } = await mountApp(path, fakeApi({ ai: aiSettingsWithFix() }))

    setLocale('tr')
    await flushPromises()
    await wrapper.find('[data-testid="suggest-fix"]').trigger('click')
    await flushPromises()
    expect(fixCalls(api).at(-1)!.body).toMatchObject({ lang: 'tr' })
    expect(wrapper.find('[data-testid="fix-verification"]').text()).toBe('Doğrulandı: düzeltme kuralı geçiyor.')
    expect(wrapper.findAll('[data-testid="fix-diff"] li')[0]!.text()).toContain('Silindi')
    expect(wrapper.find('[data-testid="fix-draft"]').text()).toContain('Taslak: insan onayı gerekir')

    setLocale('de')
    await flushPromises()
    expect(wrapper.find('[data-testid="fix-result"]').exists()).toBe(false)
    await wrapper.find('[data-testid="suggest-fix"]').trigger('click')
    await flushPromises()
    expect(fixCalls(api).at(-1)!.body).toMatchObject({ lang: 'de', regenerate: false })
    expect(wrapper.findAll('[data-testid="fix-diff"] li')[1]!.text()).toContain('Hinzugefügt')
    setLocale('en')
  })

  it('shows markup in the fix and the reason as text, never as HTML', async () => {
    const hostile = '<img src=x onerror="window.fixHacked=1"><script>window.fixHacked=1</script>'
    const fix = fixSuggestion({ fixed: hostile, rationale: hostile })
    const { wrapper } = await mountApp(path, fakeApi({ ai: aiSettingsWithFix(), fix: answer(fix) }))

    await wrapper.find('[data-testid="suggest-fix"]').trigger('click')
    await flushPromises()

    const result = wrapper.find('[data-testid="fix-result"]')
    expect(result.find('script').exists()).toBe(false)
    expect(result.findAll('img')).toHaveLength(0)
    expect(wrapper.find('[data-testid="fix-code"]').text()).toBe(hostile)
    expect((window as unknown as { fixHacked?: number }).fixHacked).toBeUndefined()
  })

  it.each([
    [{ status: 409, body: { code: 'notConfigured' } }, 'No model is set for suggesting fixes.'],
    [{ lines: [{ type: 'status', stage: 'writing', attempt: 1 }, { type: 'error', code: 'failed' }] }, 'did not give a usable fix'],
  ])('explains a failure without breaking the page (%o)', async (fix, message) => {
    const { wrapper } = await mountApp(path, fakeApi({ ai: aiSettingsWithFix(), fix }))

    await wrapper.find('[data-testid="suggest-fix"]').trigger('click')
    await flushPromises()

    const alert = wrapper.find('[data-testid="fix-error"]')
    expect(alert.attributes('role')).toBe('alert')
    expect(alert.text()).toContain(message)
    expect(wrapper.find('[data-testid="fix-result"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="fix-status"]').text()).toBe('')
    expect(wrapper.find('h1').text()).toContain('Images must have alternative text')
    expect(await axeViolations()).toEqual([])
  })
})
