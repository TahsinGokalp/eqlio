import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'

// The project page is large and every test runs axe on it, which takes more than the default 5 s under load.
const timeout = 30_000

const authPath = `/api/projects/${project.id}/authentication`

describe('signing in to the site', () => {
  it('saves basic authentication, a header and a cookie without ever showing their values again', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const section = wrapper.find('[data-testid="auth-section"]')
    expect(section.find('h2').text()).toBe('Signing in to the site')
    expect(section.find('[data-testid="auth-status"]').text()).toContain('the site is scanned signed out')
    expect(await axeViolations()).toEqual([])

    // Nothing entered: the form says what is missing.
    await section.find('form').trigger('submit')
    await flushPromises()
    expect(section.text()).toContain('Enter basic authentication, a header or a cookie.')
    expect(api.calls.some((call) => call.method === 'PUT' && call.path === authPath)).toBe(false)

    await section.find('#auth-basic').setValue(true)
    await section.find('#auth-user-name').setValue('scanner')
    await section.find('#auth-password').setValue('basic secret 1')
    await section.find('[data-testid="auth-headers-add"]').trigger('click')
    await flushPromises()
    const headerName = section.find('[data-testid="auth-headers"] input[id$="-name"]')
    expect(document.activeElement).toBe(headerName.element)
    await headerName.setValue('Authorization')
    await section.find('[data-testid="auth-cookies-add"]').trigger('click')
    await section.find('[data-testid="auth-cookies"] input[id$="-name"]').setValue('session')
    await section.find('[data-testid="auth-cookies"] input[id$="-value"]').setValue('cookie-secret-2')

    // A new header needs its value.
    await section.find('form').trigger('submit')
    await flushPromises()
    const headerValue = section.find('[data-testid="auth-headers"] input[id$="-value"]')
    expect(section.find(`#${headerValue.attributes('id')}-error`).text()).toBe('Enter the header’s value.')
    expect(document.activeElement).toBe(headerValue.element)
    expect(await axeViolations()).toEqual([])

    await headerValue.setValue('Bearer header-secret-3')
    await section.find('#auth-sign-in-pattern').setValue('/login*')
    await section.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls.find((call) => call.method === 'PUT' && call.path === authPath)?.body).toEqual({
      basic: { userName: 'scanner', password: 'basic secret 1' },
      headers: [{ name: 'Authorization', value: 'Bearer header-secret-3' }],
      cookies: [{ name: 'session', value: 'cookie-secret-2' }],
      signInPattern: '/login*',
    })

    // Saved: the names stay, the values are gone from the page.
    const status = section.find('[data-testid="auth-status"]').text()
    expect(status).toContain('Sign-in details are set for https://example.com.')
    expect(status).toContain('basic authentication; headers: Authorization; cookies: session')
    for (const secret of ['basic secret 1', 'cookie-secret-2', 'header-secret-3']) {
      expect(wrapper.html()).not.toContain(secret)
    }
    expect((section.find('#auth-user-name').element as HTMLInputElement).value).toBe('')
    expect(section.find('#auth-user-name-hint').text()).toBe('Stored. Leave both fields empty to keep them.')
    expect(section.find('[data-testid="auth-headers"]').text()).toContain('Stored. Leave it empty to keep it.')

    // Saving again without values keeps them.
    api.calls.length = 0
    await section.find('form').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'PUT' && call.path === authPath)?.body).toEqual({
      basic: {},
      headers: [{ name: 'Authorization', value: null }],
      cookies: [{ name: 'session', value: null }],
      signInPattern: '/login*',
    })
    expect(api.siteAuth[project.id]?.headers).toEqual([{ name: 'Authorization', value: 'Bearer header-secret-3' }])
    expect(await axeViolations()).toEqual([])
  }, timeout)

  it('suggests exclude patterns for sign-out links and adds them to the project', async () => {
    const api = fakeApi({
      siteAuth: {
        [project.id]: { origin: 'https://example.com', basic: null, headers: [], cookies: [{ name: 'session', value: 'v' }], signInPattern: null },
      },
    })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const suggestion = wrapper.find('[data-testid="auth-suggestion"]')
    expect(suggestion.text()).toContain('/*logout*')

    await suggestion.find('[data-testid="auth-add-excludes"]').trigger('click')
    await flushPromises()
    const update = api.calls.find((call) => call.method === 'PUT' && call.path === `/api/projects/${project.id}`)
    expect((update?.body as { settings: { excludePatterns: string[] } }).settings.excludePatterns).toEqual(
      expect.arrayContaining(['/*logout*', '/*sign-out*', '/*abmelden*']),
    )
    expect(wrapper.find('[data-testid="auth-suggestion"]').exists()).toBe(false)
  }, timeout)

  it('names the field the server refuses, and removes the details after asking', async () => {
    const api = fakeApi({
      siteAuth: {
        [project.id]: { origin: 'https://example.com', basic: null, headers: [], cookies: [{ name: 'session', value: 'v' }], signInPattern: null },
      },
    })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const section = wrapper.find('[data-testid="auth-section"]')

    await section.find('[data-testid="auth-headers-add"]').trigger('click')
    const name = section.find('[data-testid="auth-headers"] input[id$="-name"]')
    await name.setValue('Host')
    await section.find('[data-testid="auth-headers"] input[id$="-value"]').setValue('example.org')
    await section.find('form').trigger('submit')
    await flushPromises()
    expect(section.find(`#${name.attributes('id')}-error`).text()).toContain('Host, Cookie, User-Agent')
    expect(document.activeElement).toBe(name.element)

    await section.find('[data-testid="auth-remove"]').trigger('click')
    await flushPromises()
    const confirm = document.querySelector<HTMLButtonElement>('[data-testid="auth-remove-confirm"]')
    expect(document.querySelector('[role="alertdialog"]')?.textContent).toContain('Remove the sign-in details?')
    confirm?.click()
    await flushPromises()
    expect(api.calls.some((call) => call.method === 'DELETE' && call.path === authPath)).toBe(true)
    expect(api.siteAuth[project.id]).toBeUndefined()
    expect(section.find('[data-testid="auth-status"]').text()).toContain('the site is scanned signed out')
  }, timeout)

  it('warns when the details cannot be read or belong to another site, in every language', async () => {
    const api = fakeApi({
      siteAuth: {
        [project.id]: { origin: 'https://old.example.org', basic: { userName: 'u', password: 'p' }, headers: [], cookies: [], signInPattern: null },
      },
    })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const moved = wrapper.find('[data-testid="auth-moved"]')
    expect(moved.text()).toContain('entered for https://old.example.org')
    // Nothing can be kept for the new site, so the stored pair is not offered.
    expect(wrapper.find('#auth-user-name-hint').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('#auth-heading').text()).toBe('Siteye giriş')
    expect(wrapper.find('[data-testid="auth-moved"]').text()).toContain('yeniden girin')
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('#auth-heading').text()).toBe('Anmeldung auf der Website')
    expect(wrapper.find('[data-testid="auth-moved"]').text()).toContain('erneut ein')
    await setLocale('en')
  }, timeout)
})
