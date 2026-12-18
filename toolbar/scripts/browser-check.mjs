// Checks the built toolbar in a real browser on three test pages: a page of fixed HTML, a
// single-page app that renders and replaces its content with script, and a page with heavy
// styles of its own. For each page it
//   - opens the toolbar and changes every setting with the keyboard alone, and closes it again
//   - applies every setting, checks that the page changed, reloads and checks it is kept
//   - runs axe-core without the toolbar and with it (closed, open, every setting) and fails on
//     any violation that is not already on the page without the toolbar
//   - checks the panel at 320 px and that nothing but the page and the script was requested
//   - reads the page aloud through a recording stand-in for the speech engine (headless Chromium
//     has no voices): the language of each sentence, the highlight, the selection, and start,
//     pause, resume and stop with the keyboard; and checks that without speech synthesis the
//     reading controls are left out without an error
//
// Usage: npm run build && npm run check:browser [-- <screenshot directory>]
// Needs Chromium for playwright-core (npx playwright-core install chromium). BROWSER=firefox runs
// the same checks in Firefox (npx playwright-core install firefox).

import { createReadStream, existsSync, mkdirSync, readFileSync } from 'node:fs'
import { createServer } from 'node:http'
import { createRequire } from 'node:module'
import { join, resolve } from 'node:path'
import { chromium, firefox } from 'playwright-core'

const require = createRequire(import.meta.url)
const root = resolve(import.meta.dirname, '..')
const script = join(root, 'dist', 'eqlio-toolbar.js')
const pagesDir = join(root, 'test-pages')
const shots = process.argv[2] ? resolve(process.argv[2]) : undefined
const axeSource = readFileSync(require.resolve('axe-core/axe.min.js'), 'utf8')

if (!existsSync(script)) {
  console.error('Build the toolbar first: npm run build')
  process.exit(2)
}
if (shots) mkdirSync(shots, { recursive: true })

// --- static server: the test pages, the script, and the app's routes ------------------------

// The sign-language list of the test pages; its video addresses are relative to the list.
const signManifest = (origin) => ({
  version: 1,
  videos: [
    {
      id: 'v1',
      title: 'About this page',
      lang: 'ase',
      interpreter: 'Test Interpreter',
      transcript: 'Write to us or visit us.\nWe are open on weekdays.',
      duration: 3,
      sources: [{ src: 'videos/v1/original.webm', type: 'video/webm', height: null }],
      bindings: [
        { kind: 'page', url: `${origin}/sign.html` },
        { kind: 'section', url: `${origin}/sign.html`, heading: 'Opening hours' },
        { kind: 'document', url: `${origin}/files/form.pdf` },
        { kind: 'video', url: `${origin}/media/main.webm` },
      ],
    },
  ],
})

const server = createServer((request, response) => {
  const url = new URL(request.url, 'http://localhost')
  if (url.pathname === '/sign/manifest.json') {
    response.writeHead(200, { 'Content-Type': 'application/json' }).end(JSON.stringify(signManifest(origin)))
    return
  }
  if (url.pathname === '/sign/videos/v1/original.webm' || url.pathname === '/media/main.webm') {
    response.writeHead(200, { 'Content-Type': 'video/webm' })
    createReadStream(join(pagesDir, 'sign.webm')).pipe(response)
    return
  }
  let file
  if (url.pathname === '/eqlio-toolbar.js') file = script
  else if (url.pathname.startsWith('/spa/')) file = join(pagesDir, 'spa.html')
  else if (/^\/[a-z]+\.html$/.test(url.pathname)) file = join(pagesDir, url.pathname.slice(1))
  if (!file || !existsSync(file)) {
    response.writeHead(404).end()
    return
  }
  if (file.endsWith('.html')) {
    let html = readFileSync(file, 'utf8')
    // ?bare serves the page without the toolbar, for the baseline axe run.
    if (url.searchParams.has('bare')) html = html.replace(/<script src="\/eqlio-toolbar\.js"[^>]*><\/script>/, '')
    response.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }).end(html)
    return
  }
  response.writeHead(200, { 'Content-Type': 'text/javascript' })
  createReadStream(file).pipe(response)
})
await new Promise((done) => server.listen(0, '127.0.0.1', done))
const origin = `http://127.0.0.1:${server.address().port}`

// --- helpers ---------------------------------------------------------------------------------

const failures = []
let checks = 0
function check(ok, message) {
  checks++
  if (!ok) {
    failures.push(message)
    console.log(`  FAIL ${message}`)
  }
}

async function axe(page) {
  // Let animations that end (fades, slides) finish, so contrast is measured on the final state.
  await page.evaluate(() =>
    Promise.all(
      document
        .getAnimations()
        .filter((a) => a.effect?.getComputedTiming().endTime !== Infinity)
        .map((a) => a.finished.catch(() => undefined)),
    ),
  )
  if (!(await page.evaluate(() => 'axe' in window))) await page.evaluate(axeSource)
  const result = await page.evaluate(async () => {
    // eslint-disable-next-line no-undef
    const r = await axe.run(document, { resultTypes: ['violations'] })
    // Elements are compared by their markup, not by axe's selector: a selector that was unique
    // before the toolbar's element was added (such as "div") is reported differently after.
    // Inline styles are left out, since the text size setting sets them.
    return r.violations.flatMap((v) =>
      v.nodes.map((n) => `${v.id} ${n.html.replace(/ style="[^"]*"/g, '')} @ ${JSON.stringify(n.target)}`),
    )
  })
  return new Set(result)
}

function newViolations(baseline, now) {
  const seen = new Set([...baseline].map((key) => key.split(' @ ')[0]))
  return [...now].filter((key) => !seen.has(key.split(' @ ')[0]))
}

