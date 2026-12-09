import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { configuredSaml, configuredSingleSignOn, fakeApi, mountApp } from '@/test/app'
import { axeViolations } from '@/test/axe'

describe('sign-in with a SAML identity provider', () => {
  it('offers the SAML identity provider on its own, and keeps where the user wanted to go', async () => {
    const api = fakeApi({ user: null, saml: configuredSaml() })
    const { wrapper } = await mountApp('/login?redirect=%2Fprojects', api)

    const button = wrapper.find('[data-testid="saml-sign-in"]')
    expect(button.text()).toBe('Sign in with your organisation account')
    expect(button.attributes('href')).toBe('/api/auth/saml/start?redirect=%2Fprojects')
    expect(wrapper.find('[data-testid="sso-sign-in"]').exists()).toBe(false)
    expect(wrapper.find('#login-email').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])
  })

  it('names the SAML button when OpenID Connect is offered too, and hides passwords when they are off', async () => {
    const api = fakeApi({ user: null, sso: configuredSingleSignOn(), saml: configuredSaml({ localSignInDisabled: true }) })
    const { wrapper } = await mountApp('/login', api)

    expect(wrapper.find('[data-testid="sso-sign-in"]').text()).toBe('Sign in with your organisation account')
    expect(wrapper.find('[data-testid="saml-sign-in"]').text()).toBe('Sign in with your organisation account (SAML)')
    expect(wrapper.find('[data-testid="saml-sign-in"]').attributes('href')).toBe('/api/auth/saml/start')
    expect(wrapper.find('#login-email').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('[data-testid="saml-sign-in"]').text()).toBe('Kurum hesabıyla giriş yap (SAML)')
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('[data-testid="saml-sign-in"]').text()).toBe('Mit dem Organisationskonto anmelden (SAML)')
    await setLocale('en')
  })

  it('lets an invited user accept through the SAML identity provider', async () => {
    const api = fakeApi({
      user: null,
      saml: configuredSaml({ localSignInDisabled: true }),
      invitations: { 'good-secret': { email: 'new@example.org', role: 'member' } },
    })
    const { wrapper } = await mountApp('/invite#good-secret', api)

    expect(wrapper.find('[data-testid="invite-saml"]').attributes('href')).toBe('/api/auth/saml/start')
    expect(wrapper.text()).not.toContain('Signing in is not possible right now')
    expect(await axeViolations()).toEqual([])
  })
})

describe('SAML settings', () => {
  it('shows what to enter at the identity provider and sets one up from its metadata address', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp('/settings/sso', api)

    expect(wrapper.find('#saml-heading').text()).toBe('SAML 2.0 identity provider')
    expect(wrapper.find('[data-testid="saml-state"]').text()).toBe('No SAML identity provider is set.')
    expect((wrapper.find('[data-testid="saml-sp-entity-id"]').element as HTMLInputElement).value).toBe('http://localhost:3000/api/auth/saml/metadata')
    expect((wrapper.find('[data-testid="saml-acs-url"]').element as HTMLInputElement).value).toBe('http://localhost:3000/api/auth/saml/acs')
    expect(wrapper.find('[data-testid="saml-sp-metadata"]').attributes('href')).toBe('http://localhost:3000/api/auth/saml/metadata')
    expect(await axeViolations()).toEqual([])

    // Without metadata the form names the field and focuses it.
    await wrapper.find('[data-testid="saml-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#saml-metadataUrl-error').text()).toBe('Enter the metadata address, or choose or paste the metadata file.')
    expect(document.activeElement?.id).toBe('saml-metadataUrl')

    await wrapper.find('#saml-metadataUrl').setValue('https://idp.example.org/saml/metadata')
    await wrapper.find('#saml-roleAttribute').setValue('groups')
    await wrapper.find('[data-testid="saml-add-mapping"]').trigger('click')
    await flushPromises()
    expect(document.activeElement?.id).toBe('saml-mapping-0-value')
    await wrapper.find('#saml-mapping-0-value').setValue('eqlio-admins')
    await wrapper.find('#saml-mapping-0-role').setValue('admin')
    await wrapper.find('#saml-enabled').setValue(true)
    await wrapper.find('[data-testid="saml-form"]').trigger('submit')
    await flushPromises()

    const saved = api.calls.find((call) => call.method === 'PUT' && call.path === '/api/settings/saml')
    expect(saved?.body).toEqual({
      enabled: true,
      metadataUrl: 'https://idp.example.org/saml/metadata',
      emailAttribute: 'email',
      nameAttribute: '',
      roleAttribute: 'groups',
      trustEmail: true,
      signUp: 'closed',
      allowedDomains: [],
      roleMappings: [{ value: 'eqlio-admins', role: 'admin' }],
      localSignInDisabled: false,
    })
    expect(wrapper.find('[data-testid="saml-state"]').text()).toBe('The sign-in page offers the SAML identity provider.')
    expect(wrapper.find('[data-testid="saml-provider"]').text()).toContain('https://idp.example.org/saml/sso')
    expect(wrapper.find('[data-testid="saml-provider"]').text()).toContain('CN=idp.example.org')
    expect(await axeViolations()).toEqual([])

    // Reading the metadata again says so in a live region.
    await wrapper.find('[data-testid="saml-refresh"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="saml-refresh-result"]').attributes('role')).toBe('status')
    expect(wrapper.find('[data-testid="saml-refresh-result"]').text()).toBe('The metadata was read again.')
  })

  it('uploads pasted metadata and refuses to turn passwords off before the owner signed in through SAML', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp('/settings/sso', api)

    await wrapper.find('#saml-source-1').setValue(true)
    await flushPromises()
    await wrapper.find('#saml-metadataXml').setValue('<md:EntityDescriptor><md:IDPSSODescriptor/></md:EntityDescriptor>')
    await wrapper.find('#saml-enabled').setValue(true)
    await wrapper.find('#saml-localSignInDisabled').setValue(true)
    expect(await axeViolations()).toEqual([])
    await wrapper.find('[data-testid="saml-form"]').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#saml-localSignInDisabled-error').text()).toContain('Sign in through the SAML identity provider once yourself')
    const call = api.calls.find((c) => c.method === 'PUT' && c.path === '/api/settings/saml')
    const body = call?.body as { metadataXml?: string; metadataUrl?: string }
    expect(body.metadataXml).toContain('IDPSSODescriptor')
    expect(body.metadataUrl).toBeUndefined()

    api.samlLinked = true
    await wrapper.find('[data-testid="saml-form"]').trigger('submit')
    await flushPromises()
    expect(api.saml?.localSignInDisabled).toBe(true)
    expect(api.saml?.metadataUrl).toBeNull()

    // Unusable metadata is named at the field.
    await wrapper.find('#saml-metadataXml').setValue('not metadata')
    await wrapper.find('[data-testid="saml-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#saml-metadataXml-error').text()).toContain('not usable SAML 2.0 identity provider metadata')
    expect(document.activeElement?.id).toBe('saml-metadataXml')
  })

  it('removes the identity provider', async () => {
    const api = fakeApi({ saml: configuredSaml() })
    const { wrapper } = await mountApp('/settings/sso', api)

    await wrapper.find('[data-testid="saml-remove"]').trigger('click')
    await flushPromises()
    expect(api.saml?.configured).toBe(false)
    expect(wrapper.find('[data-testid="saml-state"]').text()).toBe('No SAML identity provider is set.')
  })
})
