import { flushPromises } from '@vue/test-utils'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, project, signLanguageLibrary, user } from '@/test/app'

const path = `/projects/${project.id}/sign-language`

afterEach(() => {
  vi.restoreAllMocks()
})

describe('sign-language videos', () => {
  it('are linked from the project page', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi())
    const section = wrapper.find('[data-testid="project-sign-language"]')
    expect(section.find('h2').text()).toBe('Sign language')
    expect(section.find('[data-testid="project-sign-language-link"]').attributes('href')).toBe(path)
  })

  it('show the coverage, the videos with their bindings and the embed code', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ signLanguage: { [project.id]: signLanguageLibrary() } }))

    expect(wrapper.find('h1').text()).toBe('Sign language')
    expect(wrapper.find('[data-testid="sign-public"]').text()).toContain('without signing in')
    expect(wrapper.find('[data-testid="sign-home"]').text()).toBe('The home page has a sign-language video: https://example.com/')
    expect(wrapper.find('[data-testid="sign-scanned"]').text()).toContain('1 of 4')
    expect(wrapper.findAll('[data-testid="sign-pages"] tbody tr')).toHaveLength(2)
    expect(wrapper.find('[data-testid="sign-download"]').attributes('href')).toBe(`/sign-language/${project.id}/manifest.json`)

    const video = wrapper.find('[data-testid="sign-video"]')
    expect(video.find('h3').text()).toBe('Welcome')
    expect(video.text()).toContain('German Sign Language (DGS)')
    expect(video.text()).toContain('1:15')
    expect(video.find('[data-testid="sign-copies"]').text()).toBe('None: ffmpeg is not set up on this installation')
    expect(video.findAll('[data-testid="sign-binding"]').map((b) => b.text())).toEqual([
      'Page:https://example.com/Remove Page https://example.com/',
      'Section of a page:https://example.com/contact (Opening hours)Remove Section of a page https://example.com/contact (Opening hours)',
    ])
    const embed = (video.find('[data-testid="sign-embed"]').element as HTMLTextAreaElement).value
    expect(embed).toBe(
      `<iframe src="http://localhost:3000/sign-language/${project.id}/videos/sv-1/player" title="Sign language: Welcome" width="480" height="420" allow="fullscreen" style="border:0;max-width:100%"></iframe>`,
    )
  })

  it('upload a video after checking the form, and refuse a file of another type', async () => {
    const api = fakeApi({ signLanguage: { [project.id]: signLanguageLibrary({ videos: [] }) } })
    const { wrapper } = await mountApp(path, api)
    expect(wrapper.find('[data-testid="sign-empty"]').exists()).toBe(true)

    await wrapper.find('[data-testid="sign-upload"] form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#upload-file-error').text()).toBe('Choose a video file.')
    expect(wrapper.find('#upload-transcript-error').text()).toBe('Enter the text the video signs.')
    expect(document.activeElement?.id).toBe('upload-file')

    const input = wrapper.find('[data-testid="sign-file"]').element as HTMLInputElement
    const choose = (file: File) => Object.defineProperty(input, 'files', { value: [file], configurable: true })
    await wrapper.find('#upload-title').setValue('Contact')
    await wrapper.find('#upload-language').setValue('tsm')
    await wrapper.find('#upload-transcript').setValue('Bize yazın.')

    choose(new File(['x'], 'photo.png', { type: 'image/png' }))
    await wrapper.find('[data-testid="sign-upload"] form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#upload-file-error').text()).toBe('Choose an MP4 or WebM video within the limits shown.')

    choose(new File(['x'], 'contact.mp4', { type: 'video/mp4' }))
    await wrapper.find('[data-testid="sign-upload"] form').trigger('submit')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="sign-video"]').map((v) => v.find('h3').text())).toEqual(['Contact'])
    expect(wrapper.find('[role="status"]').text()).toBe('The video "Contact" was uploaded.')
    expect((wrapper.find('#upload-title').element as HTMLInputElement).value).toBe('')
  })

  it('bind a video to a section by its heading and remove a binding', async () => {
    const api = fakeApi({ signLanguage: { [project.id]: signLanguageLibrary() } })
    const { wrapper } = await mountApp(path, api)
    const form = wrapper.find('[data-testid="sign-binding-form"]')
    const id = 'binding-sv-1'

    await wrapper.find(`#${id}-kind`).setValue('section')
    expect(wrapper.find(`#${id}-kind-hint`).text()).toBe('A part of the page, found by its heading or by a CSS selector.')
    await wrapper.find(`#${id}-url`).setValue('https://example.com/about')
    await form.trigger('submit')
    await flushPromises()
    expect(wrapper.find(`#${id}-section-error`).text()).toBe("Enter the heading's text or a CSS selector.")

    await wrapper.find(`#${id}-section`).setValue('Who we are')
    await form.trigger('submit')
    await flushPromises()
    expect(api.calls.at(-2)).toMatchObject({ method: 'POST', body: { kind: 'section', url: 'https://example.com/about', heading: 'Who we are' } })
    expect(wrapper.findAll('[data-testid="sign-binding"]')).toHaveLength(3)

    await wrapper.findAll('[data-testid="sign-binding"]')[0]!.find('button').trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="sign-binding"]')).toHaveLength(2)
    expect(wrapper.find('[role="status"]').text()).toBe('The binding was removed.')
  })

  it('delete a video after asking', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true)
    const { wrapper } = await mountApp(path, fakeApi({ signLanguage: { [project.id]: signLanguageLibrary() } }))
    await wrapper.find('[data-testid="sign-delete"]').trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="sign-video"]')).toHaveLength(1)
    await wrapper.find('[data-testid="sign-delete"]').trigger('click')
    await flushPromises()
    expect(confirm).toHaveBeenLastCalledWith('Delete the video "Welcome" with its file and bindings?')
    expect(wrapper.find('[data-testid="sign-empty"]').exists()).toBe(true)
  })

  it('are only read by viewers', async () => {
    const { wrapper } = await mountApp(path, fakeApi({ user: { ...user, role: 'viewer' }, signLanguage: { [project.id]: signLanguageLibrary() } }))
    expect(wrapper.find('[data-testid="sign-video"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="sign-upload"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="sign-binding-form"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="sign-delete"]').exists()).toBe(false)
  })

  it('are named in the toolbar code when the project has videos', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ signLanguage: { [project.id]: signLanguageLibrary() } }))
    await flushPromises()
    expect(wrapper.find('[data-testid="toolbar-hosted"]').text()).toContain(`data-sign-language="http://localhost:3000/sign-language/${project.id}/manifest.json"`)
    expect(wrapper.find('[data-testid="toolbar-self"]').text()).toContain('data-sign-language="/eqlio-sign-language.json"')
    expect(wrapper.find('[data-testid="toolbar-sign-language"]').exists()).toBe(true)

    const none = await mountApp(`/projects/${project.id}`, fakeApi())
    await flushPromises()
    expect(none.wrapper.find('[data-testid="toolbar-hosted"]').text()).not.toContain('data-sign-language')
  })

  it('has no accessibility violations in English, Turkish and German', async () => {
    for (const locale of ['en', 'tr', 'de'] as const) {
      const { wrapper } = await mountApp(path, fakeApi({ signLanguage: { [project.id]: signLanguageLibrary() } }))
      setLocale(locale)
      await flushPromises()
      expect(await axeViolations()).toEqual([])
      wrapper.unmount()
    }
    setLocale('en')
  })
})
