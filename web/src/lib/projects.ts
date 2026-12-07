import type { ExtraMode, ProjectInput, ScanSettings } from '@/api'

/** Limits the API enforces; checked here first so errors appear without a round trip. */
export const projectLimits = {
  nameMaxLength: 100,
  maxPages: 10_000,
  maxDepth: 100,
  requestDelayMs: 60_000,
  concurrency: 10,
  patterns: 50,
  patternMaxLength: 500,
} as const

export const defaultSettings = (): ScanSettings => ({
  maxPages: 100,
  useSitemap: true,
  followLinks: true,
  maxDepth: 10,
  respectRobotsTxt: true,
  requestDelayMs: 500,
  includePatterns: [],
  excludePatterns: [],
  importantPatterns: [],
  viewports: ['desktop', 'mobile'],
  wcagVersion: '2.2',
  wcagLevel: 'AA',
  concurrency: 2,
  fullPageScreenshots: false,
  keyboardChecks: true,
  layoutChecks: true,
  checkLinks: true,
  checkExternalLinks: true,
  modes: [],
})

/** The extra modes in check order. */
export const extraModes: ExtraMode[] = ['dark', 'reduced-motion', 'forced-colors']

/** The form keeps numbers and pattern lists as the text the user typed. */
export interface ProjectForm {
  name: string
  baseUrl: string
  defaultLanguage: string
  /** `sitemap` and `links`, as ticked. */
  discovery: string[]
  maxPages: string | number
  maxDepth: string | number
  concurrency: string | number
  requestDelayMs: string | number
  /** `respect` when ticked. */
  robots: string[]
  viewports: string[]
  /** `fullPage` when ticked. */
  screenshots: string[]
  /** `keyboard` when ticked. */
  keyboard: string[]
  /** `layout` when ticked. */
  layout: string[]
  /** `check` and `external`, as ticked. */
  links: string[]
  /** The extra modes ticked. */
  modes: string[]
  wcagVersion: string
  wcagLevel: string
  includePatterns: string
  excludePatterns: string
  importantPatterns: string
}

export type ProjectField =
  | 'name'
  | 'baseUrl'
  | 'defaultLanguage'
  | 'discovery'
  | 'maxPages'
  | 'maxDepth'
  | 'concurrency'
  | 'requestDelayMs'
  | 'robots'
  | 'viewports'
  | 'wcagVersion'
  | 'wcagLevel'
  | 'includePatterns'
  | 'excludePatterns'
  | 'importantPatterns'

/** Field order on the page; the first field with an error takes focus. */
export const projectFields: ProjectField[] = [
  'name',
  'baseUrl',
  'defaultLanguage',
  'discovery',
  'maxPages',
  'maxDepth',
  'concurrency',
  'requestDelayMs',
  'robots',
  'viewports',
  'wcagVersion',
  'wcagLevel',
  'includePatterns',
  'excludePatterns',
  'importantPatterns',
]

/** For each invalid field, the key of its message under `projects.errors`. */
export type ProjectErrors = Partial<Record<ProjectField, string>>

export function toForm(project?: Omit<ProjectInput, 'team'>): ProjectForm {
  const settings = project?.settings ?? defaultSettings()
  return {
    name: project?.name ?? '',
    baseUrl: project?.baseUrl ?? '',
    defaultLanguage: project?.defaultLanguage ?? 'en',
    discovery: [...(settings.useSitemap ? ['sitemap'] : []), ...(settings.followLinks ? ['links'] : [])],
    maxPages: String(settings.maxPages),
    maxDepth: String(settings.maxDepth),
    concurrency: String(settings.concurrency),
    requestDelayMs: String(settings.requestDelayMs),
    robots: settings.respectRobotsTxt ? ['respect'] : [],
    viewports: [...settings.viewports],
    screenshots: settings.fullPageScreenshots ? ['fullPage'] : [],
    // Settings stored before keyboard checks existed have none; the API treats that as on.
    keyboard: settings.keyboardChecks === false ? [] : ['keyboard'],
    // Likewise for layout checks.
    layout: settings.layoutChecks === false ? [] : ['layout'],
    // Settings stored before the link check have none; the API treats that as on.
    links: [...(settings.checkLinks === false ? [] : ['check']), ...(settings.checkExternalLinks === false ? [] : ['external'])],
    // Settings stored before the extra modes have none.
    modes: [...(settings.modes ?? [])],
    wcagVersion: settings.wcagVersion,
    wcagLevel: settings.wcagLevel,
    includePatterns: settings.includePatterns.join('\n'),
    excludePatterns: settings.excludePatterns.join('\n'),
    // Settings stored before important pages have none.
    importantPatterns: (settings.importantPatterns ?? []).join('\n'),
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
      useSitemap: form.discovery.includes('sitemap'),
      followLinks: form.discovery.includes('links'),
      maxDepth: Number(form.maxDepth),
      respectRobotsTxt: form.robots.includes('respect'),
      requestDelayMs: Number(form.requestDelayMs),
      concurrency: Number(form.concurrency),
      viewports: form.viewports as ScanSettings['viewports'],
      fullPageScreenshots: form.screenshots.includes('fullPage'),
      keyboardChecks: form.keyboard.includes('keyboard'),
      layoutChecks: form.layout.includes('layout'),
      checkLinks: form.links.includes('check'),
      checkExternalLinks: form.links.includes('external'),
      modes: extraModes.filter((mode) => form.modes.includes(mode)),
      wcagVersion: form.wcagVersion as ScanSettings['wcagVersion'],
      wcagLevel: form.wcagLevel as ScanSettings['wcagLevel'],
      includePatterns: patternLines(form.includePatterns),
      excludePatterns: patternLines(form.excludePatterns),
      importantPatterns: patternLines(form.importantPatterns),
    },
  }
}

/** Number inputs hand their value over as a number once it parses, so accept both. */
function wholeNumberIn(value: string | number, max: number, min = 1): boolean {
  const text = String(value).trim()
  return /^\d+$/.test(text) && Number(text) >= min && Number(text) <= max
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

  if (!wholeNumberIn(form.maxDepth, projectLimits.maxDepth)) {
    errors.maxDepth = 'maxDepth'
  }

  if (!wholeNumberIn(form.concurrency, projectLimits.concurrency)) {
    errors.concurrency = 'concurrency'
  }

  if (!wholeNumberIn(form.requestDelayMs, projectLimits.requestDelayMs, 0)) {
    errors.requestDelayMs = 'requestDelayMs'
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

  const important = patternsError(form.importantPatterns)
  if (important) {
    errors.importantPatterns = important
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
    discovery: 'choose',
    maxPages: 'maxPages',
    maxDepth: 'maxDepth',
    concurrency: 'concurrency',
    requestDelayMs: 'requestDelayMs',
    robots: 'choose',
    viewports: 'viewports',
    wcagVersion: 'choose',
    wcagLevel: 'choose',
    includePatterns: 'invalidPattern',
    excludePatterns: 'invalidPattern',
    importantPatterns: 'invalidPattern',
  }

  const formFieldFor: Record<string, ProjectField> = {
    useSitemap: 'discovery',
    followLinks: 'discovery',
    respectRobotsTxt: 'robots',
  }

  for (const key of Object.keys(fields)) {
    const name = key.replace(/^settings\./, '')
    const field = (formFieldFor[name] ?? name) as ProjectField
    if (projectFields.includes(field)) {
      errors[field] = messages[field]
    }
  }

  return errors
}
