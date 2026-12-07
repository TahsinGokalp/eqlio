import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { defineComponent, h } from 'vue'
import { createI18n } from 'vue-i18n'
import { collectMessages, locales, polishPlural } from '@/i18n'
import { useLocaleFormats } from '@/lib/localeFormats'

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

/** The value of a flattened key. */
function valueAt(code: string, key: string): unknown {
  return key.split('.').reduce<unknown>((node, part) => (node as Record<string, unknown>)[part], messages[code])
}

/** The number of plural forms of a message: its parts separated by `|` (a `{'|'}` literal is not a separator). */
function formCount(text: string): number {
  return text.replace(/\{'\|'\}/g, '').split('|').length
}

describe('plural forms', () => {
  const plurals = [...english].filter((key) => formCount(valueAt('en', key) as string) > 1)

  // A single form is allowed: a sentence can be worded so that it reads the same for every count (Turkish does this).
  it.each(locales.filter((locale) => locale.code !== 'en' && locale.code !== 'pl'))(
    '$name has as many plural forms as English',
    ({ code }) => {
      const wrong = plurals.filter((key) => ![1, formCount(valueAt('en', key) as string)].includes(formCount(valueAt(code, key) as string)))
      expect(wrong).toEqual([])
    },
  )

  it('Polish has one plural form more than English (one | few | many) or a single one', () => {
    const wrong = plurals.filter((key) => ![1, formCount(valueAt('en', key) as string) + 1].includes(formCount(valueAt('pl', key) as string)))
    expect(wrong).toEqual([])
  })

  it.each([
    [1, 0],
    [2, 1],
    [3, 1],
    [4, 1],
    [5, 2],
    [12, 2],
    [14, 2],
    [21, 2],
    [22, 1],
    [24, 1],
    [25, 2],
    [112, 2],
    [122, 1],
    [0, 2],
  ])('chooses the Polish form for %i', (count, form) => {
    expect(polishPlural(count, 3)).toBe(form)
    expect(polishPlural(count, 4)).toBe(count === 0 ? 0 : form + 1)
  })

  it('writes Polish counts with the right form', () => {
    const i18n = createI18n({
      legacy: false,
      locale: 'pl',
      messages: { pl: { issues: 'brak problemów | {n} problem | {n} problemy | {n} problemów' } },
      pluralRules: { pl: polishPlural },
    })
    const t = i18n.global.t
    expect(t('issues', 0)).toBe('brak problemów')
    expect(t('issues', 1)).toBe('1 problem')
    expect(t('issues', 2)).toBe('2 problemy')
    expect(t('issues', 5)).toBe('5 problemów')
    expect(t('issues', 22)).toBe('22 problemy')
  })
})

it('formats numbers and dates in European Portuguese for the pt language', () => {
  const value = 12345.67
  const date = new Date('2026-12-05T00:00:00Z')
  const dateOptions = { dateStyle: 'long', timeZone: 'UTC' } as const
  const appI18n = createI18n({ legacy: false, locale: 'pt' })
  const wrapper = mount(defineComponent({
    setup() {
      const { d, n } = useLocaleFormats()
      return () => h('p', [n(value), ' · ', d(date, dateOptions)])
    },
  }), { global: { plugins: [appI18n] } })

  const number = new Intl.NumberFormat('pt-PT').format(value)
  const day = new Intl.DateTimeFormat('pt-PT', dateOptions).format(date)
  expect(wrapper.text()).toBe(`${number} · ${day}`)
  wrapper.unmount()
})