/** Where focus is: "tb:<id>" inside the toolbar, otherwise the tag name. */
const focus = (page) =>
  page.evaluate(() => {
    const host = document.getElementById('eqlio-toolbar')
    const el = document.activeElement
    return el === host ? `tb:${host.shadowRoot.activeElement?.id ?? ''}` : (el?.tagName ?? '')
  })

const control = (page, id) =>
  page.evaluate((id) => {
    const el = document.getElementById('eqlio-toolbar').shadowRoot.getElementById(id)
    return el.type === 'checkbox' || el.type === 'radio' ? el.checked : el.value
  }, id)

const panelOpen = (page) =>
  page.evaluate(() => !document.getElementById('eqlio-toolbar').shadowRoot.getElementById('panel').hidden)

const stored = (page) => page.evaluate(() => JSON.parse(localStorage.getItem('eqlio-toolbar') ?? 'null'))

async function shot(page, name, label) {
  if (shots) await page.screenshot({ path: join(shots, `${name}-${label}.png`) })
}

/** Computed values the settings change, read from a paragraph, a link and an animated element. */
const probe = (page, sel) =>
  page.evaluate((sel) => {
    const p = document.querySelector(sel.text)
    const a = document.querySelector(sel.link)
    const anim = document.querySelector(sel.anim)
    const s = getComputedStyle(p)
    return {
      size: parseFloat(s.fontSize),
      letter: s.letterSpacing,
      word: s.wordSpacing,
      line: s.lineHeight,
      font: s.fontFamily,
      color: s.color,
      bodyBg: getComputedStyle(document.body).backgroundColor,
      filter: getComputedStyle(document.documentElement).filter,
      linkBg: getComputedStyle(a).backgroundColor,
      linkColor: getComputedStyle(a).color,
      anim: parseFloat(getComputedStyle(anim).animationDuration),
    }
  }, sel)

// --- the pages ---------------------------------------------------------------------------------

// `foreign` is a passage in another language than the page, marked with its own lang attribute.
const pages = [
  { name: 'static', path: '/static.html', lang: 'en', sel: { text: 'main p', link: 'main a[href]', anim: '.badge' }, foreign: { lang: 'tr', text: 'ekşi mayalı ekmek' } },
  { name: 'spa', path: '/spa.html', lang: 'tr', sel: { text: 'main p', link: 'main a[href]', anim: '.top' }, spa: true, foreign: { lang: 'en', text: 'Books in English are on the top shelf.' } },
  { name: 'heavy', path: '/heavy.html', lang: 'de', sel: { text: 'main p', link: 'main a[href]', anim: '.ticker span' }, foreign: { lang: 'en', text: 'Slow travel, warm welcome.' } },
  { name: 'french', path: '/french.html', lang: 'fr', sel: { text: 'main p', link: 'main a[href]', anim: '.badge' }, foreign: { lang: 'en', text: 'sourdough bread' } },
  { name: 'spanish', path: '/spanish.html', lang: 'es', sel: { text: 'main p', link: 'main a[href]', anim: '.badge' }, foreign: { lang: 'en', text: 'sourdough bread' } },
  { name: 'italian', path: '/italian.html', lang: 'it', sel: { text: 'main p', link: 'main a[href]', anim: '.badge' }, foreign: { lang: 'en', text: 'sourdough bread' } },
  { name: 'dutch', path: '/dutch.html', lang: 'nl', sel: { text: 'main p', link: 'main a[href]', anim: '.badge' }, foreign: { lang: 'en', text: 'sourdough bread' } },
  { name: 'portuguese', path: '/portuguese.html', lang: 'pt', sel: { text: 'main p', link: 'main a[href]', anim: '.badge' }, foreign: { lang: 'en', text: 'sourdough bread' } },
  { name: 'polish', path: '/polish.html', lang: 'pl', sel: { text: 'main p', link: 'main a[href]', anim: '.badge' }, foreign: { lang: 'en', text: 'sourdough bread' } },
]

/**
 * Replaces the browser's speech engine with one that records what it is asked to say and finishes
 * a sentence only when the check says so. Voices for en-US, tr-TR and de-DE are installed.
 */
function fakeSpeech() {
  const log = []
  let current = null
  const voices = ['en-US', 'tr-TR', 'de-DE', 'fr-FR', 'es-ES', 'it-IT', 'nl-NL', 'pt-PT', 'pl-PL'].map((lang) => ({ lang, name: `Test ${lang}`, localService: true, default: false, voiceURI: lang }))
  class Utterance {
    constructor(text) {
      Object.assign(this, { text, lang: '', voice: null, rate: 1, onend: null, onerror: null })
    }
  }
  const synth = {
    getVoices: () => voices,
    speak(u) {
      log.push({ text: u.text, lang: u.lang, voice: u.voice?.lang ?? null, rate: u.rate })
      current = u
    },
    cancel() {
      const u = current
      current = null
      u?.onerror?.({ error: 'interrupted' })
    },
    pause() {},
    resume() {},
    addEventListener() {},
    removeEventListener() {},
  }
  Object.defineProperty(window, 'speechSynthesis', { value: synth, configurable: true })
  Object.defineProperty(window, 'SpeechSynthesisUtterance', { value: Utterance, configurable: true })
  window.__speech = {
    log,
    end() {
      const u = current
      current = null
      u?.onend?.()
    },
  }
}

function noSpeech() {
  delete window.speechSynthesis
  delete window.SpeechSynthesisUtterance
}

