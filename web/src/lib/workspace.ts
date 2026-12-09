import steps from '@/workspace/steps.json'

/**
 * The test steps of every WCAG success criterion at Level A and AA, from `web/src/workspace/steps.json`; the server
 * reads the same file. Their wording is in `locales/<language>/auditSteps.json` (docs/audit-workspace.md).
 */
export interface TestStep {
  id: string
  tools: string[]
}

export const stepTools = ['visual', 'keyboard', 'screenReader', 'devTools', 'zoom', 'contrastTool', 'pointer', 'textSpacing', 'mediaPlayer', 'device'] as const

export const stepCatalog: { version: number; criteria: Record<string, TestStep[]> } = steps

/** The message key of a step's text: `auditSteps.c1_1_1.find.do`. */
export function stepKey(criterion: string, step: string, part: 'do' | 'expect'): string {
  return `auditSteps.c${criterion.replaceAll('.', '_')}.${step}.${part}`
}

/** Where the workspace keeps whether its single-key shortcuts are on (WCAG 2.1.4: they can be turned off). */
export const shortcutsStorageKey = 'eqlio.workspace.shortcuts'

export function shortcutsOn(): boolean {
  try {
    return localStorage.getItem(shortcutsStorageKey) === 'on'
  } catch {
    return false
  }
}

export function setShortcuts(on: boolean) {
  try {
    localStorage.setItem(shortcutsStorageKey, on ? 'on' : 'off')
  } catch {
    // Storage may be off; the choice then lasts for this page only.
  }
}

/** Whether a key press is meant for a form control rather than for a shortcut. */
export function typingIn(target: EventTarget | null): boolean {
  const element = target as HTMLElement | null
  if (!element) return false
  const tag = element.tagName
  return tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || element.isContentEditable
}
