import { describe, expect, it } from 'vitest'
import { collectMessages, locales } from '@/i18n'
import { guidedTests } from '@/lib/guided'

const messages = collectMessages()

function text(language: string, path: string): unknown {
  return path.split('.').reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], messages[language])
}

describe('guided test content', () => {
  it('has five tests with steps', () => {
    expect(guidedTests.map((t) => t.id)).toEqual(['keyboard', 'forms', 'images', 'headings', 'media'])
    for (const test of guidedTests) {
      expect(test.steps.length).toBeGreaterThan(0)
      for (const step of test.steps) {
        // A question checks criteria; a precondition decides only whether the rest applies.
        const checks = step.criteria.length + step.partial.length
        if (step.kind === 'precondition') expect(checks).toBe(0)
        else expect(checks).toBeGreaterThan(0)
      }
    }
  })

  it.each(locales)('is complete in $name', ({ code }) => {
    const missing: string[] = []
    const need = (path: string) => {
      const value = text(code, path)
      if (typeof value !== 'string' || value.trim() === '') missing.push(path)
    }
    for (const test of guidedTests) {
      need(`guided.tests.${test.id}.name`)
      need(`guided.tests.${test.id}.summary`)
      for (const step of test.steps) {
        const key = `guided.tests.${test.id}.steps.${step.id}`
        need(`${key}.title`)
        need(`${key}.do`)
        need(`${key}.expect`)
        // A step that lists the page's items asks a question about each.
        if (step.list) need(`${key}.item`)
      }
    }
    expect(missing).toEqual([])
  })

  it.each(locales)('has no steps in $name that the tests do not define', ({ code }) => {
    const tests = text(code, 'guided.tests') as Record<string, { steps: Record<string, unknown> }>
    const defined = guidedTests.flatMap((t) => t.steps.map((s) => `${t.id}.${s.id}`)).sort()
    const written = Object.entries(tests).flatMap(([id, test]) => Object.keys(test.steps).map((s) => `${id}.${s}`)).sort()
    expect(written).toEqual(defined)
  })
})