const said = (page) => page.evaluate(() => window.__speech.log.slice())
const endSentence = (page) => page.evaluate(() => window.__speech.end())
const highlighted = (page) =>
  page.evaluate(() => {
    const h = CSS.highlights.get('eqlio-reading')
    return h ? [...h][0].toString().replace(/\s+/g, ' ') : null
  })
const playLabel = (page) => page.evaluate(() => document.getElementById('eqlio-toolbar').shadowRoot.getElementById('r-play').textContent)

async function readingChecks(def, baseline) {
  const context = await browser.newContext({ viewport: { width: 1280, height: 800 } })
  await context.addInitScript(fakeSpeech)
  const page = await context.newPage()
  const errors = []
  page.on('pageerror', (e) => errors.push(String(e)))
  await page.goto(`${origin}${def.path}`)
  await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
  check((await said(page)).length === 0, `${def.name}: reading does not start on its own`)

  // Keyboard: open the panel and reach the play button.
  let tabs = 0
  while ((await focus(page)) !== 'tb:launch' && tabs++ < 80) await page.keyboard.press('Tab')
  await page.keyboard.press('Enter')
  tabs = 0
  while ((await focus(page)) !== 'tb:r-play' && tabs++ < 30) await page.keyboard.press('Tab')
  check((await focus(page)) === 'tb:r-play', `${def.name}: Tab reaches the read aloud button`)
  const labels = { start: await playLabel(page) }
  await page.keyboard.press('Enter')
  await page.waitForFunction(() => window.__speech.log.length > 0)
  const first = (await said(page))[0]
  check(first.lang === def.lang && first.voice?.startsWith(def.lang), `${def.name}: the first sentence is read in the page language (${JSON.stringify(first)})`)
  check((await highlighted(page)) === first.text, `${def.name}: the sentence being read is highlighted (${await highlighted(page)})`)
  labels.playing = await playLabel(page)
  check(labels.playing !== labels.start, `${def.name}: the play button turns into pause (${labels.playing})`)
  const v = newViolations(baseline, await axe(page))
  check(v.length === 0, `${def.name}: no new axe violations while reading: ${v.join(', ')}`)
  await shot(page, def.name, '40-reading')

  // Pause with the keyboard: the sentence stops and nothing new is said.
  await page.keyboard.press('Enter')
  const afterPause = (await said(page)).length
  labels.paused = await playLabel(page)
  check(labels.paused !== labels.playing && labels.paused !== labels.start, `${def.name}: Enter pauses (${labels.paused})`)
  await endSentence(page)
  check((await said(page)).length === afterPause, `${def.name}: nothing is read while paused`)
  // Resume: the paused sentence starts again.
  await page.keyboard.press('Space')
  const resumed = await said(page)
  check(resumed.length === afterPause + 1 && resumed.at(-1).text === first.text, `${def.name}: Space resumes the same sentence (${JSON.stringify(resumed.at(-1))})`)
  check((await playLabel(page)) === labels.playing, `${def.name}: the button says pause again`)

  // Read to the end: every sentence in the right language, the foreign passage in its own.
  for (let i = 0; i < 200 && (await playLabel(page)) !== labels.start; i++) await endSentence(page)
  check((await playLabel(page)) === labels.start, `${def.name}: reading stops after the last sentence`)
  check((await highlighted(page)) === null, `${def.name}: the highlight goes when reading ends`)
  const all = await said(page)
  const foreign = all.find((u) => u.text === def.foreign.text)
  check(foreign && foreign.lang === def.foreign.lang && foreign.voice?.startsWith(def.foreign.lang), `${def.name}: the ${def.foreign.lang} passage is read with a ${def.foreign.lang} voice (${JSON.stringify(foreign)})`)
  const wrong = all.filter((u) => u.text !== def.foreign.text && u.lang !== def.lang)
  check(wrong.length === 0, `${def.name}: the rest is read in ${def.lang}: ${JSON.stringify(wrong)}`)
  check(!all.some((u) => /Display preferences|Görünüm tercihleri|Anzeigeeinstellungen/.test(u.text)), `${def.name}: the toolbar's own text is not read`)

  // Stop with the keyboard.
  await page.keyboard.press('Enter')
  await page.keyboard.press('Tab')
  check((await focus(page)) === 'tb:r-stop', `${def.name}: Tab reaches the stop button`)
  const beforeStop = (await said(page)).length
  await page.keyboard.press('Enter')
  check((await playLabel(page)) === labels.start && (await highlighted(page)) === null, `${def.name}: Enter on stop stops reading`)
  await endSentence(page)
  check((await said(page)).length === beforeStop, `${def.name}: nothing is read after stop`)

  // Escape closes the panel during reading; opening it again goes straight to the play button.
  await page.keyboard.press('Shift+Tab')
  await page.keyboard.press('Enter')
  await page.keyboard.press('Escape')
  await page.keyboard.press('Enter')
  check((await focus(page)) === 'tb:r-play', `${def.name}: reopening the panel during reading focuses the play button (${await focus(page)})`)
  await page.keyboard.press('Tab')
  await page.keyboard.press('Enter')

  // A selection on the page is read instead of the whole content, also after clicking the toolbar.
  await page.evaluate((text) => {
    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT)
    for (let n = walker.nextNode(); n; n = walker.nextNode()) {
      const at = n.data.indexOf(text)
      if (at >= 0) {
        const r = document.createRange()
        r.setStart(n, at)
        r.setEnd(n, at + text.length)
        getSelection().removeAllRanges()
        getSelection().addRange(r)
        return
      }
    }
  }, def.foreign.text)
  const beforeSel = (await said(page)).length
  await page.click('#eqlio-toolbar >> #r-play')
  await page.waitForFunction((n) => window.__speech.log.length > n, beforeSel)
  const sel = (await said(page)).slice(beforeSel)
  check(sel[0].text === def.foreign.text && sel[0].lang === def.foreign.lang, `${def.name}: a selection is read on its own, in its language (${JSON.stringify(sel[0])})`)
  await endSentence(page)
  check((await playLabel(page)) === labels.start, `${def.name}: reading a selection ends after it`)
  check(errors.length === 0, `${def.name}: no script errors while reading: ${errors.join(', ')}`)
  await context.close()
}

