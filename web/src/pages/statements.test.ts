import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { audit, fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'

const locked = () => audit({ status: 'completed', lockedAt: '2026-12-05T09:00:00Z', institution: 'Example Council' })
const base = `/projects/${project.id}/audits/${audit().id}`

describe('accessibility statements', { timeout: 30_000 }, () => {
  it('are drafted only from a completed audit', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] } })
    const { wrapper, router } = await mountApp(base, api)
    const link = wrapper.find('[data-testid="audit-statements-link"]')
    expect(link.text()).toContain('Once the audit is completed and locked')
    await link.find('a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('audit-statements')
    expect(wrapper.find('h1').text()).toBe('Accessibility statements: Spring audit')
    expect(wrapper.find('[data-testid="statement-responsibility"]').text()).toContain('Legal responsibility for an accessibility statement lies with the organisation')
    expect(wrapper.find('[data-testid="statement-not-completed"]').text()).toContain('Complete the audit and lock it')
    expect(wrapper.find('[data-testid="statement-create"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('drafts the EU model in a chosen language and lists what is still missing', async () => {
    const api = fakeApi({ audits: { [project.id]: [locked()] } })
    const { wrapper, router } = await mountApp(`${base}/statements`, api)
    expect(wrapper.find('[data-testid="statement-list"]').text()).toContain('No statement has been drafted')
    expect(wrapper.find('#statement-language').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])

    // The United Kingdom template is in English only; the German one asks who publishes it.
    await wrapper.find('#statement-template-2').setValue(true)
    expect(wrapper.find('#statement-language').exists()).toBe(false)
    expect(wrapper.text()).toContain('This template is written in English.')
    await wrapper.find('#statement-template-1').setValue(true)
    expect(wrapper.find('#statement-basis').exists()).toBe(true)
    await wrapper.find('#statement-template').setValue(true)
    await wrapper.find('#statement-language').setValue('de')
    await wrapper.find('[data-testid="statement-create"]').trigger('submit')
    await flushPromises()

    const created = api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/statements'))
    expect(created?.body).toEqual({ template: 'eu', language: 'de', basis: null })
    expect(router.currentRoute.value.name).toBe('audit-statement')
    expect(wrapper.find('h1').text()).toBe('Accessibility statement: EU model statement')
    expect(wrapper.find('[data-testid="statement-responsibility"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="statement-audit"]').text()).toContain('55 criteria: 1 passed, 1 failed, 0 not applicable, 53 not evaluated.')
    expect(wrapper.find('[data-testid="statement-suggestion"]').text()).toBe('The audit\'s results point to: Partially compliant.')
    expect((wrapper.find('#item-0-text').element as HTMLTextAreaElement).value).toBe('Non-text Content: Logo without a text alternative')
    expect((wrapper.find('#item-0-criterion').element as HTMLInputElement).value).toBe('1.1.1')
    const missing = wrapper.find('[data-testid="statement-missing"]')
    expect(missing.text()).toContain('The legislation')
    expect(missing.text()).toContain('A way to give feedback')
    expect(missing.find('a[href="#statement-legislation"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="statement-files"]').text()).toContain('The files are written in Deutsch')
    expect(await axeViolations()).toEqual([])

    // Files are not built while mandatory content is missing.
    await wrapper.find('[data-testid="statement-files"] form').trigger('submit')
    await flushPromises()
    expect(document.activeElement?.id).toBe('missing-heading')

    await wrapper.find('#statement-organisation').setValue('Beispielamt')
    await wrapper.find('#statement-legislation').setValue('dem Barrierefreiheitsgesetz')
    await wrapper.find('#statement-feedbackUrl').setValue('https://example.com/feedback')
    await wrapper.find('#statement-enforcementBody').setValue('Durchsetzungsstelle')
    await wrapper.find('#statement-enforcementUrl').setValue('https://example.com/stelle')
    await wrapper.find('[data-testid="statement-form"]').trigger('submit')
    await flushPromises()
    const saved = api.calls.find((c) => c.method === 'PUT' && c.path.includes('/statements/'))
    expect(saved?.body).toMatchObject({
      confirmFullCompliance: false,
      content: {
        organisation: 'Beispielamt',
        status: 'partial',
        feedbackUrl: 'https://example.com/feedback',
        contactEmail: null,
        nonCompliances: [{ criterion: '1.1.1', text: 'Non-text Content: Logo without a text alternative' }],
      },
    })
    expect(wrapper.find('[data-testid="statement-missing"]').exists()).toBe(false)

    await wrapper.find('[data-testid="statement-files"] form').trigger('submit')
    await flushPromises()
    const files = api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/reports'))
    expect(files?.body).toEqual({ lang: 'de', kind: 'statement', statementId: saved?.path.split('/').pop() })
    expect(wrapper.find('[data-testid="statement-files"] [data-testid="report-html"]').exists()).toBe(true)
  })

  it('asks for an explicit confirmation before full compliance is declared while criteria are not evaluated', async () => {
    const api = fakeApi({ audits: { [project.id]: [locked()] } })
    const { wrapper } = await mountApp(`${base}/statements`, api)
    await wrapper.find('[data-testid="statement-create"]').trigger('submit')
    await flushPromises()

    expect(wrapper.find('[data-testid="statement-confirm-full"]').exists()).toBe(false)
    await wrapper.find('#statement-status').setValue(true)
    const warning = wrapper.find('[data-testid="statement-confirm-full"]')
    expect(warning.text()).toContain('1 criteria failed and 53 are not evaluated')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="statement-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.some((c) => c.method === 'PUT')).toBe(false)
    expect(document.activeElement?.id).toBe('statement-confirmFull')
    expect(wrapper.find('#statement-confirmFull-error').text()).toBe('Confirm full compliance, or choose another status.')
    expect(wrapper.find('#statement-confirmFull').attributes('aria-describedby')).toBe('statement-confirmFull-error')

    await wrapper.find('#statement-confirmFull').setValue(true)
    await wrapper.find('[data-testid="statement-form"]').trigger('submit')
    await flushPromises()
    const saved = api.calls.find((c) => c.method === 'PUT')
    expect(saved?.body).toMatchObject({ confirmFullCompliance: true, content: { status: 'full' } })
    expect(wrapper.find('[data-testid="statement-full-confirmed"]').text()).toBe('Full compliance was confirmed explicitly.')
  })

  it('shows the fields of the German service information and the United Kingdom statement', async () => {
    const api = fakeApi({ audits: { [project.id]: [locked()] } })
    const { wrapper, router } = await mountApp(`${base}/statements`, api)
    await wrapper.find('#statement-template-1').setValue(true)
    await wrapper.find('#statement-basis-1').setValue(true)
    await wrapper.find('[data-testid="statement-create"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/statements'))?.body).toEqual({ template: 'germany', language: 'de', basis: 'bfsg' })
    expect(wrapper.find('[data-testid="statement-status"]').exists()).toBe(false)
    expect(wrapper.find('#statement-serviceDescription').exists()).toBe(true)
    expect(wrapper.find('#statement-legislation').exists()).toBe(false)
    expect(wrapper.text()).toContain('Market surveillance authority')
    expect(await axeViolations()).toEqual([])

    await router.push(`${base}/statements`)
    await flushPromises()
    await wrapper.find('#statement-template-2').setValue(true)
    await wrapper.find('[data-testid="statement-create"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#statement-siteName').exists()).toBe(true)
    expect(wrapper.find('#statement-standard').exists()).toBe(false)
    expect(wrapper.find('#statement-enforcementBody').exists()).toBe(false)
    expect(wrapper.find('#statement-northernIreland').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])

    // Both are listed on the audit's statements page.
    await router.push(`${base}/statements`)
    await flushPromises()
    const list = wrapper.find('[data-testid="statement-list"]').text()
    expect(list).toContain('Germany: service provider (BFSG)')
    expect(list).toContain('United Kingdom')
  })

  it('is deleted after asking', async () => {
    const api = fakeApi({ audits: { [project.id]: [locked()] } })
    const { wrapper, router } = await mountApp(`${base}/statements`, api)
    await wrapper.find('[data-testid="statement-create"]').trigger('submit')
    await flushPromises()
    await wrapper.find('[data-testid="statement-delete"]').trigger('click')
    await flushPromises()
    const dialog = document.querySelector('[data-testid="statement-delete-dialog"]')
    expect(dialog?.textContent).toContain('This cannot be undone.')
    ;(document.querySelector('[data-testid="statement-delete-confirm"]') as HTMLButtonElement).click()
    await flushPromises()
    expect(api.calls.some((c) => c.method === 'DELETE' && c.path.includes('/statements/'))).toBe(true)
    expect(router.currentRoute.value.name).toBe('audit-statements')
    expect(wrapper.find('[data-testid="statement-list"]').text()).toContain('No statement has been drafted')
  })
})
