import { readFileSync } from 'node:fs'
import { expect, request as apiRequest, test, type Page } from '@playwright/test'
import { checkPage, signIn, siteUrl, t } from './helpers'

// The MVP scenario, once per interface language (the project's locale picks it, see playwright.config.ts):
// project → site scan → issue list and filters → status → AI explanation and fix → HTML and PDF report →
// CSV and JSON export → the same scan with an API token → the toolbar's embed code on another site.
// Every page on the way is checked with axe-core and for message keys shown instead of text.

test.describe.configure({ mode: 'serial' })

let language: string
let page: Page
let projectId: string
let scanId: string
let issuePath: string

test.beforeAll(async ({ browser }, info) => {
  language = info.project.name
  page = await browser.newPage({ locale: info.project.use.locale, acceptDownloads: true })
  await signIn(page)
})

test.afterAll(async () => {
  await page.close()
})

test('create a project', async () => {
  await checkPage(page, language, 'projects')
  await page.goto('/projects/new')
  await checkPage(page, language, 'new project')
  await page.locator('#project-name').fill(`Test site ${language}`)
  await page.locator('#project-baseUrl').fill(siteUrl)
  await page.locator('#project-maxPages').fill('5')
  await page.locator('#project-requestDelayMs').fill('0')
  await page.locator('form button[type=submit]').click()
  await page.waitForURL(/\/projects\/(?!new$)[^/]+$/)
  projectId = new URL(page.url()).pathname.split('/').at(-1)!
  await expect(page.locator('h1')).toContainText(`Test site ${language}`)
  await checkPage(page, language, 'project')
})

test('scan the site', async () => {
  await page.getByTestId('scan-site').click()
  await page.waitForURL(/\/scans\/[^/]+$/)
  scanId = new URL(page.url()).pathname.split('/').at(-1)!
  // The scan page polls; the link to the issues appears once the scan has finished.
  await expect(page.getByTestId('scan-issues')).toBeVisible({ timeout: 5 * 60_000 })
  await expect(page.getByText(t(language, 'scans.status.completed')).first()).toBeVisible()
  await expect(page.getByTestId('score-value')).toBeVisible()
  await checkPage(page, language, 'scan')
})

test('list and filter the issues', async () => {
  await page.getByTestId('scan-issues').click()
  await expect(page.getByTestId('issue-row').first()).toBeVisible()
  const all = await page.getByTestId('issue-row').count()
  for (const rule of ['image-alt', 'color-contrast', 'label']) {
    await expect(page.getByTestId('issue-row').filter({ hasText: rule })).toHaveCount(1)
  }
  // Found at both screen sizes (desktop and mobile), on both pages, as one grouped issue.
  const imageAlt = page.getByTestId('issue-row').filter({ hasText: 'image-alt' })
  await expect(imageAlt).toContainText(t(language, 'projects.viewport.desktop'))
  await expect(imageAlt).toContainText(t(language, 'projects.viewport.mobile'))
  await checkPage(page, language, 'issue list')

  await page.locator('#filter-impact').selectOption('critical')
  await expect(page).toHaveURL(/impact=critical/)
  await expect(page.getByTestId('issue-row').filter({ hasText: 'image-alt' })).toHaveCount(1)
  await expect(page.getByTestId('issue-row').filter({ hasText: 'color-contrast' })).toHaveCount(0)
  await checkPage(page, language, 'filtered issue list')

  await page.locator('#filter-url').fill('contact')
  await page.locator('#filter-url').press('Enter')
  await expect(page).toHaveURL(/url=contact/)
  await expect(page.getByTestId('issue-row').filter({ hasText: 'label' })).toHaveCount(0)

  await page.getByTestId('clear-filters').click()
  await expect(page.getByTestId('issue-row')).toHaveCount(all)
})

