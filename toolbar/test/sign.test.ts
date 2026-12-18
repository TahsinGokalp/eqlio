import axe from 'axe-core'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { MESSAGES } from '../src/i18n'
import { mountPlayers, SignWindow } from '../src/player'
import { DEFAULTS, LANGS } from '../src/settings'
import { defaultSource, findMatches, loadManifest, normalizeUrl, parseManifest, type SignVideo } from '../src/sign'
import { Toolbar } from '../src/ui'

const MANIFEST = 'https://eqlio.example.org/sign-language/p1/manifest.json'

function list(bindings: unknown[], extra: Record<string, unknown> = {}) {
  return {
    version: 1,
    videos: [
      {
        id: 'v1',
        title: 'Welcome',
        lang: 'gsg',
        interpreter: 'A. Interpreter',
        transcript: 'Welcome to our site.\nWe are open on weekdays.',
        sources: [
          { src: 'videos/v1/original.mp4', type: 'video/mp4', height: null },
          { src: 'videos/v1/720.mp4', type: 'video/mp4', height: 720 },
          { src: 'videos/v1/360.mp4', type: 'video/mp4', height: 360 },
        ],
        bindings,
        ...extra,
      },
    ],
  }
}

const videos = (bindings: unknown[]) => parseManifest(list(bindings), MANIFEST)

beforeEach(() => {
  vi.spyOn(HTMLMediaElement.prototype, 'play').mockImplementation(function (this: HTMLMediaElement) {
    Object.defineProperty(this, 'paused', { value: false, configurable: true })
    this.dispatchEvent(new Event('play'))
    return Promise.resolve()
  })
  vi.spyOn(HTMLMediaElement.prototype, 'pause').mockImplementation(function (this: HTMLMediaElement) {
    Object.defineProperty(this, 'paused', { value: true, configurable: true })
    this.dispatchEvent(new Event('pause'))
  })
  vi.spyOn(HTMLMediaElement.prototype, 'load').mockImplementation(() => undefined)
})

afterEach(() => {
  vi.restoreAllMocks()
  document.body.innerHTML = ''
})

describe('addresses and the list', () => {
  it('normalises addresses as the server does', () => {
    expect(normalizeUrl('https://Example.COM/')).toBe('https://example.com/')
    expect(normalizeUrl('https://example.com:443/about/')).toBe('https://example.com/about')
    expect(normalizeUrl('http://example.com:8080/a/b?x=1#part')).toBe('http://example.com:8080/a/b?x=1')
    expect(normalizeUrl('https://bücher.example/')).toBe('https://xn--bcher-kva.example/')
    expect(normalizeUrl('/files/a.pdf', 'https://example.com/x/')).toBe('https://example.com/files/a.pdf')
    expect(normalizeUrl('javascript:alert(1)')).toBeNull()
    expect(normalizeUrl('ftp://example.com/')).toBeNull()
  })

  it('reads video addresses relative to the list and leaves out what cannot be played', () => {
    const data = list([{ kind: 'page', url: 'https://example.com/' }, { kind: 'other', url: 'https://example.com/' }, { kind: 'page', url: '/x' }])
    data.videos.push({ ...data.videos[0], id: 'v2', transcript: '' }, { ...data.videos[0], id: 'v3', sources: [{ src: 'a.ogv', type: 'video/ogg', height: null }] })
    const parsed = parseManifest(data, MANIFEST)
    expect(parsed.map((v) => v.id)).toEqual(['v1'])
    expect(parsed[0].sources[0].src).toBe('https://eqlio.example.org/sign-language/p1/videos/v1/original.mp4')
    expect(parsed[0].bindings).toEqual([{ kind: 'page', url: 'https://example.com/', selector: null, heading: null }])
    expect(parseManifest(null, MANIFEST)).toEqual([])
    expect(defaultSource(parsed[0])).toBe(1)
  })

  it('fetches the list without cookies or referrer', async () => {
    const fetch = vi.fn().mockResolvedValue({ ok: true, json: () => Promise.resolve(list([])) })
    const win = { fetch, document } as unknown as Window
    expect(await loadManifest(win, MANIFEST)).toHaveLength(1)
    expect(fetch).toHaveBeenCalledWith(MANIFEST, expect.objectContaining({ credentials: 'omit', referrerPolicy: 'no-referrer' }))
    expect(await loadManifest({ fetch: vi.fn().mockRejectedValue(new Error('offline')), document } as unknown as Window, MANIFEST)).toEqual([])
  })
})

