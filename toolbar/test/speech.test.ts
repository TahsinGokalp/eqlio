import axe from 'axe-core'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { MESSAGES } from '../src/i18n'
import { DEFAULTS, RATES } from '../src/settings'
import { Reader, collectSentences, pickVoice, speechSupported } from '../src/speech'
import { Toolbar } from '../src/ui'

class FakeUtterance {
  lang = ''
  voice: SpeechSynthesisVoice | null = null
  rate = 1
  onend: (() => void) | null = null
  onerror: ((e: { error: string }) => void) | null = null
  constructor(readonly text: string) {}
}

const voice = (lang: string, name = lang) => ({ lang, name, localService: true, default: false }) as SpeechSynthesisVoice

function fakeSpeech(voices: SpeechSynthesisVoice[]) {
  const spoken: FakeUtterance[] = []
  const synth = {
    getVoices: () => voices,
    speak: vi.fn((u: FakeUtterance) => spoken.push(u)),
    cancel: vi.fn(),
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }
  Object.assign(window, { speechSynthesis: synth, SpeechSynthesisUtterance: FakeUtterance })
  return { synth, spoken, last: () => spoken[spoken.length - 1] }
}

const PAGE = `
  <header><p>Site name</p></header>
  <main>
    <h1>Opening hours</h1>
    <p>We bake every morning. Bread is ready at <b>seven</b>! <span lang="de">Guten Appetit.</span> Enjoy it.</p>
    <p hidden>Hidden text.</p>
    <p style="display:none">Not shown.</p>
    <p aria-hidden="true">Decoration.</p>
    <script>var x = 1</script>
    <ul><li>Monday</li><li lang="tr">Salı</li></ul>
    <label>Name <input value="typed"></label>
  </main>`

describe('collectSentences', () => {
  beforeEach(() => {
    document.documentElement.lang = 'en'
    document.body.innerHTML = PAGE
  })

  it('reads visible text sentence by sentence, each block and language on its own', () => {
    const list = collectSentences(document, document.querySelector('main')!, null)
    expect(list.map((s) => [s.text, s.lang])).toEqual([
      ['Opening hours', 'en'],
      ['We bake every morning.', 'en'],
      ['Bread is ready at seven!', 'en'],
      ['Guten Appetit.', 'de'],
      ['Enjoy it.', 'en'],
      ['Monday', 'en'],
      ['Salı', 'tr'],
      ['Name', 'en'],
    ])
  })

  it('gives each sentence a range over the page text it came from', () => {
    const list = collectSentences(document, document.querySelector('main')!, null)
    for (const s of list) expect(s.range.toString().replace(/\s+/g, ' ')).toBe(s.text)
  })

  it('reads only the selected part of the text', () => {
    const p = document.querySelector('main p')!
    const range = document.createRange()
    range.setStart(p.firstChild!, 'We bake every '.length)
    range.setEnd(p.querySelector('b')!.firstChild!, 3)
    const list = collectSentences(document, range, null)
    expect(list.map((s) => s.text)).toEqual(['morning.', 'Bread is ready at sev'])
    expect(list[1].range.toString()).toBe('Bread is ready at sev')
  })

  it('leaves out the toolbar', () => {
    const host = document.createElement('div')
    host.textContent = 'Toolbar text.'
    document.body.append(host)
    expect(collectSentences(document, document.body, host).map((s) => s.text)).not.toContain('Toolbar text.')
  })

  it('has no language when neither the element nor the page says', () => {
    document.documentElement.removeAttribute('lang')
    expect(collectSentences(document, document.querySelector('h1')!, null)[0].lang).toBe('')
  })
})

