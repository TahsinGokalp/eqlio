import type { PaletteId } from '@/lib/palette'
import type { LocaleCode } from '@/i18n'

export type ScanStatus = 'pending' | 'running' | 'completed' | 'failed' | 'cancelled' | 'interrupted'

/** `site` crawls from the start address as the project's settings say; `page` checks only that address. */
export type ScanMode = 'site' | 'page' | 'flow'

/** Issues the score counts, by their most severe impact. */
export interface SeverityCounts {
  critical: number
  serious: number
  moderate: number
  minor: number
}

/** The accessibility score: it reflects the automated checks only and is not a statement of conformance. */
export interface Score {
  /** 0 to 100; null while no page has been checked. */
  value: number | null
  /** The version of the formula; scores of different versions do not compare. */
  version: number
  issues: SeverityCounts
  /** Failures of rules that check only level AAA criteria, counted apart: they do not change the score. */
  aaaIssues?: number
}

/** What changed in a completed scan since the completed scan before it. */
export interface TrendChanges {
  /** The earlier scan; null when it was deleted since. */
  comparedScanId: string | null
  new: number
  reopened: number
  fixed: number
}

/** One finished scan that checked at least one page. */
export interface TrendPoint {
  scanId: string
  createdAt: string
  status: ScanStatus
  mode: ScanMode
  trigger: ScanTrigger
  checkedPages: number
  score: Score
  /** Null for a scan that did not complete or had no completed scan before it. */
  changes: TrendChanges | null
}

/** A project's finished scans over time, oldest first. */
export interface ProjectTrend {
  projectId: string
  from: string | null
  to: string | null
  /** The version of the score formula the scores are computed with. */
  scoreVersion: number
  /** The scans in the range; only the latest 500 are listed. */
  total: number
  points: TrendPoint[]
}

export interface ProjectScore extends Score {
  /** The scan the score is taken from: the project's latest finished scan that checked a page. */
  scanId: string
  scannedAt: string
}

export interface ScanSummary {
  id: string
  projectId: string
  projectName: string
  url: string
  mode: ScanMode
  status: ScanStatus
  pageTitle: string | null
  /** Why the scan failed or was interrupted, in English; see `problem`. */
  error: string | null
  /** Why the scan failed or was interrupted, as a code to translate; empty for scans that ended before codes were stored. */
  problem: ScanProblem | null
  /** Elements that failed a rule. */
  issueCount: number
  /** Elements the rule engine could not decide on; a person needs to check them. */
  needsReviewCount: number
  /** Pages found so far that the scan visits (pages robots.txt leaves out are not counted). */
  pageCount: number
  /** Of those, the pages already visited. */
  pagesDone: number
  /** More pages were found than the page limit allows. */
  limitReached: boolean
  cancelRequested: boolean
  createdAt: string
  finishedAt: string | null
  /** `scheduled` when the project's schedule started the scan; `manual` (or left out) when someone did. */
  trigger?: ScanTrigger
  /** Left out where a list does not carry it, for example right after a scan is queued. */
  score?: Score | null
  /** For a `flow` scan, the user flow it ran; null once the flow is deleted. */
  flowId?: string | null
  /** For a `flow` scan, the name of the flow it ran. */
  flowName?: string | null
  /**
   * When the scan's results were removed under a retention rule; empty while they are kept. Its counts and score are
   * those it had then.
   */
  prunedAt?: string | null
}

/** How long scan results are kept; an empty limit means none. */
export interface Retention {
  keepScans: number | null
  keepDays: number | null
}

export interface ProjectStorage {
  id: string
  name: string
  /** The project's own rule; null when it follows the installation's. */
  retention: Retention | null
  scans: number
  /** Scans whose results were removed. */
  prunedScans: number
  /** The size of the project's rows, without indexes; an estimate. */
  databaseBytes: number
  files: number
  fileBytes: number
}

export type CleanupKind = 'retention' | 'scan' | 'project'

export interface CleanupCounts {
  scans: number
  pages: number
  findings: number
  reports: number
  files: number
  bytes: number
}

export interface CleanupRecord extends CleanupCounts {
  id: number
  kind: CleanupKind
  at: string
  projectId: string | null
  /** Null once the project is deleted. */
  projectName: string | null
}

export interface Storage {
  retention: Retention
  databaseBytes: number
  files: number
  fileBytes: number
  projects: ProjectStorage[]
  cleanups: CleanupRecord[]
}

/** Why a scan or a page went wrong: a code the interface translates, and the values its text names. */
export interface ScanProblem {
  code: string
  args?: Record<string, string> | null
}

/** A screen size a checked page could not be checked at, and why. */
export interface ViewportProblem {
  viewport: Viewport
  problem: ScanProblem
}

export type ScanPageStatus = 'queued' | 'running' | 'completed' | 'failed' | 'skipped' | 'cancelled'

export type ScanPageReason = 'robots' | 'notHtml' | 'offSite' | 'duplicate' | 'httpError' | 'blocked' | 'loadFailed' | 'signInPage'

export interface ScanPage {
  id: number
  url: string
  /** Where the page ended up after redirects, if somewhere else. */
  finalUrl: string | null
  status: ScanPageStatus
  reason: ScanPageReason | null
  httpStatus: number | null
  title: string | null
  /** Details in English for a failed or skipped page; see `problem`. */
  error: string | null
  /** Why the page failed or was skipped, as a code to translate. */
  problem: ScanProblem | null
  /** For a checked page, the screen sizes it could not be checked at, and why. */
  viewportProblems: ViewportProblem[] | null
  depth: number
  /** The screen sizes the page was checked at; empty until it is checked. */
  viewports: Viewport[]
  issueCount: number
  /** A screenshot of the whole page is stored (only when the project asks for one). */
  hasScreenshot: boolean
  /** The page state a user flow's scan step recorded; null for pages opened by address. */
  state?: string | null
  /** The scan pressed Tab through the page; see `api.getPageKeyboard`. */
  hasKeyboard?: boolean
  /** Extra modes not checked on the page because it looked the same in them (no dark colour scheme); null for none. */
  skippedModes?: ExtraMode[] | null
}

/** Why a keyboard walk ended. */
export type KeyboardWalkEnd = 'completed' | 'noStops' | 'stopLimit' | 'timeLimit' | 'trapped' | 'interrupted'

/** Whether focus on a stop could be seen. */
export type KeyboardFocusVisibility = 'visible' | 'faint' | 'none' | 'offscreen' | 'notChecked'

/** One element the focus reached, in CSS pixels of the page screenshot. */
export interface KeyboardStop {
  number: number
  selector: string
  role: string
  name: string
  x: number
  y: number
  width: number
  height: number
  /** In fixed or sticky content: placed where it shows at the top of the page. */
  fixed: boolean
  tabIndex: number | null
  focusVisible: KeyboardFocusVisibility
  changedPixels: number | null
  obscured: 'no' | 'partly' | 'entirely'
  inFrame: boolean
}

/** The keyboard walk of one page (docs/keyboard-checks.md). */
export interface KeyboardWalk {
  stops: KeyboardStop[]
  end: KeyboardWalkEnd
  durationMs: number
  viewportWidth: number
  viewportHeight: number
  /** Size of the page screenshot; 0 without one. */
  pageWidth: number
  pageHeight: number
  /** Elements Tab could reach, counted before the walk. */
  tabbable: number
  skipLink: { stop: number; text: string; target: string; targetExists: boolean; works: boolean } | null
  /** Stop numbers of the part of the page focus stayed in. */
  trap: number[]
}

export interface ScanPageKeyboard {
  pageId: number
  url: string
  finalUrl: string | null
  title: string | null
  viewport: Viewport | null
  hasScreenshot: boolean
  walk: KeyboardWalk
}

/** A WCAG success criterion, named in the language the results were asked for. */
export interface WcagCriterion {
  number: string
  name: string
  /** Empty only for an EN 301 549 clause checked by hand that an issue was recorded from. */
  level: 'A' | 'AA' | 'AAA' | ''
  /** The WCAG version that introduced it. */
  version: string
  /**
   * The EN 301 549 clause that requires it, for example `9.1.4.3`; null for a Level AAA criterion. An issue recorded
   * from an EN 301 549 clause checked by hand carries that clause as its number and here, with an empty level.
   */
  en301549?: string | null
}

/** How much of a success criterion the rule engine checks. */
export type WcagAutomation = 'automated' | 'partial' | 'manual'

export interface CriterionListItem extends WcagCriterion {
  automation: WcagAutomation
  /** The criterion's page in the WCAG Understanding documents. */
  understandingUrl: string | null
  /** The rules a project with this version and level runs for it. */
  rules: string[]
}

export interface CriterionList {
  version: string
  level: string
  engineVersion: string | null
  criteria: CriterionListItem[]
}

/** Why an element has no screenshot. */
export type ScreenshotSkip = 'notFound' | 'hidden' | 'zeroSize' | 'limit' | 'tooLarge' | 'failed'

export interface ScanIssue {
  id: number
  /** The page the element is on. */
  pageId: number | null
  /** The address of that page. */
  pageUrl: string | null
  /** `violation`: the element failed the rule; `needsReview`: the engine could not decide. */
  kind: 'violation' | 'needsReview'
  ruleId: string
  impact: 'critical' | 'serious' | 'moderate' | 'minor'
  help: string
  description: string | null
  helpUrl: string | null
  /** The rule checks good practice that no success criterion requires. */
  bestPractice: boolean
  /** The success criteria the rule checks. */
  criteria: WcagCriterion[]
  /** The screen sizes the element failed the rule at; an element failing at several sizes is listed once. */
  viewports: Viewport[]
  selector: string | null
  html: string | null
  /** A framed screenshot of the element is stored; see `api.issueScreenshotUrl`. */
  hasScreenshot: boolean
  /** Why there is no screenshot; null when there is one, or for results stored before screenshots. */
  screenshotSkip: ScreenshotSkip | null
  /**
   * For findings of the layout checks: the element before the page was changed is at
   * `api.issueBeforeScreenshotUrl`, and the screenshot above shows it after the change.
   */
  hasBeforeScreenshot?: boolean
  /** The modes the element failed the rule in (`default` unless the project checks extra modes). */
  modes?: DisplayMode[] | null
}

export interface ScanDetail {
  summary: ScanSummary
  engineVersion: string | null
  /** The screen sizes every page of the scan is checked at, desktop first. */
  viewports: Viewport[]
  /** Pages checked so far; the pages and findings themselves are read a page at a time. */
  checkedPageCount: number
  /** What changed since the completed scan before, with up to ten issues per group; null until the scan completes. */
  comparison: ScanComparison | null
  /** How each step of the user flows the scan ran went; null when it ran none. */
  flowSteps?: FlowStepResult[] | null
  /** Documents found linked from the scan's pages (site scans only). */
  documentCount?: number
  /** Links found on the scan's pages for the broken-link check (site scans only). */
  linkCount?: number
  /** Those of them found broken. */
  brokenLinkCount?: number
  /** Video, audio and embedded players found on the scan's pages. */
  mediaCount?: number
  /** The extra modes every page is also checked in, with the pages skipped in each; null for none. */
  modes?: { mode: ExtraMode; skippedPageCount: number }[] | null
}

export type MediaKind = 'video' | 'audio' | 'embed'
export const mediaKinds: readonly MediaKind[] = ['video', 'audio', 'embed']
export type MediaVerdict = 'failure' | 'review' | 'none'
export type MediaFindingCode = 'captions' | 'descriptions' | 'transcript' | 'audioControl' | 'pause' | 'embed'

export interface MediaFinding {
  code: MediaFindingCode
  /** The page shows the problem for certain; otherwise a person has to check. */
  failure: boolean
  /** WCAG success criteria, such as `1.2.2`. */
  criteria: string[]
}

export interface ScanMediaPage {
  pageId: number
  pageUrl: string
  pageTitle: string | null
  selector: string
}

export interface ScanMedia {
  kind: MediaKind
  source: string | null
  /** For a player: `youtube`, `vimeo` and the like, or `other`. */
  provider: string | null
  name: string | null
  captions: boolean
  descriptions: boolean
  autoplay: boolean
  muted: boolean
  controls: boolean
  loop: boolean
  /** Seconds, when the browser had read it. */
  duration: number | null
  hidden: boolean
  pauseNearby: boolean
  /** Text of a nearby link or heading that may be a transcript; a guess. */
  transcript: string | null
  verdict: MediaVerdict
  findings: MediaFinding[]
  pages: ScanMediaPage[]
}

/** A text and background colour that failed the contrast check together in a scan. */
export interface ContrastColorPair {
  foreground: string
  background: string
  /** Elements with this pair. */
  occurrences: number
}

/** The colours of the contrast failures in a project's latest finished scan, for the palette tool. */
export interface ContrastColorList {
  /** Null when the project has no finished scan. */
  scanId: string | null
  scanCreatedAt: string | null
  pairs: ContrastColorPair[]
}

export interface ScanMediaList {
  counts: Record<MediaKind, number>
  failures: number
  truncated: boolean
  media: ScanMedia[]
}

export type DocumentType = 'pdf' | 'word' | 'excel' | 'powerPoint'
export const documentTypes: readonly DocumentType[] = ['pdf', 'word', 'excel', 'powerPoint']
export type DocumentStatus = 'pending' | 'checked' | 'failed' | 'skipped'
export type DocumentProblem = 'offSite' | 'robots' | 'blocked' | 'httpError' | 'unreachable'

export interface ScanDocumentLink {
  pageId: number
  pageUrl: string
  pageTitle: string | null
  /** The text a reader hears for the link; null when it has none. */
  text: string | null
  namesType: boolean
  namesSize: boolean
}

export interface ScanDocument {
  id: number
  url: string
  type: DocumentType
  status: DocumentStatus
  problem: DocumentProblem | null
  httpStatus: number | null
  contentType: string | null
  /** Bytes, from the server's headers; null when it did not say. */
  size: number | null
  /** PDF only: tagged or not; null when the first bytes did not tell. */
  tagged: boolean | null
  hasTitle: boolean | null
  hasLanguage: boolean | null
  language: string | null
  /** Some link to it does not say the file's type and size: a suggestion, not a failure. */
  linkTextSuggestion: boolean
  links: ScanDocumentLink[]
}

export interface ScanDocumentList {
  counts: Record<DocumentType, number>
  /** Some documents are still waiting to be checked. */
  pending: boolean
  documents: ScanDocument[]
}

export type LinkStatus = 'pending' | 'ok' | 'warning' | 'broken' | 'unverified' | 'skipped'
/** The filters of the link list, most important first. */
export const linkStatuses: readonly LinkStatus[] = ['broken', 'unverified', 'warning', 'ok', 'skipped', 'pending']
export type LinkProblem =
  | 'httpError'
  | 'timeout'
  | 'dnsError'
  | 'unreachable'
  | 'missingAnchor'
  | 'tooManyRedirects'
  | 'redirectChain'
  | 'botBlocked'
  | 'robots'
  | 'blocked'
  | 'externalOff'
export type LinkScope = 'internal' | 'external'

export interface ScanLinkOccurrence {
  pageId: number
  pageUrl: string
  pageTitle: string | null
  /** The text a reader hears for the link; null when it has none. */
  text: string | null
  /** One of the page's first links, pointing at a place on the same page. */
  skipLink: boolean
}

export interface ScanLink {
  id: number
  /** The address with its fragment, if any. */
  url: string
  external: boolean
  status: LinkStatus
  problem: LinkProblem | null
  httpStatus: number | null
  /** Where the redirects ended; null without redirects. */
  finalUrl: string | null
  redirects: number
  /** `2.4.1` for a broken skip link; null otherwise. */
  criterion: string | null
  occurrences: ScanLinkOccurrence[]
}

export interface ScanLinkList {
  counts: Record<LinkStatus, number>
  /** Some links are still waiting to be checked. */
  pending: boolean
  /** Links matching the filters; at most 1000 are in `links`. */
  total: number
  links: ScanLink[]
}

export type FlowKind = 'signIn' | 'journey'

export type FlowAction = 'goto' | 'click' | 'fill' | 'select' | 'wait' | 'scan'

/** How a step finds its element: by a role (and name), a label or a CSS selector; exactly one of them. */
export interface FlowTarget {
  role?: string | null
  name?: string | null
  label?: string | null
  css?: string | null
}

export interface FlowStep {
  action: FlowAction
  target?: FlowTarget | null
  url?: string | null
  text?: string | null
  /** The name of the secret a `fill` step types instead of a text. */
  secret?: string | null
  option?: string | null
  milliseconds?: number | null
  state?: string | null
}

export type FlowStepStatus = 'passed' | 'failed' | 'notRun'

export interface FlowStepResult {
  /** The step's place in the scan's list; its screenshot is at `api.flowStepScreenshotUrl`. */
  position: number
  flow: FlowKind
  index: number
  /** The step's action; `verify` is the check of the session after a sign-in flow is tried. */
  action: FlowAction | 'verify'
  /** What the step acts on: an address, an element or a page state; never a typed value. */
  description: string
  status: FlowStepStatus
  url: string | null
  durationMs: number
  problem: ScanProblem | null
  hasScreenshot: boolean
}

export interface FlowRun {
  scanId: string
  status: ScanStatus
  problem: ScanProblem | null
  createdAt: string
  finishedAt: string | null
  steps: FlowStepResult[]
}

export interface UserFlow {
  id: string
  name: string
  kind: FlowKind
  steps: FlowStep[]
  /** The flow's secrets by name; their values are never sent back. */
  secretNames: string[]
  secretsOrigin: string | null
  /** False once the home address moved to another site: enter the secrets again. */
  secretsOriginMatches: boolean
  secretsUnreadable: boolean
  createdAt: string
  updatedAt: string
  lastRun: FlowRun | null
}

export interface UserFlowInput {
  name: string
  kind: FlowKind
  steps: FlowStep[]
  /** Every secret; a value of null keeps the stored one. */
  secrets: { name: string; value: string | null }[]
}

/** The issues of one kind of change between two scans. */
export interface ScanChangeGroup {
  /** All issues of the group. */
  count: number
  /** The most severe of them; a fixed issue as the earlier scan found it. */
  items: IssueGroup[]
}

/** What changed between two scans of a project; only the pages both checked are compared. */
export interface ScanComparison {
  scanId: string
  /** Null when there was no completed scan before to compare with, or it was deleted. */
  earlierScanId: string | null
  earlierCreatedAt: string | null
  laterScanId: string | null
  laterCreatedAt: string | null
  /** Pages both scans checked. */
  commonPageCount: number
  /** Stored when the scan finished, rather than computed on request. */
  stored: boolean
  new: ScanChangeGroup
  reopened: ScanChangeGroup
  fixed: ScanChangeGroup
  recurring: ScanChangeGroup
}

/** One page of a longer list. */
export interface PagedList<T> {
  items: T[]
  /** Items on every page of the list. */
  total: number
  page: number
  pageSize: number
}

/** The findings of one rule in a scan. */
export interface ScanRuleGroup {
  ruleId: string
  /** The severity of the rule's first finding. */
  impact: Impact
  help: string
  description: string | null
  helpUrl: string | null
  bestPractice: boolean
  criteria: WcagCriterion[]
  /** The screen sizes the elements failed the rule at. */
  viewports: Viewport[]
  /** One per element and page. */
  elementCount: number
  pageCount: number
}

export interface ScanRuleGroupList {
  /** Most severe first. */
  items: ScanRuleGroup[]
  /** Findings that match the filters. */
  total: number
  /** Findings that match the filters other than the screen size. */
  anyViewportTotal: number
  /** For each screen size of the scan, the findings at it that match the other filters. */
  viewports: { viewport: Viewport; count: number }[]
  /** For a scan with extra modes, the findings in each mode (the default included) that match the other filters. */
  modes?: { mode: DisplayMode; count: number }[] | null
  /** Findings that match the filters other than the mode. */
  anyModeTotal?: number
}

/** Filters of a scan's findings; `kind` defaults to both kinds. */
export interface ScanFindingFilter {
  pageId?: number | null
  viewport?: Viewport | null
  mode?: DisplayMode | null
  kind?: FindingKind
}

export type Viewport = 'desktop' | 'mobile'

/** An extra mode a project can have its pages checked in (docs/display-modes.md). */
export type ExtraMode = 'dark' | 'reduced-motion' | 'forced-colors'

/** A mode a finding was found in: the default, or one of the extra modes. */
export type DisplayMode = 'default' | ExtraMode

export type Impact = ScanIssue['impact']
export type FindingKind = ScanIssue['kind']

/** One issue of a list: the same rule failing on the same element, on every page it is on. */
export interface IssueGroup {
  id: number
  /** The scan the counts and pages come from; null for a manual issue. */
  scanId: string | null
  kind: FindingKind
  ruleId: string
  /** The most severe impact among the occurrences shown. */
  impact: Impact
  help: string
  helpUrl: string | null
  bestPractice: boolean
  criteria: WcagCriterion[]
  viewports: Viewport[]
  /** Elements found, one per page and element. */
  occurrenceCount: number
  pageCount: number
  /** Up to five of the affected pages, by address. */
  samplePages: { id: number; url: string }[]
  firstSeenAt: string
  lastSeenAt: string
  /** Where the issue stands now. */
  status: IssueStatus
  /** When a scan found it again after it had been fixed. */
  reopenedAt: string | null
  /** A person's decision on a result the rule engine could not decide on; null while there is none. */
  review: IssueReview | null
  /** `manual` for an issue recorded from a failed criterion of an audit. */
  source: IssueSource
  /** A manual issue's description, as entered. */
  title: string | null
  pageUrl: string | null
  selector: string | null
  auditId: string | null
  /** For a manual issue recorded from an assistive technology or user test session, that session. */
  testSessionId?: number | null
  /** For a manual issue recorded from an AI review finding, the kind of review. */
  aiReview?: AiReviewKind | null
  /** The person the issue is assigned to; null while it is unassigned. */
  assignee?: IssueUser | null
  /** How soon the issue is worth fixing, and why. */
  priority?: IssuePriority | null
  /** The modes it was found in on any page. */
  modes?: DisplayMode[] | null
  /** The RGAA criteria it belongs to, such as `1.1`: from the RGAA tests its rule names, or the criterion it was recorded from. */
  rgaa?: string[] | null
}

