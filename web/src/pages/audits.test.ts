import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { audit, fakeApi, mountApp, project, sampleSuggestion } from '@/test/app'
import { axeViolations } from '@/test/axe'

const auditPath = (id = audit().id) => `/projects/${project.id}/audits/${id}`

describe('audits', () => {
  it('are reached from the project and started with the project standard', async () => {
    const api = fakeApi()
    const { wrapper, router } = await mountApp(`/projects/${project.id}`, api)
    await wrapper.find('[data-testid="project-audits"]').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.name).toBe('project-audits')
    expect(wrapper.find('h1').text()).toBe('Audits')
    expect(wrapper.find('[data-testid="audits-empty"]').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])

    // A name is needed; focus goes to the field.
    await wrapper.find('[data-testid="audit-new-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#audit-new-name-error').text()).toBe('Enter a name of at most 200 characters.')
    expect(document.activeElement?.id).toBe('audit-new-name')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#audit-new-name').setValue('Spring audit')
    await wrapper.find('#audit-new-date').setValue('2026-12-10')
    await wrapper.find('#audit-new-auditor').setValue('A. Tester')
    await wrapper.find('[data-testid="audit-new-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'POST' && call.path === `/api/projects/${project.id}/audits`)?.body).toEqual({
      name: 'Spring audit',
      date: '2026-12-10',
      wcagVersion: project.settings.wcagVersion,
      wcagLevel: project.settings.wcagLevel,
      auditor: 'A. Tester',
      requireSecondReview: false,
    })
    expect(router.currentRoute.value.name).toBe('audit')
    expect(wrapper.find('h1').text()).toContain('Spring audit')
    expect(wrapper.find('[data-testid="sample-empty"]').exists()).toBe(true)
  })

  it('lists a project audits with their standard, status and page count', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] } })
    const { wrapper } = await mountApp(`/projects/${project.id}/audits`, api)
    const item = wrapper.find('[data-testid="audit-list"] li')
    expect(item.find('a').text()).toBe('Spring audit')
    expect(item.text()).toContain('WCAG 2.2 AA · Draft · no pages')
    expect(await axeViolations()).toEqual([])
  })

  it('suggests a sample, lets it be edited and saves it with its seed', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] }, suggestion: sampleSuggestion() })
    const { wrapper } = await mountApp(auditPath(), api)
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#sample-randomCount').setValue('2')
    await wrapper.find('[data-testid="sample-suggest-form"]').trigger('submit')
    await flushPromises()
    const suggest = api.calls.find((call) => call.path.endsWith('/sample/suggestion'))
    expect(suggest?.body).toEqual({ scanId: null, seed: null, randomCount: 2 })
    expect(wrapper.find('[data-testid="sample-announcement"]').attributes('role')).toBe('status')
    expect(wrapper.find('[data-testid="sample-announcement"]').text()).toContain('5 pages suggested')
    expect(wrapper.find('[data-testid="sample-missing"]').text()).toContain('Sign-in page, Search, Sitemap')
    expect((wrapper.find('#sample-seed').element as HTMLInputElement).value).toBe('1234')
    expect(wrapper.findAll('[data-testid="sample-page"]')).toHaveLength(5)
    expect(wrapper.findAll('[data-testid="sample-page"]')[3]!.text()).toContain('Picked at random')
    expect(wrapper.find('[data-testid="sample-unsaved"]').exists()).toBe(true)
    expect(await axeViolations()).toEqual([])

    // Remove a random page; focus stays on the list.
    await wrapper.findAll('[data-testid="sample-remove"]')[4]!.trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="sample-page"]')).toHaveLength(4)
    expect(document.activeElement?.getAttribute('data-testid')).toBe('sample-remove')

    // Change a type and add a page by hand; a wrong address is refused.
    await wrapper.find('#sample-type-2').setValue('form')
    await wrapper.find('#sample-add-url').setValue('not an address')
    await wrapper.find('[data-testid="sample-add-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#sample-add-url-error').text()).toBe('Enter a full http or https address.')
    expect(document.activeElement?.id).toBe('sample-add-url')
    await wrapper.find('#sample-add-url').setValue('https://example.com/search?q=x')
    await wrapper.find('#sample-add-type').setValue('search')
    await wrapper.find('#sample-add-note').setValue('Not linked from the menu')
    await wrapper.find('[data-testid="sample-add-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="sample-page"]')).toHaveLength(5)
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="sample-save"]').trigger('click')
    await flushPromises()
    const saved = api.calls.find((call) => call.method === 'PUT' && call.path.endsWith('/sample'))?.body as {
      pages: { url: string; pageType: string; reason: string; note: string | null }[]
      scanId: string
      seed: number
      randomCount: number
    }
    expect(saved.seed).toBe(1234)
    expect(saved.scanId).toBe(sampleSuggestion().scanId)
    expect(saved.randomCount).toBe(2)
    expect(saved.pages.map((p) => p.url)).toEqual([
      'https://example.com/',
      'https://example.com/contact',
      'https://example.com/blog/',
      'https://example.com/blog/a',
      'https://example.com/search?q=x',
    ])
    expect(saved.pages[2]!.pageType).toBe('form')
    expect(saved.pages[4]).toMatchObject({ pageType: 'search', reason: 'manual', note: 'Not linked from the menu' })
    expect(wrapper.find('[data-testid="sample-unsaved"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="sample-source"]').text()).toContain('seed 1234')

    // Suggesting again with the stored seed draws on the stored scan.
    await wrapper.find('[data-testid="sample-suggest-form"]').trigger('submit')
    await flushPromises()
    const again = api.calls.filter((call) => call.path.endsWith('/sample/suggestion'))[1]
    expect(again?.body).toEqual({ scanId: sampleSuggestion().scanId, seed: 1234, randomCount: 2 })
  })

  it('says when there is no scan to suggest from', async () => {
    const { wrapper } = await mountApp(auditPath(), fakeApi({ audits: { [project.id]: [audit()] } }))
    await wrapper.find('[data-testid="sample-suggest-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="sample-announcement"]').text()).toContain('no finished scan')
    expect(wrapper.find('[data-testid="sample-empty"]').exists()).toBe(true)
  })

  it('freezes the sample when the audit starts and shows the changes made after', async () => {
    const pages = sampleSuggestion().pages.slice(0, 2)
    const api = fakeApi({ audits: { [project.id]: [audit({ sample: { ...audit().sample, pages } })] } })
    const { wrapper } = await mountApp(auditPath(), api)
    expect(wrapper.find('[data-testid="sample-freeze"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="sample-changes"]').exists()).toBe(false)

    await wrapper.find('#audit-status-1').setValue(true)
    await wrapper.find('[data-testid="audit-details-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'PUT' && call.path === `/api/projects/${project.id}/audits/${audit().id}`)?.body)
      .toMatchObject({ status: 'inProgress' })
    expect(wrapper.find('[data-testid="audit-summary"]').text()).toContain('In progress')
    expect(wrapper.find('[data-testid="sample-frozen-state"]').text()).toContain('frozen on')
    expect(wrapper.find('[data-testid="sample-frozen-state"]').text()).toContain('admin@example.com')
    expect(wrapper.find('[data-testid="sample-freeze"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="sample-changes"]').text()).toContain('No change since the sample was frozen.')

    await wrapper.findAll('[data-testid="sample-remove"]')[1]!.trigger('click')
    await wrapper.find('[data-testid="sample-save"]').trigger('click')
    await flushPromises()
    const change = wrapper.find('[data-testid="sample-change"]')
    expect(change.text()).toContain('Removed: https://example.com/contact (Contact page)')
    expect(change.text()).toContain('admin@example.com')
    expect(await axeViolations()).toEqual([])
  })

  it('freezes a draft sample by hand', async () => {
    const api = fakeApi({ audits: { [project.id]: [audit()] } })
    const { wrapper } = await mountApp(auditPath(), api)
    await wrapper.find('[data-testid="sample-freeze"]').trigger('click')
    await flushPromises()
    expect(api.calls.some((call) => call.method === 'POST' && call.path.endsWith('/sample/freeze'))).toBe(true)
    expect(wrapper.find('[data-testid="sample-frozen-state"]').text()).toContain('frozen on')
  })

  it('reads in Turkish and German', async () => {
    const { wrapper } = await mountApp(auditPath(), fakeApi({ audits: { [project.id]: [audit()] } }))
    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('#sample-heading').text()).toBe('Sayfa örneklemi')
    expect(wrapper.find('[data-testid="audit-summary"]').text()).toContain('Taslak')
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('#sample-heading').text()).toBe('Seitenstichprobe')
    expect(wrapper.find('[data-testid="sample-save"]').text()).toBe('Stichprobe speichern')
    await setLocale('en')
  })

  it('says when an audit does not exist', async () => {
    const { wrapper } = await mountApp(auditPath('0193b0e0-0000-7000-8000-00000000ffff'), fakeApi())
    expect(wrapper.text()).toContain('This audit does not exist')
    expect(await axeViolations()).toEqual([])
  })
})