/** Without speech synthesis there are no reading controls and no errors. */
async function unsupportedCheck(def) {
  const context = await browser.newContext()
  await context.addInitScript(noSpeech)
  const page = await context.newPage()
  const errors = []
  page.on('pageerror', (e) => errors.push(String(e)))
  await page.goto(`${origin}${def.path}`)
  await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
  const state = await page.evaluate(() => {
    const r = document.getElementById('eqlio-toolbar').shadowRoot
    r.getElementById('launch').click()
    return { speech: 'speechSynthesis' in window, play: !!r.getElementById('r-play'), rate: !!r.getElementById('s-rate'), text: !!r.getElementById('s-text') }
  })
  check(!state.speech && !state.play && !state.rate && state.text, `${def.name}: without speech synthesis the reading controls are left out (${JSON.stringify(state)})`)
  check(errors.length === 0, `${def.name}: no script errors without speech synthesis: ${errors.join(', ')}`)
  await context.close()
}

/** With the real engine and no voices installed, starting must not break the page. */
async function noVoicesCheck(def) {
  const context = await browser.newContext()
  const page = await context.newPage()
  const errors = []
  page.on('pageerror', (e) => errors.push(String(e)))
  await page.goto(`${origin}${def.path}`)
  await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
  await page.click('#eqlio-toolbar >> #launch')
  await page.click('#eqlio-toolbar >> #r-play')
  await page.waitForTimeout(2000)
  const status = await page.evaluate(() => document.getElementById('eqlio-toolbar').shadowRoot.querySelector('[role=status]').textContent)
  check(status.length > 0, `${def.name}: with no voices installed the visitor is told (${status})`)
  await page.click('#eqlio-toolbar >> #r-stop')
  check(errors.length === 0, `${def.name}: no script errors with the real engine and no voices: ${errors.join(', ')}`)
  await context.close()
}