describe('what belongs to the page', () => {
  const page = 'https://example.com/contact'

  it('finds the page, a section by heading or selector, a linked document and a video on the page', () => {
    document.body.innerHTML = `
      <base href="https://example.com/contact">
      <main>
        <h1>Contact</h1>
        <h2>Opening <em>hours</em></h2>
        <section id="map" aria-label="Map"><h2>How to find us</h2></section>
        <a href="/files/form.pdf">Application form</a>
        <video src="https://example.com/media/intro.mp4"></video>
      </main>`
    const matches = findMatches(
      videos([
        { kind: 'page', url: page },
        { kind: 'section', url: page, heading: 'opening  hours' },
        { kind: 'section', url: page, selector: '#map' },
        { kind: 'section', url: page, selector: '#missing' },
        { kind: 'section', url: page, selector: '##broken' },
        { kind: 'document', url: 'https://example.com/files/form.pdf' },
        { kind: 'document', url: 'https://example.com/files/other.pdf' },
        { kind: 'video', url: 'https://example.com/media/intro.mp4' },
        { kind: 'page', url: 'https://example.com/other' },
      ]),
      document,
      `${page}/#top`,
    )
    expect(matches.map((m) => [m.kind, m.name])).toEqual([
      ['page', ''],
      ['section', 'Opening hours'],
      ['section', 'How to find us'],
      ['document', 'Application form'],
      ['video', ''],
    ])
  })

  it('finds nothing on a page without a video', () => {
    document.body.innerHTML = '<main><h1>Other</h1></main>'
    expect(findMatches(videos([{ kind: 'page', url: page }]), document, 'https://example.com/elsewhere')).toEqual([])
  })
})

describe('the toolbar', () => {
  function mount() {
    document.documentElement.lang = 'en'
    const onSign = vi.fn()
    const toolbar = new Toolbar(document, { ...DEFAULTS }, { position: 'right', onChange: vi.fn(), onSign })
    document.body.append(toolbar.host)
    const root = toolbar.host.shadowRoot!
    return { toolbar, root, onSign }
  }

  it('offers a sign-language button only when a video belongs to the page', () => {
    document.body.innerHTML = '<main><h1>Contact</h1><h2>Opening hours</h2></main>'
    const { toolbar, root, onSign } = mount()
    expect(root.querySelector('.signs')).toBeNull()

    const sign = videos([{ kind: 'page', url: 'https://example.com/' }, { kind: 'section', url: 'https://example.com/', heading: 'Opening hours' }])
    toolbar.setSign(findMatches(sign, document, 'https://example.com/'))
    const buttons = [...root.querySelectorAll<HTMLButtonElement>('.signs button')]
    expect(root.querySelector('.signs legend')?.textContent).toBe('Sign language')
    expect(buttons.map((b) => b.textContent)).toEqual(['Welcome', 'WelcomeSection: Opening hours'])

    // Opening the panel focuses the first sign-language button.
    ;(root.getElementById('launch') as HTMLButtonElement).click()
    expect(root.activeElement?.id).toBe('sl-0')
    buttons[0].click()
    expect(onSign).toHaveBeenCalledWith(expect.objectContaining({ kind: 'page' }), root.getElementById('launch'), MESSAGES.en)

    toolbar.setSign(findMatches(sign, document, 'https://example.com/other'))
    expect(root.querySelector('.signs')).toBeNull()
  })

  it('passes axe with sign-language buttons in every language', async () => {
    for (const lang of LANGS) {
      document.body.innerHTML = '<main><h1>Page</h1><h2>Opening hours</h2></main>'
      document.documentElement.lang = lang
      const toolbar = new Toolbar(document, { ...DEFAULTS, lang }, { position: 'right', onChange: vi.fn(), onSign: vi.fn() })
      document.body.append(toolbar.host)
      toolbar.setSign(findMatches(videos([{ kind: 'section', url: 'https://example.com/', heading: 'Opening hours' }]), document, 'https://example.com/'))
      ;(toolbar.host.shadowRoot!.getElementById('launch') as HTMLButtonElement).click()
      const result = await axe.run(document.body, { rules: { 'color-contrast': { enabled: false } } })
      expect(result.violations.map((v) => v.id)).toEqual([])
    }
  })
})

