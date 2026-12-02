import type { ProjectInput, ScanSettings } from '@/api'

/** Limits the API enforces; checked here first so errors appear without a round trip. */
export const projectLimits = {
  nameMaxLength: 100,
  maxPages: 10_000,
  concurrency: 10,
  patterns: 50,
  patternMaxLength: 500,
} as const

export const defaultSettings = (): ScanSettings => ({
  maxPages: 100,
  includePatterns: [],
  excludePatterns: [],
  viewports: ['desktop'],
  wcagVersion: '2.2',
  wcagLevel: 'AA',
  concurrency: 2,
})

/** The form keeps numbers and pattern lists as the text the user typed. */
export interface ProjectForm {
  name: string
  baseUrl: string
  defaultLanguage: string
  maxPages: string | number
  concurrency: string | number
  viewports: string[]
  wcagVersion: string
  wcagLevel: string
  includePatterns: string
  excludePatterns: string
}

export type ProjectField =
  | 'name'
  | 'baseUrl'
  | 'defaultLanguage'
  | 'maxPages'
  | 'concurrency'
  | 'viewports'
  | 'wcagVersion'
  | 'wcagLevel'
  | 'includePatterns'
  | 'excludePatterns'

/** Field order on the page; the first field with an error takes focus. */
export const projectFields: ProjectField[] = [
  'name',
  'baseUrl',
  'defaultLanguage',
  'maxPages',
  'concurrency',
  'viewports',
  'wcagVersion',
  'wcagLevel',
  'includePatterns',
  'excludePatterns',
]

/** For each invalid field, the key of its message under `projects.errors`. */
export type ProjectErrors = Partial<Record<ProjectField, string>>

export function toForm(project?: ProjectInput): ProjectForm {
  const settings = project?.settings ?? defaultSettings()
  return {
    name: project?.name ?? '',
    baseUrl: project?.baseUrl ?? '',
    defaultLanguage: project?.defaultLanguage ?? 'en',
    maxPages: String(settings.maxPages),
    concurrency: String(settings.concurrency),
    viewports: [...settings.viewports],
    wcagVersion: settings.wcagVersion,
    wcagLevel: settings.wcagLevel,
    includePatterns: settings.includePatterns.join('\n'),
    excludePatterns: settings.excludePatterns.join('\n'),
  }
}

export function patternLines(text: string): string[] {
  return [...new Set(text.split('\n').map((line) => line.trim()).filter(Boolean))]
}

export function toInput(form: ProjectForm): ProjectInput {
  return {
    name: form.name.trim(),
    baseUrl: form.baseUrl.trim(),
    defaultLanguage: form.defaultLanguage as ProjectInput['defaultLanguage'],
    settings: {
      maxPages: Number(form.maxPages),
      concurrency: Number(form.concurrency),
      viewports: form.viewports as ScanSettings['viewports'],
      wcagVersion: form.wcagVersion as ScanSettings['wcagVersion'],
      wcagLevel: form.wcagLevel as ScanSettings['wcagLevel'],
      includePatterns: patternLines(form.includePatterns),
      excludePatterns: patternLines(form.excludePatterns),
    },
  }
}

/** Number inputs hand their value over as a number once it parses, so accept both. */
function wholeNumberIn(value: string | number, max: number): boolean {
  const text = String(value).trim()
  return /^\d+$/.test(text) && Number(text) >= 1 && Number(text) <= max
}

function patternsError(text: string): string | undefined {
  const lines = patternLines(text)
  if (lines.length > projectLimits.patterns) {
    return 'tooManyPatterns'
  }
  if (lines.some((line) => !line.startsWith('/') || /\s/.test(line) || line.length > projectLimits.patternMaxLength)) {
    return 'invalidPattern'
  }
  return undefined
}

/** Returns the message key (under `projects.errors`) for each invalid field. */
export function validateProject(form: ProjectForm): ProjectErrors {
  const errors: ProjectErrors = {}
  const name = form.name.trim()

  if (!name) {
    errors.name = 'nameRequired'
  } else if (name.length > projectLimits.nameMaxLength) {
    errors.name = 'nameTooLong'
  }

  if (!/^https?:\/\/[^\s/?#]+/i.test(form.baseUrl.trim())) {
    errors.baseUrl = 'invalidUrl'
  }

  if (!wholeNumberIn(form.maxPages, projectLimits.maxPages)) {
    errors.maxPages = 'maxPages'
  }

  if (!wholeNumberIn(form.concurrency, projectLimits.concurrency)) {
    errors.concurrency = 'concurrency'
  }

  if (form.viewports.length === 0) {
    errors.viewports = 'viewports'
  }

  const include = patternsError(form.includePatterns)
  if (include) {
    errors.includePatterns = include
  }

  const exclude = patternsError(form.excludePatterns)
  if (exclude) {
    errors.excludePatterns = exclude
  }

  return errors
}

/** Maps the API's field names (`settings.maxPages`) to the form's and a message key. */
export function serverErrors(fields: Record<string, string[]>): ProjectErrors {
  const errors: ProjectErrors = {}
  const messages: Record<ProjectField, string> = {
    name: 'nameRequired',
    baseUrl: 'invalidUrl',
    defaultLanguage: 'choose',
    maxPages: 'maxPages',
    concurrency: 'concurrency',
    viewports: 'viewports',
    wcagVersion: 'choose',
    wcagLevel: 'choose',
    includePatterns: 'invalidPattern',
    excludePatterns: 'invalidPattern',
  }

  for (const key of Object.keys(fields)) {
    const field = key.replace(/^settings\./, '') as ProjectField
    if (projectFields.includes(field)) {
      errors[field] = messages[field]
    }
  }

  return errors
}
