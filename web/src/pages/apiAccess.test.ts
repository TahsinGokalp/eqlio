import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { apiToken, fakeApi, mountApp } from '@/test/app'

describe('API access', () => {
  it('lists tokens without their secrets and the API reference', async () => {
    const { wrapper } = await mountApp('/settings/api')

    expect(wrapper.find('h1').text()).toBe('API access')
    const row = wrapper.find(`[data-token="${apiToken.id}"]`)
    expect(row.text()).toContain('CI pipeline')
    expect(row.text()).toContain('eqlio_AbCd…')
    expect(wrapper.text()).toContain('Queue a scan')
    expect(wrapper.find('[data-testid="openapi-link"]').attributes('href')).toBe('/openapi/v1.json')
    expect(wrapper.find('[data-testid="curl-example"]').text()).toContain('Authorization: Bearer <token>')
    expect(await axeViolations()).toEqual([])
  })

  it('shows a new token once and moves focus to it', async () => {
    const { wrapper, api } = await mountApp('/settings/api')

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#token-name-error').text()).toBe('Enter a name.')
    expect(document.activeElement?.id).toBe('token-name')
    expect(api.calls.some((call) => call.method === 'POST')).toBe(false)

    await wrapper.find('#token-name').setValue('  Nightly  ')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'POST', path: '/api/tokens', body: { name: 'Nightly' } })
    const secret = wrapper.find('#token-secret').element as HTMLInputElement
    expect(secret.value).toMatch(/^eqlio_/)
    expect(secret.readOnly).toBe(true)
    expect(document.activeElement?.id).toBe('token-secret')
    expect(wrapper.find('[data-testid="created-token"]').text()).toContain('You will not be able to see it again.')
    expect(wrapper.find('[data-testid="curl-example"]').text()).toContain(`Bearer ${secret.value}`)
    expect(wrapper.findAll('tbody tr').some((tr) => tr.text().includes('Nightly'))).toBe(true)
    expect(await axeViolations()).toEqual([])
  })

  it('revokes a token after confirmation', async () => {
    const { wrapper, api } = await mountApp('/settings/api')

    await wrapper.find(`[data-token="${apiToken.id}"] [data-testid="revoke-token"]`).trigger('click')
    await flushPromises()
    expect(document.body.textContent).toContain('Revoke "CI pipeline"?')
    document.querySelector<HTMLButtonElement>('[data-testid="revoke-confirm"]')!.click()
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'DELETE', path: `/api/tokens/${apiToken.id}`, body: undefined })
    const row = wrapper.find(`[data-token="${apiToken.id}"]`)
    expect(row.text()).toContain('Revoked')
    expect(row.find('[data-testid="revoke-token"]').exists()).toBe(false)
  })

  it('says when there are no tokens, in Turkish too', async () => {
    const { wrapper } = await mountApp('/settings/api', fakeApi({ apiTokens: [] }))
    setLocale('tr')
    await flushPromises()

    expect(wrapper.find('h1').text()).toBe('API erişimi')
    expect(wrapper.text()).toContain('Henüz jeton yok.')
  })
})
