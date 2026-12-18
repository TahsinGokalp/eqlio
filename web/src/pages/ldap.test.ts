import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { configuredLdap, configuredSaml, fakeApi, mountApp } from '@/test/app'
import { axeViolations } from '@/test/axe'

describe('sign-in with a directory account', () => {
  it('signs in with a directory user name and password and goes where the user wanted', async () => {
    const api = fakeApi({ user: null, ldap: configuredLdap(), ldapUsers: { ada: 'ada-password' } })
    const { wrapper, router } = await mountApp('/login?redirect=%2Fprojects', api)

    // The directory's form comes first; the Eqlio password form is one switch away.
    expect(wrapper.find('[data-testid="ldap-form"]').exists()).toBe(true)
    expect(wrapper.find('#login-email').exists()).toBe(false)
    expect(wrapper.find('#login-userName').attributes('autocomplete')).toBe('username')
    expect(await axeViolations()).toEqual([])

    // Nothing is sent without a user name and password.
    await wrapper.find('[data-testid="ldap-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#login-userName-error').text()).toBe('Enter your user name.')
    expect(document.activeElement?.id).toBe('login-userName')
    await wrapper.find('#login-userName').setValue('ada')
    await wrapper.find('[data-testid="ldap-form"]').trigger('submit')
    await flushPromises()
    expect(document.activeElement?.id).toBe('login-directoryPassword')
    expect(api.calls.some((call) => call.path === '/api/auth/ldap/login')).toBe(false)

    await wrapper.find('#login-directoryPassword').setValue('wrong')
    await wrapper.find('[data-testid="ldap-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="ldap-error"]').text()).toBe('The user name or password is incorrect, or the account is temporarily locked.')
    expect((wrapper.find('#login-directoryPassword').element as HTMLInputElement).value).toBe('')

    await wrapper.find('#login-directoryPassword').setValue('ada-password')
    await wrapper.find('[data-testid="ldap-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.path === '/api/auth/ldap/login' && (call.body as { password?: string } | undefined)?.password === 'ada-password')?.body).toEqual({
      userName: 'ada',
      password: 'ada-password',
    })
    expect(router.currentRoute.value.fullPath).toBe('/projects')
  })

  it('switches between the directory and the Eqlio password form, and moves focus', async () => {
    const api = fakeApi({ user: null, ldap: configuredLdap() })
    const { wrapper } = await mountApp('/login', api)

    await wrapper.find('[data-testid="login-switch"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="ldap-form"]').exists()).toBe(false)
    expect(document.activeElement?.id).toBe('login-email')
    expect(wrapper.find('[data-testid="login-switch"]').text()).toBe('Sign in with a directory account instead')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="login-switch"]').trigger('click')
    await flushPromises()
    expect(document.activeElement?.id).toBe('login-userName')
  })

  it('explains refusals and an unreachable directory, in every language', async () => {
    const api = fakeApi({ user: null, ldap: configuredLdap({ localSignInDisabled: true }), ldapUsers: { stranger: 's', nomail: 'n', down: 'd' } })
    const { wrapper } = await mountApp('/login', api)
    expect(wrapper.find('[data-testid="login-switch"]').exists()).toBe(false)
    expect(wrapper.find('#login-email').exists()).toBe(false)

    async function signIn(userName: string, password: string) {
      await wrapper.find('#login-userName').setValue(userName)
      await wrapper.find('#login-directoryPassword').setValue(password)
      await wrapper.find('[data-testid="ldap-form"]').trigger('submit')
      await flushPromises()
      return wrapper.find('[data-testid="ldap-error"]').text()
    }

    expect(await signIn('stranger', 's')).toContain('There is no Eqlio account for your e-mail address')
    expect(await signIn('nomail', 'n')).toContain('Your directory entry has no e-mail address')
    expect(await signIn('down', 'd')).toContain('The directory could not be reached')
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('label[for="login-userName"]').text()).toContain('Kullanıcı adı')
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('label[for="login-userName"]').text()).toContain('Benutzername')
    await setLocale('en')
  })

  it('offers the directory next to SAML, and on the invitation page', async () => {
    const api = fakeApi({
      user: null,
      saml: configuredSaml(),
      ldap: configuredLdap({ localSignInDisabled: true }),
    })
    const { wrapper } = await mountApp('/login', api)
    expect(wrapper.find('[data-testid="saml-sign-in"]').exists()).toBe(true)
    expect(wrapper.text()).toContain('or with your directory account')
    expect(wrapper.find('[data-testid="ldap-form"]').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])
  })

  it('lets an invited user accept by signing in with the directory', async () => {
    const api = fakeApi({
      user: null,
      ldap: configuredLdap({ localSignInDisabled: true }),
      invitations: { 'good-secret': { email: 'new@example.org', role: 'member' } },
    })
    const { wrapper } = await mountApp('/invite#good-secret', api)
    expect(wrapper.find('[data-testid="invite-ldap"]').attributes('href')).toBe('/login')
    expect(wrapper.text()).toContain('an invitation to new@example.org is accepted')
    expect(wrapper.text()).not.toContain('Signing in is not possible right now')
    expect(await axeViolations()).toEqual([])
  })
})

