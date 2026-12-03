// Checks the built toolbar in a real browser on three test pages: a page of fixed HTML, a
// single-page app that renders and replaces its content with script, and a page with heavy
// styles of its own. For each page it
//   - opens the toolbar and changes every setting with the keyboard alone, and closes it again
//   - applies every setting, checks that the page changed, reloads and checks it is kept
//   - runs axe-core without the toolbar and with it (closed, open, every setting) and fails on
//     any violation that is not already on the page without the toolbar
//   - checks the panel at 320 px and that nothing but the page and the script was requested
//
// Usage: npm run build && npm run check:browser [-- <screenshot directory>]
// Needs Chromium for playwright-core (npx playwright-core install chromium).

import { createReadStream, existsSync, mkdirSync, readFileSync } from 'node:fs'
import { createServer } from 'node:http'
import { createRequire } from 'node:module'
import { join, resolve } from 'node:path'
import { chromium } from 'playwright-core'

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

const server = createServer((request, response) => {
  const url = new URL(request.url, 'http://localhost')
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

const pages = [
  { name: 'static', path: '/static.html', lang: 'en', sel: { text: 'main p', link: 'main a[href]', anim: '.badge' } },
  { name: 'spa', path: '/spa.html', lang: 'tr', sel: { text: 'main p', link: 'main a[href]', anim: '.top' }, spa: true },
  { name: 'heavy', path: '/heavy.html', lang: 'de', sel: { text: 'main p', link: 'main a[href]', anim: '.ticker span' } },
]

/** One setting at a time at its strongest, with the check that it took effect. */
const settings = [
  ['text', { text: 5 }, (b, n) => Math.abs(n.size - b.size * 2) < 1],
  ['letter', { letter: 3 }, (b, n) => Math.abs(parseFloat(n.letter) - 0.2 * n.size) < 0.2],
  ['word', { word: 3 }, (b, n) => Math.abs(parseFloat(n.word) - 0.32 * n.size) < 0.2],
  ['line', { line: 3 }, (b, n) => Math.abs(parseFloat(n.line) - 2.2 * n.size) < 0.5],
  ['font', { font: true }, (b, n) => n.font.startsWith('"Atkinson Hyperlegible"')],
  ['contrast', { color: 'contrast' }, (b, n) => n.bodyBg === 'rgb(0, 0, 0)' && n.color === 'rgb(255, 255, 255)' && n.linkColor === 'rgb(255, 255, 0)'],
  ['dark', { color: 'dark' }, (b, n) => n.filter.includes('invert(1)')],
  ['grayscale', { color: 'grayscale' }, (b, n) => n.filter.includes('grayscale(1)')],
  ['links', { links: true }, (b, n) => n.linkBg === 'rgb(255, 255, 0)'],
  ['motion', { motion: true }, (b, n) => n.anim < 0.01],
  ['guide', { guide: true }, () => true],
]

const browser = await chromium.launch()
try {
  for (const def of pages) {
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
    const all = await stored(page)
    check(all?.text === 1 && all.letter === 1 && all.word === 1 && all.line === 1 && all.font && all.links && all.motion && all.guide, `${def.name}: every setting is stored: ${JSON.stringify(all)}`)
    await page.mouse.move(400, 300)
    const allOn = newViolations(baseline, await axe(page))
    check(allOn.length === 0, `${def.name}: no new axe violations with every setting on: ${allOn.join(', ')}`)
    await shot(page, def.name, '02-keyboard-all-settings')

    check((await focus(page)) === 'tb:s-lang', `${def.name}: Tab reaches the language (${await focus(page)})`)
    const langBefore = await control(page, 's-lang')
    await page.keyboard.press(langBefore === 'de' ? 'ArrowUp' : 'ArrowDown')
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
      const r = document.getElementById('eqlio-toolbar').shadowRoot.getElementById('panel').getBoundingClientRect()
      return { left: r.left, right: r.right, top: r.top, bottom: r.bottom, w: document.scrollingElement.scrollWidth }
    })
    check(box.left >= 0 && box.right <= 320 && box.top >= 0 && box.bottom <= 640, `${def.name}: the panel fits at 320 px (${JSON.stringify(box)})`)
    check(box.w <= Math.max(320, pageWidth), `${def.name}: the toolbar adds no sideways scrolling at 320 px`)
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
  }
} finally {
  await browser.close()
  server.close()
}

console.log(`\n${checks} checks, ${failures.length} failed`)
if (failures.length) {
  for (const f of failures) console.log(`- ${f}`)
  process.exit(1)
}