/** A user group an issue mostly affects (Eqlio's own estimate from its success criteria). */
export type UserGroup = 'blind' | 'lowVision' | 'colour' | 'deaf' | 'motor' | 'cognitive' | 'seizures'

/** How soon an issue is worth fixing, and what it was computed from (see docs/issue-priority.md). */
export interface IssuePriority {
  /** Higher is sooner. */
  value: number
  /** The version of the formula. */
  version: number
  impact: Impact
  /** The pages it was counted on. */
  pages: number
  /** The pages the scan checked; 0 for an issue recorded from an audit. */
  checkedPages: number
  /** Found on two or more pages: one fix covers all of them. */
  shared: boolean
  /** The lowest WCAG level among its criteria; null for a best practice. */
  level: 'A' | 'AA' | 'AAA' | null
  groups: UserGroup[]
  /** Found on a page that matches one of the project's important page patterns. */
  important: boolean
}

/** A person issues can be assigned to. */
export interface IssueUser {
  id: string
  email: string
}

/** Where an issue comes from: a scan, or a person who recorded it in an audit. */
export type IssueSource = 'scan' | 'manual'

export type IssueStatus = 'open' | 'fixed' | 'ignored' | 'falsePositive'

/** A person's decision on a result the rule engine could not decide on. */
export type IssueReview = 'problem' | 'notProblem' | 'later'

/** The review filter: a decision, or `pending` for none yet. */
export type IssueReviewFilter = IssueReview | 'pending'

/** One change of an issue's status, note, review decision or assignee. */
export interface IssueStatusChange {
  fromStatus: IssueStatus
  toStatus: IssueStatus
  noteChanged: boolean
  /** The new note when `noteChanged`; null when it was removed. */
  note: string | null
  reviewChanged: boolean
  /** The new review decision when `reviewChanged`; null when it was removed. */
  review: IssueReview | null
  /**
   * `manual`; a scan's `foundAgain` or `notFound`; or `accountDisabled` / `accountDeleted` when the assignee's account
   * was disabled or deleted and the issue became unassigned.
   */
  cause: 'manual' | 'foundAgain' | 'notFound' | 'accountDisabled' | 'accountDeleted' | 'accessRemoved'
  /** The e-mail address of the person who made the change. */
  changedBy: string | null
  /** The scan that made an automatic change. */
  scanId: string | null
  changedAt: string
  assignmentChanged?: boolean
  /** The person it was assigned to before, when `assignmentChanged`; null when unassigned or the account is gone. */
  fromAssignee?: string | null
  /** The person it is assigned to now, when `assignmentChanged`; null when unassigned or the account is gone. */
  toAssignee?: string | null
}

/** A comment on an issue: plain text, shown as text. */
export interface IssueComment {
  id: number
  issueId: number
  body: string
  /** The author's e-mail address, while the account exists. */
  author: string | null
  createdAt: string
  editedAt: string | null
  /** The signed-in user may change and delete it. */
  canChange: boolean
}

/** One entry of an issue's activity stream. */
export type IssueActivityEntry =
  | { type: 'change'; at: string; change: IssueStatusChange; comment: null }
  | { type: 'comment'; at: string; change: null; comment: IssueComment }

export interface IssueActivity {
  /** The most recent entries, oldest first. */
  items: IssueActivityEntry[]
  /** Every change and comment the issue has. */
  total: number
  canComment: boolean
}

/** When the installation sends the weekly digest. */
export interface DigestSchedule {
  day: ScheduleDay
  /** HH:mm in the time zone. */
  time: string
  timeZone: string
}

/** The signed-in user's e-mails: about issues assigned to them or comments that mention them, and the weekly digest. */
export interface NotificationSettings {
  issues: boolean
  language: ProjectLanguage
  /** Whether the user gets the weekly digest. */
  digest: boolean
  /** Whether the digest is sent even in a week in which nothing changed. */
  digestWhenQuiet: boolean
  /** The projects the digest covers; empty for every project. */
  digestProjects: string[]
  /** Whether a mail server is set up; without one the digest is hidden. */
  mailConfigured: boolean
  schedule: DigestSchedule
}

export interface NotificationSettingsInput {
  issues: boolean
  language: ProjectLanguage
  digest?: boolean
  digestWhenQuiet?: boolean
  digestProjects?: string[]
}

export interface IssueState {
  status: IssueStatus
  note: string | null
  statusChangedAt: string | null
  reopenedAt: string | null
  review: IssueReview | null
  /** The most recent changes, newest first. */
  history: IssueStatusChange[]
  /** The person the issue is assigned to; null while it is unassigned. */
  assignee?: IssueUser | null
}

export interface IssueList {
  items: IssueGroup[]
  /** Issues matching the filters, on every page of the list. */
  total: number
  page: number
  pageSize: number
  /** The success criteria of every issue in the list's scope, whatever the filters. */
  criteria: WcagCriterion[]
}

export type IssueSort = 'priority' | 'pages' | 'impact' | 'occurrences' | 'rule' | 'firstSeen' | 'lastSeen'

/** Filters, sort order and page of an issue list; empty fields are left out. */
export interface IssueQuery {
  impact?: Impact
  criterion?: string
  /** An EN 301 549 clause, for example `9.1.4.3`. */
  clause?: string
  /** RGAA criteria, for example `1.1`; several are separated by commas. */
  rgaa?: string
  level?: 'A' | 'AA' | 'AAA'
  /** Part of a page address. */
  url?: string
  viewport?: Viewport
  /** Only occurrences found in this mode. */
  mode?: DisplayMode
  kind?: FindingKind
  status?: IssueStatus
  review?: IssueReviewFilter
  /** `true`: issues on two or more pages (a shared element); `false`: on one page only. */
  shared?: 'true' | 'false'
  /** Part of an element's selector or HTML. */
  element?: string
  /** Issues new, back or found again in the scan, compared with the scan before; for a scan's list. */
  change?: 'new' | 'reopened' | 'recurring'
  /** `me`, `none` (unassigned) or a user's id. */
  assignee?: string
  sort?: IssueSort
  dir?: 'asc' | 'desc'
  page?: number
  pageSize?: number
}

/** One element an issue was found on. */
export interface IssueElement {
  /** The finding; its screenshot is at `api.issueScreenshotUrl(scanId, id)`. */
  id: number
  impact: Impact
  viewports: Viewport[]
  selector: string | null
  html: string | null
  hasScreenshot: boolean
  screenshotSkip: ScreenshotSkip | null
  /** For findings of the layout checks: a screenshot before the page was changed; see `api.issueBeforeScreenshotUrl`. */
  hasBeforeScreenshot?: boolean
  /** The modes the element failed the rule in. */
  modes?: DisplayMode[] | null
}

export interface IssueDetail {
  id: number
  projectId: string
  projectName: string
  /** The scan the counts, pages and elements come from; null for a manual issue. */
  scanId: string | null
  scanCreatedAt: string | null
  kind: FindingKind
  ruleId: string
  impact: Impact
  help: string
  description: string | null
  helpUrl: string | null
  bestPractice: boolean
  criteria: WcagCriterion[]
  viewports: Viewport[]
  occurrenceCount: number
  pageCount: number
  firstSeenAt: string
  lastSeenAt: string
  state: IssueState
  /** The most recent scans that found the issue, newest first. */
  scans: { id: string; createdAt: string }[]
  /** One page of the affected pages, each with its elements. */
  pages: {
    items: { id: number; url: string; title: string | null; elements: IssueElement[] }[]
    total: number
    page: number
    pageSize: number
  }
  source: IssueSource
  title: string | null
  pageUrl: string | null
  selector: string | null
  auditId: string | null
  auditName: string | null
  /** For a manual issue recorded from a user test session of its audit, that session. */
  testSessionId?: number | null
  /** For a manual issue recorded from an AI review finding, the kind of review. */
  aiReview?: AiReviewKind | null
  /** How soon the issue is worth fixing, and why. */
  priority?: IssuePriority | null
  /** The modes it was found in on any page. */
  modes?: DisplayMode[] | null
  /** The RGAA criteria it belongs to, such as `1.1`. */
  rgaa?: string[] | null
}

function auditPath(projectId: string, id: string): string {
  return `/api/projects/${encodeURIComponent(projectId)}/audits/${encodeURIComponent(id)}`
}

function queryString(values: Record<string, string | number | null | undefined>): string {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(values)) {
    if (value !== undefined && value !== null && value !== '') {
      params.set(key, String(value))
    }
  }
  return params.toString()
}
export type WcagVersion = '2.1' | '2.2'
export type WcagLevel = 'A' | 'AA'
/** An interface language; projects, reports and e-mails use the same languages (`locales` in `i18n.ts`). */
export type ProjectLanguage = LocaleCode

export interface ScanSettings {
  maxPages: number
  /** Find pages in the site's sitemap. */
  useSitemap: boolean
  /** Find pages by following links. */
  followLinks: boolean
  /** Most links followed from the start page. */
  maxDepth: number
  respectRobotsTxt: boolean
  /** Wait between two page requests, in milliseconds. */
  requestDelayMs: number
  includePatterns: string[]
  excludePatterns: string[]
  /** Path patterns of the site's most important pages; issues on them get a higher priority. Scans do not use them. */
  importantPatterns?: string[]
  viewports: Viewport[]
  wcagVersion: WcagVersion
  wcagLevel: WcagLevel
  concurrency: number
  /** Also store a screenshot of every whole page. */
  fullPageScreenshots: boolean
  /** Press Tab through every page in the first screen size and run the keyboard rules. */
  keyboardChecks: boolean
  /** Check every page in the first screen size at 320 px, at 200 % zoom and with wider text spacing, and measure its controls. */
  layoutChecks: boolean
  /** In a site scan, check the links on every page for broken addresses. Missing in settings stored before it: on. */
  checkLinks?: boolean
  /** With `checkLinks`, also check links to other sites. */
  checkExternalLinks?: boolean
  /** Extra modes every page is also checked in, in the first screen size. Missing in settings stored before them: none. */
  modes?: ExtraMode[]
}

/** The body of create and update. */
export interface ProjectInput {
  name: string
  baseUrl: string
  defaultLanguage: ProjectLanguage
  settings: ScanSettings
  /** A team's id, or `none` for a general project; left out to keep the project's team. Owners and administrators only. */
  team?: string
}

/** The kinds of place a sign-language video can be bound to. */
export const signBindingKinds = ['page', 'section', 'document', 'video'] as const
export type SignBindingKind = (typeof signBindingKinds)[number]

export interface SignLanguageBinding {
  id: number
  kind: SignBindingKind
  /** Normalised: lower-case host, no fragment, no trailing slash. */
  url: string
  /** For a section: a CSS selector of its element, or the text of its heading. */
  selector: string | null
  heading: string | null
}

export type SignRenditionStatus = 'none' | 'pending' | 'done' | 'failed'

export interface SignLanguageVideo {
  id: string
  title: string
  /** The sign language's ISO 639-3 code, `tsm` for example. */
  language: string
  interpreter: string | null
  transcript: string
  fileName: string
  contentType: 'video/mp4' | 'video/webm'
  fileSize: number
  durationSeconds: number | null
  renditionStatus: SignRenditionStatus
  renditions: { height: number; fileSize: number }[]
  bindings: SignLanguageBinding[]
  /** The embeddable player on this installation. */
  playerPath: string
  /** The uploaded file on this installation. */
  filePath: string
  createdAt: string
  updatedAt: string
}

export interface SignCoveredPage {
  url: string
  /** A video is bound to the whole page, not only to sections of it. */
  wholePage: boolean
  sections: number
  videos: string[]
}

export interface SignLanguageCoverage {
  homePage: string
  homePageCovered: boolean
  pages: SignCoveredPage[]
  documents: number
  videos: number
  scanId: string | null
  scannedAt: string | null
  scannedPages: number
  coveredScannedPages: number
}

export interface SignLanguageLibrary {
  videos: SignLanguageVideo[]
  languages: { code: string; abbreviation: string }[]
  maxBytes: number
  maxSeconds: number
  /** Whether smaller copies are made (ffmpeg is configured). */
  renditions: boolean
  coverage: SignLanguageCoverage
}

export interface SignLanguageVideoInput {
  title: string
  language: string
  interpreter: string
  transcript: string
}

export interface SignLanguageBindingInput {
  kind: SignBindingKind
  url: string
  selector?: string
  heading?: string
}

export type AudioVersionSource = 'pdf' | 'html' | 'markdown' | 'text'
export type AudioStatus = 'none' | 'pending' | 'done' | 'failed'

/** A section of an audio version: a heading (none for text before the first heading) and paragraphs separated by blank lines. */
export interface AudioSection {
  heading: string | null
  /** The heading's level, 1 to 6. */
  level: number
  text: string
}

export interface AudioVersionSummary {
  id: string
  title: string
  /** A BCP 47 language tag, `tr` or `de-CH` for example. */
  language: string
  source: AudioVersionSource
  fileName: string | null
  sections: number
  characters: number
  confirmed: boolean
  audioStatus: AudioStatus
  createdBy: string | null
  createdAt: string
  updatedAt: string
}

/** The server's speech engine; `configured` is false when the listening page reads with the browser's voices only. */
export interface SpeechEngineInfo {
  configured: boolean
  engine: 'piper' | 'openai' | null
  /** Where the text is sent when audio is made. */
  host: string | null
  /** Languages with a voice of their own. */
  languages: string[]
  /** One voice serves every language. */
  anyLanguage: boolean
}

export interface AudioVersionList {
  items: AudioVersionSummary[]
  maxBytes: number
  speech: SpeechEngineInfo
  sharingEnabled: boolean
}

export interface AudioVersion {
  id: string
  projectId: string
  title: string
  language: string
  source: AudioVersionSource
  fileName: string | null
  sections: AudioSection[]
  confirmed: boolean
  /** How many headings and sentences are read. */
  units: number
  audioStatus: AudioStatus
  audioVoice: string | null
  audioBytes: number
  audioError: string | null
  /** The listening page, opened in a new tab. */
  pagePath: string
  createdBy: string | null
  createdAt: string
  updatedAt: string
  /** Only right after uploading a PDF: pages that are images without text. */
  imageOnlyPages: number[]
}

export interface AudioVersionInput {
  title: string
  language: string
  sections: AudioSection[]
  confirmed: boolean
}

export type AudioTextFormat = 'text' | 'markdown' | 'html'

const audioVersionsPath = (projectId: string) => `/api/projects/${encodeURIComponent(projectId)}/audio-versions`

/** The listening page as one HTML file; with `audio` the server-made audio is inside it. */
export const audioVersionExportPath = (projectId: string, versionId: string, audio = false) =>
  `${audioVersionsPath(projectId)}/${encodeURIComponent(versionId)}/export${audio ? '?audio=true' : ''}`

/** The public list of a project's sign-language videos, which the visitor toolbar reads. */
export const signLanguageManifestPath = (projectId: string) => `/sign-language/${projectId}/manifest.json`

export type ContentAlternativeName = 'audio' | 'signLanguage' | 'easyRead' | 'fullText' | 'largePrint'

/** An accessible content page: what a QR code on printed material opens. Its short address never changes. */
export interface ContentPage {
  id: string
  /** The page's name in its short address. */
  slug: string
  /** `/c/<slug>` on the installation. */
  path: string
  /** The short address the QR code holds; null when the installation's address is not known. */
  address: string | null
  title: string
  language: string
  audioVersionId: string | null
  signLanguageVideoId: string | null
  easyReadText: string | null
  fullText: string | null
  largePrint: boolean
  indexable: boolean
  /** What visitors are offered now; an unconfirmed audio version is not. */
  alternatives: ContentAlternativeName[]
  /** How many times the page was opened, in total. */
  openCount: number
  createdAt: string
  updatedAt: string
}

export interface ContentPageList {
  items: ContentPage[]
  baseUrl: string | null
  /** Where short addresses start: the content pages' own setting, the installation's address, or the address of this request. */
  baseSource: 'contentPages' | 'publicUrl' | 'request'
  audioVersions: { id: string; title: string; language: string; confirmed: boolean }[]
  signLanguageVideos: { id: string; title: string; language: string }[]
}

export interface ContentPageInput {
  title: string
  language: string
  audioVersionId: string | null
  signLanguageVideoId: string | null
  easyReadText: string
  fullText: string
  largePrint: boolean
  indexable: boolean
  /** On creation only: a long address that cannot be guessed. */
  unguessable?: boolean
}

export type QrLevel = 'L' | 'M' | 'Q' | 'H'

export interface QrOptions {
  level: QrLevel
  frame: boolean
  caption: string
  address: boolean
}

const contentPagesPath = (projectId: string) => `/api/projects/${encodeURIComponent(projectId)}/content-pages`

/** The QR code as SVG, with its frame and lines of text. */
export const contentPageQrPath = (projectId: string, pageId: string, options: QrOptions) => {
  const query = new URLSearchParams({ format: 'svg', level: options.level, frame: String(options.frame), address: String(options.address) })
  if (options.caption.trim()) query.set('caption', options.caption.trim())
  return `${contentPagesPath(projectId)}/${encodeURIComponent(pageId)}/qr?${query}`
}

export const toolbarFeatures = ['text', 'spacing', 'font', 'colors', 'links', 'motion', 'guide', 'read'] as const
export type ToolbarFeature = (typeof toolbarFeatures)[number]

/** How the visitor toolbar appears on the project's site; written into the embed code. */
export interface ToolbarSettings {
  position: 'right' | 'left'
  /** `#rrggbb`, at least 4.5:1 against white. */
  color: string
  /** The toolbar's language when the page's own language is not one it speaks. */
  language: ProjectLanguage
  features: ToolbarFeature[]
}

/** The toolbar script on this installation. */
export interface ToolbarScriptInfo {
  /** False when the installation runs without the built script. */
  available: boolean
  version: string | null
  /** The versioned address, cached for good. */
  path: string | null
  /** The address that always serves the current script. */
  latestPath: string
  /** Subresource Integrity value, `sha384-…`. */
  integrity: string | null
  bytes: number | null
  /** The installation's public address (the `PublicUrl` setting), used in the embed code when set. */
  publicUrl?: string | null
}

export type ScanTrigger = 'manual' | 'scheduled'

export const scheduleFrequencies = ['daily', 'weekly', 'monthly'] as const
export type ScheduleFrequency = (typeof scheduleFrequencies)[number]

export const scheduleDays = ['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday', 'sunday'] as const
export type ScheduleDay = (typeof scheduleDays)[number]

/** When a project's site is scanned on its own. */
export interface ScanSchedule {
  frequency: ScheduleFrequency
  /** For a weekly schedule, the days it runs on, in week order. */
  days: ScheduleDay[]
  /** For a monthly schedule, the day from 1 to 28, or 0 for the last day of the month. */
  dayOfMonth: number
  /** `HH:mm` in `timeZone`. */
  time: string
  /** An IANA time zone, for example `Europe/Berlin`. */
  timeZone: string
}

/** The body of a schedule change; `off` removes the schedule. */
export interface ScheduleInput extends Omit<ScanSchedule, 'frequency'> {
  frequency: ScheduleFrequency | 'off'
}

export interface ProjectSchedule {
  /** Null when the site is only scanned when someone starts a scan. */
  schedule: ScanSchedule | null
  nextRunAt: string | null
  /** When the schedule last came due. */
  lastRunAt: string | null
  /** `skipped` when a scan of the project was still waiting or running then. */
  lastOutcome: 'started' | 'skipped' | null
  /** The scan started then, or the one it skipped for. */
  lastScanId: string | null
}

/** The team a project belongs to. */
export interface ProjectTeam {
  id: string
  name: string
}

export interface ProjectDetail extends Omit<ProjectInput, 'team'> {
  id: string
  /** Null for a general project; left out by older servers. */
  team?: ProjectTeam | null
  /** What the signed-in user may do in this project: in a team's project, what their team role stands for. */
  role?: UserRole
  toolbar: ToolbarSettings
  /** Left out by older servers. */
  schedule?: ProjectSchedule
  scanCount: number
  createdAt: string
  updatedAt: string
  /** Null until a scan has checked a page; left out right after the project is created or changed. */
  score?: ProjectScore | null
}

export interface ProjectSummary {
  id: string
  name: string
  baseUrl: string
  scanCount: number
  lastScan: ScanSummary | null
  /** The project's score, from its latest finished scan that checked a page. */
  score?: ProjectScore | null
  /** Null for a general project; left out by older servers. */
  team?: ProjectTeam | null
  role?: UserRole
}

export type TeamRole = 'manager' | 'member' | 'viewer'

export const teamRoles: readonly TeamRole[] = ['manager', 'member', 'viewer']

export interface TeamMember {
  userId: string
  email: string
  role: TeamRole
  /** The membership came from the single sign-on group and goes when the user leaves it. */
  fromSingleSignOn: boolean
  disabled: boolean
}

export interface Team {
  id: string
  name: string
  /** A value of the single sign-on role claim whose holders join the team at sign-in. */
  singleSignOnGroup: string | null
  singleSignOnRole: TeamRole
  /** How many projects belong to the team. */
  projects: number
  members: TeamMember[]
  createdAt: string
}

export interface TeamInput {
  name: string
  singleSignOnGroup?: string | null
  singleSignOnRole?: TeamRole
}

