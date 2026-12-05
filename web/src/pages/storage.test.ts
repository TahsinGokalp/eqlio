import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, project } from '@/test/app'

describe('storage', () => {
  it('shows the rule, the use of each project and the latest removals', async () => {
    const { wrapper } = await mountApp('/settings/storage')

    expect(wrapper.find('h1').text()).toBe('Storage')
    expect(wrapper.find('nav a[href="/settings/storage"]').attributes('aria-current')).toBe('page')
    expect((wrapper.find('#retention-keep-scans').element as HTMLInputElement).value).toBe('')
    expect((wrapper.find('#retention-keep-days').element as HTMLInputElement).value).toBe('365')
    expect(wrapper.find('[data-testid="retention-current"]').text()).toBe('Now: scans of the last 365 days.')
    expect(wrapper.find('[data-testid="storage-totals"]').text()).toContain('48 MB')
    expect(wrapper.find('[data-testid="storage-totals"]').text()).toContain('310 MB')

    const row = wrapper.find(`[data-project="${project.name}"]`)
    expect(row.find('[data-testid="project-rule"]').text()).toBe('the latest 20 scans')
    expect(row.find('[data-testid="project-database"]').text()).toBe('12 MB')
    expect(row.find('[data-testid="project-files"]').text()).toContain('300 MB')
    expect(row.find('[data-testid="project-files"]').text()).toContain('1,200 files')
    expect(row.text()).toContain('27 scans, results removed from 6')

    const records = wrapper.findAll('[data-testid="cleanup-record"]')
    expect(records).toHaveLength(2)
    expect(records[0]!.text()).toContain(`Retention rule applied to ${project.name}`)
    expect(records[0]!.text()).toContain('6 scans, 840 findings and 360 files (90 MB) removed')
    expect(records[1]!.text()).toContain('All scan data of a deleted project deleted')
    expect(await axeViolations()).toEqual([])
  })

  it('saves the installation rule, refuses wrong limits and applies the rules on request', async () => {
    const { wrapper, api } = await mountApp('/settings/storage')

    await wrapper.find('#retention-keep-scans').setValue('0')
    await wrapper.find('#retention-keep-days').setValue('')
    await wrapper.find('[data-testid="retention-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#retention-keep-scans').attributes('aria-invalid')).toBe('true')
    expect(wrapper.find('#retention-keep-scans-error').text()).toContain('Enter a whole number from 1 to 10,000')
    expect(document.activeElement?.id).toBe('retention-keep-scans')
    expect(api.calls.some((call) => call.path === '/api/storage/retention')).toBe(false)
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#retention-keep-scans').setValue('30')
    await wrapper.find('[data-testid="retention-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'PUT', path: '/api/storage/retention', body: { keepScans: 30, keepDays: null } })
    expect(wrapper.find('[data-testid="retention-current"]').text()).toBe('Now: the latest 30 scans.')
    expect(document.body.textContent).toContain('The retention rule has been saved.')

    await wrapper.find('[data-testid="clean-up-now"]').trigger('click')
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'POST', path: '/api/storage/clean-up', body: undefined })
    expect(document.body.textContent).toContain('Clean-up finished: 2 scans, 40 findings and 30 files (3 MB) removed.')
    expect(wrapper.findAll('[data-testid="cleanup-record"]')).toHaveLength(3)
  })

  it('gives a project its own rule or lets it follow the installation', async () => {
    const { wrapper, api } = await mountApp('/settings/storage')
    const row = () => wrapper.find(`[data-project="${project.name}"]`)

    await row().findAll('[data-testid="edit-retention"]').at(-1)!.trigger('click')
    await flushPromises()
    expect(document.body.textContent).toContain(`Retention rule of ${project.name}`)
    expect((document.getElementById('project-retention-mode-1') as HTMLInputElement).checked).toBe(true)
    expect((document.getElementById('project-retention-keep-scans') as HTMLInputElement).value).toBe('20')
    expect(await axeViolations()).toEqual([])

    const days = document.getElementById('project-retention-keep-days') as HTMLInputElement
    days.value = '90'
    days.dispatchEvent(new Event('input', { bubbles: true }))
    await flushPromises()
    document.querySelector<HTMLButtonElement>('[data-testid="project-retention-save"]')!.click()
    await flushPromises()
    expect(api.calls).toContainEqual({
      method: 'PUT',
      path: `/api/projects/${project.id}/retention`,
      body: { followInstallation: false, keepScans: 20, keepDays: 90 },
    })
    expect(row().find('[data-testid="project-rule"]').text()).toBe('the latest 20 scans and scans of the last 90 days')

    await row().findAll('[data-testid="edit-retention"]').at(-1)!.trigger('click')
    await flushPromises()
    const follow = document.getElementById('project-retention-mode') as HTMLInputElement
    follow.checked = true
    follow.dispatchEvent(new Event('change'))
    await flushPromises()
    expect(document.getElementById('project-retention-keep-scans')).toBeNull()
    document.querySelector<HTMLButtonElement>('[data-testid="project-retention-save"]')!.click()
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'PUT', path: `/api/projects/${project.id}/retention`, body: { followInstallation: true } })
    expect(row().find('[data-testid="project-rule"]').text()).toBe("Follows the installation's rule")
  })

  it('deletes all scan data of a project after a confirmation', async () => {
    const { wrapper, api } = await mountApp('/settings/storage')
    const row = () => wrapper.find(`[data-project="${project.name}"]`)

    await row().findAll('[data-testid="delete-project-scans"]').at(-1)!.trigger('click')
    await flushPromises()
    const dialog = document.querySelector('[role="alertdialog"]')!
    expect(dialog.textContent).toContain(`Delete all scan data of ${project.name}?`)
    expect(dialog.textContent).toContain('The project, its issues, their history and comments stay.')
    expect(api.calls.some((call) => call.method === 'DELETE')).toBe(false)
    expect(await axeViolations()).toEqual([])

    document.querySelector<HTMLButtonElement>('[data-testid="delete-project-scans-confirm"]')!.click()
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'DELETE', path: `/api/projects/${project.id}/scans`, body: undefined })
    expect(document.body.textContent).toContain(`Scan data of ${project.name} deleted:`)
    expect(row().find('[data-testid="project-files"]').text()).toContain('0 KB')
    expect(row().findAll('[data-testid="delete-project-scans"]').at(-1)!.attributes('disabled')).toBeDefined()
  })

  it('says when the storage details cannot be loaded', async () => {
    const { wrapper } = await mountApp('/settings/storage', fakeApi({ failStorage: true }))
    expect(wrapper.text()).toContain('The storage details could not be loaded.')
    expect(await axeViolations()).toEqual([])
  })

  it('is not in the menu of members', async () => {
    const { wrapper } = await mountApp('/', fakeApi({ user: { id: 'u2', email: 'member@example.org', role: 'member', hasPassword: true } }))
    expect(wrapper.find('nav a[href="/settings/storage"]').exists()).toBe(false)
  })

  it('reads in Turkish and German', async () => {
    for (const [code, title, rule] of [
      ['tr', 'Depolama', 'Şu an: son 365 günün taramaları.'],
      ['de', 'Speicher', 'Derzeit: Scans der letzten 365 Tage.'],
    ] as const) {
      const { wrapper } = await mountApp('/settings/storage')
      setLocale(code)
      await flushPromises()
      expect(wrapper.find('h1').text()).toBe(title)
      expect(wrapper.find('[data-testid="retention-current"]').text()).toBe(rule)
      wrapper.unmount()
    }
  })
})
