import { flushPromises } from '@vue/test-utils'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { audioVersion, fakeApi, mountApp, project, user } from '@/test/app'

const listPath = `/projects/${project.id}/audio-versions`
const versionPath = `${listPath}/av-1`

afterEach(() => {
  vi.restoreAllMocks()
  window.history.replaceState({}, '')
})

const speech = { configured: true, engine: 'piper' as const, host: 'piper:5000', languages: ['en', 'tr'], anyLanguage: false }

describe('audio versions', () => {
  it('are linked from the project page', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi())
    const section = wrapper.find('[data-testid="project-audio-versions"]')
    expect(section.find('h2').text()).toBe('Audio versions')
    expect(section.find('[data-testid="project-audio-versions-link"]').attributes('href')).toBe(listPath)
  })

  it('say they accompany the document and that no text leaves the installation without a speech engine', async () => {
    const { wrapper } = await mountApp(listPath, fakeApi())
    expect(wrapper.find('h1').text()).toBe('Audio versions')
    expect(wrapper.find('[data-testid="audio-notice"]').text()).toContain('does not replace tagging it')
    expect(wrapper.find('[data-testid="audio-speech"]').text()).toContain('no text leaves this installation')
    expect(wrapper.find('[data-testid="audio-empty"]').exists()).toBe(true)
  })

  it('are made from a PDF and opened for checking, with the pages that had no text', async () => {
    const api = fakeApi()
    const { wrapper, router } = await mountApp(listPath, api)
    const input = wrapper.find('[data-testid="audio-file"]').element as HTMLInputElement

    await wrapper.find('[data-testid="audio-create"] form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#create-file-error').text()).toBe('Choose a document.')
    expect(document.activeElement?.id).toBe('create-file')

    Object.defineProperty(input, 'files', { value: [new File(['%PDF-'], 'partial.pdf', { type: 'application/pdf' })], configurable: true })
    await wrapper.find('#create-language').setValue('tr')
    await wrapper.find('[data-testid="audio-create"] form').trigger('submit')
    await flushPromises()
    expect(router.currentRoute.value.fullPath).toBe(versionPath)
    expect(api.audioVersions?.[project.id]?.[0]?.language).toBe('tr')
    expect(wrapper.find('[data-testid="audio-created"]').text()).toContain('Compare them with the document below')
    expect(wrapper.find('[data-testid="audio-image-pages"]').text()).toBe('Pages 3, 4 are images without text; their content is missing.')
  })

  it('refuse a scanned PDF with the reason', async () => {
    const { wrapper } = await mountApp(listPath, fakeApi())
    const input = wrapper.find('[data-testid="audio-file"]').element as HTMLInputElement
    Object.defineProperty(input, 'files', { value: [new File(['%PDF-'], 'scan.pdf', { type: 'application/pdf' })], configurable: true })
    await wrapper.find('[data-testid="audio-create"] form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#create-file-error').text()).toBe(
      'This PDF has no text layer: its pages are images, as a scanner makes them. Run text recognition (OCR) on it first, or paste its text.',
    )
    expect(document.activeElement?.id).toBe('create-file')
  })

  it('are made from pasted Markdown in another language', async () => {
    const api = fakeApi()
    const { wrapper, router } = await mountApp(listPath, api)
    await wrapper.find('[data-testid="audio-mode-text"]').setValue(true)
    await wrapper.find('[data-testid="audio-format"]').setValue('markdown')
    await wrapper.find('[data-testid="audio-text"]').setValue('# Kontakt\n\nSchreiben Sie uns.')
    await wrapper.find('[data-testid="audio-language"]').setValue('other')
    await wrapper.find('#create-other').setValue('not a tag')
    await wrapper.find('[data-testid="audio-create"] form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#create-other-error').text()).toBe('Enter a language tag such as en, tr or de-CH.')

    await wrapper.find('#create-other').setValue('de-CH')
    await wrapper.find('[data-testid="audio-create"] form').trigger('submit')
    await flushPromises()
    expect(api.calls.at(-3)).toMatchObject({ method: 'POST', body: { text: '# Kontakt\n\nSchreiben Sie uns.', format: 'markdown', language: 'de-CH' } })
    expect(router.currentRoute.value.name).toBe('project-audio-version')
    expect(wrapper.find('h1').text()).toBe('Kontakt')
  })

  it('are corrected section by section, confirmed and then shared', async () => {
    const api = fakeApi({ audioVersions: { [project.id]: [audioVersion()] } })
    const { wrapper } = await mountApp(versionPath, api)
    expect(wrapper.find('h1').text()).toBe('Annual report')
    expect(wrapper.find('[data-testid="audio-open"]').attributes('href')).toBe(`/api/projects/${project.id}/audio-versions/av-1/page`)
    expect(wrapper.find('[data-testid="audio-export"]').attributes('href')).toBe(`/api/projects/${project.id}/audio-versions/av-1/export`)
    expect(wrapper.find('[data-testid="audio-share"]').attributes('disabled')).toBeDefined()
    expect(wrapper.find('[data-testid="audio-share"]').attributes('aria-describedby')).toBe('share-hint')

    const legends = () => wrapper.findAll('[data-testid="audio-section"] legend').map((l) => l.text())
    expect(legends()).toEqual(['Section 1: Annual report 2026', 'Section 2: Services', 'Section 3: Contact'])

    // Contact moves above Services; the focus stays on the button that moved it.
    const sections = () => wrapper.findAll('[data-testid="audio-section"]')
    await sections()[2]!.findAll('button')[0]!.trigger('click')
    await flushPromises()
    expect(legends()).toEqual(['Section 1: Annual report 2026', 'Section 2: Contact', 'Section 3: Services'])
    expect(wrapper.find('[role="status"]').text()).toBe('Contact is now section 2 of 3.')
    expect(document.activeElement?.textContent).toContain('Move up')

    // Services is joined to Contact, with its heading as a paragraph.
    await sections()[2]!.find('[data-testid="audio-merge"]').trigger('click')
    await flushPromises()
    expect(legends()).toEqual(['Section 1: Annual report 2026', 'Section 2: Contact'])
    const merged = sections()[1]!.find('textarea').element as HTMLTextAreaElement
    expect(merged.value).toBe('Write to us at any time.\n\nServices\n\nWe lend books, films and games.\n\nGroup visits are welcome.')
    expect(document.activeElement).toBe(merged)

    await sections()[0]!.find('input').setValue('Annual report of the library')
    await wrapper.find('[data-testid="audio-confirm"]').setValue(true)
    await wrapper.find('[data-testid="audio-edit"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'PUT')?.body).toMatchObject({
      title: 'Annual report',
      language: 'en',
      confirmed: true,
      sections: [
        { heading: 'Annual report of the library', level: 1 },
        { heading: 'Contact', level: 2 },
      ],
    })
    expect(wrapper.find('[role="status"]').text()).toBe('The audio version was saved.')
    expect(wrapper.find('[data-testid="audio-confirmed-state"]').text()).toBe('The order and sections were checked.')

    await wrapper.find('[data-testid="audio-share"]').trigger('click')
    await flushPromises()
    const dialog = document.querySelector('[data-testid="share-report-dialog"]')!
    expect(dialog.querySelector('h2')?.textContent).toBe('Share this audio version by link')
    ;(dialog.querySelector('[data-testid="share-create"]') as HTMLButtonElement).click()
    await flushPromises()
    expect((document.querySelector('[data-testid="share-link"]') as HTMLInputElement).value).toBe(`https://eqlio.example.org/shared/${'a'.repeat(43)}`)
  })

  it('check an empty section before saving', async () => {
    const { wrapper } = await mountApp(versionPath, fakeApi({ audioVersions: { [project.id]: [audioVersion()] } }))
    const second = wrapper.findAll('[data-testid="audio-section"]')[1]!
    await second.find('input').setValue('')
    await second.find('textarea').setValue('')
    await wrapper.find('[data-testid="audio-edit"]').trigger('submit')
    await flushPromises()
    expect(second.find('[id$="-text-error"]').text()).toBe('Enter a heading or text, or remove the section.')
    expect(document.activeElement).toBe(second.find('textarea').element)
  })

  it('send the text to the speech engine only after saying where it goes', async () => {
    const api = fakeApi({ audioSpeech: speech, audioVersions: { [project.id]: [audioVersion()] } })
    const { wrapper } = await mountApp(versionPath, api)
    expect(wrapper.find('[data-testid="audio-status"]').text()).toBe("The listening page reads with the voices of the listener's browser.")

    await wrapper.find('[data-testid="audio-make"]').trigger('click')
    await flushPromises()
    const dialog = document.querySelector('[data-testid="audio-make-dialog"]')!
    expect(dialog.textContent).toContain('The whole text of this version (166 characters) is sent to piper:5000 to be read aloud.')
    expect(dialog.textContent).toContain('7 in all')
    expect(api.calls.some((call) => call.path.endsWith('/audio'))).toBe(false)
    ;(dialog.querySelector('[data-testid="audio-make-confirm"]') as HTMLButtonElement).click()
    await flushPromises()
    expect(api.calls.at(-1)).toMatchObject({ method: 'POST', path: `/api/projects/${project.id}/audio-versions/av-1/audio` })
    expect(wrapper.find('[data-testid="audio-status"]').text()).toBe('The audio is being made…')
  })

  it('offer the audio download once it is made, and say when no engine has a voice', async () => {
    const done = audioVersion({ audioStatus: 'done', audioVoice: 'en_GB-alba-medium', audioBytes: 2 * 1024 * 1024 })
    const { wrapper } = await mountApp(versionPath, fakeApi({ audioSpeech: speech, audioVersions: { [project.id]: [done] } }))
    expect(wrapper.find('[data-testid="audio-status"]').text()).toBe('The listening page plays the audio made with the voice en_GB-alba-medium (2 MB).')
    expect(wrapper.find('[data-testid="audio-export-audio"]').attributes('href')).toBe(`/api/projects/${project.id}/audio-versions/av-1/export?audio=true`)

    const german = await mountApp(versionPath, fakeApi({ audioSpeech: speech, audioVersions: { [project.id]: [audioVersion({ language: 'de' })] } }))
    expect(german.wrapper.find('[data-testid="audio-server"]').text()).toContain('The speech engine has no voice for this language.')
    expect(german.wrapper.find('[data-testid="audio-make"]').exists()).toBe(false)
  })

  it('are only read by viewers', async () => {
    const { wrapper } = await mountApp(versionPath, fakeApi({ user: { ...user, role: 'viewer' }, audioVersions: { [project.id]: [audioVersion()] } }))
    expect(wrapper.find('[data-testid="audio-edit"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="audio-share"]').exists()).toBe(false)
    expect(wrapper.find('#text-heading').text()).toBe('Text')
    const list = await mountApp(listPath, fakeApi({ user: { ...user, role: 'viewer' } }))
    expect(list.wrapper.find('[data-testid="audio-create"]').exists()).toBe(false)
  })

  it('have no accessibility violations in English, Turkish and German', async () => {
    for (const locale of ['en', 'tr', 'de'] as const) {
      for (const path of [listPath, versionPath]) {
        const { wrapper } = await mountApp(path, fakeApi({ audioSpeech: speech, audioVersions: { [project.id]: [audioVersion()] } }))
        setLocale(locale)
        await flushPromises()
        expect(await axeViolations()).toEqual([])
        wrapper.unmount()
      }
    }
    setLocale('en')
  })
})
