import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { collectMessages, locales } from '@/i18n'

const messages = collectMessages()

function flatten(value: unknown, prefix = ''): string[] {
  if (value === null || typeof value !== 'object') {
    return [prefix]
  }

  return Object.entries(value).flatMap(([key, child]) => flatten(child, prefix ? `${prefix}.${key}` : key))
}

function sourceFiles(directory: string): string[] {
  return readdirSync(directory).flatMap((name) => {
    const path = join(directory, name)
    if (statSync(path).isDirectory()) {
      return sourceFiles(path)
    }
    return /\.(vue|ts)$/.test(name) && !name.endsWith('.test.ts') ? [path] : []
  })
}

const english = new Set(flatten(messages.en))

describe('translations', () => {
  it('has a message file set for every language', () => {
    expect(Object.keys(messages).sort()).toEqual(locales.map((locale) => locale.code).sort())
  })

  it.each(locales.filter((locale) => locale.code !== 'en'))('$name has exactly the English keys', ({ code }) => {
    const keys = new Set(flatten(messages[code]))
    expect([...english].filter((key) => !keys.has(key))).toEqual([])
    expect([...keys].filter((key) => !english.has(key))).toEqual([])
  })

  it.each(locales)('$name has no empty messages', ({ code }) => {
    const empty = flatten(messages[code]).filter((key) => {
      const value = key.split('.').reduce<unknown>((node, part) => (node as Record<string, unknown>)[part], messages[code])
      return typeof value !== 'string' || value.trim() === ''
    })
    expect(empty).toEqual([])
  })

  it('has every key the source code uses', () => {
    const missing = new Set<string>()

    for (const file of sourceFiles('src')) {
      const source = readFileSync(file, 'utf8')

      // t('area.key'), title: 'area.key', label: 'area.key'
      for (const [, key] of source.matchAll(/(?:\bt\(\s*|(?:title|label): )'([a-z][\w]*\.[\w.]+)'/g)) {
        if (!english.has(key!)) {
          missing.add(`${file}: ${key}`)
        }
      }

      // t(`area.group.${value}`): the group must exist
      for (const [, prefix] of source.matchAll(/\bt\(\s*`([a-z][\w.]*)\.\$\{/g)) {
        if (![...english].some((key) => key.startsWith(`${prefix}.`))) {
          missing.add(`${file}: ${prefix}.*`)
        }
      }
    }

    expect([...missing]).toEqual([])
  })
})
