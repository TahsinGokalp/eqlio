import definitions from '@/guided/tests.json'

/**
 * The guided tests' steps, as `web/src/guided/tests.json` defines them for the server too. Their wording is in
 * `locales/<language>/guided.json`, so it can be translated without changing code.
 */
export interface GuidedStepDefinition {
  id: string
  kind: 'question' | 'precondition'
  criteria: string[]
  partial: string[]
  list: 'images' | 'headings' | 'fields' | 'media' | null
  show: string | null
}

export interface GuidedTestDefinition {
  id: string
  steps: GuidedStepDefinition[]
}

type RawStep = { id: string; kind?: string; criteria?: string[]; partial?: string[]; list?: string; show?: string }

export const guidedTests: GuidedTestDefinition[] = (definitions.tests as { id: string; steps: RawStep[] }[]).map((test) => ({
  id: test.id,
  steps: test.steps.map((step) => ({
    id: step.id,
    kind: step.kind === 'precondition' ? 'precondition' : 'question',
    criteria: step.criteria ?? [],
    partial: step.partial ?? [],
    list: (step.list as GuidedStepDefinition['list']) ?? null,
    show: step.show ?? null,
  })),
}))

export function findGuidedTest(id: string): GuidedTestDefinition | undefined {
  return guidedTests.find((test) => test.id === id)
}
