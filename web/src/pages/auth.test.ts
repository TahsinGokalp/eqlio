import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { fakeApi, mountApp, user } from '@/test/app'

describe('sign-in', () => {
  it('reports empty fields and moves focus to the first one', async () => {
    const { wrapper } = await mountApp('/login', fakeApi({ user: null }))

    await wrapper.find('form').trigger('submit')
    await flushPromises()

    const email = wrapper.find('#login-email')
    expect(email.attributes('aria-invalid')).toBe('true')
    expect(email.attributes('aria-describedby')).toContain('login-email-error')
    expect(wrapper.find('#login-email-error').text()).toBe('Enter a valid e-mail address.')
    expect(wrapper.find('#login-password-error').text()).toBe('Enter your password.')
    expect(document.activeElement).toBe(email.element)
  })

  it('shows one general message for a wrong password', async () => {
    const { wrapper, router } = await mountApp('/login', fakeApi({ user: null }))

    await wrapper.find('#login-email').setValue(user.email)
    await wrapper.find('#login-password').setValue('wrong password!')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('[data-testid="form-error"]').attributes('role')).toBe('alert')
    expect(wrapper.find('[data-testid="form-error"]').text()).toContain('e-mail address or password is wrong')
    expect(router.currentRoute.value.name).toBe('login')
  })

  it('signs in and continues to the page that was asked for', async () => {
    const api = fakeApi({ user: null })
    const { wrapper, router } = await mountApp('/scans/0193b0e0-0000-7000-8000-0000000000a1', api)
    expect(router.currentRoute.value.name).toBe('login')

    await wrapper.find('#login-email').setValue(user.email)
    await wrapper.find('#login-password').setValue(api.password)
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('scan')
    expect(document.title).toBe('Example Domain – Scan results – Eqlio')
    expect(document.activeElement?.hasAttribute('data-page-heading')).toBe(true)
  })
})

describe('first-run setup', () => {
  it('asks for at least 12 characters and a matching repeat', async () => {
    const { wrapper } = await mountApp('/setup', fakeApi({ user: null, setupRequired: true }))

    await wrapper.find('#setup-email').setValue('owner@example.com')
    await wrapper.find('#setup-password').setValue('short')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#setup-password-error').text()).toBe('Use at least 12 characters.')
    expect(document.activeElement?.id).toBe('setup-password')

    await wrapper.find('#setup-password').setValue('a long enough password')
    await wrapper.find('#setup-confirmation').setValue('something else entirely')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#setup-confirmation-error').text()).toBe('The passwords do not match.')
  })

  it('creates the first account and opens the projects page', async () => {
    const api = fakeApi({ user: null, setupRequired: true })
    const { wrapper, router } = await mountApp('/setup', api)

    await wrapper.find('#setup-email').setValue('owner@example.com')
    await wrapper.find('#setup-password').setValue('a long enough password')
    await wrapper.find('#setup-confirmation').setValue('a long enough password')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({
      method: 'POST',
      path: '/api/setup',
      body: { email: 'owner@example.com', password: 'a long enough password' },
    })
    expect(router.currentRoute.value.name).toBe('projects')
  })
})