export interface TeamOverviewRow {
  /** Null for the general projects. */
  teamId: string | null
  name: string | null
  projects: number
  scoredProjects: number
  averageScore: number | null
  lowestScore: number | null
  openIssues: { critical: number; serious: number; moderate: number; minor: number }
  openTotal: number
}

export interface TeamOverview {
  teams: TeamOverviewRow[]
  general: TeamOverviewRow
}

export type AiProviderKind = 'openAiCompatible' | 'anthropic'

/** The kinds of work a model is chosen for. */
export type AiTaskName = 'explain' | 'fix' | 'altText' | 'summary' | 'assistant' | 'review'

export const aiTasks: readonly AiTaskName[] = ['explain', 'fix', 'altText', 'summary', 'assistant', 'review']

/** What an AI review judges; text alternatives use the altText task's model, the others the review task's. */
export type AiReviewKind = 'altText' | 'links' | 'headings' | 'plainLanguage'

export const aiReviewKinds: readonly AiReviewKind[] = ['altText', 'links', 'headings', 'plainLanguage']

/** Which kinds of AI review the installation offers. */
export type AiReviewSettings = Record<AiReviewKind, boolean>

export interface AiReviewKindStatus {
  kind: AiReviewKind
  /** The installation offers it. */
  available: boolean
  /** Its task has a model. */
  configured: boolean
  task: AiTaskName
  provider: string | null
  model: string | null
}

export interface AiReviewRun {
  id: string
  status: 'reading' | 'reviewing' | 'completed'
  kinds: AiReviewKind[]
  auditId: string | null
  pages: number
  pagesDone: number
  pagesFailed: number
  requestsPlanned: number
  requestsSent: number
  createdAt: string
  updatedAt: string
}

export type AiReviewConfidence = 'low' | 'medium' | 'high'
export type AiReviewFindingStatus = 'open' | 'dismissed' | 'accepted'

export interface AiReviewFinding {
  id: number
  runId: string
  pageId: number
  pageUrl: string
  kind: AiReviewKind
  selector: string | null
  /** What was judged, as read from the page. */
  excerpt: string
  /** The model's reason, in the interface language of the person who started the review. */
  problem: string
  /** A better wording, in the page's language. */
  suggestion: string | null
  confidence: AiReviewConfidence
  hasImage: boolean
  status: AiReviewFindingStatus
  /** The issue it was recorded as. */
  issueId: number | null
  model: string | null
  reviewedAt: string | null
  createdAt: string
}

export interface AiReviewOverview {
  kinds: AiReviewKindStatus[]
  signInRequired: boolean
  pages: number
  /** The project's audits whose sample has pages in this scan. */
  audits: { id: string; name: string; pages: number }[]
  runs: AiReviewRun[]
  findings: AiReviewFinding[]
}

/** How many pages and requests a review takes; the most it sends. */
export interface AiReviewPlan {
  pages: number
  requests: number
  byKind: Partial<Record<AiReviewKind, number>>
  estimatedInputTokens: number
}

/** How long assistant conversations are kept and how many model requests each person may make per day. */
export interface AssistantSettings {
  keepDays: number
  /** Empty for no limit. */
  dailyRequestsPerUser: number | null
}

export interface AssistantConversation {
  id: string
  title: string
  createdAt: string
  updatedAt: string
}

/** A question or an answer. Only the links in `links` may be shown as links; they came from the tools' data. */
export interface AssistantMessage {
  id: number
  role: 'user' | 'assistant'
  text: string
  model: string | null
  tools: string[]
  links: string[]
  /** Numbers in the answer that are not in the data the tools read or in the conversation. */
  unverifiedNumbers: string[]
  /** Phrases in the answer that state or deny conformance. */
  conformanceClaims: string[]
  createdAt: string
}

export interface AssistantConversationDetail extends AssistantConversation {
  messages: AssistantMessage[]
}

/** The answer to a question, with the conversation it is now part of. */
export interface AssistantAnswer {
  conversation: AssistantConversation
  message: AssistantMessage
}

/** A scan's AI summary in one language; it passed the number and wording checks before it was stored. */
export interface ScanAiSummary {
  language: ProjectLanguage
  text: string
  model: string
  /** How many answers were asked for until one passed the checks. */
  attempts: number
  createdAt: string
}

export interface ScanAiSummaryState {
  /** The summary task has a model. */
  enabled: boolean
  model: string | null
  /** The stored summary in the language asked for. */
  summary: ScanAiSummary | null
  /** The languages a summary of the scan is stored in. */
  languages: ProjectLanguage[]
}

export type AltTextReason = 'missing' | 'fileName' | 'generic' | 'tooLong'
export type AltTextStatus = 'queued' | 'suggesting' | 'ready' | 'failed'
export type AltTextRole = 'informative' | 'functional' | 'decorative' | 'complex' | 'text'
export type AltTextReview = 'draft' | 'approved' | 'rejected'

/** A model's suggestion for one image: a draft until a person approves or rejects it. */
export interface AltTextSuggestion {
  id: string
  status: AltTextStatus
  /** Why it failed, as a code to translate. */
  error: string | null
  /** The language the alternative is written in: the page's. */
  language: string
  role: AltTextRole | null
  /** Empty for a decorative image. */
  suggestedAlt: string | null
  longDescription: string | null
  note: string | null
  model: string | null
  review: AltTextReview
  approvedAlt: string | null
  reviewedAt: string | null
  hasImage: boolean
  updatedAt: string
}

/** An image of a scanned page whose text alternative is missing or looks wrong. */
export interface AltTextImage {
  pageId: number
  pageUrl: string
  selector: string
  kind: string
  source: string | null
  currentAlt: string | null
  reason: AltTextReason
  inLink: boolean
  linkText: string | null
  pageLanguage: string | null
  suggestion: AltTextSuggestion | null
}

export interface AltTextList {
  /** The altText task has a model. */
  enabled: boolean
  provider: string | null
  model: string | null
  /** The project signs in to its site; its images need a separate confirmation before they are sent. */
  signInRequired: boolean
  estimatedInputTokensPerImage: number
  images: AltTextImage[]
}

/** An AI provider. Its API key is never sent back; `hasApiKey` says whether one is stored. */
export interface AiProvider {
  id: string
  name: string
  kind: AiProviderKind
  baseUrl: string
  hasApiKey: boolean
  /** A key is stored but cannot be decrypted any more; it has to be entered again. */
  apiKeyUnreadable: boolean
  timeoutSeconds: number
  maxRetries: number
  maxConcurrency: number
  createdAt: string
  updatedAt: string
}

/** The body of create and update. `apiKey` left out keeps the stored key; an empty string removes it. */
export interface AiProviderInput {
  name: string
  kind: AiProviderKind
  baseUrl: string
  apiKey?: string
  timeoutSeconds: number
  maxRetries: number
  maxConcurrency: number
}

export interface AiTaskModel {
  task: AiTaskName
  /** Null while the task is switched off. */
  providerId: string | null
  model: string | null
}

export interface AiSettings {
  /** At least one task has a model. */
  enabled: boolean
  providers: AiProvider[]
  tasks: AiTaskModel[]
}

/** Which tasks have a model; the features of the others are hidden. */
export interface AiStatus {
  enabled: boolean
  tasks: Record<AiTaskName, boolean>
}

export interface AiTestResult {
  ok: boolean
  /** The models the provider lists; null when it could not list them. */
  models: string[] | null
  /** The model's answer, when a model was given. */
  reply: string | null
  /** Why the test failed, in English, as the provider or the connection reported it. */
  error: string | null
  durationMs: number
}

export interface AiUsageTotal {
  providerId: string | null
  providerName: string
  /** Null for connection tests. */
  task: AiTaskName | null
  model: string | null
  requests: number
  failures: number
  inputTokens: number
  outputTokens: number
  lastAt: string
}

export interface AiUsage {
  since: string
  totals: AiUsageTotal[]
}

/** What a user may do; each role includes the ones before it (see docs/roles.md). */
export type UserRole = 'viewer' | 'member' | 'admin' | 'owner'

export const userRoles: readonly UserRole[] = ['viewer', 'member', 'admin', 'owner']

export interface AccountUser {
  id: string
  email: string
  role: UserRole
  /** The user can sign in with a password; false for accounts made through single sign-on. */
  hasPassword: boolean
}

export type UserStatus = 'active' | 'invited' | 'invitationExpired' | 'disabled'

export interface UserSummary {
  id: string
  email: string
  role: UserRole
  status: UserStatus
  createdAt: string
  disabledAt: string | null
  /** For an invited user, when the invitation link stops working. */
  invitationExpiresAt: string | null
  /** The user is the one signed in. */
  isYou: boolean
}

/** The answer to an invitation: sent by e-mail, or a one-time link to pass on. */
export interface Invitation {
  user: UserSummary
  mailed: boolean
  /** The one-time link, when it was not sent by e-mail; shown only once. */
  link: string | null
  /** Why the e-mail could not be sent, in English. */
  mailError: string | null
}

export type SecurityEventKind =
  | 'userInvited'
  | 'invitationRenewed'
  | 'invitationAccepted'
  | 'roleChanged'
  | 'userDisabled'
  | 'userEnabled'
  | 'userDeleted'
  | 'aiProviderCreated'
  | 'aiProviderChanged'
  | 'aiProviderDeleted'
  | 'mailSettingsChanged'
  | 'mailSettingsDeleted'
  | 'siteAuthenticationChanged'
  | 'siteAuthenticationDeleted'
  | 'flowSecretsChanged'
  | 'webhookCreated'
  | 'webhookChanged'
  | 'webhookDeleted'
  | 'issueTrackerChanged'
  | 'issueTrackerDeleted'
  | 'singleSignOnChanged'
  | 'singleSignOnDeleted'
  | 'singleSignOnUserCreated'
  | 'singleSignOnLinked'
  | 'singleSignOnRoleChanged'
  | 'localSignInEnabledFromCommandLine'
  | 'passwordResetFromCommandLine'
  | 'reportShareCreated'
  | 'reportShareRevoked'
  | 'signedIn'
  | 'signInFailed'
  | 'passwordChanged'
  | 'apiTokenCreated'
  | 'apiTokenRevoked'
  | 'projectCreated'
  | 'projectChanged'
  | 'projectDeleted'
  | 'flowCreated'
  | 'flowChanged'
  | 'flowDeleted'
  | 'auditLocked'
  | 'auditDeleted'
  | 'scanDeleted'
  | 'projectScansDeleted'
  | 'reportDeleted'
  | 'retentionChanged'
  | 'scanDataCleanedUp'
  | 'auditLogSettingsChanged'
  | 'teamCreated'
  | 'teamChanged'
  | 'teamDeleted'
  | 'teamMembershipChanged'

/** The event kinds of the audit log by area, in the order its filter lists them. */
export const auditLogKindGroups: { area: string; kinds: SecurityEventKind[] }[] = [
  { area: 'signIn', kinds: ['signedIn', 'signInFailed', 'passwordChanged'] },
  {
    area: 'users',
    kinds: [
      'userInvited',
      'invitationRenewed',
      'invitationAccepted',
      'roleChanged',
      'userDisabled',
      'userEnabled',
      'userDeleted',
      'singleSignOnUserCreated',
      'singleSignOnLinked',
      'singleSignOnRoleChanged',
      'localSignInEnabledFromCommandLine',
      'passwordResetFromCommandLine',
      'teamCreated',
      'teamChanged',
      'teamDeleted',
      'teamMembershipChanged',
    ],
  },
  { area: 'tokens', kinds: ['apiTokenCreated', 'apiTokenRevoked'] },
  { area: 'projects', kinds: ['projectCreated', 'projectChanged', 'projectDeleted', 'flowCreated', 'flowChanged', 'flowDeleted'] },
  {
    area: 'secrets',
    kinds: [
      'aiProviderCreated',
      'aiProviderChanged',
      'aiProviderDeleted',
      'mailSettingsChanged',
      'mailSettingsDeleted',
      'singleSignOnChanged',
      'singleSignOnDeleted',
      'siteAuthenticationChanged',
      'siteAuthenticationDeleted',
      'flowSecretsChanged',
      'webhookCreated',
      'webhookChanged',
      'webhookDeleted',
      'issueTrackerChanged',
      'issueTrackerDeleted',
    ],
  },
  { area: 'audits', kinds: ['auditLocked', 'auditDeleted'] },
  { area: 'data', kinds: ['scanDeleted', 'reportDeleted', 'projectScansDeleted', 'retentionChanged', 'scanDataCleanedUp'] },
  { area: 'sharing', kinds: ['reportShareCreated', 'reportShareRevoked'] },
  { area: 'log', kinds: ['auditLogSettingsChanged'] },
]

export interface SecurityEvent {
  id: number
  at: string
  kind: SecurityEventKind
  actorEmail: string | null
  targetEmail: string | null
  projectId: string | null
  /** What changed, in English; never a secret. */
  detail: string | null
}

/** An entry of the audit log: who did what, when, to which record. */
export interface AuditLogEntry extends SecurityEvent {
  /** The API token the change came through; null for a session. */
  actorTokenName: string | null
  /** The client's address; null when the log keeps no addresses. */
  ipAddress: string | null
  /** The project's current name; null once it is deleted. */
  projectName: string | null
  /** project, scan, audit, report, flow, apiToken, user or settings. */
  recordType: string | null
  recordId: string | null
  /** The changed fields as they were, as a JSON object; secret values are masked. */
  before: string | null
  /** The changed fields as they are now, as a JSON object; secret values are masked. */
  after: string | null
}

export interface AuditLogPage {
  items: AuditLogEntry[]
  total: number
  page: number
  pageSize: number
}

export interface AuditLogFilter {
  actor?: string
  kind?: string
  /** ISO 8601. */
  from?: string
  /** ISO 8601, exclusive. */
  to?: string
}

export interface AuditLogSettings {
  keepDays: number
  storeIpAddresses: boolean
}

/** A model's explanation of an issue, written in the language it was asked for. */
export interface Explanation {
  text: string
  /** Taken from the stored answers rather than asked again. */
  cached: boolean
  model: string
  createdAt: string
}

/** How the rule engine judged a suggested fix on its own, in a page without network and scripts. */
export type FixCheck = 'passed' | 'failed' | 'inconclusive' | 'notApplicable' | 'notReproduced' | 'notChecked'

/** A model's suggested fix for an issue's element, checked with the same rule before it is shown. */
export interface FixSuggestion {
  id: string
  ruleId: string
  /** The element's HTML as the rule engine reported it. */
  original: string
  fixed: string
  /** The model's short reason, in the language asked for. */
  rationale: string
  /**
   * `verified`: the original fails the rule on its own and the fix passes it. `limited`: the fix passes, but the
   * rule depends on the rest of the page, which the check does not have. `notVerified`: anything else.
   */
  verification: 'verified' | 'limited' | 'notVerified'
  check: FixCheck
  /** The engine's message when the fix did not pass, in English. */
  checkMessage: string | null
  contextDependent: boolean
  /** The fix holds wording a person has to approve, such as a text alternative or a name. */
  draft: boolean
  /** 2 when the first suggestion did not pass and the model was asked once more. */
  attempt: number
  model: string
  cached: boolean
  createdAt: string
}

/** What the server is doing while a fix is suggested. */
export interface FixProgress {
  stage: 'writing' | 'checking'
  attempt: number
}

export type ReportStatus = 'pending' | 'running' | 'ready' | 'failed'

/** A report of one scan in one language; its files are at `api.reportFileUrl` once it is ready. */
export type ReportDetail = 'full' | 'summary'

export interface ScanReport {
  id: string
  scanId: string
  language: ProjectLanguage
  status: ReportStatus
  /** A summary leaves out the examples of elements, for scans with many issues. */
  detail: ReportDetail
  /** The report starts with the scan's AI summary in its language. */
  includeSummary: boolean
  createdAt: string
  finishedAt: string | null
  issueCount: number | null
  htmlBytes: number | null
  pdfBytes: number | null
  htmlMilliseconds: number | null
  pdfMilliseconds: number | null
}

export interface ScanReportList {
  /** The project's report language, suggested for a new report. */
  defaultLanguage: ProjectLanguage
  items: ScanReport[]
}

/** What the interface may know about a project's sign-in details; their values are never sent back. */
export interface SiteAuthentication {
  configured: boolean
  /** The site the details are sent to, and no other. */
  origin: string | null
  /** False once the project's home address moved to another site: the details are not sent there, enter them again. */
  originMatches: boolean
  hasBasic: boolean
  headerNames: string[]
  cookieNames: string[]
  /** A path pattern of the site's sign-in page. */
  signInPattern: string | null
  /** The stored details cannot be read any more (the key ring was lost). */
  unreadable: boolean
  updatedAt: string | null
  /** Exclude patterns for sign-out links the project's settings do not have yet. */
  suggestedExcludePatterns: string[]
}

/** A header or a cookie; a value left out (null) keeps the stored value of that name. */
export interface NamedValueInput {
  name: string
  value: string | null
}

export interface SiteAuthenticationInput {
  /** Null for none; `{}` keeps the stored user name and password. */
  basic: { userName?: string; password?: string } | null
  headers: NamedValueInput[]
  cookies: NamedValueInput[]
  signInPattern: string | null
}

/** The mail server alerts are sent through; the password is never sent back. */
export interface MailSettings {
  configured: boolean
  host: string | null
  port: number | null
  security: MailSecurity | null
  userName: string | null
  hasPassword: boolean
  /** A password is stored but cannot be decrypted any more; it must be entered again. */
  passwordUnreadable: boolean
  fromAddress: string | null
  fromName: string | null
  updatedAt: string | null
}

export const mailSecurities = ['startTls', 'tls', 'none'] as const
export type MailSecurity = (typeof mailSecurities)[number]

export interface MailSettingsInput {
  host: string
  port: number
  security: MailSecurity
  userName: string
  /** Left out keeps the stored password, an empty string removes it. */
  password?: string
  fromAddress: string
  fromName: string
}

export interface MailTestResult {
  sent: boolean
  /** Why the message could not be sent, in English. */
  error: string | null
}

export const alertSeverities = ['critical', 'serious'] as const
export type AlertSeverity = (typeof alertSeverities)[number]

export interface ProjectAlerts {
  /** A mail server is set; without one the e-mail settings are hidden and nothing is sent. */
  mailConfigured: boolean
  /** The rules have been saved; until then the defaults are shown and nothing is sent. */
  saved: boolean
  recipients: string[]
  newIssues: AlertSeverity | null
  scanFailed: boolean
  scoreDrop: number | null
}

export type ProjectAlertsInput = Pick<ProjectAlerts, 'recipients' | 'newIssues' | 'scanFailed' | 'scoreDrop'>

export const webhookEvents = ['scan.completed', 'scan.failed', 'issues.new', 'issues.fixed'] as const
export type WebhookEvent = (typeof webhookEvents)[number]

export interface WebhookDelivery {
  id: string
  event: WebhookEvent | 'ping'
  scanId: string | null
  status: 'pending' | 'succeeded' | 'failed'
  attempts: number
  responseStatus: number | null
  /** Why the last attempt failed, in English. */
  error: string | null
  createdAt: string
  lastAttemptAt: string | null
  nextAttemptAt: string | null
}

export const webhookKinds = ['webhook', 'slack', 'teams', 'discord'] as const
export type WebhookKind = (typeof webhookKinds)[number]

/**
 * A project's webhook or chat channel; its secret is never sent back. A chat channel's address is its secret, so `url`
 * holds only its scheme and host (`https://hooks.slack.com/…`).
 */
export interface Webhook {
  id: string
  kind: WebhookKind
  url: string
  events: WebhookEvent[]
  enabled: boolean
  secretUnreadable: boolean
  createdAt: string
  updatedAt: string
  lastDelivery: WebhookDelivery | null
}

export interface WebhookInput {
  /** Set when adding; it cannot change. */
  kind?: WebhookKind
  /** For a chat channel, left out on change keeps the stored address. */
  url?: string
  /** Needed to add a webhook; left out on change keeps the stored one. Chat channels have none. */
  secret?: string
  events: WebhookEvent[]
  enabled: boolean
}

export const issueTrackerKinds = ['gitHub', 'gitLab', 'jiraCloud', 'jiraDataCenter', 'azureDevOps'] as const
export type IssueTrackerKind = (typeof issueTrackerKinds)[number]
export const issueTrackerOnFixed = ['close', 'comment', 'nothing'] as const
export type IssueTrackerOnFixed = (typeof issueTrackerOnFixed)[number]

export interface IssueTrackerAssignee {
  userId: string
  /** The person in the tracker: GitHub login, GitLab user name, Jira account id or user name, Azure DevOps e-mail. */
  external: string
}

/** A project's connection to its issue tracker; the token is never sent back. */
export interface IssueTracker {
  kind: IssueTrackerKind
  /** Empty for github.com, gitlab.com and dev.azure.com. */
  baseUrl: string | null
  target: string
  userName: string | null
  issueType: string | null
  labels: string[]
  severityLabels: boolean
  assignees: IssueTrackerAssignee[]
  onFixed: IssueTrackerOnFixed
  autoOpenCritical: boolean
  enabled: boolean
  /** The stored token cannot be decrypted (the key ring was lost); it must be entered again. */
  tokenUnreadable: boolean
  /** Whether a screenshot can be attached (not on GitHub). */
  supportsAttachments: boolean
  createdAt: string
  updatedAt: string
}

export interface IssueTrackerInput {
  kind: IssueTrackerKind
  baseUrl: string | null
  target: string
  userName: string | null
  /** Needed to connect, and again when the kind or address changes; left out keeps the stored one. */
  token?: string
  issueType: string | null
  labels: string[]
  severityLabels: boolean
  assignees: IssueTrackerAssignee[]
  onFixed: IssueTrackerOnFixed
  autoOpenCritical: boolean
  enabled: boolean
}

export interface IssueTrackerTest {
  succeeded: boolean
  name: string | null
  error: string | null
}

