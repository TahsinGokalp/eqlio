import type { Audit, AuditOutcome, GuidedAnswer, GuidedOverview, GuidedStepStatus, GuidedTestState, PageInventory } from '@/api'
import { guidedTests, type GuidedStepDefinition, type GuidedTestDefinition } from '@/lib/guided'

/** The fake API's guided tests: answers kept per audit, evaluated as the server does (docs/guided-tests.md). */

export interface StoredGuidedAnswer {
  test: string
  pageUrl: string
  step: string
  item: string
  answer: GuidedAnswer
  note: string | null
  updatedAt: string
}

interface StoredResultLike {
  criterion: string
  pageUrl: string | null
  outcome: AuditOutcome
  note: string | null
  updatedBy: string | null
  updatedAt: string
  history?: { outcome: AuditOutcome; noteChanged: boolean; changedAt: string }[]
}

const names: Record<string, [string, string]> = {
  '1.1.1': ['Non-text Content', 'A'],
  '1.2.1': ['Audio-only and Video-only (Prerecorded)', 'A'],
  '1.2.2': ['Captions (Prerecorded)', 'A'],
  '1.2.3': ['Audio Description or Media Alternative (Prerecorded)', 'A'],
  '1.2.4': ['Captions (Live)', 'AA'],
  '1.2.5': ['Audio Description (Prerecorded)', 'AA'],
  '1.3.1': ['Info and Relationships', 'A'],
  '1.3.2': ['Meaningful Sequence', 'A'],
  '1.3.5': ['Identify Input Purpose', 'AA'],
  '1.4.1': ['Use of Color', 'A'],
  '1.4.2': ['Audio Control', 'A'],
  '1.4.5': ['Images of Text', 'AA'],
  '2.1.1': ['Keyboard', 'A'],
  '2.1.2': ['No Keyboard Trap', 'A'],
  '2.1.4': ['Character Key Shortcuts', 'A'],
  '2.2.2': ['Pause, Stop, Hide', 'A'],
  '2.3.1': ['Three Flashes or Below Threshold', 'A'],
  '2.4.1': ['Bypass Blocks', 'A'],
  '2.4.2': ['Page Titled', 'A'],
  '2.4.3': ['Focus Order', 'A'],
  '2.4.4': ['Link Purpose (In Context)', 'A'],
  '2.4.6': ['Headings and Labels', 'AA'],
  '2.4.7': ['Focus Visible', 'AA'],
  '2.4.11': ['Focus Not Obscured (Minimum)', 'AA'],
  '2.5.3': ['Label in Name', 'A'],
  '3.1.1': ['Language of Page', 'A'],
  '3.2.1': ['On Focus', 'A'],
  '3.2.2': ['On Input', 'A'],
  '3.3.1': ['Error Identification', 'A'],
  '3.3.2': ['Labels or Instructions', 'A'],
  '3.3.3': ['Error Suggestion', 'AA'],
  '3.3.7': ['Redundant Entry', 'A'],
  '4.1.2': ['Name, Role, Value', 'A'],
}

const compare = (a: string, b: string) => {
  const left = a.split('.').map(Number)
  const right = b.split('.').map(Number)
  for (let i = 0; i < 3; i++) if (left[i] !== right[i]) return (left[i] ?? 0) - (right[i] ?? 0)
  return 0
}

const testCriteria = (test: GuidedTestDefinition) =>
  [...new Set(test.steps.flatMap((s) => [...s.criteria, ...s.partial]))].sort(compare)

function itemKeys(inventory: PageInventory | undefined, list: GuidedStepDefinition['list']): string[] {
  if (!inventory || !list) return []
  return inventory[list].map((item) => item.selector)
}

function evaluate(test: GuidedTestDefinition, answers: StoredGuidedAnswer[], inventory: PageInventory | undefined) {
  const statuses = new Map<string, GuidedStepStatus>()
  let skipping = false
  for (const step of test.steps) {
    if (skipping) {
      statuses.set(step.id, 'skipped')
      continue
    }
    const own = answers.find((a) => a.step === step.id && a.item === '')?.answer
    let status: GuidedStepStatus = own ?? 'open'
    if (step.list) {
      const keys = itemKeys(inventory, step.list)
      const items = answers.filter((a) => a.step === step.id && a.item !== '' && keys.includes(a.item))
      if (items.some((a) => a.answer === 'no')) status = 'no'
      else if (own) status = own
      else if (keys.length > 0 && keys.every((k) => items.some((a) => a.item === k)))
        status = items.some((a) => a.answer === 'yes') ? 'yes' : 'notApplicable'
      else status = 'open'
    }
    statuses.set(step.id, status)
    if (step.kind === 'precondition' && status === 'no') skipping = true
  }

  const criteria = new Map<string, AuditOutcome>()
  for (const number of testCriteria(test)) {
    const related = test.steps.filter((s) => s.criteria.includes(number) || s.partial.includes(number))
    const whole = related.filter((s) => s.criteria.includes(number))
    let outcome: AuditOutcome
    if (related.some((s) => statuses.get(s.id) === 'no')) outcome = 'fail'
    else if (related.some((s) => statuses.get(s.id) === 'open') || whole.length === 0) outcome = 'notChecked'
    else outcome = whole.some((s) => statuses.get(s.id) === 'yes') ? 'pass' : 'notApplicable'
    criteria.set(number, outcome)
  }

  const answered = [...statuses.values()].filter((s) => s !== 'open').length
  const nextStep = test.steps.find((s) => statuses.get(s.id) === 'open')?.id ?? null
  return { statuses, criteria, answered, nextStep }
}

