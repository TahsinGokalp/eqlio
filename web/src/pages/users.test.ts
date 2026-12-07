import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import type { UserRole, UserSummary } from '@/api'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, project, user } from '@/test/app'

function member(email: string, role: UserRole, overrides: Partial<UserSummary> = {}): UserSummary {
  return {
    id: `0193b0e0-0000-7000-8000-${email.length.toString().padStart(12, '0')}`,
    email,
    role,
    status: 'active',
    createdAt: '2026-12-01T10:00:00Z',
    disabledAt: null,
    invitationExpiresAt: null,
    isYou: false,
    ...overrides,
  }
}

const owner: UserSummary = { ...member(user.email, 'owner'), id: user.id, isYou: true }

function asRole(role: UserRole) {
  return fakeApi({ user: { ...user, role }, users: [owner, member('viewer@example.com', 'viewer')] })
}

function menu(wrapper: Awaited<ReturnType<typeof mountApp>>['wrapper']): string[] {
  return wrapper.findAll('nav[aria-label="Main"] a').map((link) => link.text())
}

describe('Roles in the interface', () => {
  it('shows a viewer neither settings nor actions that change something', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, asRole('viewer'))

    expect(menu(wrapper)).toEqual(['Projects', 'Scans', 'Colour contrast', 'Guides', 'API access'])
    expect(wrapper.find('[data-testid="scan-site"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="delete-project"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="flow-add"]').exists()).toBe(false)
    expect(wrapper.text()).not.toContain('Edit')
    expect(await axeViolations()).toEqual([])
  })

  it('lets a member scan but keeps project settings for administrators', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, asRole('member'))

    expect(menu(wrapper)).toEqual(['Projects', 'Scans', 'Colour contrast', 'Guides', 'API access'])
    expect(wrapper.find('[data-testid="scan-site"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="delete-project"]').exists()).toBe(false)
  })

  it('shows administrators the settings and the users page', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, asRole('admin'))

    expect(menu(wrapper)).toEqual(['Projects', 'Scans', 'Colour contrast', 'Guides', 'AI assistance', 'API access', 'E-mail', 'Appearance', 'Storage', 'Users', 'Teams', 'Audit log'])
    expect(wrapper.find('[data-testid="delete-project"]').exists()).toBe(true)
  })

  it('tells a role that a page is not for it', async () => {
    const { wrapper, router } = await mountApp('/settings/mail', asRole('member'))

    expect(router.currentRoute.value.name).toBe('forbidden')
    expect(wrapper.find('h1').text()).toBe('Not available for your role')
    expect(await axeViolations()).toEqual([])
  })

  it('offers a viewer only read-only API tokens', async () => {
    const { wrapper } = await mountApp('/settings/api', asRole('viewer'))

    const options = wrapper.findAll('#token-scope option').map((option) => option.attributes('value'))
    expect(options).toEqual(['read'])
  })
})