test('change an issue status', async () => {
  await page.getByTestId('issue-row').filter({ hasText: 'image-alt' }).getByRole('link').click()
  await page.waitForURL(/\/issues\/\d+/)
  issuePath = new URL(page.url()).pathname + new URL(page.url()).search
  await expect(page.getByTestId('affected-page').filter({ hasText: 'contact.html' })).toHaveCount(1)
  // Evidence: the element's selector, its HTML and a framed screenshot.
  await expect(page.getByTestId('affected-page').first()).toContainText('<img')
  const shot = page.getByTestId('element-screenshot').first()
  await shot.scrollIntoViewIfNeeded()
  await expect.poll(() => shot.evaluate((img: HTMLImageElement) => img.complete && img.naturalWidth > 0)).toBe(true)
  await checkPage(page, language, 'issue')

  await page.locator('input[name=issue-status][value=ignored]').check()
  await page.locator('#issue-note').fill('Decorative test image.')
  await page.getByRole('button', { name: t(language, 'issues.statusForm.save'), exact: true }).click()
  await expect(page.getByTestId('issue-note')).toContainText('Decorative test image.')
  await expect(page.getByTestId('issue-activity')).toContainText(t(language, 'issues.status.ignored'))

  await page.locator('input[name=issue-status][value=open]').check()
  await page.getByRole('button', { name: t(language, 'issues.statusForm.save'), exact: true }).click()
  await expect(page.getByTestId('issue-activity')).toContainText(t(language, 'issues.status.open'))
  await checkPage(page, language, 'issue after a status change')
})

test('AI explanation and fix suggestion with the fake provider', async () => {
  await page.getByTestId('explain').click()
  await expect(page.getByTestId('explanation-text')).toContainText('screen reader users', { timeout: 60_000 })
  await expect(page.getByTestId('explanation-notice')).toContainText('fake-model')

  await page.getByTestId('suggest-fix').click()
  // The worker checks the fix with the rule before it is shown.
  await expect(page.getByTestId('fix-result')).toBeVisible({ timeout: 2 * 60_000 })
  await expect(page.getByTestId('fix-code')).toContainText('alt="Company logo"')
  await expect(page.getByTestId('fix-diff')).toContainText('alt="Company logo"')
  await expect(page.getByTestId('fix-verification')).toBeVisible()
  await expect(page.getByTestId('fix-draft')).toBeVisible()
  await checkPage(page, language, 'issue with explanation and fix')
})

test('HTML and PDF report', async () => {
  await page.goto(`/scans/${scanId}`)
  await page.getByTestId('report-language').selectOption(language)
  await page.getByTestId('create-report').click()
  const ready = page.locator('[data-report-status=ready]').first()
  await expect(ready).toBeVisible({ timeout: 3 * 60_000 })
  await checkPage(page, language, 'scan with a report')

  const [html] = await Promise.all([page.waitForEvent('download'), ready.getByTestId('report-html').click()])
  const markup = readFileSync((await html.path())!, 'utf8')
  expect(markup).toContain(`<html lang="${language}"`)
  expect(markup).toContain('image-alt')

  const [pdf] = await Promise.all([page.waitForEvent('download'), ready.getByTestId('report-pdf').click()])
  expect(readFileSync((await pdf.path())!).subarray(0, 5).toString()).toBe('%PDF-')
})

test('CSV and JSON export', async () => {
  await page.goto(`/scans/${scanId}/issues`)
  await expect(page.getByTestId('issue-export')).toBeVisible()

  const [csv] = await Promise.all([page.waitForEvent('download'), page.getByTestId('export-csv').click()])
  const csvText = readFileSync((await csv.path())!, 'utf8')
  expect(csvText).toContain('image-alt')
  expect(csvText).toContain('color-contrast')

  const [json] = await Promise.all([page.waitForEvent('download'), page.getByTestId('export-json').click()])
  const exported = JSON.parse(readFileSync((await json.path())!, 'utf8'))
  expect(JSON.stringify(exported)).toContain('image-alt')
})