function combine(outcomes: AuditOutcome[]): AuditOutcome {
  if (outcomes.includes('fail')) return 'fail'
  if (outcomes.includes('pass')) return 'pass'
  return outcomes.includes('notApplicable') ? 'notApplicable' : 'notChecked'
}

function combined(stored: StoredGuidedAnswer[], pageUrl: string, inventory: PageInventory | undefined) {
  const outcomes = new Map<string, AuditOutcome[]>()
  for (const test of guidedTests) {
    const result = evaluate(test, stored.filter((a) => a.test === test.id && a.pageUrl === pageUrl), inventory)
    for (const [number, outcome] of result.criteria) outcomes.set(number, [...(outcomes.get(number) ?? []), outcome])
  }
  return new Map([...outcomes].map(([number, list]) => [number, combine(list)]))
}

const inAudit = (audit: Audit, number: string) => audit.wcagLevel !== 'A' || names[number]?.[1] === 'A'

export function guidedState(
  audit: Audit,
  test: GuidedTestDefinition,
  pageUrl: string,
  stored: StoredGuidedAnswer[],
  inventory: PageInventory | undefined,
  results: StoredResultLike[],
): GuidedTestState {
  const answers = stored.filter((a) => a.test === test.id && a.pageUrl === pageUrl)
  const result = evaluate(test, answers, pageUrl ? inventory : undefined)
  const all = combined(stored, pageUrl, pageUrl ? inventory : undefined)
  const resultPage = pageUrl || null
  return {
    test: test.id,
    pageUrl,
    pageTitle: audit.sample.pages.find((p) => p.url === pageUrl)?.title ?? null,
    lockedAt: audit.lockedAt,
    answered: result.answered,
    total: test.steps.length,
    nextStep: result.nextStep,
    complete: result.nextStep === null,
    steps: test.steps.map((step) => {
      const own = answers.find((a) => a.step === step.id && a.item === '')
      return {
        id: step.id,
        status: result.statuses.get(step.id)!,
        answer: own?.answer ?? null,
        note: own?.note ?? null,
        updatedAt: own?.updatedAt ?? null,
        items: answers.filter((a) => a.step === step.id && a.item !== '').map((a) => ({ item: a.item, answer: a.answer, note: a.note })),
      }
    }),
    criteria: testCriteria(test).map((number) => ({
      number,
      name: names[number]?.[0] ?? number,
      level: names[number]?.[1] ?? 'A',
      inAudit: inAudit(audit, number),
      outcome: result.criteria.get(number)!,
      combined: all.get(number) ?? 'notChecked',
      checklist: results.find((r) => r.criterion === number && r.pageUrl === resultPage)?.outcome ?? 'notChecked',
    })),
    inventory:
      pageUrl && inventory
        ? { scanId: '0193b0e0-0000-7000-8000-0000000000a1', scanCreatedAt: '2026-12-01T09:00:00Z', url: pageUrl, data: inventory }
        : null,
  }
}

export function guidedOverview(audit: Audit, stored: StoredGuidedAnswer[], inventories: Record<string, PageInventory>): GuidedOverview {
  const progress: GuidedOverview['progress'] = []
  const pages = [...new Set(stored.map((a) => a.pageUrl))]
  for (const pageUrl of pages) {
    for (const test of guidedTests) {
      const answers = stored.filter((a) => a.test === test.id && a.pageUrl === pageUrl)
      if (answers.length === 0) continue
      const result = evaluate(test, answers, pageUrl ? inventories[pageUrl] : undefined)
      progress.push({
        pageUrl,
        test: test.id,
        answered: result.answered,
        total: test.steps.length,
        complete: result.nextStep === null,
        failed: [...result.criteria.values()].filter((o) => o === 'fail').length,
      })
    }
  }
  return {
    wcagVersion: audit.wcagVersion,
    wcagLevel: audit.wcagLevel,
    lockedAt: audit.lockedAt,
    tests: guidedTests.map((t) => ({ id: t.id, steps: t.steps.length, criteria: testCriteria(t) })),
    pages: audit.sample.pages.map((p) => ({ url: p.url, title: p.title, pageType: p.pageType })),
    progress,
  }
}

/** Records the combined results of a test's criteria in the checklist, as the server does; returns what changed. */
export function applyGuided(
  audit: Audit,
  test: GuidedTestDefinition,
  pageUrl: string,
  stored: StoredGuidedAnswer[],
  inventory: PageInventory | undefined,
  results: StoredResultLike[],
  user: string,
): { criterion: string; outcome: AuditOutcome }[] {
  const all = combined(stored, pageUrl, pageUrl ? inventory : undefined)
  const applied: { criterion: string; outcome: AuditOutcome }[] = []
  const resultPage = pageUrl || null
  const now = new Date().toISOString()
  for (const number of testCriteria(test)) {
    const outcome = all.get(number) ?? 'notChecked'
    if (outcome === 'notChecked' || !inAudit(audit, number)) continue
    let result = results.find((r) => r.criterion === number && r.pageUrl === resultPage)
    if (result?.outcome === outcome) continue
    if (!result) {
      result = { criterion: number, pageUrl: resultPage, outcome, note: null, updatedBy: user, updatedAt: now, history: [] }
      results.push(result)
    }
    result.outcome = outcome
    result.updatedBy = user
    result.updatedAt = now
    result.history = [...(result.history ?? []), { outcome, noteChanged: false, changedAt: now }]
    applied.push({ criterion: number, outcome })
  }
  return applied
}