describe('Users page', () => {
  it('invites a user and shows the one-time link when no mail server is set', async () => {
    const { wrapper, api } = await mountApp('/settings/users', asRole('owner'))

    expect(wrapper.find('h1').text()).toBe('Users')
    expect(wrapper.find('[data-user="viewer@example.com"]').text()).toContain('Active')

    await wrapper.find('#invite-email').setValue('new@example.com')
    await wrapper.find('[data-testid="invite-role"]').setValue('admin')
    await wrapper.find('[data-testid="invite-form"]').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'POST', path: '/api/users', body: { email: 'new@example.com', role: 'admin', language: 'en' } })
    const link = wrapper.find('[data-testid="invitation-link"]').element as HTMLInputElement
    expect(link.value).toBe('http://localhost/invite#secret-link')
    expect(document.activeElement?.id).toBe('invitation-link')
    expect(wrapper.find('[data-user="new@example.com"]').text()).toContain('Invited, link valid until')
    expect(wrapper.findAll('[data-testid="security-event"]')[0]!.text()).toContain('Invited new@example.com as Administrator')
    expect(await axeViolations()).toEqual([])
  })

  it('says the invitation was sent when a mail server is set', async () => {
    const api = asRole('admin')
    api.mailConfigured = true
    const { wrapper } = await mountApp('/settings/users', api)

    await wrapper.find('#invite-email').setValue('mailed@example.com')
    await wrapper.find('[data-testid="invite-form"]').trigger('submit')
    await flushPromises()

    expect(wrapper.find('[data-testid="invitation-result"]').text()).toBe('An invitation was sent to mailed@example.com.')
    expect(wrapper.find('[data-testid="invitation-link"]').exists()).toBe(false)
  })

  it('lets administrators invite but not change roles or invite owners', async () => {
    const { wrapper } = await mountApp('/settings/users', asRole('admin'))

    const roles = wrapper.findAll('[data-testid="invite-role"] option').map((option) => option.attributes('value'))
    expect(roles).toEqual(['viewer', 'member', 'admin'])
    expect(wrapper.find('[data-testid="user-role"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="disable-user"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="delete-user"]').exists()).toBe(false)
  })

  it('refuses to demote the last owner and says why', async () => {
    const { wrapper, api } = await mountApp('/settings/users', asRole('owner'))

    const row = wrapper.find(`[data-user="${user.email}"]`)
    await row.find('[data-testid="user-role"]').setValue('member')
    await row.find('[data-testid="save-role"]').trigger('click')
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'PUT', path: `/api/users/${owner.id}/role`, body: { role: 'member' } })
    expect(document.body.textContent).toContain('The installation needs at least one active owner.')
    expect(api.users!.find((u) => u.id === owner.id)!.role).toBe('owner')
  })

  it('disables and deletes a user after confirming', async () => {
    const { wrapper, api } = await mountApp('/settings/users', asRole('owner'))

    const viewer = () => wrapper.find('[data-user="viewer@example.com"]')
    await viewer().find('[data-testid="disable-user"]').trigger('click')
    await flushPromises()
    expect(viewer().text()).toContain('Disabled')

    await viewer().find('[data-testid="delete-user"]').trigger('click')
    await flushPromises()
    expect(document.body.textContent).toContain('Delete viewer@example.com?')
    ;(document.querySelector('[data-testid="delete-confirm"]') as HTMLButtonElement).click()
    await flushPromises()

    expect(api.users!.some((u) => u.email === 'viewer@example.com')).toBe(false)
    expect(viewer().exists()).toBe(false)
  })

  it('is translated', async () => {
    const { wrapper } = await mountApp('/settings/users', asRole('owner'))
    setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Kullanıcılar')
    setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Benutzer')
    setLocale('en')
  })
})

describe('Accepting an invitation', () => {
  it('sets a password and signs the new user in', async () => {
    const api = fakeApi({ user: null, invitations: { 'good-secret': { email: 'new@example.com', role: 'member' } } })
    const { wrapper, router } = await mountApp('/invite#good-secret', api)

    expect(wrapper.find('h1').text()).toBe('Set up your account')
    expect(wrapper.find('[data-testid="invite-intro"]').text()).toBe('You have been invited to Eqlio as Member. Choose a password for new@example.com.')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#invite-password').setValue('a long enough password')
    await wrapper.find('#invite-confirmation').setValue('something else entirely')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#invite-confirmation-error').text()).toBe('The passwords do not match.')

    await wrapper.find('#invite-confirmation').setValue('a long enough password')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'POST', path: '/api/invitations/accept', body: { token: 'good-secret', password: 'a long enough password' } })
    expect(router.currentRoute.value.name).toBe('projects')
  })

  it('explains an invalid link', async () => {
    const { wrapper } = await mountApp('/invite#used-secret', fakeApi({ user: null, invitations: {} }))

    expect(wrapper.find('[data-testid="invite-invalid"]').text()).toContain('This invitation link is not valid')
    expect(await axeViolations()).toEqual([])
  })
})