describe('the player window', () => {
  function open(sign: SignVideo, follow: HTMLVideoElement | null = null) {
    document.body.innerHTML = '<main><h1>Page</h1><button id="opener">Open</button></main>'
    const opener = document.getElementById('opener') as HTMLButtonElement
    opener.focus()
    const onClose = vi.fn()
    const win = new SignWindow(document, sign, MESSAGES.en, { color: '#1d4ed8', lang: 'en', position: 'right', opener, follow, onClose })
    const root = win.host.shadowRoot!
    return { win, root, opener, onClose, video: root.querySelector('video')! }
  }

  it('does not play by itself and is used with the keyboard alone', () => {
    const { root, video, opener, onClose } = open(videos([])[0])
    expect(video.autoplay).toBe(false)
    expect(video.hasAttribute('autoplay')).toBe(false)
    expect(video.hasAttribute('controls')).toBe(false)
    expect(video.getAttribute('lang')).toBe('gsg')
    expect(video.getAttribute('src')).toBe('https://eqlio.example.org/sign-language/p1/videos/v1/720.mp4')
    expect(HTMLMediaElement.prototype.play).not.toHaveBeenCalled()

    // Focus starts on the move button; every control is a native button, select or summary.
    expect(root.activeElement?.getAttribute('aria-label')).toBe('Move')
    const focusable = [...root.querySelectorAll('button, select, summary')].map((e) => e.getAttribute('aria-label') ?? e.textContent)
    expect(focusable).toEqual(['Move', 'Close the video', 'Play', '0.5 ×0.75 ×1 ×1.25 ×1.5 ×2 ×', 'Original720p360p', 'Written text', 'Resize'])

    const play = [...root.querySelectorAll('button')].find((b) => b.textContent === 'Play')!
    play.click()
    expect(HTMLMediaElement.prototype.play).toHaveBeenCalledTimes(1)
    expect(play.textContent).toBe('Pause')
    play.click()
    expect(play.textContent).toBe('Play')

    const rate = root.querySelectorAll('select')[0]
    rate.value = '1.5'
    rate.dispatchEvent(new Event('change'))
    expect(video.playbackRate).toBe(1.5)

    const quality = root.querySelectorAll('select')[1]
    quality.value = '2'
    quality.dispatchEvent(new Event('change'))
    expect(video.getAttribute('src')).toBe('https://eqlio.example.org/sign-language/p1/videos/v1/360.mp4')

    // Escape closes the window and focus goes back to where it was opened.
    root.querySelector('.win')!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))
    expect(document.getElementById('eqlio-sign-window')).toBeNull()
    expect(document.activeElement).toBe(opener)
    expect(onClose).toHaveBeenCalled()
  })

  it('moves and resizes with the arrow keys and steps through corners and sizes with a press', () => {
    const { root } = open(videos([])[0])
    const win = root.querySelector<HTMLElement>('.win')!
    const move = root.querySelector<HTMLButtonElement>('.move')!
    const left = parseInt(win.style.left)
    const top = parseInt(win.style.top)
    move.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft', bubbles: true }))
    move.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowUp', shiftKey: true, bubbles: true }))
    expect(parseInt(win.style.left)).toBe(left - 16)
    expect(parseInt(win.style.top)).toBe(top - 64)

    move.click()
    expect([win.style.left, win.style.top]).not.toEqual([`${left - 16}px`, `${top - 64}px`])

    const resize = root.querySelector<HTMLButtonElement>('.size')!
    const width = parseInt(win.style.width)
    resize.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }))
    expect(parseInt(win.style.width)).toBe(width + 16)
    resize.click()
    expect(parseInt(win.style.width)).not.toBe(width + 16)
  })

  it('plays along with a video of the page', () => {
    const main = document.createElement('video')
    const { video } = open(videos([])[0], main)
    Object.defineProperty(main, 'currentTime', { value: 12, configurable: true })
    main.dispatchEvent(new Event('play'))
    expect(video.currentTime).toBe(12)
    expect(HTMLMediaElement.prototype.play).toHaveBeenCalled()
    main.dispatchEvent(new Event('pause'))
    expect(video.paused).toBe(true)
  })

  it('passes axe in every language', async () => {
    for (const lang of LANGS) {
      document.body.innerHTML = '<main><h1>Page</h1></main>'
      new SignWindow(document, videos([])[0], MESSAGES[lang], { color: '#1d4ed8', lang, position: 'left' })
      const result = await axe.run(document.body, { rules: { 'color-contrast': { enabled: false } } })
      expect(result.violations.map((v) => v.id)).toEqual([])
    }
  })
})

describe('players placed in a page', () => {
  it('fills each placeholder with its video and says so when the video is missing', async () => {
    document.body.innerHTML = '<main><h1>Page</h1><div data-eqlio-sign-video="v1"></div><div data-eqlio-sign-video="gone"></div></main>'
    const load = vi.fn().mockResolvedValue(videos([]))
    expect(await mountPlayers(document, MANIFEST, MESSAGES.de, '#1d4ed8', load)).toBe(1)
    expect(load).toHaveBeenCalledTimes(1)
    const [first, second] = [...document.querySelectorAll('[data-eqlio-sign-video] > div')].map((host) => host.shadowRoot!)
    expect(first.querySelector('h2')?.textContent).toBe('Gebärdensprache: Welcome')
    expect(first.querySelector('video')?.hasAttribute('autoplay')).toBe(false)
    expect(second.textContent).toBe('Das Video konnte nicht geladen werden.')
    const result = await axe.run(document.body, { rules: { 'color-contrast': { enabled: false } } })
    expect(result.violations.map((v) => v.id)).toEqual([])
  })
})