test('the same scan through the API with a token', async ({ baseURL }) => {
  await page.goto('/settings/api')
  await checkPage(page, language, 'API access')
  await page.locator('#token-name').fill(`End-to-end ${language}`)
  await page.getByTestId('create-token').click()
  await expect(page.getByTestId('created-token')).toBeVisible()
  const secret = await page.locator('#token-secret').inputValue()
  expect(secret).toMatch(/^eqlio_/)
  await checkPage(page, language, 'API access with a new token')

  const anonymous = await apiRequest.newContext({ baseURL })
  expect((await anonymous.get(`/api/projects/${projectId}`)).status()).toBe(401)

  const api = await apiRequest.newContext({ baseURL, extraHTTPHeaders: { Authorization: `Bearer ${secret}` } })
  const started = await api.post(`/api/projects/${projectId}/scans`, { data: {} })
  expect(started.status()).toBeLessThan(300)
  const { id } = await started.json()

  let status = ''
  for (let i = 0; i < 150 && !['completed', 'failed', 'cancelled'].includes(status); i++) {
    await new Promise((done) => setTimeout(done, 2000))
    status = (await (await api.get(`/api/scans/${id}`)).json()).summary.status
  }
  expect(status).toBe('completed')

  const groups = await (await api.get(`/api/scans/${id}/issue-groups`)).json()
  expect(JSON.stringify(groups)).toContain('image-alt')
  const csv = await api.get(`/api/scans/${id}/issue-groups/export?format=csv`)
  expect(csv.status()).toBe(200)
  expect(await csv.text()).toContain('image-alt')

  // A token cannot make new tokens.
  expect((await api.post('/api/tokens', { data: { name: 'another' } })).status()).toBe(403)

  // Revoked in the interface, the token stops working.
  await page.getByTestId('revoke-token').first().click()
  await page.getByTestId('revoke-confirm').click()
  await expect.poll(async () => (await api.get(`/api/scans/${id}`)).status()).toBe(401)

  await anonymous.dispose()
  await api.dispose()
})

test('embed the visitor toolbar on another site', async () => {
  await page.goto(`/projects/${projectId}`)
  const code = (await page.getByTestId('toolbar-hosted').innerText()).trim()
  expect(code).toContain('integrity=')
  expect(code).toContain('http://api:8080/')

  // Another origin, as a site that adds the toolbar would be (see fake-ai.mjs).
  const visitor = await page.context().browser()!.newPage()
  await visitor.goto(`http://fakeai:8080/visitor?${new URLSearchParams({ lang: language, code })}`)
  const toolbar = visitor.locator('#eqlio-toolbar')
  await expect(toolbar).toBeAttached()
  const launcher = toolbar.locator('button').first()
  await launcher.click()
  await expect(toolbar.getByRole('dialog')).toBeVisible()
  await checkPage(visitor, language, 'another site with the toolbar open')
  await visitor.close()
})