describe('pickVoice', () => {
  const voices = [voice('en-GB'), voice('en_US'), voice('de-DE'), voice('tr-TR')]
  it('prefers the same region, then the same language', () => {
    expect(pickVoice(voices, 'en-US')?.lang).toBe('en_US')
    expect(pickVoice(voices, 'de-AT')?.lang).toBe('de-DE')
    expect(pickVoice(voices, 'TR')?.lang).toBe('tr-TR')
  })
  it('prefers a voice on the device to an online one', () => {
    const online = { ...voice('de-AT'), localService: false } as SpeechSynthesisVoice
    expect(pickVoice([online, voice('de-DE')], 'de-AT')?.lang).toBe('de-DE')
    expect(pickVoice([online], 'de-AT')).toBe(online)
  })
  it('finds nothing for a language without a voice', () => {
    expect(pickVoice(voices, 'fr')).toBeNull()
    expect(pickVoice(voices, '')).toBeNull()
  })
})

describe('Reader', () => {
  beforeEach(() => {
    document.documentElement.lang = 'en'
    document.body.innerHTML = '<main><p>One. Two.</p><p lang="tr">Üç.</p></main>'
  })
  afterEach(() => {
    delete (window as any).speechSynthesis
    delete (window as any).SpeechSynthesisUtterance
  })

  it('is supported only where the browser has speech synthesis', () => {
    expect(speechSupported(window)).toBe(false)
    fakeSpeech([])
    expect(speechSupported(window)).toBe(true)
  })

  it('reads sentence after sentence in each language, then stops', async () => {
    const { spoken, last } = fakeSpeech([voice('en-US'), voice('tr-TR')])
    const reader = new Reader(document, () => null)
    const states: string[] = []
    reader.events = { onState: (s) => states.push(s), onMissingVoices: vi.fn(), onEmpty: vi.fn(), onError: vi.fn() }
    reader.rate = 1.5
    await reader.start()
    expect(last()).toMatchObject({ text: 'One.', lang: 'en', rate: 1.5 })
    expect(last().voice?.lang).toBe('en-US')
    last().onend!()
    expect(last().text).toBe('Two.')
    last().onend!()
    expect(last()).toMatchObject({ text: 'Üç.', lang: 'tr' })
    expect(last().voice?.lang).toBe('tr-TR')
    last().onend!()
    expect(spoken).toHaveLength(3)
    expect(reader.state).toBe('idle')
    expect(states).toEqual(['playing', 'idle'])
  })

  it('pauses, resumes the same sentence and stops', async () => {
    const { synth, spoken, last } = fakeSpeech([voice('en-US')])
    const reader = new Reader(document, () => null)
    await reader.start()
    last().onend!()
    reader.pause()
    expect(reader.state).toBe('paused')
    expect(synth.cancel).toHaveBeenCalled()
    // The cancelled sentence's end event does not move on.
    spoken[1].onerror!({ error: 'interrupted' })
    spoken[1].onend!()
    expect(spoken).toHaveLength(2)
    reader.resume()
    expect(reader.state).toBe('playing')
    expect(last().text).toBe('Two.')
    expect(spoken).toHaveLength(3)
    reader.stop()
    expect(reader.state).toBe('idle')
    last().onend!()
    expect(spoken).toHaveLength(3)
  })

  it('says which languages have no voice and still reads them', async () => {
    const { last } = fakeSpeech([voice('en-US')])
    const reader = new Reader(document, () => null)
    const missing = vi.fn()
    reader.events = { onState: vi.fn(), onMissingVoices: missing, onEmpty: vi.fn(), onError: vi.fn() }
    await reader.start()
    expect(missing).toHaveBeenCalledWith(['tr'])
    last().onend!()
    last().onend!()
    expect(last()).toMatchObject({ text: 'Üç.', lang: 'tr', voice: null })
  })

  it('reports an engine error and stops', async () => {
    const { last } = fakeSpeech([voice('en-US')])
    const reader = new Reader(document, () => null)
    const onError = vi.fn()
    reader.events = { onState: vi.fn(), onMissingVoices: vi.fn(), onEmpty: vi.fn(), onError }
    await reader.start()
    last().onerror!({ error: 'synthesis-failed' })
    expect(onError).toHaveBeenCalled()
    expect(reader.state).toBe('idle')
  })

  it('reads the selected text rather than the whole page', async () => {
    const { spoken } = fakeSpeech([voice('en-US')])
    const range = document.createRange()
    range.selectNodeContents(document.querySelector('p[lang=tr]')!)
    document.getSelection()!.addRange(range)
    const reader = new Reader(document, () => null)
    await reader.start()
    expect(spoken.map((u) => u.text)).toEqual(['Üç.'])
    document.getSelection()!.removeAllRanges()
  })

  it('applies a new speed from the current sentence', async () => {
    const { last } = fakeSpeech([voice('en-US')])
    const reader = new Reader(document, () => null)
    await reader.start()
    reader.setRate(2)
    expect(last()).toMatchObject({ text: 'One.', rate: 2 })
  })
})