/** The issue in the project's tracker that an Eqlio issue was opened as. */
export interface IssueTrackerLink {
  issueId: number
  kind: IssueTrackerKind
  status: 'pending' | 'open' | 'failed'
  fixStatus: 'none' | 'pending' | 'done' | 'failed'
  externalId: string | null
  url: string | null
  /** Whether it was closed in the tracker when last asked; Eqlio's status does not follow it. */
  externalClosed: boolean | null
  stateCheckedAt: string | null
  includeScreenshot: boolean
  automatic: boolean
  attempts: number
  /** Why the last attempt failed, in English. */
  error: string | null
  nextAttemptAt: string | null
  fixedSentAt: string | null
  createdAt: string
}

/** Which tracker a project is connected to, as everyone who sees its issues may know. */
export interface IssueTrackerSummary {
  kind: IssueTrackerKind
  enabled: boolean
  supportsAttachments: boolean
}

/** What an issue's page knows of the project's tracker and the issue there. */
export interface IssueTrackerStatus {
  tracker: IssueTrackerSummary | null
  link: IssueTrackerLink | null
}

export interface IssueTrackerBulkResult {
  queued: number
  skipped: number
}

/** How users may sign in: with a password, through the organisation's identity provider, or both. */
export interface SignInMethods {
  local: boolean
  /** The OpenID Connect provider. */
  singleSignOn: boolean
  /** The SAML 2.0 identity provider. */
  saml: boolean
  /** A directory (LDAP or Active Directory) account with its user name and password. */
  ldap: boolean
}

export interface SessionState {
  setupRequired: boolean
  user: AccountUser | null
  signIn: SignInMethods
}

export const singleSignOnSignUps = ['closed', 'open', 'allowedDomains'] as const
export type SingleSignOnSignUp = (typeof singleSignOnSignUps)[number]

/** A value of the provider's group or role claim and the role it gives; owners are only made in Eqlio. */
export interface SingleSignOnRoleMapping {
  value: string
  role: Exclude<UserRole, 'owner'>
}

/** The OpenID Connect provider users may sign in with; the client secret is never sent back. */
export interface SingleSignOnSettings {
  configured: boolean
  enabled: boolean
  discoveryUrl: string | null
  clientId: string | null
  hasClientSecret: boolean
  /** A secret is stored but cannot be decrypted any more; it must be entered again. */
  clientSecretUnreadable: boolean
  scopes: string
  signUp: SingleSignOnSignUp
  allowedDomains: string[]
  roleClaim: string | null
  roleMappings: SingleSignOnRoleMapping[]
  localSignInDisabled: boolean
  /** The address to register at the provider as the redirect URI. */
  redirectUri: string
  updatedAt: string | null
}

export interface SingleSignOnSettingsInput {
  enabled: boolean
  discoveryUrl: string
  clientId: string
  /** Left out keeps the stored secret, an empty string removes it. */
  clientSecret?: string
  scopes: string
  signUp: SingleSignOnSignUp
  allowedDomains: string[]
  roleClaim: string
  roleMappings: SingleSignOnRoleMapping[]
  localSignInDisabled: boolean
}

export interface SingleSignOnTestResult {
  ok: boolean
  issuer: string | null
  /** Why the provider's document could not be read, in English. */
  error: string | null
}

export interface SamlCertificate {
  subject: string
  thumbprint: string
  notAfter: string
}

/** The SAML 2.0 identity provider users may sign in with, and the addresses to enter for Eqlio at the provider. */
export interface SamlSettings {
  configured: boolean
  enabled: boolean
  /** Where the metadata is read from; null when it was uploaded. */
  metadataUrl: string | null
  metadataReadAt: string | null
  idpEntityId: string | null
  singleSignOnUrl: string | null
  certificates: SamlCertificate[]
  wantsSignedRequests: boolean
  /** Why the stored metadata cannot be used, in English. */
  metadataError: string | null
  emailAttribute: string
  nameAttribute: string | null
  roleAttribute: string | null
  trustEmail: boolean
  signUp: SingleSignOnSignUp
  allowedDomains: string[]
  roleMappings: SingleSignOnRoleMapping[]
  localSignInDisabled: boolean
  serviceProviderEntityId: string
  acsUrl: string
  serviceProviderMetadataUrl: string
  updatedAt: string | null
}

export interface SamlSettingsInput {
  enabled: boolean
  /** Read the metadata from this address (when it changed). */
  metadataUrl?: string
  /** Uploaded metadata; takes the place of the address. */
  metadataXml?: string
  emailAttribute: string
  nameAttribute: string
  roleAttribute: string
  trustEmail: boolean
  signUp: SingleSignOnSignUp
  allowedDomains: string[]
  roleMappings: SingleSignOnRoleMapping[]
  localSignInDisabled: boolean
}

export const ldapSecurityModes = ['ldaps', 'startTls', 'none'] as const
export type LdapSecurity = (typeof ldapSecurityModes)[number]
export const ldapGroupSources = ['none', 'attribute', 'search'] as const
export type LdapGroupSource = (typeof ldapGroupSources)[number]

/** The LDAP directory users may sign in with; the service account's password is never sent back. */
export interface LdapSettings {
  configured: boolean
  enabled: boolean
  host: string | null
  port: number
  security: LdapSecurity
  verifyCertificate: boolean
  /** A CA certificate (PEM) trusted for the directory, in addition to the system's. */
  trustedCertificate: string | null
  bindDn: string | null
  hasBindPassword: boolean
  /** A password is stored but cannot be decrypted any more; it must be entered again. */
  bindPasswordUnreadable: boolean
  searchBase: string | null
  userFilter: string
  emailAttribute: string
  nameAttribute: string | null
  trustEmail: boolean
  groupSource: LdapGroupSource
  groupAttribute: string
  groupSearchBase: string | null
  groupFilter: string
  signUp: SingleSignOnSignUp
  allowedDomains: string[]
  roleMappings: SingleSignOnRoleMapping[]
  localSignInDisabled: boolean
  updatedAt: string | null
}

export interface LdapSettingsInput {
  enabled: boolean
  host: string
  port: number
  security: LdapSecurity
  verifyCertificate: boolean
  trustedCertificate: string
  bindDn: string
  /** Left out keeps the stored password. */
  bindPassword?: string
  searchBase: string
  userFilter: string
  emailAttribute: string
  nameAttribute: string
  trustEmail: boolean
  groupSource: LdapGroupSource
  groupAttribute: string
  groupSearchBase: string
  groupFilter: string
  signUp: SingleSignOnSignUp
  allowedDomains: string[]
  roleMappings: SingleSignOnRoleMapping[]
  localSignInDisabled: boolean
}

export interface LdapTestResult {
  ok: boolean
  /** Why the connection did not work, in English. */
  error: string | null
}

export type LdapUserTestFailure = 'notFound' | 'wrongPassword' | 'disabled' | 'directory'

/** A user looked up in the directory, and what they would get in Eqlio. */
export interface LdapUserTestResult {
  found: boolean
  /** A password was given and the directory accepted it. */
  passwordChecked: boolean
  failure: LdapUserTestFailure | null
  /** Why it did not work, in English. */
  error: string | null
  dn: string | null
  email: string | null
  name: string | null
  /** Group DNs and their common names. */
  groups: string[]
  /** The role the groups map to; null when roles are not taken from the directory. */
  role: Exclude<UserRole, 'owner'> | null
  teams: string[]
}

export type AuditStatus = 'draft' | 'inProgress' | 'completed'
/**
 * What an audit is checked against: WCAG criteria, the ministry's Level A checklist (Türkiye), EN 301 549, the test
 * steps for Germany's BITV 2.0 (the clauses of an EN 301 549 version split into steps, with the checks BITV 2.0 adds),
 * or France's RGAA (its criteria, numbered `RGAA-1.1`, against WCAG 2.1 Levels A and AA; see docs/rgaa.md).
 */
export type AuditStandard = 'wcag' | 'turkeyLevelA' | 'en301549' | 'bitv' | 'rgaa'
export const auditStandards: AuditStandard[] = ['wcag', 'turkeyLevelA', 'en301549', 'bitv', 'rgaa']

/**
 * The versions of EN 301 549 an audit can follow, as the API keeps them (see docs/en-301-549.md): the WCAG version of
 * their chapter 9, and whether the version is cited in the Official Journal of the European Union.
 */
export const en301549Versions = [
  { version: '3.2.1', wcagVersion: '2.1', cited: true },
  { version: '4.1.1', wcagVersion: '2.2', cited: false },
] as const
export type En301549Version = (typeof en301549Versions)[number]['version']
/** The version a new audit takes: the one cited in the Official Journal. */
export const defaultEn301549Version: En301549Version = '3.2.1'
export type AuditPlatform = 'web' | 'mobile'
export const auditPlatforms: AuditPlatform[] = ['web', 'mobile']
export const auditStatuses: AuditStatus[] = ['draft', 'inProgress', 'completed']
export const wcagVersions = ['2.0', '2.1', '2.2'] as const
export const wcagLevels = ['A', 'AA', 'AAA'] as const

/** The kinds of page a sample stands for; the key types come first, in the order a suggestion lists them. */
export const samplePageTypes = [
  'home',
  'signIn',
  'contact',
  'search',
  'sitemap',
  'help',
  'legal',
  'accessibilityStatement',
  'service',
  'form',
  'document',
  'other',
] as const
export type SamplePageType = (typeof samplePageTypes)[number]
export type SamplePageReason = 'suggested' | 'random' | 'manual'

export interface SamplePage {
  url: string
  title: string | null
  pageType: SamplePageType
  reason: SamplePageReason
  note: string | null
}

/** A change to a frozen sample. */
export interface SampleChange {
  kind: 'added' | 'removed' | 'changed'
  url: string
  pageType: SamplePageType
  reason: SamplePageReason
  /** E-mail address of who made it; null once the account is gone. */
  user: string | null
  changedAt: string
}

export interface AuditSample {
  /** The scan the sample was suggested from. */
  scanId: string | null
  /** The seed of the random pages; the same seed on the same scan draws the same pages. */
  seed: number | null
  randomCount: number | null
  frozenAt: string | null
  frozenBy: string | null
  pages: SamplePage[]
  /** Changes since the sample was frozen, newest first. */
  changes: SampleChange[]
}

export interface AuditSummary {
  id: string
  name: string
  date: string
  wcagVersion: string
  wcagLevel: string
  auditor: string | null
  status: AuditStatus
  standard: AuditStandard
  checklistVersion: string | null
  platform: AuditPlatform
  pageCount: number
  sampleFrozenAt: string | null
  /** When the audit was locked as completed; from then on it cannot change. */
  lockedAt: string | null
  updatedAt: string
  /** 1 for a first audit, one more for each retest round. */
  round?: number
  previousAuditId?: string | null
}

export interface Audit {
  id: string
  projectId: string
  name: string
  date: string
  wcagVersion: string
  wcagLevel: string
  auditor: string | null
  status: AuditStatus
  standard: AuditStandard
  /** For the Turkish checklist, the version of the list the audit answers; for EN 301 549, the version of the standard. */
  checklistVersion: string | null
  platform: AuditPlatform
  institution: string | null
  sample: AuditSample
  lockedAt: string | null
  lockedBy: string | null
  createdAt: string
  updatedAt: string
  /** Whether a second person has to confirm each checked criterion before the audit can be locked. */
  requireSecondReview?: boolean
  /** 1 for a first audit, one more for each retest round. */
  round?: number
  /** For a retest round, the audit it checks again. */
  previousAuditId?: string | null
  /** The retest round that checks this audit again, once one is started. */
  nextAuditId?: string | null
}

/** What a person found when checking a success criterion. */
/** Guided tests (docs/guided-tests.md). */
export type GuidedAnswer = 'yes' | 'no' | 'notApplicable'
export type GuidedStepStatus = 'open' | 'yes' | 'no' | 'notApplicable' | 'skipped'

export interface InventoryImage {
  selector: string
  kind: 'img' | 'svg' | 'input' | 'area' | 'role'
  source: string | null
  alt: string | null
  name: string | null
  hidden: boolean
  inLink: boolean
  linkText: string | null
}

export interface InventoryHeading {
  selector: string
  level: number
  text: string
}

export interface InventoryField {
  selector: string
  type: string
  label: string | null
  labelSource: 'label' | 'aria-labelledby' | 'aria-label' | 'title' | 'placeholder' | 'none'
  required: boolean
  autocomplete: string | null
}

export interface InventoryMedia {
  selector: string
  kind: 'video' | 'audio' | 'embed'
  source: string | null
  captions: boolean
  autoplay: boolean
  muted: boolean
  controls: boolean
  descriptions?: boolean
  loop?: boolean
  duration?: number | null
  hidden?: boolean
  pauseNearby?: boolean
  transcript?: string | null
  provider?: string | null
  name?: string | null
}

export interface PageInventory {
  language: string | null
  title: string | null
  images: InventoryImage[]
  imagesTruncated: boolean
  headings: InventoryHeading[]
  headingsTruncated: boolean
  fields: InventoryField[]
  fieldsTruncated: boolean
  media: InventoryMedia[]
  mediaTruncated: boolean
  landmarks: { role: string; name: string | null }[]
  skipLinks: { text: string; target: string; targetExists: boolean }[]
}

export interface GuidedStepState {
  id: string
  status: GuidedStepStatus
  answer: GuidedAnswer | null
  note: string | null
  updatedAt: string | null
  items: { item: string; answer: GuidedAnswer; note: string | null }[]
}

export interface GuidedCriterion {
  number: string
  name: string
  level: string
  inAudit: boolean
  outcome: AuditOutcome
  combined: AuditOutcome
  checklist: AuditOutcome
}

export interface GuidedTestState {
  test: string
  pageUrl: string
  pageTitle: string | null
  lockedAt: string | null
  answered: number
  total: number
  nextStep: string | null
  complete: boolean
  steps: GuidedStepState[]
  criteria: GuidedCriterion[]
  inventory: { scanId: string; scanCreatedAt: string; url: string; data: PageInventory } | null
}

export interface GuidedOverview {
  wcagVersion: string
  wcagLevel: string
  lockedAt: string | null
  tests: { id: string; steps: number; criteria: string[] }[]
  pages: { url: string; title: string | null; pageType: SamplePageType }[]
  progress: { pageUrl: string; test: string; answered: number; total: number; complete: boolean; failed: number }[]
}

export interface GuidedAnswerInput {
  pageUrl: string
  step: string
  item?: string
  answer: GuidedAnswer | null
  note?: string
}


export type AuditOutcome = 'notChecked' | 'pass' | 'fail' | 'notApplicable'
export const auditOutcomes: AuditOutcome[] = ['notChecked', 'pass', 'fail', 'notApplicable']

export interface AutomatedCount {
  violations: number
  needsReview: number
}

/** One criterion of an audit's checklist. */
export interface ChecklistItem {
  number: string
  name: string
  /** Empty for an EN 301 549 clause checked by hand. */
  level: WcagCriterion['level']
  version: string
  automation: WcagAutomation
  understandingUrl: string | null
  /** The overall result: a failure on any page, or for the whole criterion, fails it. */
  outcome: AuditOutcome
  /** The result given for the whole criterion. */
  own: AuditOutcome
  /** `fail` while nobody gave a result and the scan found failures; a person decides. */
  suggested: AuditOutcome | null
  pagesChecked: number
  pagesFailed: number
  automated: AutomatedCount
  evidenceCount: number
  updatedBy: string | null
  updatedAt: string | null
  /** For an audit against EN 301 549, the clause the item stands for; a clause checked by hand has it as its number. */
  clause: string | null
  /**
   * For an audit under BITV 2.0, the test step the item stands for, such as `9.1.1.1a` or `BITV-4.1`; under the RGAA,
   * the criterion's number (`1.1` for `RGAA-1.1`).
   */
  step?: string | null
}

export interface AuditChecklist {
  auditId: string
  wcagVersion: string
  wcagLevel: string
  lockedAt: string | null
  lockedBy: string | null
  /** The scan whose findings are shown next to each criterion. */
  scanId: string | null
  scanCreatedAt: string | null
  pageCount: number
  total: number
  checked: number
  criteria: ChecklistItem[]
  standard: AuditStandard
  /** For EN 301 549 and BITV 2.0, the version of EN 301 549. */
  standardVersion: string | null
}

export interface AuditResultValue {
  outcome: AuditOutcome
  note: string | null
  updatedBy: string | null
  updatedAt: string | null
  /** Rises with every change; sent back with the next change so that nobody overwrites another person's unseen. */
  version?: number
}

// The audit workspace (docs/audit-workspace.md)

export type FindingSeverity = 'critical' | 'serious' | 'moderate' | 'minor'
export const findingSeverities: FindingSeverity[] = ['critical', 'serious', 'moderate', 'minor']
export const findingUserGroups = ['blind', 'lowVision', 'colourVision', 'hearing', 'mobility', 'cognitive', 'speech', 'seizures'] as const
export type FindingUserGroup = (typeof findingUserGroups)[number]
export type FindingRetest = 'pending' | 'fixed' | 'persists'
export const findingRetests: FindingRetest[] = ['pending', 'fixed', 'persists']

export interface WorkspacePerson {
  id: string
  email: string
}

export interface WorkspaceItem {
  number: string
  name: string
  level: WcagCriterion['level']
  outcome: AuditOutcome
  /** How many test steps it has; 0 for one without steps. */
  steps: number
  stepProgress: { pageUrl: string | null; answered: number }[]
  pagesChecked: number
  findings: number
  assignee: WorkspacePerson | null
  reviewedBy: string | null
  clause: string | null
  step: string | null
}

export interface Workspace {
  auditId: string
  name: string
  status: AuditStatus
  standard: AuditStandard
  wcagVersion: string
  wcagLevel: string
  locked: boolean
  requireSecondReview: boolean
  round: number
  previousAuditId: string | null
  previousName: string | null
  pages: { url: string; title: string | null; pageType: SamplePageType; assignee: WorkspacePerson | null }[]
  criteria: WorkspaceItem[]
  stepsVersion: number
}

export interface StepResultValue {
  outcome: AuditOutcome
  note: string | null
  version: number
  updatedBy: string | null
  updatedAt: string | null
}

export interface AuditFinding {
  id: number
  criterion: string
  title: string
  severity: FindingSeverity
  affectedUsers: FindingUserGroup[]
  stepsToReproduce: string | null
  recommendation: string | null
  /** Sample pages it is on; empty for the whole site. */
  pages: string[]
  previousId: number | null
  /** For a finding carried over from the previous round. */
  retest: FindingRetest | null
  version: number
  createdBy: string | null
  createdAt: string
  updatedBy: string | null
  updatedAt: string
}

export interface FindingInput {
  title: string
  severity: FindingSeverity
  affectedUsers: FindingUserGroup[]
  stepsToReproduce: string
  recommendation: string
  pages: string[]
  version?: number
}

export interface WorkspaceReview {
  required: boolean
  reviewedBy: string | null
  reviewedAt: string | null
  canReview: boolean
  reason: 'notChecked' | 'ownResults' | 'reviewed' | null
}

export interface WorkspaceCriterion {
  number: string
  name: string
  level: WcagCriterion['level']
  /** The WCAG success criterion whose steps it takes. */
  wcag: string
  understandingUrl: string | null
  locked: boolean
  pageUrl: string | null
  steps: { id: string; tools: string[]; result: StepResultValue }[]
  /** What the steps add up to. */
  suggested: AuditOutcome
  /** The result for the page, or for the whole criterion. */
  result: StepResultValue
  outcome: AuditOutcome
  automated: CriterionResult['automated']
  evidence: AuditEvidence[]
  findings: AuditFinding[]
  review: WorkspaceReview
  assignee: WorkspacePerson | null
  checkedBy: string[]
}

export interface AuditTemplate {
  id: string
  name: string
  standard: AuditStandard
  wcagVersion: string
  wcagLevel: string
  checklistVersion: string | null
  platform: AuditPlatform
  randomCount: number | null
  requireSecondReview: boolean
  createdAt: string
}

export interface AuditTemplateInput {
  name: string
  standard: AuditStandard
  wcagVersion?: string
  wcagLevel?: string
  checklistVersion?: string
  platform?: AuditPlatform
  randomCount?: number | null
  requireSecondReview: boolean
}

export type EvidenceKind = 'screenshot' | 'url' | 'selector'

export interface AuditEvidence {
  id: number
  kind: EvidenceKind
  /** The sample page it belongs to; null for the whole criterion. */
  pageUrl: string | null
  /** The address, the selector, or a screenshot's file name. */
  value: string
  note: string | null
  contentType: string | null
  fileSize: number | null
  createdBy: string | null
  createdAt: string
  /** The test step it belongs to; null for evidence of the result. */
  step?: string | null
}

export interface ManualIssue {
  id: number
  criterion: string
  title: string
  pageUrl: string | null
  selector: string | null
  impact: Impact
  status: IssueStatus
}

/** One criterion of an audit with everything recorded for it. */
export interface CriterionResult {
  number: string
  name: string
  /** Empty for an EN 301 549 clause checked by hand. */
  level: WcagCriterion['level']
  version: string
  automation: WcagAutomation
  understandingUrl: string | null
  locked: boolean
  outcome: AuditOutcome
  suggested: AuditOutcome | null
  own: AuditResultValue
  pages: { url: string; title: string | null; pageType: SamplePageType; result: AuditResultValue; automated: AutomatedCount }[]
  automated: {
    scanId: string | null
    scanCreatedAt: string | null
    violations: number
    needsReview: number
    issues: { id: number; ruleId: string; help: string; violation: boolean; pageCount: number }[]
  }
  evidence: AuditEvidence[]
  /** Changes of its results, newest first. */
  history: { pageUrl: string | null; outcome: AuditOutcome; noteChanged: boolean; user: string | null; changedAt: string }[]
  issues: ManualIssue[]
  /** For an audit against EN 301 549, the clause the criterion stands for. */
  clause: string | null
  /** For an audit under BITV 2.0, the test step it stands for. */
  step?: string | null
}