// The pages of the scenario again, with its real data, as some users see them: at 320 CSS pixels in the dark theme,
// at 200 % zoom, and on a wide screen in the dark theme, all with reduced motion. Each must pass axe-core, must not
// scroll sideways, and every element reached with Tab must show a focus indicator and not be hidden by anything.
test('the pages at 320 px, at 200 % zoom and in the dark theme, by keyboard', async ({ browser }) => {
  const paths = [
    '/',
    `/projects/${projectId}`,
    `/projects/${projectId}/edit`,
    `/projects/${projectId}/issues`,
    `/projects/${projectId}/review`,
    '/scans',
    `/scans/${scanId}`,
    `/scans/${scanId}/issues`,
    issuePath,
    '/rules/image-alt/help',
    '/settings/ai',
    '/settings/ai/providers/new',
    '/settings/api',
    '/settings/appearance',
    '/no-such-page',
  ]
  const views = [
    { name: '320px dark', width: 320, height: 640, scale: 1, theme: 'dark' },
    { name: 'zoom200 light', width: 640, height: 400, scale: 2, theme: 'light' },
    { name: 'desktop dark', width: 1280, height: 800, scale: 1, theme: 'dark' },
  ] as const
  const storageState = await page.context().storageState()
  const problems: string[] = []
  let stops = 0

  for (const view of views) {
    const context = await browser.newContext({
      storageState,
      locale: test.info().project.use.locale,
      viewport: { width: view.width, height: view.height },
      deviceScaleFactor: view.scale,
      colorScheme: view.theme,
      reducedMotion: 'reduce',
    })
    await context.addInitScript((theme) => localStorage.setItem('eqlio.theme', theme), view.theme)
    const viewPage = await context.newPage()
    for (const path of paths) {
      const label = `${view.name} ${path}`
      await viewPage.goto(path)
      await viewPage.locator('h1').first().waitFor()
      try {
        await checkPage(viewPage, language, label)
      } catch (error) {
        problems.push(String((error as Error).message).split('\n').slice(0, 12).join('\n'))
      }
      const overflow = await viewPage.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
      if (overflow > 0) problems.push(`${label}: scrolls sideways by ${overflow}px`)
      const tabbed = await tabThrough(viewPage)
      stops += tabbed.stops
      problems.push(...tabbed.problems.map((problem) => `${label}: ${problem}`))
    }
    await context.close()
  }
  console.log(`${language}: ${views.length * paths.length} page views, ${stops} focus stops`)
  expect(problems).toEqual([])
})

/** Presses Tab through the page; every stop needs a focus indicator it lacks at rest, and must not be covered. */
async function tabThrough(target: Page): Promise<{ problems: string[]; stops: number }> {
  await target.evaluate(() => {
    const look = (element: Element) => {
      const style = getComputedStyle(element)
      const outline = style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) > 0 && !/rgba\(0, 0, 0, 0\)|transparent/.test(style.outlineColor)
      return { outline: outline ? `${style.outlineWidth} ${style.outlineColor}` : '', shadow: style.boxShadow }
    }
    const w = window as unknown as Record<string, unknown>
    w.__look = look
    w.__rest = new Map([...document.querySelectorAll('*')].map((element) => [element, look(element)]))
  })
  const problems: string[] = []
  const seen = new Set<string>()
  for (let step = 0; step < 80; step++) {
    await target.keyboard.press('Tab')
    const focus = await target.evaluate(() => {
      const element = document.activeElement as HTMLElement | null
      if (!element || element === document.body) return null
      const w = window as unknown as {
        __look: (e: Element) => { outline: string; shadow: string }
        __rest: Map<Element, { outline: string; shadow: string }>
      }
      const now = w.__look(element)
      const rest = w.__rest.get(element) ?? { outline: '', shadow: 'none' }
      const name = `${element.tagName.toLowerCase()}${element.id ? `#${element.id}` : ''} "${(element.getAttribute('aria-label') ?? element.textContent ?? '').trim().slice(0, 40)}"`
      // Focus not obscured (2.4.11): some part of the element is on screen and not under another element.
      const box = element.getBoundingClientRect()
      const points = [
        [box.left + box.width / 2, box.top + box.height / 2],
        [box.left + 2, box.top + 2],
        [box.right - 2, box.bottom - 2],
      ]
      const shown = points.some(([x, y]) => {
        if (x! < 0 || y! < 0 || x! >= innerWidth || y! >= innerHeight) return false
        const top = document.elementFromPoint(x!, y!)
        return !!top && (element.contains(top) || top.contains(element))
      })
      return { name, visible: (now.outline !== '' && now.outline !== rest.outline) || now.shadow !== rest.shadow, shown }
    })
    if (!focus || seen.has(focus.name)) break
    seen.add(focus.name)
    if (!focus.visible) problems.push(`no visible focus on ${focus.name}`)
    if (!focus.shown) problems.push(`focus hidden on ${focus.name}`)
  }
  return { problems, stops: seen.size }
}