describe('reading controls', () => {
  beforeEach(() => {
    document.documentElement.lang = 'en'
    document.body.innerHTML = '<main><h1>Page</h1><p>Text. More text.</p></main>'
  })
  afterEach(() => {
    delete (window as any).speechSynthesis
    delete (window as any).SpeechSynthesisUtterance
    document.body.innerHTML = ''
  })

  function mount(reader: Reader | null, prefs = {}) {
    const onChange = vi.fn()
    const toolbar = new Toolbar(document, { ...DEFAULTS, ...prefs }, { position: 'right', onChange, reader })
    document.body.append(toolbar.host)
    const root = toolbar.host.shadowRoot!
    return { root, onChange, $: <T extends HTMLElement>(id: string) => root.getElementById(id) as T }
  }

  it('are left out when the browser cannot speak', () => {
    const { $ } = mount(null)
    expect($('r-play')).toBeNull()
    expect($('s-rate')).toBeNull()
  })

  it('start, pause, resume and stop with buttons that say what they do', async () => {
    const { spoken } = fakeSpeech([voice('en-US')])
    const reader = new Reader(document, () => null)
    const { $ } = mount(reader)
    const play = $<HTMLButtonElement>('r-play')
    expect(play.textContent).toBe(MESSAGES.en.start)
    play.click()
    await vi.waitFor(() => expect(spoken).toHaveLength(1))
    expect(play.textContent).toBe(MESSAGES.en.pause)
    play.click()
    expect(reader.state).toBe('paused')
    expect(play.textContent).toBe(MESSAGES.en.resume)
    play.click()
    expect(reader.state).toBe('playing')
    $('r-stop').click()
    expect(reader.state).toBe('idle')
    expect(play.textContent).toBe(MESSAGES.en.start)
  })

  it('moves focus to the play button when the panel is opened during reading', async () => {
    fakeSpeech([voice('en-US')])
    const reader = new Reader(document, () => null)
    const { root, $ } = mount(reader)
    await reader.start()
    $('launch').click()
    expect(root.activeElement?.id).toBe('r-play')
  })

  it('stores the speed and passes it to the reader', () => {
    fakeSpeech([])
    const reader = new Reader(document, () => null)
    const { $, onChange } = mount(reader, { rate: 4 })
    expect(reader.rate).toBe(RATES[4])
    const rate = $<HTMLSelectElement>('s-rate')
    expect(rate.value).toBe('4')
    rate.value = '1'
    rate.dispatchEvent(new Event('change'))
    expect(onChange).toHaveBeenLastCalledWith(expect.objectContaining({ rate: 1 }))
    expect(reader.rate).toBe(RATES[1])
  })

  it('names a missing voice in the toolbar language', async () => {
    fakeSpeech([voice('en-US')])
    document.body.innerHTML = '<main><p lang="de">Hallo.</p></main>'
    const reader = new Reader(document, () => null)
    const { root } = mount(reader, { lang: 'tr' })
    await reader.start()
    expect(root.querySelector('[role=status]')!.textContent).toContain('Almanca')
  })

  it('passes axe with the reading controls in every language', async () => {
    fakeSpeech([])
    for (const lang of ['en', 'tr', 'de', 'fr', 'es', 'it', 'nl', 'pt', 'pl'] as const) {
      document.body.innerHTML = '<main><h1>Page</h1><p>Text</p></main>'
      const { $ } = mount(new Reader(document, () => null), { lang })
      $('launch').click()
      const result = await axe.run(document.body, { rules: { 'color-contrast': { enabled: false } } })
      expect(result.violations.map((v) => v.id)).toEqual([])
    }
  })
})