export interface EvidenceInput {
  kind: EvidenceKind
  value?: string
  file?: File
  pageUrl?: string | null
  /** A test step of the criterion. */
  step?: string | null
  note?: string
}

/** The kind of assistive technology a test session was done with. */
export const assistiveTechnologyKinds = ['screenReader', 'magnifier', 'voiceControl', 'switchAccess', 'other', 'none'] as const
export type AssistiveTechnologyKind = (typeof assistiveTechnologyKinds)[number]

/** A participant's general disability category; health data, kept only with explicit consent. */
export const disabilityCategories = ['vision', 'hearing', 'mobility', 'cognitive', 'speech', 'multiple'] as const
export type DisabilityCategory = (typeof disabilityCategories)[number]

export const testTaskOutcomes = ['completed', 'struggled', 'notCompleted'] as const
export type TestTaskOutcome = (typeof testTaskOutcomes)[number]

export interface TestTask {
  id: number
  title: string
  /** null while the task has not been tried. */
  outcome: TestTaskOutcome | null
  observation: string | null
}

export interface TestFile {
  id: number
  name: string
  contentType: string
  fileSize: number
  createdAt: string
}

export interface TestIssue {
  id: number
  /** The task the observation was made in. */
  taskId: number | null
  criterion: string
  title: string
  impact: Impact
  status: IssueStatus
}

/** An assistive technology or user test session of an audit. */
export interface TestSession {
  id: number
  /** The audit is locked, so the session cannot change. */
  locked: boolean
  date: string
  /** A pseudonym or role, such as "Tester A". */
  tester: string
  /** A participant with a disability, rather than an expert using assistive technology. */
  participant: boolean
  /** Only when consent was recorded. */
  disabilityCategory: DisabilityCategory | null
  consent: boolean
  assistiveTechnology: AssistiveTechnologyKind
  assistiveTechnologyName: string | null
  assistiveTechnologyVersion: string | null
  browser: string | null
  operatingSystem: string | null
  device: string | null
  observations: string | null
  tasks: TestTask[]
  files: TestFile[]
  issues: TestIssue[]
  createdBy: string | null
  createdAt: string
  updatedAt: string
}

export interface TestSessionInput {
  date: string
  tester: string
  participant: boolean
  disabilityCategory: DisabilityCategory | null
  consent: boolean
  assistiveTechnology: AssistiveTechnologyKind
  assistiveTechnologyName: string
  assistiveTechnologyVersion: string
  browser: string
  operatingSystem: string
  device: string
  observations: string
  /** Replace the stored tasks; a task keeps its id (and the issues that name it) when sent with it. */
  tasks: { id: number | null; title: string; outcome: TestTaskOutcome | null; observation: string }[]
}

export interface TestSessionSummary {
  id: number
  date: string
  tester: string
  participant: boolean
  assistiveTechnology: AssistiveTechnologyKind
  assistiveTechnologyName: string | null
  assistiveTechnologyVersion: string | null
  browser: string | null
  operatingSystem: string | null
  device: string | null
  tasks: number
  completed: number
  struggled: number
  notCompleted: number
  files: number
  issues: number
}

/** One combination of assistive technology, browser and operating system, with how its tasks went. */
export interface TestCoverage {
  assistiveTechnology: AssistiveTechnologyKind
  assistiveTechnologyName: string | null
  browser: string | null
  operatingSystem: string | null
  sessions: number
  completed: number
  struggled: number
  notCompleted: number
  notTried: number
}

export interface UserTestList {
  locked: boolean
  sessions: TestSessionSummary[]
  coverage: TestCoverage[]
}

export interface TestIssueInput {
  taskId: number | null
  criterion: string
  title: string
  pageUrl: string
  selector: string
  impact: Impact
  note: string
}

export interface ManualIssueInput {
  title: string
  pageUrl: string | null
  selector: string
  impact: Impact
  note: string
}

/** What the scan says about a criterion next to a person's result. */
export type AutomatedStatus = 'violations' | 'clean' | 'notCovered' | 'noScan'

/** A criterion's status in an audit, from a person's results only. */
export type CriterionStatus = 'passed' | 'failed' | 'notApplicable' | 'notEvaluated'
export const criterionStatuses: CriterionStatus[] = ['passed', 'failed', 'notApplicable', 'notEvaluated']

export interface AuditTableRow {
  number: string
  name: string
  /** Empty for an EN 301 549 clause checked by hand. */
  level: WcagCriterion['level']
  version: string
  automation: WcagAutomation
  understandingUrl: string | null
  automated: AutomatedStatus
  violations: number
  needsReview: number
  /** The overall result from a person's results. */
  manual: AuditOutcome
  own: AuditOutcome
  note: string | null
  pagesChecked: number
  pagesFailed: number
  status: CriterionStatus
  evidence: { id: number; kind: EvidenceKind; pageUrl: string | null; value: string; note: string | null; filePath: string | null }[]
  /** For an audit against EN 301 549, the clause the row stands for. */
  clause: string | null
  /** For an audit under BITV 2.0, the test step the row stands for; under the RGAA, the criterion's number. */
  step?: string | null
  /** For an audit under the RGAA, the WCAG success criteria the criterion maps to. */
  wcag?: string[] | null
  /** For an audit under the RGAA, the result on each page of the sample, in the sample's order. */
  pageOutcomes?: AuditOutcome[] | null
}

export interface AuditTableSummary {
  total: number
  passed: number
  failed: number
  notApplicable: number
  notEvaluated: number
  /** The share of criteria passed or not applicable; null while any criterion is not evaluated. */
  metPercent: number | null
}

/** Every success criterion of an audit with the automated result, the manual result, the status and the evidence. */
export interface AuditTable {
  auditId: string
  projectId: string
  auditName: string
  wcagVersion: string
  wcagLevel: string
  lockedAt: string | null
  scanId: string | null
  scanCreatedAt: string | null
  pages: { url: string; title: string | null; pageType: SamplePageType }[]
  summary: AuditTableSummary
  criteria: AuditTableRow[]
  standard: AuditStandard
  /** For EN 301 549 and BITV 2.0, the version of EN 301 549; for the RGAA, its version. */
  standardVersion: string | null
  /** For an audit under the RGAA, the rates its method gives. */
  rgaa?: RgaaRates | null
}

/** What an RGAA criterion adds up to over the sample: conforming, non-conforming, not applicable or not tested. */
export type RgaaStatus = 'conforming' | 'nonConforming' | 'notApplicable' | 'notTested'
export const rgaaStatuses: RgaaStatus[] = ['conforming', 'nonConforming', 'notApplicable', 'notTested']

/** The rates of an audit under the RGAA (see docs/rgaa.md). */
export interface RgaaRates {
  /** Each criterion's status over the sample, by its key (`RGAA-1.1`). */
  statuses: Record<string, RgaaStatus>
  /** Each page's counts and rate (0 to 1; null when no criterion applies to it). */
  pages: { url: string; conforming: number; nonConforming: number; notApplicable: number; notTested: number; rate: number | null }[]
  /** Results (criterion and page) still open; the rates wait for every one. */
  openCells: number
  /** The share of criteria met, 0 to 100; null while a result is open or when no criterion applies. */
  percentage: number | null
  /** The average rate of the pages, 0 to 100 with one decimal; null while a result is open or no criterion applies. */
  average: number | null
  conforming: number
  nonConforming: number
  notApplicable: number
  notTested: number
  complete: boolean
}

/** Whether reports may be shared by link in this installation, and the links' lifetimes in days. */
export interface ReportSharing {
  enabled: boolean
  defaultDays: number
  maxDays: number
}

/** What a shared link shows: a scan report, an audit's results, the Turkish review report, a statement, a conformance report or an audio version. */
export type ReportShareKind = 'scan' | 'audit' | 'review' | 'statement' | 'conformance' | 'audioVersion'

/** A read-only link to one report; its secret is shown only when it is created. */
export interface ReportShare {
  id: string
  projectId: string
  kind: ReportShareKind
  reportId: string
  scanId: string | null
  auditId: string | null
  /** The scanned address for a scan report, the audit's name otherwise. */
  title: string
  language: string
  reportCreatedAt: string
  createdBy: string | null
  createdAt: string
  expiresAt: string
  lastAccessedAt: string | null
  accessCount: number
  hasPassword: boolean
}

/** What a link is made for. */
export type SharedTarget = { scanReportId: string } | { auditReportId: string } | { audioVersionId: string; projectId: string }

export interface CreatedReportShare {
  share: ReportShare
  path: string
  /** The whole link with the installation's address; null when the server does not know it. */
  url: string | null
}

export interface ReportShareList {
  enabled: boolean
  items: ReportShare[]
}

/** A report of one audit in one language; its files are at `api.auditReportFileUrl` once it is ready. */
export type AuditReportKind = 'results' | 'review' | 'statement' | 'conformance'

export interface AuditReport {
  id: string
  auditId: string
  /** `review` is the review report of the Turkish checklist, in Turkish; `statement` the files of an accessibility statement. */
  kind: AuditReportKind
  /** For a statement's files, the statement. */
  statementId?: string | null
  /** For a conformance report's files, the conformance report. */
  conformanceReportId?: string | null
  language: ProjectLanguage
  status: ReportStatus
  createdAt: string
  finishedAt: string | null
  htmlBytes: number | null
  pdfBytes: number | null
  /** Whether a results report names the testers of the user test sessions; they are numbered otherwise. */
  nameTesters?: boolean
}

export interface AuditReportList {
  defaultLanguage: ProjectLanguage
  items: AuditReport[]
}

/** The model an accessibility statement follows (see docs/statements.md). */
export type StatementTemplate = 'eu' | 'germany' | 'unitedKingdom' | 'france'
/** France's template is drafted only from an audit under the RGAA, and such an audit has no other. */
export const statementTemplates: StatementTemplate[] = ['eu', 'germany', 'unitedKingdom', 'france']

/** The languages each template is written in; the first is the default. */
export const statementLanguages: Record<StatementTemplate, ProjectLanguage[]> = {
  eu: ['en', 'tr', 'de', 'es', 'it', 'nl', 'pt', 'pl'],
  germany: ['de'],
  unitedKingdom: ['en'],
  france: ['fr'],
}

/** For the German template: public bodies (BGG and BITV 2.0) or service providers (BFSG). */
export type GermanBasis = 'bitv' | 'bfsg'
export const germanBases: GermanBasis[] = ['bitv', 'bfsg']

export type ComplianceStatus = 'full' | 'partial' | 'notCompliant'
export const complianceStatuses: ComplianceStatus[] = ['full', 'partial', 'notCompliant']

export type EvaluationMethod = 'selfAssessment' | 'thirdParty'
export const evaluationMethods: EvaluationMethod[] = ['selfAssessment', 'thirdParty']

export interface StatementItem {
  criterion: string | null
  text: string
}

/** What a statement says; every field but the list may be empty. Dates are yyyy-mm-dd. */
export interface StatementContent {
  basis: GermanBasis | null
  siteName: string | null
  organisation: string | null
  scope: string | null
  legislation: string | null
  standard: string | null
  status: ComplianceStatus | null
  nonCompliances: StatementItem[]
  disproportionateBurden: string | null
  outOfScope: string | null
  alternatives: string | null
  preparedOn: string | null
  method: EvaluationMethod
  methodNote: string | null
  lastReviewedOn: string | null
  feedbackUrl: string | null
  contactEmail: string | null
  contactPhone: string | null
  contactDetails: string | null
  enforcementBody: string | null
  enforcementUrl: string | null
  enforcementContact: string | null
  northernIreland: boolean
  serviceDescription: string | null
  serviceDelivery: string | null
  improvements: string | null
  reportUrl: string | null
  /** For France: the multi-year accessibility plan (schéma pluriannuel). */
  multiYearPlanUrl?: string | null
  /** For France: the action plan of the current year. */
  actionPlanUrl?: string | null
  /** For France: the technologies the site is built with. */
  technologies?: string | null
  /** For France: the user agents and assistive technologies the audit was done with. */
  testEnvironment?: string | null
  /** For France: the tools used during the evaluation. */
  tools?: string | null
}

export interface StatementSummary {
  id: string
  template: StatementTemplate
  language: ProjectLanguage
  basis: GermanBasis | null
  status: ComplianceStatus | null
  /** How many mandatory items are still missing. */
  missing: number
  createdAt: string
  updatedAt: string
}

export interface Statement {
  id: string
  auditId: string
  template: StatementTemplate
  language: ProjectLanguage
  content: StatementContent
  /** When a person confirmed full compliance although criteria failed or were not evaluated. */
  fullConfirmedAt: string | null
  createdAt: string
  updatedAt: string
  audit: {
    auditId: string
    auditName: string
    date: string
    auditor: string | null
    wcagVersion: string
    wcagLevel: string
    platform: AuditPlatform
    lockedAt: string | null
    projectName: string
    siteUrl: string
    samplePages: number
    summary: AuditTableSummary
    /** The addresses of the sample's pages, in order. */
    pageUrls?: string[] | null
    /** For an audit under the RGAA, its rates. */
    rgaa?: RgaaRates | null
    /** The version of the audit's standard (EN 301 549 or the RGAA). */
    standardVersion?: string | null
  }
  /** The status the audit's results point to; a person still chooses. */
  suggested: ComplianceStatus | null
  /** Whether full compliance can only be declared with an explicit confirmation. */
  fullNeedsConfirmation: boolean
  failed: { number: string; name: string; note: string | null }[]
  /** Mandatory content still missing, by field name; files are built only when it is empty. */
  missing: string[]
}

/** Which standards an accessibility conformance report covers (see docs/conformance-reports.md). */
export type ConformanceEdition = 'wcag' | 'section508' | 'eu' | 'international'
export const conformanceEditions: ConformanceEdition[] = ['wcag', 'section508', 'eu', 'international']
/** The languages a conformance report is written in; the first is the default. */
export const conformanceLanguages: ProjectLanguage[] = ['en', 'tr', 'de']

export type ConformanceLevel = 'supports' | 'partiallySupports' | 'doesNotSupport' | 'notApplicable' | 'notEvaluated'
export const conformanceLevels: ConformanceLevel[] = ['supports', 'partiallySupports', 'doesNotSupport', 'notApplicable', 'notEvaluated']

export type ConformanceStandard = 'wcag' | 'section508' | 'en301549'

export interface ConformanceEntry {
  chapter: string
  number: string
  level: ConformanceLevel | null
  remarks: string | null
}

export interface ConformanceChapterEntry {
  chapter: string
  notApplicable: boolean
  notes: string | null
}

/** What a conformance report says; dates are yyyy-mm-dd. */
export interface ConformanceContent {
  productName: string | null
  productVersion: string | null
  productDescription: string | null
  reportDate: string | null
  vendorName: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  contactUrl: string | null
  authorName: string | null
  authorCompany: string | null
  authorEmail: string | null
  notes: string | null
  evaluationMethods: string | null
  legalDisclaimer: string | null
  chapters: ConformanceChapterEntry[]
  entries: ConformanceEntry[]
}

export interface ConformanceRow {
  number: string
  name: string
  /** The language of the name when it is not the report's (titles without a translation stay English). */
  nameLanguage: string | null
  wcagLevel: string | null
  wcagVersion: string | null
  /** The criterion's status in the audit; null when the audit does not cover it. */
  auditStatus: CriterionStatus | null
  auditNote: string | null
  pagesFailed: number
  pagesChecked: number
  /** The level the audit points to; a person chooses. */
  suggested: ConformanceLevel | null
  level: ConformanceLevel | null
  remarks: string | null
}

export interface ConformanceChapter {
  id: string
  standard: ConformanceStandard
  /** EN 301 549 clause 9: its requirements are the WCAG tables. */
  seeWcag: boolean
  /** Hardware or telephony, which a website does not have; suggested as not applicable as a whole. */
  usuallyNotApplicable: boolean
  notApplicable: boolean
  notes: string | null
  rows: ConformanceRow[]
}

export interface ConformanceReportSummary {
  id: string
  edition: ConformanceEdition
  language: ProjectLanguage
  productName: string | null
  missing: number
  undecided: number
  notEvaluated: number
  createdAt: string
  updatedAt: string
}

export interface ConformanceReport {
  id: string
  auditId: string
  edition: ConformanceEdition
  language: ProjectLanguage
  content: ConformanceContent
  createdAt: string
  updatedAt: string
  audit: {
    auditId: string
    auditName: string
    date: string
    auditor: string | null
    standard: AuditStandard
    standardVersion: string | null
    wcagVersion: string
    wcagLevel: string
    lockedAt: string | null
    projectName: string
    siteUrl: string
    samplePages: number
    summary: AuditTableSummary
  }
  chapters: ConformanceChapter[]
  /** Mandatory content still missing, by field name (`levels` while a criterion has no level). */
  missing: string[]
  undecided: number
  /** Criteria marked not evaluated; while any is, the report says it is not complete. */
  notEvaluated: number
}

export interface AuditInput {
  name: string
  date: string
  wcagVersion: string
  wcagLevel: string
  auditor: string
  status?: AuditStatus
  standard?: AuditStandard
  /** For EN 301 549, the version of the standard; chosen when the audit is started. */
  checklistVersion?: string
  platform?: AuditPlatform
  institution?: string
  requireSecondReview?: boolean
  templateId?: string
}

// The Turkish Level A checklist (see docs/turkey-checklist.md)

export type ChecklistAnswer = 'yes' | 'no' | 'notApplicable'
export type ChecklistQuestionKind = 'precondition' | 'required' | 'unwanted'
export type QuestionResult = 'unanswered' | 'answered' | 'met' | 'notMet' | 'notApplicable' | 'skipped'
export type ChecklistCriterionStatus = 'met' | 'notMet' | 'notApplicable' | 'open'
export type ReviewStage = 'automated' | 'manual' | 'user'
export const reviewStages: ReviewStage[] = ['automated', 'manual', 'user']
export const disabilityGroups = ['visual', 'hearing', 'physical', 'cognitive', 'autism', 'specificLearning', 'colourBlindness'] as const
export type DisabilityGroup = (typeof disabilityGroups)[number]
/** The groups the directive requires a user test with; the others are recommended. */
export const requiredDisabilityGroups: DisabilityGroup[] = ['visual', 'hearing', 'physical']

export interface ReviewQuestion {
  number: number
  kind: ChecklistQuestionKind
  /** Eqlio's summary in Turkish, for the audit's platform; the official text is in the ministry's document. */
  text: string
  branch: { on: 'yes' | 'no'; to: number } | null
  /** The list names exceptions that also skip; they are recorded as not applicable with the reason. */
  exception: boolean
  /** The answer as given, also when the question is skipped. */
  answer: ChecklistAnswer | null
  result: QuestionResult
  note: string | null
  evidence: string | null
  updatedAt: string | null
}

export interface ReviewCriterion {
  /** The checklist's own number, 1 to 31. */
  number: number
  principle: number
  wcag: string
  /** The WCAG criterion's name in Turkish. */
  name: string
  understandingUrl: string | null
  status: ChecklistCriterionStatus
  automated: AutomatedStatus
  violations: number
  needsReview: number
  questions: ReviewQuestion[]
}

export interface ReviewMember {
  id: number
  name: string
  title: string | null
  unit: string | null
  webMobileUnit: boolean
}

export interface ReviewTest {
  id: number
  stage: ReviewStage
  date: string
  performedBy: string
  disabilityGroup: DisabilityGroup | null
  assistiveTechnology: string | null
  tools: string | null
  result: string | null
}

export interface TurkeyReview {
  auditId: string
  projectId: string
  projectName: string
  siteUrl: string
  auditName: string
  date: string
  auditor: string | null
  institution: string | null
  platform: AuditPlatform
  auditStatus: AuditStatus
  lockedAt: string | null
  scanId: string | null
  scanCreatedAt: string | null
  source: { version: string; title: string; publisher: string; sourceUrl: string; documentDate: string; accessedOn: string }
  summary: {
    criteria: number
    met: number
    notMet: number
    notApplicable: number
    open: number
    questions: number
    unanswered: number
    questionsNotMet: number
  }
  criteria: ReviewCriterion[]
  commission: ReviewMember[]
  tests: ReviewTest[]
  pages: { url: string; title: string | null; pageType: SamplePageType }[]
  checks: {
    commissionWarnings: ('tooFewMembers' | 'noWebMobileUnit')[]
    missingGroups: DisabilityGroup[]
    missingStages: ReviewStage[]
  }
}

export interface ReviewTestInput {
  stage: ReviewStage
  date: string
  performedBy: string
  disabilityGroup: DisabilityGroup | null
  assistiveTechnology: string
  tools: string
  result: string
}

/** A suggested sample; nothing is saved until the sample is. */
export interface SampleSuggestion {
  /** Null when the project has no finished scan that checked a page. */
  scanId: string | null
  scanUrl: string | null
  scanFinishedAt: string | null
  seed: number
  randomCount: number
  pages: SamplePage[]
  /** Key page types no page was found for. */
  missing: SamplePageType[]
}

export interface SampleInput {
  pages: SamplePage[]
  scanId: string | null
  seed: number | null
  randomCount: number | null
}

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message = `Request failed with status ${status}`) {
    super(message)
    this.status = status
  }
}

/** The request was refused because of the listed fields (HTTP 400 with field errors). */
export class ValidationError extends ApiError {
  readonly fields: Record<string, string[]>

  constructor(fields: Record<string, string[]>) {
    super(400, 'Validation failed')
    this.fields = fields
  }

  has(field: string): boolean {
    return (this.fields[field]?.length ?? 0) > 0
  }
}

