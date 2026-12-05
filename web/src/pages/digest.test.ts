import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { configuredMail, fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'

async function openNotifications(wrapper: Awaited<ReturnType<typeof mountApp>>['wrapper']) {
  await wrapper.find('[data-testid="user-menu"]').trigger('click')
  await flushPromises()
  document.querySelector<HTMLElement>('[data-testid="open-notifications"]')!.click()
  await flushPromises()
  return document.querySelector<HTMLElement>('[data-testid="notification-settings"]')!
}

describe('weekly digest', () => {
  it('is turned on for chosen projects in the notification settings', async () => {
    const api = fakeApi({ mail: configuredMail(), digestSchedule: { day: 'friday', time: '16:30', timeZone: 'Europe/Istanbul' } })
    const { wrapper } = await mountApp('/projects', api)
    const dialog = await openNotifications(wrapper)

    expect(dialog.querySelector('[data-testid="digest-schedule-text"]')!.textContent).toContain('Sent on Friday at 16:30 (Europe/Istanbul).')
    dialog.querySelector<HTMLInputElement>('[data-testid="notify-digest"]')!.click()
    await flushPromises()
    dialog.querySelector<HTMLInputElement>('#notify-digest-quiet')!.click()
    dialog.querySelector<HTMLInputElement>('#notify-digest-scope-1')!.click()
    await flushPromises()

    // Choosing to limit the projects without choosing any is caught before saving.
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'))
    await flushPromises()
    expect(dialog.textContent).toContain('Choose at least one project, or include all projects.')
    expect(document.activeElement?.id).toBe('notify-digest-projects')
    expect(api.calls.some((c) => c.method === 'PUT' && c.path === '/api/account/notifications')).toBe(false)
    expect(await axeViolations()).toEqual([])

    const box = dialog.querySelector<HTMLInputElement>('#notify-digest-projects')!
    expect(box.closest('label')!.textContent).toContain(project.name)
    box.click()
    await flushPromises()
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'))
    await flushPromises()

    expect(api.calls.find((c) => c.method === 'PUT' && c.path === '/api/account/notifications')!.body).toEqual({
      issues: true,
      language: 'en',
      digest: true,
      digestWhenQuiet: true,
      digestProjects: [project.id],
    })
    expect(api.notificationSettings).toMatchObject({ digest: true, digestProjects: [project.id] })
  })

  it('has its time set with the mail server', async () => {
    const api = fakeApi({ mail: configuredMail() })
    const { wrapper } = await mountApp('/settings/mail', api)
    const section = wrapper.find('[data-testid="digest-schedule"]')
    expect(section.find('h2').text()).toBe('Weekly digest')
    expect((section.find('#digest-time').element as HTMLInputElement).value).toBe('08:00')

    await section.find('#digest-time').setValue('7:5')
    await section.find('form').trigger('submit')
    await flushPromises()
    expect(section.text()).toContain('Enter a time as HH:mm.')
    expect(document.activeElement?.id).toBe('digest-time')
    expect(await axeViolations()).toEqual([])

    await section.find('#digest-day').setValue('wednesday')
    await section.find('#digest-time').setValue('07:15')
    await section.find('#digest-time-zone').setValue('Europe/Berlin')
    await section.find('form').trigger('submit')
    await flushPromises()
    expect(api.digestSchedule).toEqual({ day: 'wednesday', time: '07:15', timeZone: 'Europe/Berlin' })
    wrapper.unmount()

    // Without a mail server there is no digest to time.
    const { wrapper: bare } = await mountApp('/settings/mail', fakeApi())
    expect(bare.find('[data-testid="digest-schedule"]').exists()).toBe(false)
  })

  it('is stopped by the link in a digest without signing in', async () => {
    const api = fakeApi({ user: null })
    const { wrapper, router } = await mountApp('/unsubscribe#valid-token', api)
    expect(router.currentRoute.value.name).toBe('unsubscribe')
    expect(wrapper.find('h1').text()).toBe('Stop the weekly digest')
    expect(await axeViolations()).toEqual([])
    // Opening the link changes nothing; the button does.
    expect(api.unsubscribed).toBeUndefined()

    await wrapper.find('[data-testid="unsubscribe-submit"]').trigger('click')
    await flushPromises()
    expect(api.unsubscribed).toBe(1)
    expect(wrapper.find('[data-testid="unsubscribe-done"]').text()).toContain('The weekly digest is off.')
    expect(router.currentRoute.value.hash).toBe('')
    expect(wrapper.find('a[href="/login"]').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])
  })

  it('says when the link is not valid, also when signed in and in another language', async () => {
    const { wrapper, router } = await mountApp('/unsubscribe#forged', fakeApi())
    expect(router.currentRoute.value.name).toBe('unsubscribe')
    await wrapper.find('[data-testid="unsubscribe-submit"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="unsubscribe-invalid"]').text()).toContain('This link is not valid.')
    expect(wrapper.findAll('a').some((a) => a.text() === 'Go to projects')).toBe(true)

    setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('Haftalık özeti durdur')
    setLocale('en')

    const { wrapper: empty } = await mountApp('/unsubscribe', fakeApi({ user: null }))
    expect(empty.find('[data-testid="unsubscribe-invalid"]').exists()).toBe(true)
    expect(empty.find('[data-testid="unsubscribe-submit"]').exists()).toBe(false)
  })
})
