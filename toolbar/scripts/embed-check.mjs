// Checks the embed code on a page of another origin, in a real browser.
//
// Self-hosted: the page's own server serves dist/eqlio-toolbar.js next to the page, loaded with its
// integrity value and options on the tag. The check fails if the page requests anything from any
// other origin, so it also shows that the copy works while an Eqlio installation is switched off.
//
// Hosted (with --hosted <file>): the file holds the script tag the project page shows for "Load it
// from this Eqlio installation". The page, on its own origin, loads the toolbar from the
// installation; the check also changes one character of the integrity value and expects the
// browser to refuse the script.
//
// Usage: npm run build && node scripts/embed-check.mjs [--hosted <file with the script tag>]
// Needs Chromium for playwright-core (npx playwright-core install chromium).

import { createHash } from 'node:crypto'
import { existsSync, readFileSync } from 'node:fs'
import { createServer } from 'node:http'
import { join, resolve } from 'node:path'
import { chromium } from 'playwright-core'

const root = resolve(import.meta.dirname, '..')
const scriptFile = join(root, 'dist', 'eqlio-toolbar.js')
const hostedArg = process.argv.indexOf('--hosted')
const hostedTag = hostedArg > 0 ? readFileSync(resolve(process.argv[hostedArg + 1]), 'utf8').trim() : null

if (!existsSync(scriptFile)) {
  console.error('Build the toolbar first: npm run build')
  process.exit(2)
}

const script = readFileSync(scriptFile)
const integrity = 'sha384-' + createHash('sha384').update(script).digest('base64')
const selfTag = `<script src="/eqlio-toolbar.js" integrity="${integrity}" defer data-position="left" data-color="#0f766e" data-lang="de" data-features="text read"></script>`

const page = (tag) => `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Site</title></head>
<body><main><h1>Une page</h1><p>Du texte.</p></main>${tag}</body></html>`

let currentTag = selfTag
const server = createServer((request, response) => {
  if (request.url === '/eqlio-toolbar.js') {
    response.writeHead(200, { 'Content-Type': 'text/javascript' }).end(script)
  } else if (request.url === '/') {
    response.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }).end(page(currentTag))
  } else {
    response.writeHead(404).end()
  }
})
await new Promise((done) => server.listen(0, '127.0.0.1', done))
const origin = `http://127.0.0.1:${server.address().port}`

const failures = []
function check(ok, message) {
  console.log(`  ${ok ? 'ok  ' : 'FAIL'} ${message}`)
  if (!ok) failures.push(message)
}

const browser = await chromium.launch()

/** Opens the page with the given tag and returns what the toolbar shows, and every request made. */
async function open(tag) {
  currentTag = tag
  const context = await browser.newContext()
  const requests = []
  const errors = []
  context.on('request', (request) => requests.push(request.url()))
  const tab = await context.newPage()
  tab.on('pageerror', (error) => errors.push(String(error)))
  tab.on('console', (message) => message.type() === 'error' && errors.push(message.text()))
  await tab.goto(origin + '/')
  await tab.waitForLoadState('load')
  await tab.waitForTimeout(300)
  const state = await tab.evaluate(() => {
    const host = document.getElementById('eqlio-toolbar')
    const shadow = host?.shadowRoot
    if (!shadow) return null
    const launch = shadow.getElementById('launch')
    launch.click()
    const box = launch.getBoundingClientRect()
    return {
      left: box.left < window.innerWidth / 2,
      background: getComputedStyle(launch).backgroundColor,
      lang: host.getAttribute('lang'),
      controls: [...shadow.querySelectorAll('#panel select, #panel input, #panel button')].map((el) => el.id),
    }
  })
  await context.close()
  return { state, requests, errors }
}

console.log(`Self-hosted copy on ${origin}`)
{
  const { state, requests, errors } = await open(selfTag)
  check(state !== null, 'the toolbar is on the page')
  check(state?.left === true, 'data-position="left" puts the button on the left')
  check(state?.background === 'rgb(15, 118, 110)', `data-color sets the button colour (${state?.background})`)
  check(state?.lang === 'de', 'data-lang is used when the page language is not supported')
  check(
    state?.controls.includes('s-text') && !state.controls.includes('s-letter') && !state.controls.includes('t-font'),
    'data-features leaves the other settings out',
  )
  const outside = requests.filter((url) => new URL(url).origin !== origin)
  check(outside.length === 0, `no request outside the page's origin${outside.length ? ': ' + outside.join(', ') : ''}`)
  check(errors.length === 0, `no script error${errors.length ? ': ' + errors.join('; ') : ''}`)
}

if (hostedTag) {
  const src = /src="([^"]+)"/.exec(hostedTag)?.[1]
  console.log(`Hosted: ${src} on a page of ${origin}`)
  check(!!src && new URL(src).origin !== origin, 'the script comes from another origin than the page')
  const { state, requests, errors } = await open(hostedTag)
  check(state !== null, 'the toolbar is on the page, loaded with its integrity value and crossorigin')
  check(errors.length === 0, `no script error${errors.length ? ': ' + errors.join('; ') : ''}`)
  const others = requests.filter((url) => new URL(url).origin !== origin && url !== src)
  check(others.length === 0, `nothing requested but the page and the script${others.length ? ': ' + others.join(', ') : ''}`)

  const broken = hostedTag.replace(/integrity="sha384-(.)/, (_, c) => `integrity="sha384-${c === 'A' ? 'B' : 'A'}`)
  const refused = await open(broken)
  check(refused.state === null, 'a script that does not match the integrity value is refused')
}

await browser.close()
server.close()
if (failures.length > 0) {
  console.log(`${failures.length} problem(s).`)
  process.exit(1)
}
console.log('No problems found.')