/** The request token was missing or stale (HTTP 400 without field errors). */
export class RequestTokenError extends ApiError {}

export class UnauthorizedError extends ApiError {}

/** The signed-in user's role does not allow the request (HTTP 403); `code` says why, when the API names it. */
export class ForbiddenError extends ApiError {
  readonly code: string | undefined

  constructor(status: number, code?: string) {
    super(status)
    this.code = code
  }
}

export class NotFoundError extends ApiError {}

/** The request conflicts with the current state (HTTP 409); `code` and `problem` say how, when the API names it. */
export class ConflictError extends ApiError {
  readonly problem: Record<string, unknown>

  constructor(status: number, problem: Record<string, unknown> = {}) {
    super(status)
    this.problem = problem
  }

  get code(): string | undefined {
    return typeof this.problem.code === 'string' ? this.problem.code : undefined
  }
}

export class TooManyRequestsError extends ApiError {}

/** The AI provider failed or could not be reached (HTTP 502, or a failure part-way through a streamed answer). */
export class ProviderError extends ApiError {
  /** The API's reason, when it names one: `failed`, or `unverified` for a summary that did not pass its checks. */
  readonly code: string | undefined

  constructor(status: number, code?: string) {
    super(status)
    this.code = code
  }
}

/** The API hands out a request token in this cookie; changes must echo it in the header below. */
const requestTokenCookie = 'XSRF-TOKEN'
const requestTokenHeader = 'X-XSRF-TOKEN'

function requestToken(): string | undefined {
  const prefix = `${requestTokenCookie}=`
  const cookie = document.cookie.split('; ').find((part) => part.startsWith(prefix))
  return cookie ? decodeURIComponent(cookie.slice(prefix.length)) : undefined
}

type UnauthorizedHandler = () => void
let onUnauthorized: UnauthorizedHandler | undefined

/** Called when a request that needs a session is answered with 401, so the app can return to sign-in. */
export function handleUnauthorized(handler: UnauthorizedHandler) {
  onUnauthorized = handler
}

/** A personal API token, without its secret. */
export interface ApiToken {
  id: string
  name: string
  /** The first characters of the secret, to tell tokens apart. */
  hint: string
  createdAt: string
  lastUsedAt: string | null
  revokedAt: string | null
  /** When the token stops working; null if it does not expire. */
  expiresAt: string | null
  /** `read` may only send GET and HEAD requests. */
  scope: ApiTokenScope
}

export type ApiTokenScope = 'read' | 'readWrite'

/** Days a token may live; null for a token that does not expire. */
export type ApiTokenLifetime = 7 | 30 | 90 | 365 | null

export interface CreateApiTokenRequest {
  name: string
  expiresInDays: ApiTokenLifetime
  scope: ApiTokenScope
}

export interface CreatedApiToken {
  token: ApiToken
  /** Shown only in this answer; the server keeps a hash of it. */
  secret: string
}

/** The parts of the OpenAPI description the interface lists. */
export interface OpenApiOperation {
  summary?: string
  tags?: string[]
}

export interface OpenApiDescription {
  info: { title: string; version: string }
  paths: Record<string, Record<string, OpenApiOperation>>
}

export const openApiPath = '/openapi/v1.json'

/** The panel's theme colour, the same for everyone on the installation. */
/** A logo shown at the top of reports. */
export interface ReportLogo {
  /** The file as stored (an SVG after cleaning), as a `data:` address. */
  file: string
  contentType: 'image/png' | 'image/svg+xml'
  altText: string
  updatedAt: string
}

/** The organisation's name, logo and colour at the top of reports. */
export interface ReportBranding {
  organisationName: string | null
  logo: ReportLogo | null
  /** The theme colour, or the default one when it has less than 4.5:1 against white. */
  color: string
}

export interface Appearance {
  /** A ready palette, or `custom` for the organisation's own colour. */
  palette: PaletteId | 'custom'
  /** `#rrggbb`; only with the custom palette. */
  customColor: string | null
}

interface RequestOptions extends RequestInit {
  /** Sign-in answers 401 for a wrong password; that is not a lost session. */
  expectUnauthorized?: boolean
}

async function readBody(response: Response): Promise<unknown> {
  const text = await response.text()
  if (!text) {
    return undefined
  }

  try {
    return JSON.parse(text)
  } catch {
    return undefined
  }
}

function send(path: string, init: RequestInit, accept = 'application/json'): Promise<Response> {
  const headers: Record<string, string> = { Accept: accept }
  // A form sets its own type, with the boundary between its parts.
  if (init.body !== undefined && !(init.body instanceof FormData)) {
    headers['Content-Type'] = 'application/json'
  }

  const method = (init.method ?? 'GET').toUpperCase()
  const token = requestToken()
  if (method !== 'GET' && method !== 'HEAD' && token) {
    headers[requestTokenHeader] = token
  }

  return fetch(path, { ...init, credentials: 'same-origin', headers })
}

async function request<T>(path: string, init: RequestOptions = {}): Promise<T> {
  const { expectUnauthorized, ...rest } = init
  const response = await send(path, rest)
  const body = await readBody(response)

  if (response.ok) {
    return body as T
  }

  throw failure(response, body, expectUnauthorized)
}

function failure(response: Response, body: unknown, expectUnauthorized?: boolean): ApiError {
  switch (response.status) {
    case 400: {
      const errors = (body as { errors?: Record<string, string[]> } | undefined)?.errors
      return errors ? new ValidationError(errors) : new RequestTokenError(400)
    }
    case 401:
      if (!expectUnauthorized) {
        onUnauthorized?.()
      }
      return new UnauthorizedError(401)
    case 403: {
      const code = (body as { code?: unknown } | undefined)?.code
      return new ForbiddenError(403, typeof code === 'string' ? code : undefined)
    }
    case 404:
      return new NotFoundError(404)
    case 409:
      return new ConflictError(409, body && typeof body === 'object' ? (body as Record<string, unknown>) : {})
    case 429:
      return new TooManyRequestsError(429)
    case 502: {
      const code = (body as { code?: unknown } | undefined)?.code
      return new ProviderError(502, typeof code === 'string' ? code : undefined)
    }
    default:
      return new ApiError(response.status)
  }
}

/** One line of a streamed explanation. */
type ExplanationLine =
  | { type: 'text'; text: string }
  | ({ type: 'done' } & Explanation)
  | { type: 'error'; code: string }

/**
 * Reads newline-delimited JSON as it arrives, handing each line on. Falls back to reading the whole body where the
 * response has no readable stream.
 */
async function readLines<Line>(response: Response, onLine: (line: Line) => void): Promise<void> {
  const handle = (text: string) => {
    if (text.trim()) {
      onLine(JSON.parse(text) as Line)
    }
  }

  const reader = response.body?.getReader()
  if (!reader) {
    ;(await response.text()).split('\n').forEach(handle)
    return
  }

  const decoder = new TextDecoder()
  let buffered = ''
  for (;;) {
    const { done, value } = await reader.read()
    buffered += decoder.decode(value, { stream: !done })
    const lines = buffered.split('\n')
    buffered = lines.pop() ?? ''
    lines.forEach(handle)
    if (done) {
      handle(buffered)
      return
    }
  }
}

/** Asks for an issue's explanation; `onText` receives each piece of a new answer as the model writes it. */
async function explainIssue(
  id: number,
  options: { language: string; scanId?: string; regenerate?: boolean },
  onText: (piece: string) => void,
  signal?: AbortSignal,
): Promise<Explanation> {
  const response = await send(
    `/api/issues/${id}/explanation`,
    { method: 'POST', body: json({ lang: options.language, scan: options.scanId, regenerate: options.regenerate ?? false }), signal },
    'application/x-ndjson',
  )
  if (!response.ok) {
    throw failure(response, await readBody(response))
  }

  let result: Explanation | undefined
  let failed = false
  await readLines<ExplanationLine>(response, (line) => {
    if (line.type === 'text') {
      onText(line.text)
    } else if (line.type === 'done') {
      result = { text: line.text, cached: line.cached, model: line.model, createdAt: line.createdAt }
    } else {
      failed = true
    }
  })

  if (failed || !result) {
    throw new ProviderError(502)
  }
  return result
}

/** One line of an assistant's answer. */
type AssistantLine =
  | { type: 'tool'; tools: string[] }
  | { type: 'text'; text: string }
  | ({ type: 'done' } & AssistantAnswer)
  | { type: 'error'; code: string }

/**
 * Asks the assistant about a project's results. `onTool` hears when the model reads data, `onText` receives each
 * piece of the answer as it is written. A daily limit reached throws `TooManyRequestsError`; no model, `ConflictError`.
 */
async function askAssistant(
  projectId: string,
  options: { question: string; language: string; conversationId?: string },
  handlers: { onTool: (tools: string[]) => void; onText: (piece: string) => void },
  signal?: AbortSignal,
): Promise<AssistantAnswer> {
  const response = await send(
    `/api/projects/${encodeURIComponent(projectId)}/assistant/questions`,
    {
      method: 'POST',
      body: json({ question: options.question, lang: options.language, conversation: options.conversationId }),
      signal,
    },
    'application/x-ndjson',
  )
  if (!response.ok) {
    throw failure(response, await readBody(response))
  }

  let result: AssistantAnswer | undefined
  await readLines<AssistantLine>(response, (line) => {
    if (line.type === 'tool') {
      handlers.onTool(line.tools)
    } else if (line.type === 'text') {
      handlers.onText(line.text)
    } else if (line.type === 'done') {
      result = { conversation: line.conversation, message: line.message }
    }
  })

  if (!result) {
    throw new ProviderError(502)
  }
  return result
}

/** One line of a fix being suggested. */
type FixLine =
  | ({ type: 'status' } & FixProgress)
  | { type: 'done'; fix: FixSuggestion }
  | { type: 'error'; code: string }

/** Asks for a fix of an issue's element; `onProgress` hears when the model writes and when the fix is checked. */
async function suggestFix(
  id: number,
  options: { language: string; scanId?: string; regenerate?: boolean },
  onProgress: (progress: FixProgress) => void,
  signal?: AbortSignal,
): Promise<FixSuggestion> {
  const response = await send(
    `/api/issues/${id}/fix`,
    { method: 'POST', body: json({ lang: options.language, scan: options.scanId, regenerate: options.regenerate ?? false }), signal },
    'application/x-ndjson',
  )
  if (!response.ok) {
    throw failure(response, await readBody(response))
  }

  let result: FixSuggestion | undefined
  await readLines<FixLine>(response, (line) => {
    if (line.type === 'status') {
      onProgress({ stage: line.stage, attempt: line.attempt })
    } else if (line.type === 'done') {
      result = line.fix
    }
  })

  if (!result) {
    throw new ProviderError(502)
  }
  return result
}

const json = (value: unknown) => JSON.stringify(value)

