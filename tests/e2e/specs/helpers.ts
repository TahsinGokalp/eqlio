import { readdirSync, readFileSync } from 'node:fs'
import { createRequire } from 'node:module'
import { join, resolve } from 'node:path'
import { expect, type Page } from '@playwright/test'

export const email = 'admin@example.org'
export const password = 'correct horse battery staple'
export const providerName = 'Fake provider'
export const fakeModel = 'fake-model'
export const siteUrl = 'http://site/'

const require = createRequire(import.meta.url)
const axeSource = readFileSync(require.resolve('axe-core/axe.min.js'), 'utf8')
const localeRoot = resolve(import.meta.dirname, '../../../web/src/locales')

type Messages = { [key: string]: string | Messages }

function load(language: string): Messages {
  const messages: Messages = {}
  for (const file of readdirSync(join(localeRoot, language))) {
    messages[file.replace(/\.json$/, '')] = JSON.parse(readFileSync(join(localeRoot, language, file), 'utf8'))
  }
  return messages
}

const catalogs: Record<string, Messages> = {}

/** The interface's own message for a key, as vue-i18n would show it (first plural form, named values filled in). */
export function t(language: string, key: string, values: Record<string, string | number> = {}): string {
  catalogs[language] ??= load(language)
  let node: string | Messages | undefined = catalogs[language]
  for (const part of key.split('.')) {
    node = typeof node === 'object' ? node[part] : undefined
  }
  if (typeof node !== 'string') {
    throw new Error(`No message ${key} in ${language}`)
  }
  return node.split(' | ').at(-1)!.replace(/\{(\w+)\}/g, (_, name: string) => String(values[name] ?? `{${name}}`))
}

/** Every message key of the English catalogue, to find keys shown in place of a missing translation. */
function keys(node: Messages, prefix = ''): string[] {
  return Object.entries(node).flatMap(([name, value]) =>
    typeof value === 'string' ? [`${prefix}${name}`] : keys(value, `${prefix}${name}.`),
  )
}

const allKeys = (() => {
  catalogs.en ??= load('en')
  return new Set(keys(catalogs.en).filter((key) => key.split('.').length > 2))
})()

/**
 * Checks the page as it is now: the document language, no message key shown instead of text, and axe-core with
 * every WCAG 2.0 to 2.2 A and AA rule and best practices, without a single violation.
 */
export async function checkPage(page: Page, language: string, name: string) {
  await page.waitForLoadState('networkidle')
  await expect(page.locator('html')).toHaveAttribute('lang', language)

  const text = await page.locator('body').innerText()
  const shownKeys = (text.match(/\b[a-z][\w]*(?:\.[\w]+){2,}\b/g) ?? []).filter((word) => allKeys.has(word))
  expect(shownKeys, `${name}: message keys shown as text`).toEqual([])

  await page.evaluate(axeSource)
  const violations = await page.evaluate(async () => {
    // @ts-expect-error axe is put on the page above
    const result = await window.axe.run(document, {
      runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice'] },
    })
    return result.violations.map((v: { id: string; nodes: { target: unknown }[] }) => ({
      id: v.id,
      targets: v.nodes.map((n) => JSON.stringify(n.target)),
    }))
  })
  expect(violations, `${name}: axe-core violations`).toEqual([])
}

export async function signIn(page: Page) {
  await page.goto('/login')
  await page.locator('#login-email').fill(email)
  await page.locator('#login-password').fill(password)
  await page.locator('form button[type=submit]').click()
  await page.waitForURL((url) => !url.pathname.startsWith('/login'))
}
