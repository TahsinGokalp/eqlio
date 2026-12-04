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
    expect(row.find('[data-testid="token-scope-cell"]').text()).toBe('Read and write')
    expect(row.find('[data-testid="token-expires-cell"]').text()).toContain('2027')
    // Narrow screens hide the expiry column, so the first column repeats it.
    expect(row.find('[data-testid="token-expires-inline"]').text()).toMatch(/^Expires .*2027/)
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

    expect(api.calls).toContainEqual({ method: 'POST', path: '/api/tokens', body: { name: 'Nightly', scope: 'readWrite', expiresInDays: 90 } })
    const secret = wrapper.find('#token-secret').element as HTMLInputElement
    expect(secret.value).toMatch(/^eqlio_/)
    expect(secret.readOnly).toBe(true)
    expect(document.activeElement?.id).toBe('token-secret')
    expect(wrapper.find('[data-testid="created-token"]').text()).toContain('You will not be able to see it again.')
    expect(wrapper.find('[data-testid="curl-example"]').text()).toContain(`Bearer ${secret.value}`)
    expect(wrapper.findAll('tbody tr').some((tr) => tr.text().includes('Nightly'))).toBe(true)
    expect(await axeViolations()).toEqual([])
  })

  it('creates a read-only token that never expires and shows a read-only example', async () => {
    const { wrapper, api } = await mountApp('/settings/api')

    expect(wrapper.find('#token-scope').attributes('aria-describedby')).toBe('token-scope-hint')
    expect(wrapper.find('label[for="token-lifetime"]').text()).toBe('Expires after')
    await wrapper.find('#token-name').setValue('Dashboard')
    await wrapper.find('#token-scope').setValue('read')
    await wrapper.find('#token-lifetime').setValue('never')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'POST', path: '/api/tokens', body: { name: 'Dashboard', scope: 'read', expiresInDays: null } })
    const example = wrapper.find('[data-testid="curl-example"]').text()
    expect(example).not.toContain('-X POST')
    expect(example).toContain('/api/scans/<scan-id>')
    expect(wrapper.find('[data-testid="read-only-example"]').exists()).toBe(true)
    const row = wrapper.findAll('tbody tr').find((tr) => tr.text().includes('Dashboard'))!
    expect(row.find('[data-testid="token-scope-cell"]').text()).toBe('Read only')
    expect(row.find('[data-testid="token-expires-cell"]').text()).toBe('Never')
    expect(row.find('[data-testid="token-expires-inline"]').text()).toBe('Never expires')
    expect(await axeViolations()).toEqual([])
  })

  it('marks an expired token and offers no revoke button for it', async () => {
    const expired = { ...apiToken, expiresAt: '2026-01-01T00:00:00Z' }
    const { wrapper } = await mountApp('/settings/api', fakeApi({ apiTokens: [expired] }))

    const row = wrapper.find(`[data-token="${apiToken.id}"]`)
    expect(row.find('[data-testid="token-expired"]').text()).toContain('Expired')
    expect(row.find('[data-testid="revoke-token"]').exists()).toBe(false)
    expect(row.find('[data-testid="token-expires-inline"]').exists()).toBe(false)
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
    expect(wrapper.find('label[for="token-scope"]').text()).toBe('Erişim')
    expect(wrapper.find('#token-lifetime option[value="never"]').text()).toBe('Süresiz')
  })
})
