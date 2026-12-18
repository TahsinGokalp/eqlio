import { flushPromises } from '@vue/test-utils'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { audioVersion, contentPage, fakeApi, mountApp, project, signLanguageLibrary } from '@/test/app'

const listPath = `/projects/${project.id}/content-pages`
const pagePath = `${listPath}/cp-1`

beforeEach(() => {
  vi.useFakeTimers({ shouldAdvanceTime: true })
  URL.createObjectURL = vi.fn(() => 'blob:qr')
  URL.revokeObjectURL = vi.fn()
})

afterEach(() => {
  vi.useRealTimers()
  vi.restoreAllMocks()
  window.history.replaceState({}, '')
})

function withPages() {
  return fakeApi({
    contentPages: { [project.id]: [contentPage()] },
    audioVersions: {
      [project.id]: [audioVersion({ id: 'av-1', title: 'Annual report', confirmed: true }), audioVersion({ id: 'av-2', title: 'Draft', confirmed: false })],
    },
    signLanguage: { [project.id]: signLanguageLibrary() },
  })
}

async function settle(): Promise<void> {
  await vi.advanceTimersByTimeAsync(300)
  await flushPromises()
}

describe('content pages', () => {
  it('are linked from the project page', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi())
    const section = wrapper.find('[data-testid="project-content-pages"]')
    expect(section.find('h2').text()).toBe('QR codes for printed material')
    expect(section.find('[data-testid="project-content-pages-link"]').attributes('href')).toBe(listPath)
  })

  it('list their short addresses, what they offer and how often they were opened, with the warning about printed codes', async () => {
    const { wrapper } = await mountApp(listPath, withPages())
    expect(wrapper.find('h1').text()).toBe('QR codes for printed material')
    expect(wrapper.find('[data-testid="content-notice"]').text()).toContain('every printed code stops working')
    expect(wrapper.find('[data-testid="content-base"]').text()).toBe('Short addresses start with https://access.example.org, the domain set for them.')
    const item = wrapper.find('[data-testid="content-page"]')
    expect(item.text()).toContain('https://access.example.org/c/abcd2345')
    expect(item.find('[data-testid="content-offers"]').text()).toBe('Easy-to-read text, Full text')
    expect(item.text()).toContain('12')
  })

  it('are made with at least one version, and only checked audio versions are named as shown', async () => {
    const api = withPages()
    const { wrapper, router } = await mountApp(listPath, api)
    const form = wrapper.find('[data-testid="content-create"] form')

    await form.trigger('submit')
    await flushPromises()
    expect(wrapper.find('#create-title-error').text()).toBe('Enter a title.')
    expect(wrapper.find('#create-alternatives-error').text()).toBe('Choose at least one version to offer.')
    expect(document.activeElement?.id).toBe('create-title')

    const audioOptions = wrapper.findAll('[data-testid="content-audio"] option').map((o) => o.text())
    expect(audioOptions).toEqual(['None', 'Annual report', 'Draft (not checked yet, not shown)'])

    await wrapper.find('[data-testid="content-title"]').setValue('Rental contract')
    await wrapper.find('[data-testid="content-audio"]').setValue('av-1')
    await wrapper.find('[data-testid="content-large-print"]').setValue(true)
    await form.trigger('submit')
    await flushPromises()
    expect(wrapper.find('#create-large-print-error').text()).toBe('Large print needs the full text or the easy-to-read text.')
    expect(document.activeElement?.id).toBe('create-large-print')

    await wrapper.find('[data-testid="content-full-text"]').setValue('The tenant pays the rent.')
    await wrapper.find('[data-testid="content-unguessable"]').setValue(true)
    await form.trigger('submit')
    await flushPromises()
    expect(api.calls.find((c) => c.method === 'POST' && c.path.endsWith('/content-pages'))?.body).toMatchObject({
      title: 'Rental contract',
      language: 'en',
      audioVersionId: 'av-1',
      fullText: 'The tenant pays the rent.',
      largePrint: true,
      unguessable: true,
    })
    expect(router.currentRoute.value.fullPath).toBe(`${listPath}/cp-2`)
    await settle()
    expect(wrapper.find('[data-testid="content-created"]').text()).toContain('Its short address will not change')
    expect(wrapper.find('[data-testid="content-address"]').text()).toBe(`https://access.example.org/c/${'a'.repeat(26)}`)
  })

  it('make the QR code with the chosen options and keep the address when what they offer changes', async () => {
    const api = withPages()
    const { wrapper } = await mountApp(pagePath, api)
    await settle()
    expect(wrapper.find('h1').text()).toBe('Bus timetable')
    const qrCalls = () => api.calls.filter((c) => c.path.includes('/qr?'))
    expect(qrCalls().at(-1)?.path).toContain('format=svg&level=Q&frame=true&address=true&caption=Audio+and+sign-language+version')
    expect(wrapper.find('[data-testid="qr-preview"]').attributes('alt')).toBe('Preview of the QR code')

    await wrapper.find('[data-testid="qr-level"]').setValue('H')
    await wrapper.find('[data-testid="qr-frame"]').setValue(false)
    await wrapper.find('[data-testid="qr-caption"]').setValue('')
    await settle()
    expect(qrCalls().at(-1)?.path).toContain('format=svg&level=H&frame=false&address=true')
    expect(qrCalls().at(-1)?.path).not.toContain('caption')

    await wrapper.find('[data-testid="content-sign"]').setValue(signLanguageLibrary().videos[0]!.id)
    await wrapper.find('[data-testid="content-edit"] form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="content-saved"]').text()).toBe('The changes are saved. The address and the code stay the same.')
    expect(wrapper.find('[data-testid="content-address"]').text()).toBe('https://access.example.org/c/abcd2345')
  })

  it('are deleted after a warning that printed codes stop working', async () => {
    const api = withPages()
    const { wrapper, router } = await mountApp(pagePath, api)
    await settle()
    await wrapper.find('[data-testid="content-delete"]').trigger('click')
    await flushPromises()
    const dialog = document.querySelector('[data-testid="content-delete-dialog"]') as HTMLElement
    expect(dialog.textContent).toContain('Every printed code of “Bus timetable” will lead to a page saying it is not found.')
    ;(document.querySelector('[data-testid="content-delete-confirm"]') as HTMLButtonElement).click()
    await flushPromises()
    expect(router.currentRoute.value.fullPath).toBe(listPath)
    expect(api.contentPages?.[project.id]).toEqual([])
  })

  it('have no accessibility violations in English, Turkish and German', async () => {
    for (const path of [listPath, pagePath]) {
      for (const locale of ['en', 'tr', 'de'] as const) {
        const { wrapper } = await mountApp(path, withPages())
        setLocale(locale)
        await settle()
        expect(await axeViolations()).toEqual([])
        wrapper.unmount()
      }
    }
    setLocale('en')
  })
})
