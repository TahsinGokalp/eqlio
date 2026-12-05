import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { configuredSingleSignOn, fakeApi, mountApp, user } from '@/test/app'
import { axeViolations } from '@/test/axe'

describe('sign-in with the organisation account', () => {
  it('offers the identity provider next to the password, and keeps where the user wanted to go', async () => {
    const api = fakeApi({ user: null, sso: configuredSingleSignOn() })
    const { wrapper } = await mountApp('/login?redirect=%2Fprojects%3Fq%3D1', api)

    const button = wrapper.find('[data-testid="sso-sign-in"]')
    expect(button.text()).toBe('Sign in with your organisation account')
    expect(button.attributes('href')).toBe('/api/auth/sso/start?redirect=%2Fprojects%3Fq%3D1')
    expect(wrapper.find('#login-email').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])
  })

  it('shows only the identity provider while password sign-in is off', async () => {
    const api = fakeApi({ user: null, sso: configuredSingleSignOn({ localSignInDisabled: true }) })
    const { wrapper } = await mountApp('/login', api)

    expect(wrapper.find('[data-testid="sso-sign-in"]').attributes('href')).toBe('/api/auth/sso/start')
    expect(wrapper.find('#login-email').exists()).toBe(false)
    expect(wrapper.find('#login-password').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('explains why the provider could not sign the user in, in every language', async () => {
    const api = fakeApi({ user: null, sso: configuredSingleSignOn() })
    const { wrapper } = await mountApp('/login?ssoError=emailNotVerified', api)

    const alert = wrapper.find('[data-testid="sso-error"]')
    expect(alert.attributes('role')).toBe('alert')
    expect(alert.text()).toContain('has not verified your e-mail address')
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('[data-testid="sso-error"]').text()).toContain('e-posta adresinizi doğrulamamış')
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('[data-testid="sso-error"]').text()).toContain('nicht bestätigt')
    await setLocale('en')

    // An unknown code still says something useful.
    const other = await mountApp('/login?ssoError=somethingElse', fakeApi({ user: null }))
    expect(other.wrapper.find('[data-testid="sso-error"]').text()).toBe('Signing in with the organisation account did not work. Try again.')
  })

  it('hides the password form when sign-in with a password was turned off meanwhile', async () => {
    const api = fakeApi({ user: null })
    const { wrapper } = await mountApp('/login', api)
    api.sso = configuredSingleSignOn({ localSignInDisabled: true })

    await wrapper.find('#login-email').setValue(user.email)
    await wrapper.find('#login-password').setValue(api.password)
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#login-email').exists()).toBe(false)
    expect(wrapper.find('[data-testid="form-error"]').text()).toBe('Signing in with a password is turned off. Sign in with your organisation account.')
    expect(wrapper.find('[data-testid="sso-sign-in"]').exists()).toBe(true)
  })

  it('lets an invited user accept with the organisation account when passwords are off', async () => {
    const api = fakeApi({
      user: null,
      sso: configuredSingleSignOn({ localSignInDisabled: true }),
      invitations: { 'good-secret': { email: 'new@example.org', role: 'member' } },
    })
    const { wrapper } = await mountApp('/invite#good-secret', api)

    expect(wrapper.find('[data-testid="invite-intro"]').text()).toBe(
      'You have been invited to Eqlio as Member. Sign in with your organisation account for new@example.org.',
    )
    expect(wrapper.find('[data-testid="invite-sso"]').attributes('href')).toBe('/api/auth/sso/start')
    expect(wrapper.find('#invite-password').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('offers no password change to an account made through the provider', async () => {
    const { wrapper } = await mountApp('/projects', fakeApi({ user: { ...user, hasPassword: false } }))
    await wrapper.find('[data-testid="user-menu"]').trigger('click')
    await flushPromises()
    expect(wrapper.text()).toContain('Sign out')
    expect(wrapper.text()).not.toContain('Change password')
  })
})

describe('single sign-on settings', () => {
  it('sets up a provider with role mapping without ever showing the client secret', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp('/settings/sso', api)

    expect(wrapper.find('h1').text()).toBe('Single sign-on')
    expect(wrapper.find('[data-testid="sso-state"]').text()).toContain('No identity provider is set')
    expect((wrapper.find('[data-testid="sso-redirect-uri"]').element as HTMLInputElement).value).toBe(
      'http://localhost:3000/api/auth/sso/callback',
    )
    expect(await axeViolations()).toEqual([])

    // Missing fields are named, and focus goes to the first.
    await wrapper.find('[data-testid="sso-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#sso-discoveryUrl-error').text()).toContain('issuer or discovery address')
    expect(wrapper.find('#sso-clientId-error').text()).toBe('Enter the client ID the provider gave Eqlio.')
    expect(document.activeElement?.id).toBe('sso-discoveryUrl')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#sso-discoveryUrl').setValue('https://login.example.org/realms/staff')
    await wrapper.find('#sso-clientId').setValue('eqlio')
    await wrapper.find('#sso-clientSecret').setValue('client secret 123')
    await wrapper.find('#sso-signUp-2').setValue(true)
    await wrapper.find('#sso-allowedDomains').setValue('example.org\nstaff.example.org')
    await wrapper.find('#sso-roleClaim').setValue('groups')
    await wrapper.find('[data-testid="sso-add-mapping"]').trigger('click')
    await flushPromises()
    expect(document.activeElement?.id).toBe('sso-mapping-0-value')
    await wrapper.find('#sso-mapping-0-value').setValue('eqlio-admins')
    await wrapper.find('#sso-mapping-0-role').setValue('admin')
    await wrapper.find('#sso-enabled').setValue(true)
    expect(await axeViolations()).toEqual([])
    await wrapper.find('[data-testid="sso-form"]').trigger('submit')
    await flushPromises()

    const saved = api.calls.find((call) => call.method === 'PUT' && call.path === '/api/settings/sso')
    expect(saved?.body).toEqual({
      enabled: true,
      discoveryUrl: 'https://login.example.org/realms/staff',
      clientId: 'eqlio',
      clientSecret: 'client secret 123',
      scopes: 'openid profile email',
      signUp: 'allowedDomains',
      allowedDomains: ['example.org', 'staff.example.org'],
      roleClaim: 'groups',
      roleMappings: [{ value: 'eqlio-admins', role: 'admin' }],
      localSignInDisabled: false,
    })
    expect((wrapper.find('#sso-clientSecret').element as HTMLInputElement).value).toBe('')
    expect(wrapper.find('#sso-clientSecret-hint').text()).toContain('A client secret is stored')
    expect(wrapper.html()).not.toContain('client secret 123')
    expect(wrapper.find('[data-testid="sso-state"]').text()).toContain('The sign-in page offers the identity provider')

    // The provider's document can be checked.
    await wrapper.find('[data-testid="sso-test"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="sso-test-result"]').text()).toBe('The provider answered. Issuer: https://login.example.org/realms/staff')
  })

  it('does not turn password sign-in off before the owner has signed in through the provider', async () => {
    const api = fakeApi({ sso: configuredSingleSignOn() })
    const { wrapper } = await mountApp('/settings/sso', api)

    await wrapper.find('#sso-localSignInDisabled').setValue(true)
    await wrapper.find('[data-testid="sso-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#sso-localSignInDisabled-error').text()).toContain('Sign in through the provider once yourself')
    expect(document.activeElement?.id).toBe('sso-localSignInDisabled')
    expect(api.sso?.localSignInDisabled).toBe(false)
    expect(await axeViolations()).toEqual([])

    api.ssoLinked = true
    await wrapper.find('[data-testid="sso-form"]').trigger('submit')
    await flushPromises()
    expect(api.sso?.localSignInDisabled).toBe(true)
    // The stored secret was kept: none was entered.
    expect(api.calls.filter((call) => call.method === 'PUT').at(-1)?.body).not.toHaveProperty('clientSecret')
  })

  it('removes a mapping and moves focus to the one before', async () => {
    const api = fakeApi({ sso: configuredSingleSignOn() })
    const { wrapper } = await mountApp('/settings/sso', api)

    expect(wrapper.findAll('[data-testid="sso-mappings"] li')).toHaveLength(2)
    const remove = wrapper.findAll('[data-testid="sso-mappings"] button')[1]!
    expect(remove.text()).toBe('Remove mapping 2')
    await remove.trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="sso-mappings"] li')).toHaveLength(1)
    expect(document.activeElement?.id).toBe('sso-mapping-0-value')
  })

  it('is for owners only', async () => {
    const { wrapper, router } = await mountApp('/settings/sso', fakeApi({ user: { ...user, role: 'admin' } }))
    expect(router.currentRoute.value.name).toBe('forbidden')
    expect(wrapper.text()).not.toContain('Single sign-on')
  })
})