/** One setting at a time at its strongest, with the check that it took effect. */
const settings = [
  ['text', { text: 5 }, (b, n) => Math.abs(n.size - b.size * 2) < 1],
  ['letter', { letter: 3 }, (b, n) => Math.abs(parseFloat(n.letter) - 0.2 * n.size) < 0.2],
  ['word', { word: 3 }, (b, n) => Math.abs(parseFloat(n.word) - 0.32 * n.size) < 0.2],
  ['line', { line: 3 }, (b, n) => Math.abs(parseFloat(n.line) - 2.2 * n.size) < 0.5],
  ['font', { font: true }, (b, n) => /^"?Atkinson Hyperlegible/.test(n.font)],
  ['contrast', { color: 'contrast' }, (b, n) => n.bodyBg === 'rgb(0, 0, 0)' && n.color === 'rgb(255, 255, 255)' && n.linkColor === 'rgb(255, 255, 0)'],
  ['dark', { color: 'dark' }, (b, n) => n.filter.includes('invert(1)')],
  ['grayscale', { color: 'grayscale' }, (b, n) => n.filter.includes('grayscale(1)')],
  ['links', { links: true }, (b, n) => n.linkBg === 'rgb(255, 255, 0)'],
  ['motion', { motion: true }, (b, n) => n.anim < 0.01],
  ['guide', { guide: true }, () => true],
]

// --- sign-language videos -------------------------------------------------------------------
// The panel offers the videos that belong to the page (and none on a page without one); the
// player window is used with the keyboard alone, does not play by itself, follows a video of the
// page, passes axe, and nothing is requested from anywhere but the site.

/** Where focus is inside the player window: its control's label, or null outside it. */
const windowFocus = (page) =>
  page.evaluate(() => {
    const host = document.getElementById('eqlio-sign-window')
    if (!host || document.activeElement !== host) return null
    const el = host.shadowRoot.activeElement
    return el ? el.getAttribute('aria-label') ?? el.textContent.trim() : null
  })

const signVideo = (page) =>
  page.evaluate(() => {
    const v = document.getElementById('eqlio-sign-window')?.shadowRoot.querySelector('video')
    return v ? { paused: v.paused, time: v.currentTime, rate: v.playbackRate, ready: v.readyState, autoplay: v.autoplay } : null
  })

async function signChecks() {
  console.log('sign language (/sign.html)')
  const context = await browser.newContext({ viewport: { width: 1280, height: 800 }, reducedMotion: 'reduce' })
  const requests = []
  context.on('request', (r) => requests.push(r.url()))
  const page = await context.newPage()
  const errors = []
  page.on('pageerror', (e) => errors.push(String(e)))

  await page.goto(`${origin}/sign.html?bare`)
  const baseline = await axe(page)
  await page.goto(`${origin}/sign.html`)
  await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
  await page.waitForFunction(() => document.getElementById('eqlio-toolbar').shadowRoot.querySelectorAll('.signs button').length > 0, null, { timeout: 5000 }).catch(() => undefined)
  const labels = await page.evaluate(() => [...document.getElementById('eqlio-toolbar').shadowRoot.querySelectorAll('.signs button')].map((b) => b.textContent))
  check(labels.length === 4, `sign: the panel offers the page, the section, the document and the video (${JSON.stringify(labels)})`)

  // Keyboard only: Tab to the launcher, open, open the first video.
  for (let i = 0; i < 30 && (await focus(page)) !== 'tb:launch'; i++) await page.keyboard.press('Tab')
  check((await focus(page)) === 'tb:launch', 'sign: Tab reaches the launcher')
  await page.keyboard.press('Enter')
  check((await focus(page)) === 'tb:sl-0', `sign: opening the panel focuses the first sign-language video (${await focus(page)})`)
  await page.keyboard.press('Enter')
  await page.waitForSelector('#eqlio-sign-window', { state: 'attached' })
  check((await windowFocus(page)) === 'Move', `sign: the window opens with focus on its move button (${await windowFocus(page)})`)
  await page.waitForFunction(() => document.getElementById('eqlio-sign-window').shadowRoot.querySelector('video').readyState >= 1, null, { timeout: 5000 }).catch(() => undefined)
  const before = await signVideo(page)
  check(before && before.paused && before.time === 0 && !before.autoplay, `sign: the video does not play by itself (${JSON.stringify(before)})`)
  check(before && before.ready >= 1, `sign: the video loads (${JSON.stringify(before)})`)
  check(await page.evaluate(() => document.getAnimations().length === 0), 'sign: no animations with reduced motion')

  const box = () => page.evaluate(() => {
    const r = document.getElementById('eqlio-sign-window').shadowRoot.querySelector('.win').getBoundingClientRect()
    return { left: r.left, top: r.top, width: r.width, bottom: r.bottom, right: r.right }
  })
  const start = await box()
  check(start.left >= 0 && start.right <= 1280 && start.top >= 0 && start.bottom <= 800, `sign: the window opens inside the viewport (${JSON.stringify(start)})`)
  await page.keyboard.press('ArrowLeft')
  await page.keyboard.press('Shift+ArrowUp')
  const moved = await box()
  check(Math.round(start.left - moved.left) === 16 && Math.round(start.top - moved.top) === 64, `sign: the arrow keys move the window (${JSON.stringify(moved)})`)
  await page.keyboard.press('Enter')
  const cornered = await box()
  check(cornered.left !== moved.left || cornered.top !== moved.top, 'sign: a press on the move button moves the window to the next corner')

  // Drag with the pointer.
  const handle = await page.evaluate(() => {
    const r = document.getElementById('eqlio-sign-window').shadowRoot.querySelector('.move').getBoundingClientRect()
    return { x: r.left + r.width / 2, y: r.top + r.height / 2 }
  })
  await page.mouse.move(handle.x, handle.y)
  await page.mouse.down()
  await page.mouse.move(handle.x + 60, handle.y + 40, { steps: 5 })
  await page.mouse.up()
  const dragged = await box()
  check(Math.abs(dragged.left - cornered.left - 60) < 2 || Math.abs(dragged.top - cornered.top - 40) < 2, `sign: the window can be dragged (${JSON.stringify(dragged)})`)

  const order = []
  for (let i = 0; i < 7; i++) {
    await page.keyboard.press('Tab')
    order.push(await windowFocus(page))
  }
  check(JSON.stringify(order) === JSON.stringify(['Close the video', 'Play', '1 ×', 'Full screen', 'Written text', 'Resize', null]) ||
    JSON.stringify(order.slice(0, 6)) === JSON.stringify(['Close the video', 'Play', '0.5 ×0.75 ×1 ×1.25 ×1.5 ×2 ×', 'Full screen', 'Written text', 'Resize']),
    `sign: Tab goes through every control of the window in order (${JSON.stringify(order)})`)

  // Back to the controls with Shift+Tab, all with the keyboard.
  const back = async (label) => {
    for (let i = 0; i < 10 && (await windowFocus(page)) !== label && !(label === 'speed' && (await windowFocus(page))?.includes('×')); i++) await page.keyboard.press('Shift+Tab')
  }
  await back('Resize')
  const width = (await box()).width
  await page.keyboard.press('ArrowRight')
  check(Math.round((await box()).width - width) === 16, 'sign: the arrow keys resize the window')
  await page.keyboard.press('Enter')
  check(Math.round((await box()).width) !== Math.round(width + 16), 'sign: a press on the size button steps to the next size')
  await back('Written text')
  await page.keyboard.press('Enter')
  check(await page.evaluate(() => document.getElementById('eqlio-sign-window').shadowRoot.querySelector('details').open), 'sign: Enter opens the written text')
  await back('speed')
  await page.keyboard.press('ArrowDown')
  check((await signVideo(page)).rate === 1.25, `sign: the speed changes with the keyboard (${(await signVideo(page)).rate})`)
  await back('Play')
  await page.keyboard.press('Enter')
  await page.waitForTimeout(600)
  const playing = await signVideo(page)
  check(!playing.paused && playing.time > 0, `sign: Enter plays the video (${JSON.stringify(playing)})`)
  check((await windowFocus(page)) === 'Pause', 'sign: the play button then says Pause')
  await page.keyboard.press('Space')
  check((await signVideo(page)).paused, 'sign: Space pauses it')

  const withWindow = newViolations(baseline, await axe(page))
  check(withWindow.length === 0, `sign: no new axe violations with the panel and the player open: ${withWindow.join(', ')}`)
  await shot(page, 'sign', '10-window')

  await page.keyboard.press('Escape')
  check(!(await page.evaluate(() => !!document.getElementById('eqlio-sign-window'))), 'sign: Escape closes the window')
  check((await focus(page)) === 'tb:launch', `sign: focus goes back to the toolbar (${await focus(page)})`)

  // The video binding plays along with the page's video.
  await page.evaluate(() => {
    const r = document.getElementById('eqlio-toolbar').shadowRoot
    if (r.getElementById('panel').hidden) r.getElementById('launch').click()
    r.getElementById('sl-3').click()
  })
  await page.waitForSelector('#eqlio-sign-window', { state: 'attached' })
  await page.evaluate(() => document.querySelector('main video').play())
  await page.waitForTimeout(800)
  const along = await signVideo(page)
  const main = await page.evaluate(() => ({ paused: document.querySelector('main video').paused, time: document.querySelector('main video').currentTime }))
  check(!along.paused && Math.abs(along.time - main.time) < 0.6, `sign: the video plays along with the page's video (${JSON.stringify({ along, main })})`)
  await page.evaluate(() => document.querySelector('main video').pause())
  await page.waitForTimeout(100)
  check((await signVideo(page)).paused, 'sign: and pauses with it')

  // In dark mode the player is turned back, so the video keeps its colours.
  await page.evaluate(() => localStorage.setItem('eqlio-toolbar', JSON.stringify({ color: 'dark' })))
  await page.reload()
  await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
  await page.waitForFunction(() => document.getElementById('eqlio-toolbar').shadowRoot.querySelectorAll('.signs button').length > 0, null, { timeout: 5000 }).catch(() => undefined)
  await page.evaluate(() => {
    const r = document.getElementById('eqlio-toolbar').shadowRoot
    r.getElementById('launch').click()
    r.getElementById('sl-0').click()
  })
  const filter = await page.evaluate(() => getComputedStyle(document.getElementById('eqlio-sign-window')).filter)
  check(filter.includes('invert(1)'), `sign: the window is turned back in dark mode (${filter})`)
  const darkBox = await box()
  check(darkBox.left >= 0 && darkBox.right <= 1280 && darkBox.top >= 0 && darkBox.bottom <= 800, `sign: the window stays in the viewport in dark mode (${JSON.stringify(darkBox)})`)
  await page.evaluate(() => localStorage.removeItem('eqlio-toolbar'))

  // 320 px.
  await page.setViewportSize({ width: 320, height: 640 })
  await page.reload()
  await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
  await page.waitForFunction(() => document.getElementById('eqlio-toolbar').shadowRoot.querySelectorAll('.signs button').length > 0, null, { timeout: 5000 }).catch(() => undefined)
  await page.evaluate(() => {
    const r = document.getElementById('eqlio-toolbar').shadowRoot
    r.getElementById('launch').click()
    r.getElementById('sl-0').click()
  })
  const narrow = await box()
  check(narrow.left >= 0 && narrow.right <= 320 && narrow.top >= 0 && narrow.bottom <= 640, `sign: the window fits at 320 px (${JSON.stringify(narrow)})`)
  check((await page.evaluate(() => document.scrollingElement.scrollWidth)) <= 320, 'sign: no sideways scrolling at 320 px')
  const narrowViolations = newViolations(baseline, await axe(page))
  check(narrowViolations.length === 0, `sign: no new axe violations at 320 px: ${narrowViolations.join(', ')}`)
  await shot(page, 'sign', '20-320px')

  // A page without a video gets no sign-language button.
  await page.setViewportSize({ width: 1280, height: 800 })
  await page.goto(`${origin}/signless.html`)
  await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
  await page.waitForTimeout(500)
  check(await page.evaluate(() => !document.getElementById('eqlio-toolbar').shadowRoot.querySelector('.signs')), 'sign: a page without a video has no sign-language button')

  // The player placed in a page, without the toolbar.
  await page.goto(`${origin}/signembed.html?bare`)
  const embedBaseline = await axe(page)
  await page.goto(`${origin}/signembed.html`)
  await page.waitForFunction(() => document.querySelector('[data-eqlio-sign-video] > div')?.shadowRoot?.querySelector('video'), null, { timeout: 5000 }).catch(() => undefined)
  const embed = await page.evaluate(() => {
    const r = document.querySelector('[data-eqlio-sign-video] > div')?.shadowRoot
    return { toolbar: !!document.getElementById('eqlio-toolbar'), title: r?.querySelector('h2')?.textContent, play: r?.querySelector('.btn')?.textContent }
  })
  check(!embed.toolbar && embed.title === 'Gebärdensprache: About this page' && embed.play === 'Abspielen', `sign: the placed player shows without the toolbar, in the page's language (${JSON.stringify(embed)})`)
  await page.keyboard.press('Tab')
  const embedFocus = await page.evaluate(() => document.querySelector('[data-eqlio-sign-video] > div').shadowRoot.activeElement?.textContent)
  check(embedFocus === 'Abspielen', `sign: Tab reaches the placed player's play button (${embedFocus})`)
  const embedViolations = newViolations(embedBaseline, await axe(page))
  check(embedViolations.length === 0, `sign: no new axe violations with the placed player: ${embedViolations.join(', ')}`)
  await shot(page, 'sign', '30-placed')

  // Nothing but the site: its pages, the script, the list and the videos.
  const allowed = ['/sign.html', '/signless.html', '/signembed.html', '/eqlio-toolbar.js', '/sign/manifest.json', '/sign/videos/v1/original.webm', '/media/main.webm']
  const other = requests.filter((u) => {
    const url = new URL(u)
    return !(url.origin === origin && allowed.includes(url.pathname))
  })
  check(other.length === 0, `sign: nothing outside the site is requested: ${other.join(', ')}`)
  check((await context.cookies()).length === 0, 'sign: no cookies')
  check(errors.length === 0, `sign: no script errors: ${errors.join(', ')}`)
  console.log(`  ${requests.length} requests: ${[...new Set(requests.map((u) => new URL(u).pathname))].join(', ')}`)
  await context.close()
}

const browser = await (process.env.BROWSER === 'firefox' ? firefox : chromium).launch()
try {
  for (const def of process.env.ONLY === 'sign' ? [] : pages) {
    console.log(`${def.name} (${def.path})`)
    const context = await browser.newContext({ viewport: { width: 1280, height: 800 } })
    const requests = []
    context.on('request', (r) => requests.push(r.url()))
    const page = await context.newPage()
    const errors = []
    page.on('pageerror', (e) => errors.push(String(e)))

    // Baseline: the page without the toolbar.
    await page.goto(`${origin}${def.path}?bare`)
    const baseline = await axe(page)
    if (process.env.DEBUG) console.log([...baseline])
    const base = await probe(page, def.sel)

    // With the toolbar, closed.
    await page.goto(`${origin}${def.path}`)
    await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
    check((await page.evaluate(() => document.getElementById('eqlio-toolbar').lang)) === def.lang, `${def.name}: toolbar language follows the page (${def.lang})`)
    check(newViolations(baseline, await axe(page)).length === 0, `${def.name}: no new axe violations with the toolbar closed: ${newViolations(baseline, await axe(page))}`)
    await shot(page, def.name, '00-closed')

    // --- keyboard only ---
    let tabs = 0
    while ((await focus(page)) !== 'tb:launch' && tabs++ < 80) await page.keyboard.press('Tab')
    check((await focus(page)) === 'tb:launch', `${def.name}: the launcher is reached with Tab`)
    await page.keyboard.press('Enter')
    check(await panelOpen(page), `${def.name}: Enter opens the panel`)
    check((await focus(page)) === 'tb:s-text', `${def.name}: focus moves into the panel (${await focus(page)})`)
    const open = newViolations(baseline, await axe(page))
    check(open.length === 0, `${def.name}: no new axe violations with the panel open: ${open.join(', ')}`)
    await shot(page, def.name, '01-open')

    for (const id of ['s-text', 's-letter', 's-word', 's-line']) {
      check((await focus(page)) === `tb:${id}`, `${def.name}: Tab reaches ${id} (${await focus(page)})`)
      await page.keyboard.press('ArrowDown')
      check((await control(page, id)) === '1', `${def.name}: ArrowDown changes ${id}`)
      await page.keyboard.press('Tab')
    }
    check((await focus(page)) === 'tb:c-default', `${def.name}: Tab reaches the colour modes (${await focus(page)})`)
    for (const mode of ['contrast', 'dark', 'grayscale']) {
      await page.keyboard.press('ArrowDown')
      check((await control(page, `c-${mode}`)) === true, `${def.name}: arrow key selects ${mode}`)
      check((await stored(page))?.color === mode, `${def.name}: ${mode} is stored`)
    }
    await page.keyboard.press('Tab')
    for (const id of ['t-font', 't-links', 't-motion', 't-guide']) {
      check((await focus(page)) === `tb:${id}`, `${def.name}: Tab reaches ${id} (${await focus(page)})`)
      await page.keyboard.press('Space')
      check((await control(page, id)) === true, `${def.name}: Space switches ${id} on`)
      await page.keyboard.press('Tab')
    }
    for (const id of ['r-play', 'r-stop', 's-rate']) {
      check((await focus(page)) === `tb:${id}`, `${def.name}: Tab reaches ${id} (${await focus(page)})`)
      await page.keyboard.press('Tab')
    }
    const all = await stored(page)
    check(all?.text === 1 && all.letter === 1 && all.word === 1 && all.line === 1 && all.font && all.links && all.motion && all.guide, `${def.name}: every setting is stored: ${JSON.stringify(all)}`)
    await page.mouse.move(400, 300)
    const allOn = newViolations(baseline, await axe(page))
    check(allOn.length === 0, `${def.name}: no new axe violations with every setting on: ${allOn.join(', ')}`)
    await shot(page, def.name, '02-keyboard-all-settings')

    check((await focus(page)) === 'tb:s-lang', `${def.name}: Tab reaches the language (${await focus(page)})`)
    const langBefore = await control(page, 's-lang')
    await page.keyboard.press(langBefore === 'pl' ? 'ArrowUp' : 'ArrowDown')
    const langAfter = await control(page, 's-lang')
    check(langAfter !== langBefore, `${def.name}: an arrow key changes the toolbar language`)
    check((await page.evaluate(() => document.getElementById('eqlio-toolbar').lang)) === langAfter, `${def.name}: the toolbar is shown in ${langAfter}`)
    check((await focus(page)) === 'tb:s-lang', `${def.name}: focus stays on the language after the change`)
    await page.keyboard.press('Tab')
    check((await focus(page)) === 'tb:reset', `${def.name}: Tab reaches reset`)
    await page.keyboard.press('Enter')
    const afterReset = await stored(page)
    check(afterReset && Object.keys(afterReset).length && afterReset.text === 0 && afterReset.color === 'default' && !afterReset.guide && afterReset.lang === langAfter, `${def.name}: reset clears every setting but the chosen language: ${JSON.stringify(afterReset)}`)
    check(Math.abs((await probe(page, def.sel)).size - base.size) < 0.5, `${def.name}: reset puts the text size back`)
    const status = await page.evaluate(() => document.getElementById('eqlio-toolbar').shadowRoot.querySelector('[role=status]').textContent)
    check(status.length > 0, `${def.name}: reset is announced`)
    await page.keyboard.press('Escape')
    check(!(await panelOpen(page)), `${def.name}: Escape closes the panel`)
    check((await focus(page)) === 'tb:launch', `${def.name}: focus returns to the launcher`)
    await page.keyboard.press('Space')
    check(await panelOpen(page), `${def.name}: Space opens the panel again`)
    await page.keyboard.press('Shift+Tab')
    check((await focus(page)) === 'tb:close', `${def.name}: Shift+Tab reaches the close button`)
    await page.keyboard.press('Enter')
    check(!(await panelOpen(page)) && (await focus(page)) === 'tb:launch', `${def.name}: the close button closes the panel`)

    // --- every setting on its own, kept after a reload ---
    for (const [label, prefs, ok] of settings) {
      await page.evaluate((p) => localStorage.setItem('eqlio-toolbar', JSON.stringify(p)), prefs)
      await page.reload()
      await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
      await page.waitForTimeout(50)
      const now = await probe(page, def.sel)
      check(ok(base, now), `${def.name}: ${label} takes effect after a reload (${JSON.stringify(now)})`)
      const key = Object.keys(prefs)[0]
      const shown = await page.evaluate((key) => {
        const r = document.getElementById('eqlio-toolbar').shadowRoot
        return key === 'color' ? [...r.querySelectorAll('input[name=color]')].find((i) => i.checked)?.value : (r.getElementById(`s-${key}`) ?? r.getElementById(`t-${key}`))[r.getElementById(`s-${key}`) ? 'value' : 'checked']
      }, key)
      check(String(shown) === String(prefs[key]), `${def.name}: the panel shows the kept ${label} setting (${shown})`)
      if (label === 'guide') {
        await page.mouse.move(300, 250)
        await page.mouse.move(320, 260)
        const top = await page.evaluate(() => {
          const g = document.getElementById('eqlio-toolbar').shadowRoot.querySelector('.guide')
          return g.hidden ? null : g.getBoundingClientRect().top
        })
        check(top !== null && Math.abs(top - 254) < 10, `${def.name}: the reading guide follows the pointer (${top})`)
      }
      const v = newViolations(baseline, await axe(page))
      check(v.length === 0, `${def.name}: no new axe violations with ${label}: ${v.join(', ')}`)
      await shot(page, def.name, `10-${label}`)
    }

    // --- single-page app: new content gets the text size too, and the toolbar stays ---
    if (def.spa) {
      await page.evaluate(() => localStorage.setItem('eqlio-toolbar', JSON.stringify({ text: 5 })))
      await page.reload()
      await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
      await page.click('a[href="/spa/about"]')
      await page.click('#more')
      await page.waitForTimeout(100)
      const sizes = await page.evaluate(() => [parseFloat(getComputedStyle(document.querySelector('main p')).fontSize), parseFloat(getComputedStyle(document.querySelector('.added')).fontSize)])
      check(Math.abs(sizes[0] - base.size * 2) < 1 && Math.abs(sizes[1] - base.size * 2) < 1, `spa: content added after a route change gets the text size (${sizes})`)
      check(await page.evaluate(() => document.getElementById('eqlio-toolbar')?.isConnected === true), 'spa: the toolbar stays after a route change')
      await shot(page, def.name, '20-route-change-text-200')
    }

    // --- 320 px ---
    await page.evaluate(() => localStorage.removeItem('eqlio-toolbar'))
    await page.setViewportSize({ width: 320, height: 640 })
    await page.reload()
    await page.waitForSelector('#eqlio-toolbar', { state: 'attached' })
    const pageWidth = await page.evaluate(() => document.scrollingElement.scrollWidth)
    await page.evaluate(() => document.getElementById('eqlio-toolbar').shadowRoot.getElementById('launch').click())
    const box = await page.evaluate(() => {
      const panel = document.getElementById('eqlio-toolbar').shadowRoot.getElementById('panel')
      const r = panel.getBoundingClientRect()
      return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, w: document.scrollingElement.scrollWidth, panelOverflow: panel.scrollWidth - panel.clientWidth }
    })
    check(box.left >= 0 && box.right <= 320 && box.top >= 0 && box.bottom <= 640, `${def.name}: the panel fits at 320 px (${JSON.stringify(box)})`)
    check(box.w <= Math.max(320, pageWidth), `${def.name}: the toolbar adds no sideways scrolling at 320 px`)
    check(box.panelOverflow <= 0, `${def.name}: the panel contents fit at 320 px (${box.panelOverflow} px overflow)`)
    const narrow = newViolations(baseline, await axe(page))
    check(narrow.length === 0, `${def.name}: no new axe violations at 320 px: ${narrow.join(', ')}`)
    await shot(page, def.name, '30-320px-open')

    // --- requests, cookies, errors ---
    const other = requests.filter((u) => {
      const url = new URL(u)
      return !(url.origin === origin && (url.pathname === def.path || url.pathname === '/eqlio-toolbar.js' || (def.spa && url.pathname.startsWith('/spa'))))
    })
    check(other.length === 0, `${def.name}: nothing but the page and the script is requested: ${other.join(', ')}`)
    check((await context.cookies()).length === 0, `${def.name}: no cookies`)
    check(errors.length === 0, `${def.name}: no script errors: ${errors.join(', ')}`)
    console.log(`  ${requests.length} requests: ${[...new Set(requests.map((u) => new URL(u).pathname))].join(', ')}`)
    await context.close()

    await readingChecks(def, baseline)
    await unsupportedCheck(def)
    if (def === pages[0]) await noVoicesCheck(def)
  }
  await signChecks()
} finally {
  await browser.close()
  server.close()
}

console.log(`\n${checks} checks, ${failures.length} failed`)
if (failures.length) {
  for (const f of failures) console.log(`- ${f}`)
  process.exit(1)
}