describe('LDAP settings', () => {
  it('sets up a directory, warns about unencrypted connections and keeps the password off the page', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp('/settings/sso', api)

    expect(wrapper.find('#ldap-heading').text()).toBe('LDAP directory')
    expect(wrapper.find('[data-testid="ldap-state"]').text()).toBe('No directory is set.')
    expect(wrapper.find('[data-testid="ldap-tests"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    // Required fields are named and the first gets focus.
    await wrapper.find('[data-testid="ldap-settings-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#ldap-host-error').text()).toContain("Enter the server's host name")
    expect(wrapper.find('#ldap-bindPassword-error').text()).toBe("Enter the service account's password.")
    expect(document.activeElement?.id).toBe('ldap-host')

    // Choosing no encryption shows a warning and the usual port follows the choice.
    await wrapper.find('#ldap-security-2').setValue(true)
    await flushPromises()
    expect(wrapper.find('[data-testid="ldap-unencrypted"]').text()).toContain('cross the network readable')
    expect((wrapper.find('#ldap-port').element as HTMLInputElement).value).toBe('389')
    await wrapper.find('#ldap-security').setValue(true)
    await flushPromises()
    expect(wrapper.find('[data-testid="ldap-unencrypted"]').exists()).toBe(false)
    expect((wrapper.find('#ldap-port').element as HTMLInputElement).value).toBe('636')

    await wrapper.find('#ldap-verifyCertificate').setValue(false)
    await flushPromises()
    expect(wrapper.find('[data-testid="ldap-no-verify"]').exists()).toBe(true)
    await wrapper.find('#ldap-verifyCertificate').setValue(true)

    await wrapper.find('#ldap-host').setValue('dc1.example.org')
    await wrapper.find('#ldap-bindDn').setValue('cn=eqlio,ou=services,dc=example,dc=org')
    await wrapper.find('#ldap-bindPassword').setValue('service-secret')
    await wrapper.find('#ldap-searchBase').setValue('ou=people,dc=example,dc=org')

    // A mapping needs groups to be read.
    await wrapper.find('[data-testid="ldap-add-mapping"]').trigger('click')
    await flushPromises()
    expect(document.activeElement?.id).toBe('ldap-mapping-0-value')
    await wrapper.find('#ldap-mapping-0-value').setValue('eqlio-admins')
    await wrapper.find('#ldap-mapping-0-role').setValue('admin')
    await wrapper.find('[data-testid="ldap-settings-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#ldap-groupSource-error').text()).toBe('Choose where groups are read from before mapping them to roles.')

    await wrapper.find('#ldap-groupSource-1').setValue(true)
    await wrapper.find('#ldap-enabled').setValue(true)
    expect(await axeViolations()).toEqual([])
    await wrapper.find('[data-testid="ldap-settings-form"]').trigger('submit')
    await flushPromises()

    const saved = api.calls.find((call) => call.method === 'PUT' && call.path === '/api/settings/ldap')
    expect(saved?.body).toEqual({
      enabled: true,
      host: 'dc1.example.org',
      port: 636,
      security: 'ldaps',
      verifyCertificate: true,
      trustedCertificate: '',
      bindDn: 'cn=eqlio,ou=services,dc=example,dc=org',
      bindPassword: 'service-secret',
      searchBase: 'ou=people,dc=example,dc=org',
      userFilter: '(&(objectClass=inetOrgPerson)(uid={username}))',
      emailAttribute: 'mail',
      nameAttribute: 'cn',
      trustEmail: true,
      groupSource: 'attribute',
      groupAttribute: 'memberOf',
      groupSearchBase: '',
      groupFilter: '(&(objectClass=groupOfNames)(member={dn}))',
      signUp: 'closed',
      allowedDomains: [],
      roleMappings: [{ value: 'eqlio-admins', role: 'admin' }],
      localSignInDisabled: false,
    })
    expect((wrapper.find('#ldap-bindPassword').element as HTMLInputElement).value).toBe('')
    expect(wrapper.find('#ldap-bindPassword-hint').text()).toBe('A password is stored. Leave empty to keep it.')
    expect(wrapper.find('[data-testid="ldap-state"]').text()).toBe('The sign-in page offers signing in with a directory account.')

    // Saving again without a password keeps it.
    await wrapper.find('[data-testid="ldap-settings-form"]').trigger('submit')
    await flushPromises()
    const again = api.calls.filter((call) => call.method === 'PUT' && call.path === '/api/settings/ldap').at(-1)
    expect((again?.body as Record<string, unknown>).bindPassword).toBeUndefined()
  })

  it('tests the connection and a user and shows what they would get', async () => {
    const api = fakeApi({ ldap: configuredLdap(), ldapUsers: { ada: 'ada-password' } })
    const { wrapper } = await mountApp('/settings/sso', api)

    await wrapper.find('[data-testid="ldap-test-connection"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="ldap-connection-result"]').attributes('role')).toBe('status')
    expect(wrapper.find('[data-testid="ldap-connection-result"]').text()).toContain('Connected')

    await wrapper.find('[data-testid="ldap-test-user-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#ldap-test-userName-error').text()).toBe('Enter a user name.')

    await wrapper.find('#ldap-test-userName').setValue('ada')
    await wrapper.find('#ldap-test-password').setValue('nope')
    await wrapper.find('[data-testid="ldap-test-user-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="ldap-user-result"]').text()).toBe('The user was found, but the password is wrong.')
    expect((wrapper.find('#ldap-test-password').element as HTMLInputElement).value).toBe('')

    await wrapper.find('#ldap-test-password').setValue('ada-password')
    await wrapper.find('[data-testid="ldap-test-user-form"]').trigger('submit')
    await flushPromises()
    const result = wrapper.find('[data-testid="ldap-user-result"]').text()
    expect(result).toContain('The user was found and the password is correct.')
    expect(result).toContain('uid=ada,ou=people,dc=example,dc=org')
    expect(result).toContain('eqlio-admins')
    expect(result).toContain('Administrator')
    expect(result).toContain('Web')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#ldap-test-userName').setValue('nobody')
    await wrapper.find('[data-testid="ldap-test-user-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="ldap-user-result"]').text()).toContain('No single user matches the filter')
  })

  it('refuses to turn passwords off before the owner signed in with the directory, and removes it', async () => {
    const api = fakeApi({ ldap: configuredLdap() })
    const { wrapper } = await mountApp('/settings/sso', api)

    await wrapper.find('#ldap-localSignInDisabled').setValue(true)
    await wrapper.find('[data-testid="ldap-settings-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#ldap-localSignInDisabled-error').text()).toContain('Sign in with your directory account once yourself')
    expect(document.activeElement?.id).toBe('ldap-localSignInDisabled')

    api.ldapLinked = true
    await wrapper.find('[data-testid="ldap-settings-form"]').trigger('submit')
    await flushPromises()
    expect(api.ldap?.localSignInDisabled).toBe(true)

    await wrapper.find('[data-testid="ldap-remove"]').trigger('click')
    await flushPromises()
    expect(api.ldap?.configured).toBe(false)
    expect(wrapper.find('[data-testid="ldap-state"]').text()).toBe('No directory is set.')
  })
})