export const api = {
  session: () => request<SessionState>('/api/session'),
  setup: (email: string, password: string) =>
    request<AccountUser>('/api/setup', { method: 'POST', body: json({ email, password }), expectUnauthorized: true }),
  login: (email: string, password: string) =>
    request<AccountUser>('/api/auth/login', { method: 'POST', body: json({ email, password }), expectUnauthorized: true }),
  /** Signs in with a directory account; the directory checks the password. */
  loginWithDirectory: (userName: string, password: string) =>
    request<AccountUser>('/api/auth/ldap/login', { method: 'POST', body: json({ userName, password }), expectUnauthorized: true }),
  logout: () => request<void>('/api/auth/logout', { method: 'POST' }),
  changePassword: (currentPassword: string, newPassword: string) =>
    request<void>('/api/auth/password', { method: 'POST', body: json({ currentPassword, newPassword }) }),

  listUsers: () => request<UserSummary[]>('/api/users'),
  inviteUser: (email: string, role: UserRole, language: string) =>
    request<Invitation>('/api/users', { method: 'POST', body: json({ email, role, language }) }),
  renewInvitation: (id: string, language: string) =>
    request<Invitation>(`/api/users/${encodeURIComponent(id)}/invitation`, { method: 'POST', body: json({ language }) }),
  changeUserRole: (id: string, role: UserRole) =>
    request<UserSummary>(`/api/users/${encodeURIComponent(id)}/role`, { method: 'PUT', body: json({ role }) }),
  disableUser: (id: string) => request<UserSummary>(`/api/users/${encodeURIComponent(id)}/disable`, { method: 'POST' }),
  enableUser: (id: string) => request<UserSummary>(`/api/users/${encodeURIComponent(id)}/enable`, { method: 'POST' }),
  deleteUser: (id: string) => request<void>(`/api/users/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  listSecurityEvents: () => request<SecurityEvent[]>('/api/security-events'),
  getAuditLog: (filter: AuditLogFilter, page: number) =>
    request<AuditLogPage>('/api/audit-log?' + queryString({ ...filter, page })),
  /** Download address of the filtered audit log as CSV; the browser sends the session cookie with it. */
  auditLogCsvUrl: (filter: AuditLogFilter) => {
    const query = queryString({ ...filter })
    return '/api/audit-log/csv' + (query ? `?${query}` : '')
  },
  getAuditLogActors: () => request<string[]>('/api/audit-log/actors'),
  getAuditLogSettings: () => request<AuditLogSettings>('/api/audit-log/settings'),
  updateAuditLogSettings: (settings: AuditLogSettings) =>
    request<AuditLogSettings>('/api/audit-log/settings', { method: 'PUT', body: json(settings) }),
  lookupInvitation: (token: string) =>
    request<{ email: string; role: UserRole }>('/api/invitations/lookup', {
      method: 'POST',
      body: json({ token }),
      expectUnauthorized: true,
    }),
  acceptInvitation: (token: string, password: string) =>
    request<AccountUser>('/api/invitations/accept', {
      method: 'POST',
      body: json({ token, password }),
      expectUnauthorized: true,
    }),

  listScans: () => request<ScanSummary[]>('/api/scans'),
  getScan: (id: string, language?: string) =>
    request<ScanDetail>(`/api/scans/${encodeURIComponent(id)}${language ? `?${queryString({ lang: language })}` : ''}`),
  /** What changed between the scan and `other` (or the scan before it), with up to `limit` issues per group. */
  getScanComparison: (id: string, other: string | null, limit: number, language: string) =>
    request<ScanComparison>(
      `/api/scans/${encodeURIComponent(id)}/comparison?${queryString({ with: other ?? undefined, limit, lang: language })}`,
    ),
  /** The scan's pages in visiting order; with a `viewport`, each page counts the issues found at it. */
  listScanPages: (id: string, page: number, viewport: Viewport | null) =>
    request<PagedList<ScanPage>>(`/api/scans/${encodeURIComponent(id)}/pages?${queryString({ page, viewport })}`),
  /** One page of the scan, as in `listScanPages`. */
  getScanPage: (id: string, pageId: number, viewport: Viewport | null = null) =>
    request<ScanPage>(`/api/scans/${encodeURIComponent(id)}/pages/${pageId}?${queryString({ viewport })}`),
  /** The scan's findings counted by rule; `language` names the success criteria. */
  listScanRuleGroups: (id: string, filter: ScanFindingFilter, language: string) =>
    request<ScanRuleGroupList>(`/api/scans/${encodeURIComponent(id)}/rule-groups?${queryString({ ...filter, lang: language })}`),
  /** One page of the scan's findings of one rule. */
  listScanFindings: (id: string, rule: string, filter: ScanFindingFilter, page: number, language: string) =>
    request<PagedList<ScanIssue>>(
      `/api/scans/${encodeURIComponent(id)}/findings?${queryString({ rule, ...filter, page, lang: language })}`,
    ),
  cancelScan: (id: string) => request<ScanSummary>(`/api/scans/${encodeURIComponent(id)}/cancel`, { method: 'POST' }),
  deleteScan: (id: string) => request<void>(`/api/scans/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  /** Image addresses; the browser sends the session cookie with them. */
  issueScreenshotUrl: (scanId: string, issueId: number) =>
    `/api/scans/${encodeURIComponent(scanId)}/issues/${issueId}/screenshot`,
  issueBeforeScreenshotUrl: (scanId: string, issueId: number) =>
    `/api/scans/${encodeURIComponent(scanId)}/issues/${issueId}/screenshot/before`,
  pageScreenshotUrl: (scanId: string, pageId: number) =>
    `/api/scans/${encodeURIComponent(scanId)}/pages/${pageId}/screenshot`,
  /** The keyboard walk of a page: the elements Tab reached, in order. */
  getPageKeyboard: (scanId: string, pageId: number) =>
    request<ScanPageKeyboard>(`/api/scans/${encodeURIComponent(scanId)}/pages/${pageId}/keyboard`),
  getContrastColors: (projectId: string) =>
    request<ContrastColorList>(`/api/projects/${encodeURIComponent(projectId)}/contrast-colors`),
  getScanMedia: (scanId: string, kind?: MediaKind) =>
    request<ScanMediaList>(`/api/scans/${encodeURIComponent(scanId)}/media?` + queryString({ kind })),
  getScanDocuments: (scanId: string, type?: DocumentType) =>
    request<ScanDocumentList>(`/api/scans/${encodeURIComponent(scanId)}/documents?` + queryString({ type })),
  /** Download address of the scan's documents as CSV; the browser sends the session cookie with it. */
  scanDocumentsExportUrl: (scanId: string, language: string, type?: DocumentType) =>
    `/api/scans/${encodeURIComponent(scanId)}/documents/export?` + queryString({ type, lang: language }),
  getScanLinks: (scanId: string, status?: LinkStatus, scope?: LinkScope) =>
    request<ScanLinkList>(`/api/scans/${encodeURIComponent(scanId)}/links?` + queryString({ status, scope })),
  /** Download address of the scan's links as CSV; the browser sends the session cookie with it. */
  scanLinksExportUrl: (scanId: string, language: string, status?: LinkStatus, scope?: LinkScope) =>
    `/api/scans/${encodeURIComponent(scanId)}/links/export?` + queryString({ status, scope, lang: language }),
  getAltText: (scanId: string) => request<AltTextList>(`/api/scans/${encodeURIComponent(scanId)}/alt-text`),
  requestAltText: (
    scanId: string,
    body: { items?: { pageId: number; selector: string }[]; all?: boolean; lang: string; confirmSignedIn: boolean },
  ) =>
    request<{ queued: number; skipped: number }>(`/api/scans/${encodeURIComponent(scanId)}/alt-text`, {
      method: 'POST',
      body: json(body),
    }),
  reviewAltText: (id: string, review: AltTextReview, alt?: string) =>
    request<AltTextSuggestion>(`/api/alt-text/${encodeURIComponent(id)}/review`, {
      method: 'PUT',
      body: json({ review, alt }),
    }),
  altTextImageUrl: (id: string) => `/api/alt-text/${encodeURIComponent(id)}/image`,
  /** Download address of the approved alternatives as CSV; the browser sends the session cookie with it. */
  altTextExportUrl: (scanId: string, language: string) =>
    `/api/scans/${encodeURIComponent(scanId)}/alt-text/export?` + queryString({ lang: language }),
  keyboardScreenshotUrl: (scanId: string, pageId: number) =>
    `/api/scans/${encodeURIComponent(scanId)}/pages/${pageId}/keyboard/screenshot`,

  listReports: (scanId: string) => request<ScanReportList>(`/api/scans/${encodeURIComponent(scanId)}/reports`),
  /** Queues a report of a finished scan; a report in that language already being prepared is answered instead. */
  createReport: (scanId: string, language: ProjectLanguage, detail: ReportDetail = 'full', includeSummary = false) =>
    request<ScanReport>(`/api/scans/${encodeURIComponent(scanId)}/reports`, {
      method: 'POST',
      body: json({ lang: language, detail, includeSummary }),
    }),
  /** The scan's stored AI summary in a language, and whether the summary task has a model. */
  getScanSummary: (scanId: string, language: string) =>
    request<ScanAiSummaryState>(`/api/scans/${encodeURIComponent(scanId)}/summary?` + queryString({ lang: language })),
  /**
   * Writes the scan's AI summary in a language, replacing the stored one. Throws `ConflictError` (no model, or the
   * scan is not finished) and `ProviderError` with code `failed` or `unverified`.
   */
  createScanSummary: (scanId: string, language: string) =>
    request<ScanAiSummary>(`/api/scans/${encodeURIComponent(scanId)}/summary`, {
      method: 'POST',
      body: json({ lang: language }),
    }),
  /** Download addresses; the browser sends the session cookie with them. */
  reportFileUrl: (reportId: string, format: 'html' | 'pdf') => `/api/reports/${encodeURIComponent(reportId)}/${format}`,
  /** Whether reports may be shared by link. */
  getReportSharing: () => request<ReportSharing>('/api/report-sharing'),
  /** Creates a read-only link to a ready scan or audit report, or a confirmed audio version; the link is in this answer only. */
  createReportShare: (report: SharedTarget, expiresInDays: number, password: string) =>
    request<CreatedReportShare>(
      'scanReportId' in report
        ? `/api/reports/${encodeURIComponent(report.scanReportId)}/shares`
        : 'auditReportId' in report
          ? `/api/audit-reports/${encodeURIComponent(report.auditReportId)}/shares`
          : `${audioVersionsPath(report.projectId)}/${encodeURIComponent(report.audioVersionId)}/shares`,
      { method: 'POST', body: json({ expiresInDays, password: password || null }) },
    ),
  /** The project's links that are neither expired nor revoked. */
  listReportShares: (projectId: string) => request<ReportShareList>(`/api/projects/${encodeURIComponent(projectId)}/report-shares`),
  revokeReportShare: (shareId: string) => request<void>(`/api/report-shares/${encodeURIComponent(shareId)}`, { method: 'DELETE' }),
  /** Deletes a report and its files. */
  deleteReport: (reportId: string) => request<void>(`/api/reports/${encodeURIComponent(reportId)}`, { method: 'DELETE' }),

  /** The issues of a project (each as the latest scan that found it) or of one scan. */
  listIssues: (scope: { projectId: string } | { scanId: string }, query: IssueQuery, language: string) =>
    request<IssueList>(
      ('projectId' in scope
        ? `/api/projects/${encodeURIComponent(scope.projectId)}/issues?`
        : `/api/scans/${encodeURIComponent(scope.scanId)}/issue-groups?`) + queryString({ ...query, lang: language }),
    ),
  /**
   * Download address of the whole filtered list (every page of it, in the same order) as CSV or JSON; the browser
   * sends the session cookie with it.
   */
  issueExportUrl: (scope: { projectId: string } | { scanId: string }, query: IssueQuery, format: 'csv' | 'json', language: string) =>
    ('projectId' in scope
      ? `/api/projects/${encodeURIComponent(scope.projectId)}/issues/export?`
      : `/api/scans/${encodeURIComponent(scope.scanId)}/issue-groups/export?`) +
    queryString({ ...query, page: undefined, format, lang: language }),
  /** One issue as `scanId` (by default the latest scan that found it) found it, one page of its pages at a time. */
  getIssue: (id: number, options: { scanId?: string; page?: number }, language: string) =>
    request<IssueDetail>(
      `/api/issues/${id}?` + queryString({ scan: options.scanId, page: options.page, lang: language }),
    ),
  /**
   * Changes one issue's status, its note (an empty text removes it), its review decision (`pending` removes it), or
   * several of them.
   */
  updateIssue: (id: number, change: { status?: IssueStatus; note?: string; review?: IssueReviewFilter; assignee?: string }) =>
    request<IssueState>(`/api/issues/${id}`, { method: 'PATCH', body: json(change) }),
  /** Assigns several issues to a person (a user's id), or leaves them unassigned (`none`); answers how many changed. */
  assignIssues: (ids: number[], assignee: string) =>
    request<{ changed: number }>('/api/issues/status', { method: 'POST', body: json({ ids, assignee }) }),
  /** The people issues can be assigned to; with `projectId`, only those who may work on that project's issues. */
  listAssignees: (projectId?: string) =>
    request<IssueUser[]>('/api/issues/assignees' + (projectId ? `?${queryString({ project: projectId })}` : '')),
  /** An issue's changes and comments, oldest first. */
  getIssueActivity: (id: number) => request<IssueActivity>(`/api/issues/${id}/activity`),
  addIssueComment: (id: number, body: string) =>
    request<IssueComment>(`/api/issues/${id}/comments`, { method: 'POST', body: json({ body }) }),
  editIssueComment: (id: number, commentId: number, body: string) =>
    request<IssueComment>(`/api/issues/${id}/comments/${commentId}`, { method: 'PATCH', body: json({ body }) }),
  deleteIssueComment: (id: number, commentId: number) =>
    request<void>(`/api/issues/${id}/comments/${commentId}`, { method: 'DELETE' }),
  getNotificationSettings: () => request<NotificationSettings>('/api/account/notifications'),
  setNotificationSettings: (settings: NotificationSettingsInput) =>
    request<NotificationSettings>('/api/account/notifications', { method: 'PUT', body: json(settings) }),
  /** Sets the status of several issues; answers how many changed. */
  updateIssues: (ids: number[], status: IssueStatus, note?: string) =>
    request<{ changed: number }>('/api/issues/status', { method: 'POST', body: json({ ids, status, note }) }),
  /** Sets the review decision of several undecided results (`pending` removes it); answers how many changed. */
  reviewIssues: (ids: number[], review: IssueReviewFilter) =>
    request<{ changed: number }>('/api/issues/status', { method: 'POST', body: json({ ids, review }) }),
  /**
   * Sets the status or the review decision of every issue the list's filters match, on every page of the list.
   * `expected` is the number the person agreed to; when the filters match another number by then, nothing changes and
   * a `ConflictError` is thrown.
   */
  updateMatchingIssues: (
    scope: { projectId: string } | { scanId: string },
    query: IssueQuery,
    change: { status: IssueStatus } | { review: IssueReviewFilter },
    expected: number,
  ) =>
    request<{ matched: number; changed: number }>(
      ('projectId' in scope
        ? `/api/projects/${encodeURIComponent(scope.projectId)}/issues/status?`
        : `/api/scans/${encodeURIComponent(scope.scanId)}/issue-groups/status?`) +
        queryString({ ...query, page: undefined, pageSize: undefined, sort: undefined, dir: undefined }),
      { method: 'POST', body: json({ ...change, expected }) },
    ),
  /** The success criteria of a WCAG version and level, each with how much of it the rules check. */
  listCriteria: (version: string, level: string, language: string) =>
    request<CriterionList>('/api/wcag/criteria?' + queryString({ version, level, lang: language })),

  getAiSettings: () => request<AiSettings>('/api/ai'),
  getAiStatus: () => request<AiStatus>('/api/ai/status'),
  createAiProvider: (provider: AiProviderInput) =>
    request<AiProvider>('/api/ai/providers', { method: 'POST', body: json(provider) }),
  updateAiProvider: (id: string, provider: AiProviderInput) =>
    request<AiProvider>(`/api/ai/providers/${encodeURIComponent(id)}`, { method: 'PUT', body: json(provider) }),
  deleteAiProvider: (id: string) => request<void>(`/api/ai/providers/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  testAiProvider: (id: string, model?: string) =>
    request<AiTestResult>(`/api/ai/providers/${encodeURIComponent(id)}/test`, { method: 'POST', body: json({ model }) }),
  setAiTasks: (tasks: Partial<Record<AiTaskName, { providerId: string; model: string } | null>>) =>
    request<AiSettings>('/api/ai/tasks', { method: 'PUT', body: json(tasks) }),
  getAiUsage: () => request<AiUsage>('/api/ai/usage'),
  listApiTokens: () => request<ApiToken[]>('/api/tokens'),
  createApiToken: (token: CreateApiTokenRequest) => request<CreatedApiToken>('/api/tokens', { method: 'POST', body: json(token) }),
  revokeApiToken: (id: string) => request<void>(`/api/tokens/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  getOpenApi: () => request<OpenApiDescription>(openApiPath),
  getStorage: () => request<Storage>('/api/storage'),
  updateRetention: (retention: Retention) =>
    request<Retention>('/api/storage/retention', { method: 'PUT', body: json(retention) }),
  /** Gives a project its own rule, or with `null` lets it follow the installation's. */
  updateProjectRetention: (projectId: string, retention: Retention | null) =>
    request<{ projectId: string; retention: Retention | null }>(`/api/projects/${encodeURIComponent(projectId)}/retention`, {
      method: 'PUT',
      body: json(retention ? { followInstallation: false, ...retention } : { followInstallation: true }),
    }),
  cleanUpNow: () => request<CleanupCounts>('/api/storage/clean-up', { method: 'POST' }),
  deleteProjectScans: (projectId: string) =>
    request<CleanupCounts>(`/api/projects/${encodeURIComponent(projectId)}/scans`, { method: 'DELETE' }),
  getReportBranding: () => request<ReportBranding>('/api/report-branding'),
  updateReportOrganisationName: (organisationName: string) =>
    request<ReportBranding>('/api/report-branding', { method: 'PUT', body: json({ organisationName }) }),
  /** Uploads (`file` as a data: address) or keeps (`file` null) the logo and sets its text alternative. */
  saveReportLogo: (file: string | null, altText: string) =>
    request<ReportLogo>('/api/report-branding/logo', { method: 'PUT', body: json({ file, altText }) }),
  deleteReportLogo: () => request<void>('/api/report-branding/logo', { method: 'DELETE' }),
  /** The project's own report logo, or null when its reports use the installation's. */
  getProjectReportLogo: async (projectId: string) => {
    try {
      return await request<ReportLogo>(`/api/projects/${encodeURIComponent(projectId)}/report-logo`)
    } catch (failure) {
      if (failure instanceof NotFoundError) {
        return null
      }
      throw failure
    }
  },
  saveProjectReportLogo: (projectId: string, file: string | null, altText: string) =>
    request<ReportLogo>(`/api/projects/${encodeURIComponent(projectId)}/report-logo`, {
      method: 'PUT',
      body: json({ file, altText }),
    }),
  deleteProjectReportLogo: (projectId: string) =>
    request<void>(`/api/projects/${encodeURIComponent(projectId)}/report-logo`, { method: 'DELETE' }),
  getAppearance: () => request<Appearance>('/api/appearance'),
  updateAppearance: (appearance: Appearance) =>
    request<Appearance>('/api/appearance', { method: 'PUT', body: json(appearance) }),
  /**
   * Explains an issue in plain language with the model of the `explain` task. A stored answer comes back at once
   * unless `regenerate` is set. Throws `ConflictError` when no model is set and `ProviderError` when the provider fails.
   */
  explainIssue,
  suggestFix,
  askAssistant,
  /** Your conversations with the assistant about a project, newest first. */
  getAssistantConversations: (projectId: string) =>
    request<AssistantConversation[]>(`/api/projects/${encodeURIComponent(projectId)}/assistant/conversations`),
  getAssistantConversation: (projectId: string, conversationId: string) =>
    request<AssistantConversationDetail>(
      `/api/projects/${encodeURIComponent(projectId)}/assistant/conversations/${encodeURIComponent(conversationId)}`,
    ),
  deleteAssistantConversation: (projectId: string, conversationId: string) =>
    request<void>(`/api/projects/${encodeURIComponent(projectId)}/assistant/conversations/${encodeURIComponent(conversationId)}`, {
      method: 'DELETE',
    }),
  deleteAssistantConversations: (projectId: string) =>
    request<void>(`/api/projects/${encodeURIComponent(projectId)}/assistant/conversations`, { method: 'DELETE' }),
  getAiReview: (scanId: string) => request<AiReviewOverview>(`/api/scans/${encodeURIComponent(scanId)}/ai-review`),
  planAiReview: (scanId: string, kinds: AiReviewKind[], auditId: string | null) =>
    request<AiReviewPlan>(`/api/scans/${encodeURIComponent(scanId)}/ai-review/plan`, {
      method: 'POST',
      body: json({ kinds, auditId }),
    }),
  startAiReview: (scanId: string, body: { kinds: AiReviewKind[]; auditId: string | null; lang: string; confirmSignedIn: boolean }) =>
    request<AiReviewPlan>(`/api/scans/${encodeURIComponent(scanId)}/ai-review`, { method: 'POST', body: json(body) }),
  decideAiReviewFinding: (id: number, status: 'open' | 'dismissed') =>
    request<AiReviewFinding>(`/api/ai-review/findings/${id}/status`, { method: 'PUT', body: json({ status }) }),
  recordAiReviewFinding: (id: number, body: { title: string | null; criterion: string | null; impact: string }) =>
    request<{ issueId: number; finding: AiReviewFinding }>(`/api/ai-review/findings/${id}/issue`, {
      method: 'POST',
      body: json(body),
    }),
  aiReviewImageUrl: (id: number) => `/api/ai-review/findings/${id}/image`,
  getAiReviewSettings: () => request<AiReviewSettings>('/api/ai/review'),
  saveAiReviewSettings: (settings: AiReviewSettings) =>
    request<AiReviewSettings>('/api/ai/review', { method: 'PUT', body: json(settings) }),
  getAssistantSettings: () => request<AssistantSettings>('/api/ai/assistant'),
  saveAssistantSettings: (settings: AssistantSettings) =>
    request<AssistantSettings>('/api/ai/assistant', { method: 'PUT', body: json(settings) }),
  listTeams: () => request<Team[]>('/api/teams'),
  createTeam: (team: TeamInput) => request<Team>('/api/teams', { method: 'POST', body: json(team) }),
  updateTeam: (id: string, team: TeamInput) =>
    request<Team>(`/api/teams/${encodeURIComponent(id)}`, { method: 'PUT', body: json(team) }),
  deleteTeam: (id: string) => request<void>(`/api/teams/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  setTeamMember: (teamId: string, userId: string, role: TeamRole) =>
    request<Team>(`/api/teams/${encodeURIComponent(teamId)}/members/${encodeURIComponent(userId)}`, {
      method: 'PUT',
      body: json({ role }),
    }),
  removeTeamMember: (teamId: string, userId: string) =>
    request<Team>(`/api/teams/${encodeURIComponent(teamId)}/members/${encodeURIComponent(userId)}`, { method: 'DELETE' }),
  getTeamOverview: () => request<TeamOverview>('/api/teams/overview'),
  listProjects: () => request<ProjectSummary[]>('/api/projects'),
  getProject: (id: string) => request<ProjectDetail>(`/api/projects/${encodeURIComponent(id)}`),
  createProject: (project: ProjectInput) =>
    request<ProjectDetail>('/api/projects', { method: 'POST', body: json(project) }),
  updateProject: (id: string, project: ProjectInput) =>
    request<ProjectDetail>(`/api/projects/${encodeURIComponent(id)}`, { method: 'PUT', body: json(project) }),
  updateProjectToolbar: (id: string, toolbar: ToolbarSettings) =>
    request<ToolbarSettings>(`/api/projects/${encodeURIComponent(id)}/toolbar`, { method: 'PUT', body: json(toolbar) }),
  updateProjectSchedule: (id: string, schedule: ScheduleInput) =>
    request<ProjectSchedule>(`/api/projects/${encodeURIComponent(id)}/schedule`, { method: 'PUT', body: json(schedule) }),
  getSingleSignOnSettings: () => request<SingleSignOnSettings>('/api/settings/sso'),
  updateSingleSignOnSettings: (settings: SingleSignOnSettingsInput) =>
    request<SingleSignOnSettings>('/api/settings/sso', { method: 'PUT', body: json(settings) }),
  deleteSingleSignOnSettings: () => request<void>('/api/settings/sso', { method: 'DELETE' }),
  /** Reads the stored provider's discovery document. Throws `ConflictError` when no provider is set. */
  testSingleSignOnSettings: () => request<SingleSignOnTestResult>('/api/settings/sso/test', { method: 'POST' }),
  /** Where the browser goes to sign in through the provider; it comes back to `redirect` afterwards. */
  singleSignOnUrl: (redirect?: string) =>
    redirect && redirect !== '/' ? `/api/auth/sso/start?redirect=${encodeURIComponent(redirect)}` : '/api/auth/sso/start',
  getSamlSettings: () => request<SamlSettings>('/api/settings/saml'),
  updateSamlSettings: (settings: SamlSettingsInput) =>
    request<SamlSettings>('/api/settings/saml', { method: 'PUT', body: json(settings) }),
  deleteSamlSettings: () => request<void>('/api/settings/saml', { method: 'DELETE' }),
  refreshSamlMetadata: () => request<SamlSettings>('/api/settings/saml/refresh', { method: 'POST' }),
  /** Where the browser goes to sign in through the SAML identity provider; it comes back to `redirect` afterwards. */
  samlUrl: (redirect?: string) =>
    redirect && redirect !== '/' ? `/api/auth/saml/start?redirect=${encodeURIComponent(redirect)}` : '/api/auth/saml/start',
  getLdapSettings: () => request<LdapSettings>('/api/settings/ldap'),
  updateLdapSettings: (settings: LdapSettingsInput) =>
    request<LdapSettings>('/api/settings/ldap', { method: 'PUT', body: json(settings) }),
  deleteLdapSettings: () => request<void>('/api/settings/ldap', { method: 'DELETE' }),
  /** Connects to the stored directory with the service account. Throws `ConflictError` when none is set. */
  testLdapConnection: () => request<LdapTestResult>('/api/settings/ldap/test', { method: 'POST' }),
  /** Looks a user up in the stored directory; with a password, checks it too. */
  testLdapUser: (userName: string, password?: string) =>
    request<LdapUserTestResult>('/api/settings/ldap/test-user', { method: 'POST', body: json({ userName, password: password || undefined }) }),
  getMailSettings: () => request<MailSettings>('/api/settings/mail'),
  updateMailSettings: (settings: MailSettingsInput) =>
    request<MailSettings>('/api/settings/mail', { method: 'PUT', body: json(settings) }),
  deleteMailSettings: () => request<void>('/api/settings/mail', { method: 'DELETE' }),
  getDigestSchedule: () => request<DigestSchedule>('/api/settings/digest'),
  setDigestSchedule: (schedule: DigestSchedule) =>
    request<DigestSchedule>('/api/settings/digest', { method: 'PUT', body: json(schedule) }),
  /** Turns the weekly digest off with the token of a digest's link; needs no session. */
  unsubscribeDigest: (token: string) =>
    request<void>('/api/digest/unsubscribe', { method: 'POST', body: json({ token }), expectUnauthorized: true }),
  /** Sends a test message; answers whether it was sent. Throws `ConflictError` when no mail server is set. */
  testMailSettings: (to: string, language: string) =>
    request<MailTestResult>('/api/settings/mail/test', { method: 'POST', body: json({ to, language }) }),
  listFlows: (projectId: string) => request<UserFlow[]>(`/api/projects/${encodeURIComponent(projectId)}/flows`),
  getFlow: (projectId: string, id: string) =>
    request<UserFlow>(`/api/projects/${encodeURIComponent(projectId)}/flows/${encodeURIComponent(id)}`),
  createFlow: (projectId: string, flow: UserFlowInput) =>
    request<UserFlow>(`/api/projects/${encodeURIComponent(projectId)}/flows`, { method: 'POST', body: json(flow) }),
  updateFlow: (projectId: string, id: string, flow: UserFlowInput) =>
    request<UserFlow>(`/api/projects/${encodeURIComponent(projectId)}/flows/${encodeURIComponent(id)}`, { method: 'PUT', body: json(flow) }),
  deleteFlow: (projectId: string, id: string) =>
    request<void>(`/api/projects/${encodeURIComponent(projectId)}/flows/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  /** Runs the flow as a scan of its own and answers the queued scan. */
  runFlow: (projectId: string, id: string) =>
    request<ScanSummary>(`/api/projects/${encodeURIComponent(projectId)}/flows/${encodeURIComponent(id)}/run`, { method: 'POST' }),
  flowStepScreenshotUrl: (scanId: string, position: number) =>
    `/api/scans/${encodeURIComponent(scanId)}/flow-steps/${position}/screenshot`,
  getProjectAuthentication: (id: string) =>
    request<SiteAuthentication>(`/api/projects/${encodeURIComponent(id)}/authentication`),
  updateProjectAuthentication: (id: string, authentication: SiteAuthenticationInput) =>
    request<SiteAuthentication>(`/api/projects/${encodeURIComponent(id)}/authentication`, {
      method: 'PUT',
      body: json(authentication),
    }),
  deleteProjectAuthentication: (id: string) =>
    request<void>(`/api/projects/${encodeURIComponent(id)}/authentication`, { method: 'DELETE' }),
  getProjectAlerts: (id: string) => request<ProjectAlerts>(`/api/projects/${encodeURIComponent(id)}/alerts`),
  updateProjectAlerts: (id: string, alerts: ProjectAlertsInput) =>
    request<ProjectAlerts>(`/api/projects/${encodeURIComponent(id)}/alerts`, { method: 'PUT', body: json(alerts) }),
  listWebhooks: (projectId: string) => request<Webhook[]>(`/api/projects/${encodeURIComponent(projectId)}/webhooks`),
  createWebhook: (projectId: string, webhook: WebhookInput) =>
    request<Webhook>(`/api/projects/${encodeURIComponent(projectId)}/webhooks`, { method: 'POST', body: json(webhook) }),
  updateWebhook: (projectId: string, id: string, webhook: WebhookInput) =>
    request<Webhook>(`/api/projects/${encodeURIComponent(projectId)}/webhooks/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: json(webhook),
    }),
  deleteWebhook: (projectId: string, id: string) =>
    request<void>(`/api/projects/${encodeURIComponent(projectId)}/webhooks/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  testWebhook: (projectId: string, id: string) =>
    request<WebhookDelivery>(`/api/projects/${encodeURIComponent(projectId)}/webhooks/${encodeURIComponent(id)}/test`, {
      method: 'POST',
    }),
  listWebhookDeliveries: (projectId: string, id: string) =>
    request<WebhookDelivery[]>(
      `/api/projects/${encodeURIComponent(projectId)}/webhooks/${encodeURIComponent(id)}/deliveries`,
    ),
  getIssueTracker: async (projectId: string) =>
    (await request<IssueTracker | undefined>(`/api/projects/${encodeURIComponent(projectId)}/issue-tracker`)) ?? null,
  saveIssueTracker: (projectId: string, tracker: IssueTrackerInput) =>
    request<IssueTracker>(`/api/projects/${encodeURIComponent(projectId)}/issue-tracker`, { method: 'PUT', body: json(tracker) }),
  getIssueTrackerSummary: async (projectId: string) =>
    (await request<IssueTrackerSummary | undefined>(`/api/projects/${encodeURIComponent(projectId)}/issue-tracker/summary`)) ?? null,
  deleteIssueTracker: (projectId: string) =>
    request<void>(`/api/projects/${encodeURIComponent(projectId)}/issue-tracker`, { method: 'DELETE' }),
  testIssueTracker: (projectId: string, tracker: IssueTrackerInput) =>
    request<IssueTrackerTest>(`/api/projects/${encodeURIComponent(projectId)}/issue-tracker/test`, { method: 'POST', body: json(tracker) }),
  getIssueTrackerStatus: (issueId: number) => request<IssueTrackerStatus>(`/api/issues/${issueId}/tracker`),
  openInIssueTracker: (issueId: number, includeScreenshot: boolean) =>
    request<IssueTrackerLink>(`/api/issues/${issueId}/tracker`, { method: 'POST', body: json({ includeScreenshot }) }),
  openManyInIssueTracker: (projectId: string, ids: number[], includeScreenshot: boolean) =>
    request<IssueTrackerBulkResult>(`/api/projects/${encodeURIComponent(projectId)}/issue-tracker/issues`, {
      method: 'POST',
      body: json({ ids, includeScreenshot }),
    }),
  retryIssueTrackerLink: (issueId: number) => request<IssueTrackerLink>(`/api/issues/${issueId}/tracker/retry`, { method: 'POST' }),
  refreshIssueTrackerLink: (issueId: number) => request<IssueTrackerLink>(`/api/issues/${issueId}/tracker/refresh`, { method: 'POST' }),
  getAuditTable: (projectId: string, id: string, language: string) =>
    request<AuditTable>(`${auditPath(projectId, id)}/table?` + queryString({ lang: language })),
  /** Download address of the audit's results by criterion; the browser sends the session cookie with it. */
  auditTableExportUrl: (projectId: string, id: string, format: 'csv' | 'json', language: string) =>
    `${auditPath(projectId, id)}/table/export?` + queryString({ format, lang: language }),
  listAuditReports: (projectId: string, id: string, statementId?: string, conformanceReportId?: string) =>
    request<AuditReportList>(
      `${auditPath(projectId, id)}/reports` +
        (statementId ? `?${queryString({ statementId })}` : conformanceReportId ? `?${queryString({ conformanceReportId })}` : ''),
    ),
  /** Queues an audit report; a report in that language already being prepared is answered instead. */
  createAuditReport: (
    projectId: string,
    id: string,
    language: ProjectLanguage,
    kind: AuditReportKind = 'results',
    statementId?: string,
    nameTesters = false,
  ) =>
    request<AuditReport>(`${auditPath(projectId, id)}/reports`, {
      method: 'POST',
      body: json(
        statementId && kind === 'conformance'
          ? { lang: language, kind, conformanceReportId: statementId }
          : statementId
            ? { lang: language, kind, statementId }
            : nameTesters
              ? { lang: language, kind, nameTesters }
              : { lang: language, kind },
      ),
    }),
  listUserTests: (projectId: string, id: string) => request<UserTestList>(`${auditPath(projectId, id)}/user-tests`),
  createUserTest: (projectId: string, id: string, session: TestSessionInput) =>
    request<TestSession>(`${auditPath(projectId, id)}/user-tests`, { method: 'POST', body: json(session) }),
  getUserTest: (projectId: string, id: string, sessionId: number) =>
    request<TestSession>(`${auditPath(projectId, id)}/user-tests/${sessionId}`),
  updateUserTest: (projectId: string, id: string, sessionId: number, session: TestSessionInput) =>
    request<TestSession>(`${auditPath(projectId, id)}/user-tests/${sessionId}`, { method: 'PUT', body: json(session) }),
  /** Deletes the session with its tasks, files and personal data; issues recorded from it stay. */
  deleteUserTest: (projectId: string, id: string, sessionId: number) =>
    request<void>(`${auditPath(projectId, id)}/user-tests/${sessionId}`, { method: 'DELETE' }),
  listAudioVersions: (projectId: string) => request<AudioVersionList>(audioVersionsPath(projectId)),
  /** Makes an audio version from a PDF with a text layer, or an HTML, Markdown or text file. */
  uploadAudioVersion: (projectId: string, file: File, language: string, title: string) => {
    const form = new FormData()
    form.set('file', file)
    if (language) form.set('language', language)
    if (title) form.set('title', title)
    return request<AudioVersion>(audioVersionsPath(projectId), { method: 'POST', body: form })
  },
  createAudioVersionFromText: (projectId: string, text: string, format: AudioTextFormat, language: string, title: string) =>
    request<AudioVersion>(`${audioVersionsPath(projectId)}/text`, {
      method: 'POST',
      body: json({ text, format, language: language || null, title: title || null }),
    }),
  getAudioVersion: (projectId: string, versionId: string) =>
    request<AudioVersion>(`${audioVersionsPath(projectId)}/${encodeURIComponent(versionId)}`),
  updateAudioVersion: (projectId: string, versionId: string, input: AudioVersionInput) =>
    request<AudioVersion>(`${audioVersionsPath(projectId)}/${encodeURIComponent(versionId)}`, { method: 'PUT', body: json(input) }),
  deleteAudioVersion: (projectId: string, versionId: string) =>
    request<void>(`${audioVersionsPath(projectId)}/${encodeURIComponent(versionId)}`, { method: 'DELETE' }),
  /** Has the server's speech engine make the audio; the version's text is sent to it. */
  makeAudioVersionAudio: (projectId: string, versionId: string) =>
    request<AudioVersion>(`${audioVersionsPath(projectId)}/${encodeURIComponent(versionId)}/audio`, { method: 'POST' }),
  deleteAudioVersionAudio: (projectId: string, versionId: string) =>
    request<AudioVersion>(`${audioVersionsPath(projectId)}/${encodeURIComponent(versionId)}/audio`, { method: 'DELETE' }),
  listContentPages: (projectId: string) => request<ContentPageList>(contentPagesPath(projectId)),
  createContentPage: (projectId: string, input: ContentPageInput) =>
    request<ContentPage>(contentPagesPath(projectId), { method: 'POST', body: json(input) }),
  getContentPage: (projectId: string, pageId: string) =>
    request<ContentPage>(`${contentPagesPath(projectId)}/${encodeURIComponent(pageId)}`),
  updateContentPage: (projectId: string, pageId: string, input: ContentPageInput) =>
    request<ContentPage>(`${contentPagesPath(projectId)}/${encodeURIComponent(pageId)}`, { method: 'PUT', body: json(input) }),
  deleteContentPage: (projectId: string, pageId: string) =>
    request<void>(`${contentPagesPath(projectId)}/${encodeURIComponent(pageId)}`, { method: 'DELETE' }),
  /** The page's QR code as SVG; a 400 names the options the server refused. */
  getContentPageQr: async (projectId: string, pageId: string, options: QrOptions): Promise<Blob> => {
    const response = await send(contentPageQrPath(projectId, pageId, options), {}, 'image/svg+xml')
    if (!response.ok) throw failure(response, await readBody(response))
    return response.blob()
  },
  getSignLanguage: (projectId: string) => request<SignLanguageLibrary>(`/api/projects/${projectId}/sign-language`),
  uploadSignLanguageVideo: (projectId: string, input: SignLanguageVideoInput, file: File) => {
    const form = new FormData()
    form.set('title', input.title)
    form.set('language', input.language)
    form.set('interpreter', input.interpreter)
    form.set('transcript', input.transcript)
    form.set('file', file)
    return request<SignLanguageVideo>(`/api/projects/${projectId}/sign-language`, { method: 'POST', body: form })
  },
  updateSignLanguageVideo: (projectId: string, videoId: string, input: SignLanguageVideoInput) =>
    request<SignLanguageVideo>(`/api/projects/${projectId}/sign-language/${videoId}`, { method: 'PUT', body: json(input) }),
  deleteSignLanguageVideo: (projectId: string, videoId: string) =>
    request<void>(`/api/projects/${projectId}/sign-language/${videoId}`, { method: 'DELETE' }),
  addSignLanguageBinding: (projectId: string, videoId: string, input: SignLanguageBindingInput) =>
    request<SignLanguageVideo>(`/api/projects/${projectId}/sign-language/${videoId}/bindings`, { method: 'POST', body: json(input) }),
  deleteSignLanguageBinding: (projectId: string, videoId: string, bindingId: number) =>
    request<SignLanguageVideo>(`/api/projects/${projectId}/sign-language/${videoId}/bindings/${bindingId}`, { method: 'DELETE' }),
  addUserTestFile: (projectId: string, id: string, sessionId: number, file: File) => {
    const form = new FormData()
    form.set('file', file)
    return request<TestSession>(`${auditPath(projectId, id)}/user-tests/${sessionId}/files`, { method: 'POST', body: form })
  },
  /** The address of an evidence file; it is served only to a signed-in user. */
  userTestFileUrl: (projectId: string, id: string, sessionId: number, fileId: number) =>
    `${auditPath(projectId, id)}/user-tests/${sessionId}/files/${fileId}`,
  deleteUserTestFile: (projectId: string, id: string, sessionId: number, fileId: number) =>
    request<TestSession>(`${auditPath(projectId, id)}/user-tests/${sessionId}/files/${fileId}`, { method: 'DELETE' }),
  createUserTestIssue: (projectId: string, id: string, sessionId: number, issue: TestIssueInput) =>
    request<TestSession>(`${auditPath(projectId, id)}/user-tests/${sessionId}/issues`, { method: 'POST', body: json(issue) }),
  listStatements: (projectId: string, id: string) => request<StatementSummary[]>(`${auditPath(projectId, id)}/statements`),
  createStatement: (projectId: string, id: string, input: { template: StatementTemplate; language: ProjectLanguage; basis: GermanBasis | null }) =>
    request<Statement>(`${auditPath(projectId, id)}/statements`, { method: 'POST', body: json(input) }),
  getStatement: (projectId: string, id: string, statementId: string) =>
    request<Statement>(`${auditPath(projectId, id)}/statements/${encodeURIComponent(statementId)}`),
  /** Replaces what the statement says. Declaring full compliance may need `confirmFullCompliance` (409 `confirmationRequired`). */
  updateStatement: (projectId: string, id: string, statementId: string, content: StatementContent, confirmFullCompliance = false) =>
    request<Statement>(`${auditPath(projectId, id)}/statements/${encodeURIComponent(statementId)}`, {
      method: 'PUT',
      body: json({ content, confirmFullCompliance }),
    }),
  deleteStatement: (projectId: string, id: string, statementId: string) =>
    request<void>(`${auditPath(projectId, id)}/statements/${encodeURIComponent(statementId)}`, { method: 'DELETE' }),
  listConformanceReports: (projectId: string, id: string) =>
    request<ConformanceReportSummary[]>(`${auditPath(projectId, id)}/conformance-reports`),
  createConformanceReport: (projectId: string, id: string, input: { edition: ConformanceEdition; language: ProjectLanguage }) =>
    request<ConformanceReport>(`${auditPath(projectId, id)}/conformance-reports`, { method: 'POST', body: json(input) }),
  getConformanceReport: (projectId: string, id: string, reportId: string) =>
    request<ConformanceReport>(`${auditPath(projectId, id)}/conformance-reports/${encodeURIComponent(reportId)}`),
  updateConformanceReport: (projectId: string, id: string, reportId: string, content: ConformanceContent) =>
    request<ConformanceReport>(`${auditPath(projectId, id)}/conformance-reports/${encodeURIComponent(reportId)}`, {
      method: 'PUT',
      body: json({ content }),
    }),
  deleteConformanceReport: (projectId: string, id: string, reportId: string) =>
    request<void>(`${auditPath(projectId, id)}/conformance-reports/${encodeURIComponent(reportId)}`, { method: 'DELETE' }),
  /** Download address of the OpenACR file or the editable document; the browser sends the session cookie with it. */
  conformanceReportFileUrl: (projectId: string, id: string, reportId: string, format: 'openacr' | 'document') =>
    `${auditPath(projectId, id)}/conformance-reports/${encodeURIComponent(reportId)}/${format}`,
  getReview: (projectId: string, id: string) => request<TurkeyReview>(`${auditPath(projectId, id)}/review`),
  /** Answers a question of the Turkish checklist; an empty answer, note and evidence clears it. */
  answerReviewQuestion: (
    projectId: string,
    id: string,
    question: number,
    answer: { answer: ChecklistAnswer | null; note: string; evidence: string },
  ) => request<TurkeyReview>(`${auditPath(projectId, id)}/review/questions/${question}`, { method: 'PUT', body: json(answer) }),
  saveReviewCommission: (projectId: string, id: string, members: Omit<ReviewMember, 'id'>[]) =>
    request<TurkeyReview>(`${auditPath(projectId, id)}/review/commission`, { method: 'PUT', body: json({ members }) }),
  addReviewTest: (projectId: string, id: string, test: ReviewTestInput) =>
    request<TurkeyReview>(`${auditPath(projectId, id)}/review/tests`, { method: 'POST', body: json(test) }),
  deleteReviewTest: (projectId: string, id: string, testId: number) =>
    request<TurkeyReview>(`${auditPath(projectId, id)}/review/tests/${testId}`, { method: 'DELETE' }),
  auditReportFileUrl: (reportId: string, format: 'html' | 'pdf') => `/api/audit-reports/${encodeURIComponent(reportId)}/${format}`,
  deleteAuditReport: (reportId: string) =>
    request<void>(`/api/audit-reports/${encodeURIComponent(reportId)}`, { method: 'DELETE' }),
  getGuidedOverview: (projectId: string, id: string) => request<GuidedOverview>(`${auditPath(projectId, id)}/guided/`),
  getGuidedTest: (projectId: string, id: string, test: string, pageUrl: string, language: string) =>
    request<GuidedTestState>(
      `${auditPath(projectId, id)}/guided/${encodeURIComponent(test)}?` + queryString({ page: pageUrl || undefined, lang: language }),
    ),
  answerGuidedTest: (projectId: string, id: string, test: string, answer: GuidedAnswerInput, language: string) =>
    request<GuidedTestState>(`${auditPath(projectId, id)}/guided/${encodeURIComponent(test)}/answers?` + queryString({ lang: language }), {
      method: 'PUT',
      body: json(answer),
    }),
  applyGuidedTest: (projectId: string, id: string, test: string, pageUrl: string, language: string) =>
    request<{ applied: { criterion: string; outcome: AuditOutcome }[]; test: GuidedTestState }>(
      `${auditPath(projectId, id)}/guided/${encodeURIComponent(test)}/apply?` + queryString({ lang: language }),
      { method: 'POST', body: json({ pageUrl }) },
    ),
  getChecklist: (projectId: string, id: string, language: string) =>
    request<AuditChecklist>(`${auditPath(projectId, id)}/checklist?` + queryString({ lang: language })),
  getAuditCriterion: (projectId: string, id: string, criterion: string, language: string) =>
    request<CriterionResult>(`${auditPath(projectId, id)}/criteria/${encodeURIComponent(criterion)}?` + queryString({ lang: language })),
  setAuditResult: (
    projectId: string,
    id: string,
    criterion: string,
    result: { pageUrl: string | null; outcome: AuditOutcome; note: string; version?: number },
    language: string,
  ) =>
    request<CriterionResult>(`${auditPath(projectId, id)}/criteria/${encodeURIComponent(criterion)}/result?` + queryString({ lang: language }), {
      method: 'PUT',
      body: json(result),
    }),
  addEvidence: (projectId: string, id: string, criterion: string, evidence: EvidenceInput, language: string) => {
    const form = new FormData()
    form.set('kind', evidence.kind)
    if (evidence.value) form.set('value', evidence.value)
    if (evidence.file) form.set('file', evidence.file)
    if (evidence.pageUrl) form.set('pageUrl', evidence.pageUrl)
    if (evidence.step) form.set('step', evidence.step)
    if (evidence.note) form.set('note', evidence.note)
    return request<CriterionResult>(
      `${auditPath(projectId, id)}/criteria/${encodeURIComponent(criterion)}/evidence?` + queryString({ lang: language }),
      { method: 'POST', body: form },
    )
  },
  /** The address of an uploaded screenshot; it is served only to a signed-in user. */
  evidenceFileUrl: (projectId: string, id: string, evidenceId: number) => `${auditPath(projectId, id)}/evidence/${evidenceId}/file`,
  deleteEvidence: (projectId: string, id: string, evidenceId: number) =>
    request<void>(`${auditPath(projectId, id)}/evidence/${evidenceId}`, { method: 'DELETE' }),
  createManualIssue: (projectId: string, id: string, criterion: string, issue: ManualIssueInput) =>
    request<ManualIssue>(`${auditPath(projectId, id)}/criteria/${encodeURIComponent(criterion)}/issues`, {
      method: 'POST',
      body: json(issue),
    }),
  getWorkspace: (projectId: string, id: string, language: string) =>
    request<Workspace>(`${auditPath(projectId, id)}/workspace?` + queryString({ lang: language })),
  getWorkspaceCriterion: (projectId: string, id: string, criterion: string, pageUrl: string | null, language: string) =>
    request<WorkspaceCriterion>(
      `${auditPath(projectId, id)}/workspace/criteria/${encodeURIComponent(criterion)}?` + queryString({ page: pageUrl || undefined, lang: language }),
    ),
  setStepResult: (
    projectId: string,
    id: string,
    criterion: string,
    step: string,
    result: { pageUrl: string | null; outcome: AuditOutcome; note: string; version: number },
  ) =>
    request<StepResultValue>(`${auditPath(projectId, id)}/criteria/${encodeURIComponent(criterion)}/steps/${encodeURIComponent(step)}`, {
      method: 'PUT',
      body: json(result),
    }),
  listFindings: (projectId: string, id: string) => request<AuditFinding[]>(`${auditPath(projectId, id)}/findings`),
  createFinding: (projectId: string, id: string, criterion: string, finding: FindingInput) =>
    request<AuditFinding>(`${auditPath(projectId, id)}/criteria/${encodeURIComponent(criterion)}/findings`, { method: 'POST', body: json(finding) }),
  updateFinding: (projectId: string, id: string, findingId: number, finding: FindingInput) =>
    request<AuditFinding>(`${auditPath(projectId, id)}/findings/${findingId}`, { method: 'PUT', body: json(finding) }),
  retestFinding: (projectId: string, id: string, findingId: number, retest: FindingRetest, version: number) =>
    request<AuditFinding>(`${auditPath(projectId, id)}/findings/${findingId}/retest`, { method: 'PUT', body: json({ retest, version }) }),
  deleteFinding: (projectId: string, id: string, findingId: number) =>
    request<void>(`${auditPath(projectId, id)}/findings/${findingId}`, { method: 'DELETE' }),
  assignInAudit: (projectId: string, id: string, assignment: { criterion?: string; pageUrl?: string; userId: string | null }) =>
    request<{ criterion: string | null; pageUrl: string | null; assignee: WorkspacePerson | null }>(`${auditPath(projectId, id)}/assignments`, {
      method: 'PUT',
      body: json(assignment),
    }),
  reviewCriterion: (projectId: string, id: string, criterion: string) =>
    request<WorkspaceReview>(`${auditPath(projectId, id)}/criteria/${encodeURIComponent(criterion)}/review`, { method: 'POST' }),
  withdrawReview: (projectId: string, id: string, criterion: string) =>
    request<WorkspaceReview>(`${auditPath(projectId, id)}/criteria/${encodeURIComponent(criterion)}/review`, { method: 'DELETE' }),
  startRetest: (projectId: string, id: string) => request<Audit>(`${auditPath(projectId, id)}/retest`, { method: 'POST', body: json({}) }),
  listAuditTemplates: () => request<AuditTemplate[]>('/api/audit-templates'),
  createAuditTemplate: (template: AuditTemplateInput) =>
    request<AuditTemplate>('/api/audit-templates', { method: 'POST', body: json(template) }),
  deleteAuditTemplate: (templateId: string) =>
    request<void>(`/api/audit-templates/${encodeURIComponent(templateId)}`, { method: 'DELETE' }),
  lockAudit: (projectId: string, id: string) => request<Audit>(`${auditPath(projectId, id)}/lock`, { method: 'POST' }),
  listAudits: (projectId: string) => request<AuditSummary[]>(`/api/projects/${encodeURIComponent(projectId)}/audits`),
  createAudit: (projectId: string, audit: AuditInput) =>
    request<Audit>(`/api/projects/${encodeURIComponent(projectId)}/audits`, { method: 'POST', body: json(audit) }),
  getAudit: (projectId: string, id: string) =>
    request<Audit>(`/api/projects/${encodeURIComponent(projectId)}/audits/${encodeURIComponent(id)}`),
  updateAudit: (projectId: string, id: string, audit: AuditInput) =>
    request<Audit>(`/api/projects/${encodeURIComponent(projectId)}/audits/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: json(audit),
    }),
  deleteAudit: (projectId: string, id: string) =>
    request<void>(`/api/projects/${encodeURIComponent(projectId)}/audits/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  suggestSample: (projectId: string, id: string, options: { scanId?: string | null; seed?: number | null; randomCount: number }) =>
    request<SampleSuggestion>(
      `/api/projects/${encodeURIComponent(projectId)}/audits/${encodeURIComponent(id)}/sample/suggestion`,
      { method: 'POST', body: json(options) },
    ),
  saveSample: (projectId: string, id: string, sample: SampleInput) =>
    request<Audit>(`/api/projects/${encodeURIComponent(projectId)}/audits/${encodeURIComponent(id)}/sample`, {
      method: 'PUT',
      body: json(sample),
    }),
  freezeSample: (projectId: string, id: string) =>
    request<Audit>(`/api/projects/${encodeURIComponent(projectId)}/audits/${encodeURIComponent(id)}/sample/freeze`, {
      method: 'POST',
    }),
  getToolbarScript: () => request<ToolbarScriptInfo>('/api/toolbar'),
  deleteProject: (id: string) => request<void>(`/api/projects/${encodeURIComponent(id)}`, { method: 'DELETE' }),
  /** The project's finished scans between `from` and `to` (ISO 8601, both optional), oldest first. */
  getProjectTrend: (id: string, from?: string, to?: string) => {
    const query = new URLSearchParams()
    if (from) query.set('from', from)
    if (to) query.set('to', to)
    const search = query.size > 0 ? `?${query}` : ''
    return request<ProjectTrend>(`/api/projects/${encodeURIComponent(id)}/trend${search}`)
  },
  listProjectScans: (id: string) => request<ScanSummary[]>(`/api/projects/${encodeURIComponent(id)}/scans`),
  /** Scans the whole site from the home address, or only `url` when given (it must be on the same host). */
  startScan: (projectId: string, url?: string) =>
    request<ScanSummary>(`/api/projects/${encodeURIComponent(projectId)}/scans`, {
      method: 'POST',
      body: json(url ? { url } : {}),
    }),
}
