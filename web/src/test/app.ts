import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { vi } from 'vitest'
import { createMemoryHistory, type Router } from 'vue-router'
import type {
  Audit,
  PageInventory,
  AuditChecklist,
  AuditEvidence,
  AuditOutcome,
  ChecklistItem,
  CriterionResult,
  ManualIssue,
  SampleSuggestion,
  MailSettings,
  ProjectAlerts,
  Webhook,
  WebhookDelivery,
  ApiToken,
  Appearance,
  OpenApiDescription,
  AccountUser,
  SecurityEvent,
  UserRole,
  UserSummary,
  AiProvider,
  AiSettings,
  AiTaskName,
  AiUsage,
  CriterionListItem,
  FixSuggestion,
  IssueComment,
  IssueDetail,
  IssueGroup,
  IssuePriority,
  IssueUser,
  NotificationSettings,
  DigestSchedule,
  IssueReviewFilter,
  IssueStatus,
  ProjectDetail,
  ProjectInput,
  ProjectTrend,
  TrendPoint,
  ScanDetail,
  ScanDocumentList,
  ScanLinkList,
  ScanMediaList,
  ScanIssue,
  ScanPage,
  ScanReport,
  ScanRuleGroup,
  ScanRuleGroupList,
  ScanSummary,
  Viewport,
  DisplayMode,
  ScanComparison,
  AuditReport,
  AuditTable,
  ReviewMember,
  GermanBasis,
  ProjectLanguage,
  Statement,
  StatementContent,
  StatementSummary,
  StatementTemplate,
  Storage,
} from '@/api'
import type { FlowStep, FlowRun, FlowKind, KeyboardStop, ScanPageKeyboard } from '@/api'
import type { AuditFinding, AuditTemplate, StepResultValue, Workspace, WorkspaceCriterion } from '@/api'
import { stepCatalog } from '@/lib/workspace'
import type { LdapSettings, SamlSettings, SingleSignOnSettings } from '@/api'
import type { AiReviewFinding, AiReviewOverview, AiReviewSettings, AltTextList, AltTextReview, ScanAiSummary } from '@/api'
import type { AssistantConversation, AssistantConversationDetail, AssistantMessage, AssistantSettings } from '@/api'
import type { ContrastColorList, SignLanguageLibrary, SignLanguageVideo } from '@/api'
import type { AudioVersion, SpeechEngineInfo } from '@/api'
import type { ContentPage } from '@/api'
import type { AuditLogEntry, AuditLogSettings } from '@/api'
import type { ReportLogo, ReportShare, ReportSharing } from '@/api'
import type { IssueTracker, IssueTrackerLink } from '@/api'
import type { Team, TeamOverview, TeamRole } from '@/api'
import type { TestCoverage, TestSession } from '@/api'
import type { ConformanceChapter, ConformanceContent, ConformanceEdition, ConformanceReport, ConformanceReportSummary } from '@/api'
import type { RgaaRates, RgaaStatus } from '@/api'
import { findRgaa, rgaa as rgaaData } from '@/lib/rgaa'
import App from '@/App.vue'
import { i18n, setLocale } from '@/i18n'
import { buildRouter } from '@/router'
import { applyGuided, guidedOverview, guidedState, type StoredGuidedAnswer } from './guided'
import { emptyReview, fakeQuestions, fakeReview, type StoredReview } from './review'
import { findGuidedTest } from '@/lib/guided'
import { loadSession } from '@/session'

export interface FakeApi {
  /** What changed in each issue's scan, for the issue list's change filter. */
  issueChanges?: Record<number, 'new' | 'reopened' | 'recurring'>
  setupRequired: boolean
  user: AccountUser | null
  password: string
  /** Every user of the installation, for the users page. */
  users?: UserSummary[]
  /** The installation's teams, for the teams page and the project form. */
  teams?: Team[]
  teamOverview?: TeamOverview
  /** Open invitations by their secret. */
  invitations?: Record<string, { email: string; role: UserRole }>
  securityEvents?: SecurityEvent[]
  /** The audit log's entries, newest first; the fake filters them by actor and kind and pages them by 2. */
  auditLog?: AuditLogEntry[]
  auditLogSettings?: AuditLogSettings
  /** The invitation is sent by e-mail instead of returning a link. */
  mailConfigured?: boolean
  projects: ProjectDetail[]
  scans: ScanSummary[]
  /** Every scan with all its pages and findings; the fake answers them a page at a time. */
  details: Record<string, ScanFixture>
  /** The issues of every project and scan list. */
  issues: IssueGroup[]
  issueDetails: Record<number, IssueDetail>
  ai: AiSettings
  aiUsage: AiUsage
  /** Keys the fake stored, by provider; never sent back. */
  aiKeys: Record<string, string>
  /** The answer to an explanation request: the lines of a streamed answer, or a status code with a body. */
  explanation: { lines: unknown[] } | { status: number; body?: unknown }
  /** The answer to a fix request, in the same shapes. */
  fix: { lines: unknown[] } | { status: number; body?: unknown }
  /** The answer to an assistant question, in the same shapes. */
  assistant?: { lines: unknown[] } | { status: number; body?: unknown }
  /** The signed-in user's assistant conversations, with their messages. */
  assistantConversations?: AssistantConversationDetail[]
  assistantSettings?: AssistantSettings
  /** The reports of each scan, newest first. */
  reports: Record<string, ScanReport[]>
  /** The user's API tokens, newest first. */
  apiTokens: ApiToken[]
  /** Answer the success criteria list with a server error. */
  failCriteria?: boolean
  /** The installation's theme colour. */
  appearance: Appearance
  /** The organisation's name and the installation's report logo. */
  reportBranding?: { organisationName: string | null; logo: ReportLogo | null }
  /** Each project's own report logo. */
  projectLogos?: Record<string, ReportLogo>
  /** Whether reports may be shared by link; on by default. */
  reportSharing?: ReportSharing
  /** Links to reports, revoked ones included (with `revoked`). */
  reportShares?: (ReportShare & { revoked?: boolean })[]
  /** Storage use, retention rules and removals; built from the projects unless set. */
  storage?: Storage
  /** Scans a completed audit's sample was drawn from; deleting them is refused. */
  auditLockedScans?: string[]
  /** Answer the storage page with a server error. */
  failStorage?: boolean
  /** The installation's public address the toolbar endpoint reports. */
  publicUrl?: string | null
  /** The trend of each project by id; a project without one has no finished scans. */
  trends: Record<string, ProjectTrend>
  /** Answer the trend with a server error. */
  failTrend?: boolean
  /** The identity provider; not configured unless set. Its client secret is kept apart and never sent back. */
  sso?: SingleSignOnSettings
  ssoSecret?: string
  /** The single sign-on owner has signed in through the provider, so password sign-in may be turned off. */
  ssoLinked?: boolean
  /** The SAML identity provider; not configured unless set. */
  saml?: SamlSettings
  /** The owner has signed in through the SAML identity provider. */
  samlLinked?: boolean
  /** The LDAP directory; not configured unless set. */
  ldap?: LdapSettings
  /** The owner has signed in with a directory account. */
  ldapLinked?: boolean
  /** Directory accounts the fake knows: user name → password. */
  ldapUsers?: Record<string, string>
  /** The mail server; not configured unless set. */
  mail: MailSettings
  /** The mail password the fake stored; never sent back. */
  mailPassword?: string
  /** Each project's alert rules by id; a project without them gets the unsaved defaults. */
  alerts: Record<string, Omit<ProjectAlerts, 'mailConfigured'>>
  /** Each project's webhooks by id. */
  webhooks: Record<string, Webhook[]>
  /** Each project's issue tracker connection by id; its token is kept apart and never sent back. */
  issueTrackers: Record<string, IssueTracker>
  /** The tokens the fake stored, by project id. */
  issueTrackerTokens: Record<string, string>
  /** Each issue's link to the tracker, by issue id. */
  trackerLinks: Record<number, IssueTrackerLink>
  /** How a tracker test ends; it passes unless set. */
  trackerTest?: { succeeded: boolean; name: string | null; error: string | null }
  /** Each project's sign-in details by id, with their values, which the fake never sends back. */
  siteAuth: Record<string, StoredSiteAuth>
  /** Each project's user flows by project id, with their secret values, which the fake never sends back. */
  flows: Record<string, StoredFlow[]>
  /** How a tried flow's run ends; without one, it passes every step. */
  flowRun?: (flow: StoredFlow) => FlowRun
  /** The secrets the fake stored, by webhook; never sent back. */
  webhookSecrets: Record<string, string>
  /** Each webhook's deliveries, newest first. */
  deliveries: Record<string, WebhookDelivery[]>
  /** How a test event ends: received, or failed with this reason. */
  webhookTest?: { ok: true } | { ok: false; error: string }
  /** Each project's audits by project id, newest first. */
  audits: Record<string, Audit[]>
  /** The answer to a sample suggestion; without one, the project has no scan to suggest from. */
  suggestion?: SampleSuggestion
  /** Each audit's results by audit id. */
  auditResults: Record<string, StoredResult[]>
  /** Each audit's evidence by audit id. */
  auditEvidence: Record<string, AuditEvidence[]>
  auditReports: Record<string, AuditReport[]>
  /** Issues recorded by hand, by audit id. */
  manualIssues: Record<string, ManualIssue[]>
  /** The Turkish checklist reviews, by audit id. */
  reviews: Record<string, StoredReview>
  /** The workspace's test step results, findings, assignments and confirmations, by audit id. */
  stepResults?: Record<string, (StepResultValue & { criterion: string; pageUrl: string | null; step: string })[]>
  findings?: Record<string, AuditFinding[]>
  assignments?: Record<string, { criterion: string | null; pageUrl: string | null; userId: string; email: string }[]>
  confirmations?: Record<string, { criterion: string; reviewedBy: string; reviewedAt: string }[]>
  auditTemplates?: AuditTemplate[]
  /** Assistive technology and user test sessions, by audit id. */
  userTests: Record<string, TestSession[]>
  /** Accessibility statements, by audit id. */
  statements: Record<string, Statement[]>
  /** Accessibility conformance reports, by audit id. */
  conformanceReports?: Record<string, ConformanceReport[]>
  /** Guided test answers, by audit id. */
  guidedAnswers: Record<string, StoredGuidedAnswer[]>
  /** What the latest scan read of each page, by address; a page without one has no scanned contents. */
  inventories: Record<string, PageInventory>
  /** Keyboard walks by `<scan id>/<page id>`; a page without one has none. */
  keyboards: Record<string, ScanPageKeyboard>
  /** Alternative-text suggestions by scan id. */
  altText?: Record<string, AltTextList>
  /** AI reviews by scan id. */
  aiReview?: Record<string, AiReviewOverview>
  /** Which kinds of AI review the installation offers. */
  aiReviewSettings?: AiReviewSettings
  /** Documents linked from a scan's pages, by scan id. */
  documents?: Record<string, ScanDocumentList>
  /** Links of a scan's pages with the broken-link check's result, by scan id. */
  links?: Record<string, ScanLinkList>
  /** Media found on a scan's pages, by scan id. */
  media?: Record<string, ScanMediaList>
  /** Audio versions by project id; a project without an entry has none. */
  audioVersions?: Record<string, AudioVersion[]>
  /** The server's speech engine; none unless set. */
  audioSpeech?: SpeechEngineInfo
  /** Sign-language videos by project id; a project without an entry has none. */
  signLanguage?: Record<string, SignLanguageLibrary>
  /** Content pages by project id; a project without an entry has none. */
  contentPages?: Record<string, ContentPage[]>
  /** The colours of the contrast failures in a project's latest scan, by project id; a project without one has no finished scan. */
  contrastColors?: Record<string, ContrastColorList>
  /** Stored AI summaries by scan; a summary request answers `summaryAnswer` (text, or an error code). */
  summaries?: Record<string, ScanAiSummary[]>
  summaryAnswer?: string | { status: number; code: string }
  calls: { method: string; path: string; body?: unknown }[]
  /** The comments of each issue, oldest first. */
  comments?: Record<number, IssueComment[]>
  /** The people issues can be assigned to; by default the signed-in user and a member. */
  assignees?: IssueUser[]
  notificationSettings?: Partial<NotificationSettings>
  /** When the weekly digest is sent. */
  digestSchedule: DigestSchedule
  /** How many times the weekly digest was turned off by a link. */
  unsubscribed?: number
}

/** A member issues can be assigned to, next to the signed-in user. */
export const teammate: IssueUser = { id: '0193b0e0-0000-7000-8000-0000000000a2', email: 'dev@example.com' }

export const user: AccountUser = {
  id: '0193b0e0-0000-7000-8000-000000000001',
  email: 'admin@example.com',
  role: 'owner',
  hasPassword: true,
}

export const project: ProjectDetail = {
  id: '0193b0e0-0000-7000-8000-0000000000c1',
  name: 'Example site',
  baseUrl: 'https://example.com/',
  defaultLanguage: 'en',
  settings: {
    maxPages: 100,
    useSitemap: true,
    followLinks: true,
    maxDepth: 10,
    respectRobotsTxt: true,
    requestDelayMs: 500,
    includePatterns: [],
    excludePatterns: ['/admin/*'],
    viewports: ['desktop'],
    wcagVersion: '2.2',
    wcagLevel: 'AA',
    concurrency: 2,
    fullPageScreenshots: false,
    keyboardChecks: true,
    layoutChecks: true,
    checkLinks: true,
    checkExternalLinks: true,
  },
  toolbar: {
    position: 'right',
    color: '#1d4ed8',
    language: 'en',
    features: ['text', 'spacing', 'font', 'colors', 'links', 'motion', 'guide', 'read'],
  },
  schedule: { schedule: null, nextRunAt: null, lastRunAt: null, lastOutcome: null, lastScanId: null },
  scanCount: 3,
  createdAt: '2026-11-30T10:00:00Z',
  updatedAt: '2026-11-30T10:00:00Z',
  score: {
    scanId: '0193b0e0-0000-7000-8000-0000000000a1',
    scannedAt: '2026-12-01T10:00:00Z',
    value: 62,
    version: 1,
    issues: { critical: 0, serious: 1, moderate: 1, minor: 0 },
  },
}

export const completedScan: ScanSummary = {
  id: '0193b0e0-0000-7000-8000-0000000000a1',
  projectId: project.id,
  projectName: project.name,
  url: 'https://example.com/',
  mode: 'site',
  status: 'completed',
  pageTitle: 'Example Domain',
  error: null,
  problem: null,
  issueCount: 2,
  needsReviewCount: 1,
  pageCount: 3,
  pagesDone: 3,
  limitReached: true,
  cancelRequested: false,
  createdAt: '2026-12-01T10:00:00Z',
  finishedAt: '2026-12-01T10:00:20Z',
  score: { value: 62, version: 1, issues: { critical: 0, serious: 1, moderate: 1, minor: 0 } },
}

export const failedScan: ScanSummary = {
  ...completedScan,
  id: '0193b0e0-0000-7000-8000-0000000000a2',
  url: 'https://unreachable.example/',
  mode: 'page',
  status: 'failed',
  pageTitle: null,
  error: 'The host name unreachable.example could not be found.',
  problem: { code: 'hostNotFound', args: { host: 'unreachable.example' } },
  issueCount: 0,
  needsReviewCount: 0,
  pageCount: 1,
  pagesDone: 1,
  limitReached: false,
}

export const runningScan: ScanSummary = {
  ...completedScan,
  id: '0193b0e0-0000-7000-8000-0000000000a3',
  url: 'https://example.org/a/very/long/path/that/should/wrap/on/small/screens',
  status: 'running',
  pageTitle: null,
  issueCount: 1,
  needsReviewCount: 0,
  pageCount: 10,
  pagesDone: 4,
  limitReached: false,
}

export const cancelledScan: ScanSummary = {
  ...completedScan,
  id: '0193b0e0-0000-7000-8000-0000000000a4',
  status: 'cancelled',
  pageCount: 2,
  pagesDone: 2,
  limitReached: false,
}

const page = (id: number, url: string, extra: Partial<ScanPage> = {}): ScanPage => ({
  id,
  url,
  finalUrl: null,
  status: 'completed',
  reason: null,
  httpStatus: 200,
  title: null,
  error: null,
  problem: null,
  viewportProblems: null,
  depth: id === 1 ? 0 : 1,
  viewports: (extra.status ?? 'completed') === 'completed' ? ['desktop', 'mobile'] : [],
  issueCount: 0,
  hasScreenshot: false,
  ...extra,
})

/** A scan as the fake API stores it: the summary with every page and finding. */
export interface ScanFixture extends Omit<ScanDetail, 'checkedPageCount' | 'comparison'> {
  comparison?: ScanComparison | null
  pages: ScanPage[]
  issues: Omit<ScanIssue, 'pageUrl'>[]
}

export const completedDetail: ScanFixture = {
  summary: completedScan,
  engineVersion: '4.11.0',
  viewports: ['desktop', 'mobile'],
  pages: [
    page(1, 'https://example.com/', { title: 'Example Domain', issueCount: 1, hasScreenshot: true, hasKeyboard: true }),
    page(2, 'https://example.com/about', { title: 'About us', issueCount: 1, finalUrl: 'https://example.com/about/' }),
    page(3, 'https://example.com/private/', {
      status: 'skipped',
      reason: 'robots',
      httpStatus: null,
      error: 'The site’s robots.txt does not allow this address.',
      problem: { code: 'robotsDisallowed' },
    }),
    page(4, 'https://example.com/missing', {
      status: 'failed',
      reason: 'httpError',
      httpStatus: 404,
      error: 'The page answered with HTTP status 404.',
      problem: { code: 'httpStatus', args: { status: '404' } },
    }),
  ],
  issues: [
    {
      id: 11,
      pageId: 1,
      ruleId: 'image-alt',
      impact: 'critical',
      help: 'Images must have alternative text',
      description: 'Ensure <img> elements have alternative text or a role of none or presentation',
      helpUrl: 'https://example.com/rules/image-alt',
      kind: 'violation',
      bestPractice: false,
      criteria: [{ number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0', en301549: '9.1.1.1' }],
      viewports: ['desktop', 'mobile'],
      selector: 'img.logo',
      html: '<img class="logo" src="logo.png">',
      hasScreenshot: true,
      screenshotSkip: null,
    },
    {
      id: 12,
      pageId: 2,
      ruleId: 'region',
      impact: 'moderate',
      help: 'All page content should be contained by landmarks',
      description: null,
      helpUrl: null,
      kind: 'violation',
      bestPractice: true,
      criteria: [],
      viewports: ['mobile'],
      selector: 'body > p',
      html: '<p>Hello</p>',
      hasScreenshot: false,
      screenshotSkip: 'hidden',
    },
    {
      id: 13,
      pageId: 1,
      kind: 'needsReview',
      ruleId: 'color-contrast',
      impact: 'serious',
      help: 'Elements must meet minimum color contrast ratio thresholds',
      description: null,
      helpUrl: null,
      bestPractice: false,
      criteria: [{ number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', version: '2.0', en301549: '9.1.4.3' }],
      viewports: ['desktop'],
      selector: 'header > p',
      html: '<p>On a picture</p>',
      hasScreenshot: false,
      screenshotSkip: null,
    },
  ],
}

const issueGroup = (id: number, extra: Partial<IssueGroup>): IssueGroup => ({
  id,
  scanId: completedScan.id,
  kind: 'violation',
  ruleId: 'image-alt',
  impact: 'critical',
  help: 'Images must have alternative text',
  helpUrl: 'https://example.com/rules/image-alt',
  bestPractice: false,
  criteria: [{ number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0', en301549: '9.1.1.1' }],
  viewports: ['desktop', 'mobile'],
  occurrenceCount: 3,
  pageCount: 2,
  samplePages: [
    { id: 1, url: 'https://example.com/' },
    { id: 2, url: 'https://example.com/about' },
  ],
  firstSeenAt: '2026-12-01T10:00:00Z',
  lastSeenAt: '2026-12-01T10:00:00Z',
  status: 'open',
  reopenedAt: null,
  review: null,
  source: 'scan',
  title: null,
  pageUrl: null,
  selector: null,
  auditId: null,
  ...extra,
})

export const issueGroups: IssueGroup[] = [
  issueGroup(101, {}),
  issueGroup(102, {
    ruleId: 'region',
    impact: 'moderate',
    help: 'All page content should be contained by landmarks',
    helpUrl: null,
    bestPractice: true,
    criteria: [],
    viewports: ['mobile'],
    occurrenceCount: 1,
    pageCount: 1,
    samplePages: [{ id: 2, url: 'https://example.com/about' }],
  }),
  issueGroup(103, {
    kind: 'needsReview',
    ruleId: 'color-contrast',
    impact: 'serious',
    help: 'Elements must meet minimum color contrast ratio thresholds',
    criteria: [{ number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', version: '2.0', en301549: '9.1.4.3' }],
    viewports: ['desktop'],
    occurrenceCount: 1,
    pageCount: 1,
    samplePages: [{ id: 1, url: 'https://example.com/' }],
  }),
]

export const issueDetail: IssueDetail = {
  id: 101,
  projectId: project.id,
  projectName: project.name,
  scanId: completedScan.id,
  scanCreatedAt: completedScan.createdAt,
  kind: 'violation',
  ruleId: 'image-alt',
  impact: 'critical',
  help: 'Images must have alternative text',
  description: 'Ensure <img> elements have alternative text or a role of none or presentation',
  helpUrl: 'https://example.com/rules/image-alt',
  bestPractice: false,
  criteria: [{ number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0', en301549: '9.1.1.1' }],
  viewports: ['desktop', 'mobile'],
  occurrenceCount: 3,
  pageCount: 2,
  firstSeenAt: '2026-11-30T10:00:00Z',
  lastSeenAt: '2026-12-01T10:00:00Z',
  priority: {
    value: 118,
    version: 1,
    impact: 'critical',
    pages: 2,
    checkedPages: 2,
    shared: true,
    level: 'A',
    groups: ['blind', 'deaf', 'cognitive'],
    important: true,
  },
  state: {
    status: 'open',
    note: null,
    statusChangedAt: '2026-12-01T10:05:00Z',
    reopenedAt: '2026-12-01T10:05:00Z',
    review: null,
    history: [
      { fromStatus: 'fixed', toStatus: 'open', noteChanged: false, note: null, reviewChanged: false, review: null, cause: 'foundAgain', changedBy: null, scanId: 'scan-1', changedAt: '2026-12-01T10:05:00Z' },
      { fromStatus: 'open', toStatus: 'fixed', noteChanged: true, note: 'Alt text added', reviewChanged: false, review: null, cause: 'manual', changedBy: 'admin@example.org', scanId: null, changedAt: '2026-11-30T12:00:00Z' },
    ],
  },
  scans: [
    { id: completedScan.id, createdAt: completedScan.createdAt },
    { id: cancelledScan.id, createdAt: '2026-11-30T10:00:00Z' },
  ],
  pages: {
    items: [
      {
        id: 1,
        url: 'https://example.com/',
        title: 'Example Domain',
        elements: [
          { id: 11, impact: 'critical', viewports: ['desktop', 'mobile'], selector: 'img.logo', html: '<img class="logo" src="logo.png">', hasScreenshot: true, screenshotSkip: null },
          { id: 14, impact: 'critical', viewports: ['desktop'], selector: 'footer img', html: '<img src="logo.png">', hasScreenshot: false, screenshotSkip: 'hidden' },
        ],
      },
      {
        id: 2,
        url: 'https://example.com/about',
        title: null,
        elements: [
          { id: 15, impact: 'serious', viewports: ['mobile'], selector: 'img.logo', html: '<img class="logo" src="logo.png">', hasScreenshot: false, screenshotSkip: null },
        ],
      },
    ],
    total: 2,
    page: 1,
    pageSize: 50,
  },
  source: 'scan',
  title: null,
  pageUrl: null,
  selector: null,
  auditId: null,
  auditName: null,
}

/** An issue recorded by hand from a failed criterion of an audit. */
export function manualIssueDetail(overrides: Partial<IssueDetail> = {}): IssueDetail {
  return {
    ...issueDetail,
    id: 900,
    scanId: null,
    scanCreatedAt: null,
    ruleId: 'manual',
    impact: 'serious',
    help: 'Focus is trapped in the map',
    description: null,
    helpUrl: null,
    criteria: [{ number: '2.1.2', name: 'No Keyboard Trap', level: 'A', version: '2.0', en301549: '9.2.1.2' }],
    viewports: [],
    occurrenceCount: 1,
    pageCount: 1,
    state: { status: 'open', note: 'Found with Tab', statusChangedAt: '2026-12-05T10:00:00Z', reopenedAt: null, review: null, history: [] },
    scans: [],
    pages: { items: [], total: 0, page: 1, pageSize: 50 },
    source: 'manual',
    title: 'Focus is trapped in the map',
    pageUrl: 'https://example.com/',
    selector: '#map',
    auditId: '0193b0e0-0000-7000-8000-0000000a0d01',
    auditName: 'Spring audit',
    ...overrides,
  }
}

/** The undecided contrast result of the lists, as its detail shows it. */
export const reviewDetail: IssueDetail = {
  ...issueDetail,
  id: 103,
  kind: 'needsReview',
  ruleId: 'color-contrast',
  impact: 'serious',
  help: 'Elements must meet minimum color contrast ratio thresholds',
  description: null,
  helpUrl: null,
  criteria: [{ number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', version: '2.0', en301549: '9.1.4.3' }],
  viewports: ['desktop'],
  occurrenceCount: 1,
  pageCount: 1,
  state: { status: 'open', note: null, statusChangedAt: null, reopenedAt: null, review: null, history: [] },
  pages: {
    items: [
      {
        id: 1,
        url: 'https://example.com/',
        title: 'Example Domain',
        elements: [
          { id: 13, impact: 'serious', viewports: ['desktop'], selector: 'header > p', html: '<p>On a picture</p>', hasScreenshot: false, screenshotSkip: null },
        ],
      },
    ],
    total: 1,
    page: 1,
    pageSize: 50,
  },
}

const criterion = (number: string, name: string, level: 'A' | 'AA', automation: CriterionListItem['automation']): CriterionListItem => ({
  number,
  name,
  level,
  version: '2.0',
  automation,
  understandingUrl: `https://www.w3.org/WAI/WCAG22/Understanding/${name.toLowerCase().replaceAll(' ', '-')}`,
  rules: automation === 'manual' ? [] : ['some-rule'],
})

/** A few success criteria of WCAG 2.2 AA with their automation status. */
export const wcagCriteria: CriterionListItem[] = [
  criterion('1.1.1', 'Non-text Content', 'A', 'partial'),
  criterion('1.2.1', 'Audio-only and Video-only (Prerecorded)', 'A', 'manual'),
  criterion('1.4.3', 'Contrast (Minimum)', 'AA', 'automated'),
  criterion('2.4.7', 'Focus Visible', 'AA', 'manual'),
]

const impactRank = ['critical', 'serious', 'moderate', 'minor']

/** A small version of the API's issue list: the filters, sort orders and pages the interface uses. */
function paged<T>(items: T[], query: URLSearchParams) {
  const page = Number(query.get('page') ?? 1)
  const pageSize = Number(query.get('pageSize') ?? 50)
  return { items: items.slice((page - 1) * pageSize, page * pageSize), total: items.length, page, pageSize }
}

/** The findings of a scan the query's page, screen size and kind filters ask for. */
function filterFindings(scan: ScanFixture, query: URLSearchParams, withViewport = true, withMode = true): ScanIssue[] {
  const pageId = query.get('pageId')
  const viewport = query.get('viewport') as Viewport | null
  const mode = query.get('mode') as DisplayMode | null
  const kind = query.get('kind')
  return scan.issues
    .filter((issue) =>
      (!pageId || String(issue.pageId) === pageId) &&
      (!kind || issue.kind === kind) &&
      (!withViewport || !viewport || issue.viewports.includes(viewport)) &&
      (!withMode || !mode || (issue.modes ?? ['default']).includes(mode)))
    .map((issue) => ({ ...issue, pageUrl: scan.pages.find((p) => p.id === issue.pageId)?.url ?? null }))
}

function scanPages(scan: ScanFixture, query: URLSearchParams) {
  return paged(withIssueCounts(scan, query), query)
}

/** The scan's pages; with a `viewport`, each counts only the issues found at it. */
function withIssueCounts(scan: ScanFixture, query: URLSearchParams) {
  const viewport = query.get('viewport') as Viewport | null
  return scan.pages.map((page) =>
    viewport
      ? { ...page, issueCount: scan.issues.filter((i) => i.pageId === page.id && i.kind === 'violation' && i.viewports.includes(viewport)).length }
      : page,
  )
}

function scanFindings(scan: ScanFixture, query: URLSearchParams) {
  const rule = query.get('rule')
  return paged(filterFindings(scan, query).filter((issue) => !rule || issue.ruleId === rule), query)
}

function scanRuleGroups(scan: ScanFixture, query: URLSearchParams): ScanRuleGroupList {
  const unsized = filterFindings(scan, query, false)
  const shown = filterFindings(scan, query)
  const viewport = query.get('viewport') as Viewport | null
  const groups = new Map<string, ScanRuleGroup>()
  for (const issue of shown) {
    const group = groups.get(issue.ruleId) ?? {
      ruleId: issue.ruleId,
      impact: issue.impact,
      help: issue.help,
      description: issue.description,
      helpUrl: issue.helpUrl,
      bestPractice: issue.bestPractice,
      criteria: issue.criteria,
      viewports: [],
      elementCount: 0,
      pageCount: 0,
    }
    group.elementCount++
    groups.set(issue.ruleId, group)
  }
  for (const group of groups.values()) {
    const ofRule = shown.filter((issue) => issue.ruleId === group.ruleId)
    group.pageCount = new Set(ofRule.map((issue) => issue.pageId)).size
    group.viewports = scan.viewports.filter((v) => (!viewport || v === viewport) && ofRule.some((issue) => issue.viewports.includes(v)))
  }
  const unmoded = filterFindings(scan, query, true, false)
  const modes: DisplayMode[] = scan.modes?.length ? ['default', ...scan.modes.map((m) => m.mode)] : []
  return {
    items: [...groups.values()].sort((a, b) => impactRank.indexOf(a.impact) - impactRank.indexOf(b.impact)),
    total: shown.length,
    anyViewportTotal: unsized.length,
    viewports: scan.viewports.map((v) => ({ viewport: v, count: unsized.filter((issue) => issue.viewports.includes(v)).length })),
    modes: modes.length
      ? modes.map((m) => ({ mode: m, count: unmoded.filter((issue) => (issue.modes ?? ['default']).includes(m)).length }))
      : null,
    anyModeTotal: unmoded.length,
  }
}

/** The issues the list's filters match, on every page. */
function matchingIssues(state: FakeApi, query: URLSearchParams): IssueGroup[] {
  return state.issues.filter((issue) => {
    const criterion = query.get('criterion')
    const clause = query.get('clause')
    const rgaa = query.get('rgaa')?.split(',')
    const level = query.get('level')
    const url = query.get('url')?.toLowerCase()
    return (
      (!query.get('impact') || issue.impact === query.get('impact')) &&
      issue.kind === (query.get('kind') ?? 'violation') &&
      (!query.get('status') || issue.status === query.get('status')) &&
      (!query.get('review') || (issue.review ?? 'pending') === query.get('review')) &&
      (!query.get('viewport') || issue.viewports.includes(query.get('viewport') as never)) &&
      (!query.get('mode') || (issue.modes ?? ['default']).includes(query.get('mode') as never)) &&
      (!criterion || issue.criteria.some((c) => c.number === criterion)) &&
      (!clause || issue.criteria.some((c) => c.en301549 === clause)) &&
      (!rgaa || rgaa.some((number) => (issue.rgaa ?? []).includes(number))) &&
      // Levels are cumulative: AA is A and AA.
      (!level || issue.criteria.some((c) => c.level.length <= level.length)) &&
      (!url || issue.samplePages.some((page) => page.url.toLowerCase().includes(url))) &&
      (!query.get('shared') || (issue.pageCount >= 2) === (query.get('shared') === 'true')) &&
      (!query.get('change') || state.issueChanges?.[issue.id] === query.get('change')) &&
      (!query.get('assignee') ||
        (query.get('assignee') === 'none' ? !issue.assignee
          : query.get('assignee') === 'me' ? issue.assignee?.id === state.user?.id
          : issue.assignee?.id === query.get('assignee')))
    )
  })
}

/** Applies a status, review or assignee change to one issue; answers it unchanged when it already had that. */
function changeIssue(
  issue: IssueGroup,
  change: { status?: IssueStatus; review?: IssueReviewFilter; assignee?: string },
  people: IssueUser[] = [],
): IssueGroup {
  if (change.assignee) {
    const assignee = change.assignee === 'none' ? null : (people.find((p) => p.id === change.assignee) ?? null)
    return (issue.assignee?.id ?? null) === (assignee?.id ?? null) ? issue : { ...issue, assignee }
  }
  if (change.review) {
    const review = change.review === 'pending' ? null : change.review
    return issue.review === review ? issue : { ...issue, review, kind: review === 'problem' ? 'violation' : 'needsReview' }
  }
  return issue.status === change.status ? issue : { ...issue, status: change.status!, reopenedAt: null }
}

/** A priority in the shape the API gives, from the issue's severity, pages and criteria (not the real formula). */
export function fakePriority(issue: IssueGroup): IssuePriority {
  const weight = { critical: 10, serious: 6, moderate: 3, minor: 1 }[issue.impact] ?? 1
  const level = issue.criteria.length > 0 ? (issue.criteria.some((c) => c.level === 'A') ? 'A' : 'AA') : null
  return {
    value: weight * (1 + issue.pageCount) * (level === 'A' ? 2 : 1),
    version: 1,
    impact: issue.impact,
    pages: issue.pageCount,
    checkedPages: issue.source === 'manual' ? 0 : Math.max(issue.pageCount, 3),
    shared: issue.pageCount >= 2,
    level,
    groups: level === 'A' ? ['blind', 'deaf', 'cognitive'] : level === 'AA' ? ['lowVision', 'colour'] : [],
    important: false,
  }
}

function issueList(state: FakeApi, query: URLSearchParams) {
  let items = matchingIssues(state, query).map((issue) => ({ ...issue, priority: issue.priority ?? fakePriority(issue) }))

  const sort = query.get('sort') ?? 'priority'
  const descending = (query.get('dir') ?? (sort === 'rule' ? 'asc' : 'desc')) === 'desc'
  const key = (issue: IssueGroup): number | string =>
    sort === 'rule' ? issue.ruleId
      : sort === 'impact' ? -impactRank.indexOf(issue.impact)
      : sort === 'occurrences' ? issue.occurrenceCount
      : sort === 'priority' ? issue.priority!.value
      : issue.pageCount
  items = [...items].sort((a, b) => {
    const order = key(a) < key(b) ? -1 : key(a) > key(b) ? 1 : 0
    return (descending ? -order : order) || a.id - b.id
  })

  const page = Number(query.get('page') ?? 1)
  const pageSize = Number(query.get('pageSize') ?? 50)
  const criteria = [...new Map(state.issues.flatMap((issue) => issue.criteria).map((c) => [c.number, c])).values()]
  return { items: items.slice((page - 1) * pageSize, page * pageSize), total: items.length, page, pageSize, criteria }
}

export const aiProvider: AiProvider = {
  id: '0193b0e0-0000-7000-8000-0000000000e1',
  name: 'Local models',
  kind: 'openAiCompatible',
  baseUrl: 'http://localhost:11434/v1',
  hasApiKey: false,
  apiKeyUnreadable: false,
  timeoutSeconds: 60,
  maxRetries: 2,
  maxConcurrency: 2,
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: '2026-12-01T10:00:00Z',
}

export const cloudProvider: AiProvider = {
  ...aiProvider,
  id: '0193b0e0-0000-7000-8000-0000000000e2',
  name: 'Cloud',
  kind: 'anthropic',
  baseUrl: 'https://api.anthropic.com',
  hasApiKey: true,
}

/** A suggested fix for the image of `issueDetail`, checked and verified. */
export function fixSuggestion(overrides: Partial<FixSuggestion> = {}): FixSuggestion {
  return {
    id: '0193b0e0-0000-7000-8000-0000000000f1',
    ruleId: 'image-alt',
    original: '<img class="logo" src="logo.png">',
    fixed: '<img class="logo" src="logo.png" alt="Example company">',
    rationale: 'Added a text alternative that names the logo.',
    verification: 'verified',
    check: 'passed',
    checkMessage: null,
    contextDependent: false,
    draft: true,
    attempt: 1,
    model: 'qwen3:4b-instruct',
    cached: false,
    createdAt: '2026-12-03T09:00:00Z',
    ...overrides,
  }
}

/** AI settings with a model for explaining and fixing. */
export function aiSettingsWithFix(): AiSettings {
  const settings = aiSettings()
  settings.tasks = settings.tasks.map((task) =>
    task.task === 'altText' || task.task === 'summary' ? task : { ...task, providerId: aiProvider.id, model: 'qwen3:4b-instruct' },
  )
  return settings
}

/** AI settings with a vision model for alternative-text suggestions. */
export function aiSettingsWithAltText(): AiSettings {
  const settings = aiSettings()
  settings.tasks = settings.tasks.map((task) =>
    task.task === 'altText' ? { ...task, providerId: aiProvider.id, model: 'qwen2.5vl:3b' } : task,
  )
  return settings
}

/** AI settings with a model for scan summaries. */
export function aiSettingsWithSummary(): AiSettings {
  const settings = aiSettings()
  settings.tasks = settings.tasks.map((task) =>
    task.task === 'summary' ? { ...task, providerId: aiProvider.id, model: 'qwen3:4b-instruct' } : task,
  )
  return settings
}

/** Documents of the completed scan: a tagged PDF linked from two pages, a PDF that failed and a Word file. */
export function mediaList(overrides: Partial<ScanMediaList> = {}): ScanMediaList {
  const page = { pageId: 1, pageUrl: 'https://example.com/', pageTitle: 'Example Domain', selector: '#film' }
  const base = {
    source: null,
    provider: null,
    name: null,
    captions: false,
    descriptions: false,
    autoplay: false,
    muted: false,
    controls: true,
    loop: false,
    duration: null,
    hidden: false,
    pauseNearby: false,
    transcript: null,
  }
  return {
    counts: { video: 2, audio: 1, embed: 1 },
    failures: 2,
    truncated: false,
    media: [
      {
        ...base,
        kind: 'video',
        source: 'https://example.com/media/launch.mp4',
        duration: 94.4,
        transcript: 'Read the transcript',
        verdict: 'failure',
        findings: [
          { code: 'captions', failure: true, criteria: ['1.2.2'] },
          { code: 'descriptions', failure: false, criteria: ['1.2.3', '1.2.5'] },
        ],
        pages: [page, { ...page, pageId: 2, pageUrl: 'https://example.com/about', pageTitle: 'About' }],
      },
      {
        ...base,
        kind: 'audio',
        source: 'https://example.com/media/welcome.mp3',
        controls: false,
        autoplay: true,
        loop: true,
        verdict: 'failure',
        findings: [
          { code: 'transcript', failure: false, criteria: ['1.2.1'] },
          { code: 'audioControl', failure: true, criteria: ['1.4.2'] },
        ],
        pages: [{ ...page, selector: '#welcome' }],
      },
      {
        ...base,
        kind: 'video',
        source: 'https://example.com/media/background.mp4',
        controls: false,
        autoplay: true,
        muted: true,
        loop: true,
        verdict: 'review',
        findings: [
          { code: 'captions', failure: false, criteria: ['1.2.2'] },
          { code: 'descriptions', failure: false, criteria: ['1.2.3', '1.2.5'] },
          { code: 'pause', failure: false, criteria: ['2.2.2'] },
        ],
        pages: [{ ...page, selector: '#background' }],
      },
      {
        ...base,
        kind: 'embed',
        source: 'https://www.youtube-nocookie.com/embed/abc',
        provider: 'youtube',
        name: 'Interview with the team',
        verdict: 'review',
        findings: [{ code: 'embed', failure: false, criteria: ['1.2.1', '1.2.2', '1.2.3', '1.2.5'] }],
        pages: [{ ...page, selector: 'iframe' }],
      },
    ],
    ...overrides,
  }
}

/** Links of the completed scan: a broken skip link, a missing page on two pages, a rate-limited link elsewhere, a redirect chain and a working link. */
export function linkList(overrides: Partial<ScanLinkList> = {}): ScanLinkList {
  const home = { pageId: 1, pageUrl: 'https://example.com/', pageTitle: 'Example Domain' }
  const about = { pageId: 2, pageUrl: 'https://example.com/about', pageTitle: 'About' }
  return {
    counts: { pending: 0, ok: 1, warning: 1, broken: 2, unverified: 1, skipped: 0 },
    pending: false,
    total: 5,
    links: [
      {
        id: 1, url: 'https://example.com/#content', external: false, status: 'broken', problem: 'missingAnchor', httpStatus: 200,
        finalUrl: null, redirects: 0, criterion: '2.4.1', occurrences: [{ ...home, text: 'Skip to content', skipLink: true }],
      },
      {
        id: 2, url: 'https://example.com/old-page', external: false, status: 'broken', problem: 'httpError', httpStatus: 404,
        finalUrl: null, redirects: 0, criterion: null,
        occurrences: [{ ...home, text: 'Old page', skipLink: false }, { ...about, text: null, skipLink: false }],
      },
      {
        id: 3, url: 'https://other.example/news', external: true, status: 'unverified', problem: 'botBlocked', httpStatus: 429,
        finalUrl: null, redirects: 0, criterion: null, occurrences: [{ ...about, text: 'News', skipLink: false }],
      },
      {
        id: 4, url: 'https://example.com/moved', external: false, status: 'warning', problem: 'redirectChain', httpStatus: 200,
        finalUrl: 'https://example.com/new', redirects: 2, criterion: null, occurrences: [{ ...home, text: 'Moved', skipLink: false }],
      },
      {
        id: 5, url: 'https://example.com/about', external: false, status: 'ok', problem: null, httpStatus: 200,
        finalUrl: null, redirects: 0, criterion: null, occurrences: [{ ...home, text: 'About', skipLink: false }],
      },
    ],
    ...overrides,
  }
}

export function documentList(overrides: Partial<ScanDocumentList> = {}): ScanDocumentList {
  return {
    counts: { pdf: 2, word: 1, excel: 0, powerPoint: 0 },
    pending: false,
    documents: [
      {
        id: 1,
        url: 'https://example.com/files/annual-report.pdf',
        type: 'pdf',
        status: 'checked',
        problem: null,
        httpStatus: 206,
        contentType: 'application/pdf',
        size: 1258291,
        tagged: true,
        hasTitle: null,
        hasLanguage: true,
        language: 'en-GB',
        linkTextSuggestion: true,
        links: [
          { pageId: 1, pageUrl: 'https://example.com/', pageTitle: 'Example Domain', text: 'Annual report (PDF, 1.2 MB)', namesType: true, namesSize: true },
          { pageId: 2, pageUrl: 'https://example.com/about', pageTitle: 'About', text: 'Annual report', namesType: false, namesSize: false },
        ],
      },
      {
        id: 2,
        url: 'https://example.com/files/old.pdf',
        type: 'pdf',
        status: 'failed',
        problem: 'httpError',
        httpStatus: 404,
        contentType: null,
        size: null,
        tagged: null,
        hasTitle: null,
        hasLanguage: null,
        language: null,
        linkTextSuggestion: true,
        links: [{ pageId: 1, pageUrl: 'https://example.com/', pageTitle: 'Example Domain', text: null, namesType: false, namesSize: false }],
      },
      {
        id: 3,
        url: 'https://example.com/files/letter.docx',
        type: 'word',
        status: 'checked',
        problem: null,
        httpStatus: 200,
        contentType: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
        size: 800,
        tagged: null,
        hasTitle: null,
        hasLanguage: null,
        language: null,
        linkTextSuggestion: true,
        links: [{ pageId: 2, pageUrl: 'https://example.com/about', pageTitle: 'About', text: 'Letter (Word)', namesType: true, namesSize: false }],
      },
    ],
    ...overrides,
  }
}

/** Images of the completed scan with a missing or doubtful alternative: one without a suggestion, one with a draft. */
export function altTextList(overrides: Partial<AltTextList> = {}): AltTextList {
  return {
    enabled: true,
    provider: aiProvider.name,
    model: 'qwen2.5vl:3b',
    signInRequired: false,
    estimatedInputTokensPerImage: 1500,
    images: [
      {
        pageId: 1,
        pageUrl: 'https://example.com/',
        selector: '#logo',
        kind: 'img',
        source: 'https://example.com/logo.png',
        currentAlt: null,
        reason: 'missing',
        inLink: true,
        linkText: '',
        pageLanguage: 'tr',
        suggestion: null,
      },
      {
        pageId: 1,
        pageUrl: 'https://example.com/',
        selector: '#chart',
        kind: 'img',
        source: 'https://example.com/IMG_2041.jpg',
        currentAlt: 'IMG_2041.jpg',
        reason: 'fileName',
        inLink: false,
        linkText: null,
        pageLanguage: 'tr',
        suggestion: {
          id: '0193a000-0000-7000-8000-00000000a171',
          status: 'ready',
          error: null,
          language: 'tr',
          role: 'complex',
          suggestedAlt: 'Aylara göre satışlar artıyor',
          longDescription: 'Ocak 10, Şubat 20.',
          note: 'A chart.',
          model: 'qwen2.5vl:3b',
          review: 'draft',
          approvedAlt: null,
          reviewedAt: null,
          hasImage: true,
          updatedAt: '2026-12-05T09:00:00Z',
        },
      },
    ],
    ...overrides,
  }
}

export function aiSettings(withProviders = true): AiSettings {
  return withProviders
    ? {
        enabled: true,
        providers: [structuredClone(cloudProvider), structuredClone(aiProvider)],
        tasks: [
          { task: 'explain', providerId: aiProvider.id, model: 'qwen3:4b-instruct' },
          { task: 'fix', providerId: null, model: null },
          { task: 'altText', providerId: null, model: null },
          { task: 'summary', providerId: null, model: null },
          { task: 'assistant', providerId: null, model: null },
          { task: 'review', providerId: null, model: null },
        ],
      }
    : {
        enabled: false,
        providers: [],
        tasks: [
          { task: 'explain', providerId: null, model: null },
          { task: 'fix', providerId: null, model: null },
          { task: 'altText', providerId: null, model: null },
          { task: 'summary', providerId: null, model: null },
          { task: 'assistant', providerId: null, model: null },
          { task: 'review', providerId: null, model: null },
        ],
      }
}

/** AI settings with a model for reviewing wording. */
export function aiSettingsWithReview(): AiSettings {
  const settings = aiSettings()
  settings.tasks = settings.tasks.map((task) =>
    task.task === 'review' ? { ...task, providerId: aiProvider.id, model: 'qwen3:4b-instruct' } : task,
  )
  return settings
}

/** An AI review of the completed scan: link and plain-language reviews have a model, text alternatives do not. */
export function aiReviewOverview(overrides: Partial<AiReviewOverview> = {}): AiReviewOverview {
  const finding = (id: number, values: Partial<AiReviewFinding>): AiReviewFinding => ({
    id,
    runId: '0193a000-0000-7000-8000-00000000a1a1',
    pageId: 1,
    pageUrl: 'https://example.com/',
    kind: 'links',
    selector: '#more',
    excerpt: 'Read more',
    problem: '“Read more” does not say where it goes.',
    suggestion: 'Read more about opening hours',
    confidence: 'high',
    hasImage: false,
    status: 'open',
    issueId: null,
    model: 'qwen3:4b-instruct',
    reviewedAt: null,
    createdAt: '2026-12-10T09:00:00Z',
    ...values,
  })
  return {
    kinds: [
      { kind: 'altText', available: true, configured: false, task: 'altText', provider: null, model: null },
      { kind: 'links', available: true, configured: true, task: 'review', provider: 'Local models', model: 'qwen3:4b-instruct' },
      { kind: 'headings', available: false, configured: true, task: 'review', provider: 'Local models', model: 'qwen3:4b-instruct' },
      { kind: 'plainLanguage', available: true, configured: true, task: 'review', provider: 'Local models', model: 'qwen3:4b-instruct' },
    ],
    signInRequired: false,
    pages: 3,
    audits: [{ id: '0193a000-0000-7000-8000-0000000a0d17', name: 'Spring audit', pages: 2 }],
    runs: [
      {
        id: '0193a000-0000-7000-8000-00000000a1a1',
        status: 'completed',
        kinds: ['links', 'plainLanguage'],
        auditId: null,
        pages: 3,
        pagesDone: 3,
        pagesFailed: 0,
        requestsPlanned: 6,
        requestsSent: 5,
        createdAt: '2026-12-10T09:00:00Z',
        updatedAt: '2026-12-10T09:05:00Z',
      },
    ],
    findings: [
      finding(1, {}),
      finding(2, {
        kind: 'plainLanguage',
        selector: null,
        excerpt: 'Pursuant to the aforementioned stipulations, visitors shall furnish identification.',
        problem: 'The sentence uses legal words a general reader may not know.',
        suggestion: 'Bring an identity card when you visit.',
        confidence: 'medium',
      }),
      finding(3, { status: 'dismissed', excerpt: 'More', reviewedAt: '2026-12-10T10:00:00Z' }),
    ],
    ...overrides,
  }
}

/** AI settings with a model for the assistant. */
export function aiSettingsWithAssistant(): AiSettings {
  const settings = aiSettings()
  settings.tasks = settings.tasks.map((task) =>
    task.task === 'assistant' ? { ...task, providerId: aiProvider.id, model: 'qwen3:8b' } : task,
  )
  return settings
}

export const aiUsage: AiUsage = {
  since: '2026-11-03T10:00:00Z',
  totals: [
    {
      providerId: aiProvider.id,
      providerName: aiProvider.name,
      task: 'explain',
      model: 'qwen3:4b-instruct',
      requests: 1200,
      failures: 3,
      inputTokens: 845000,
      outputTokens: 212000,
      lastAt: '2026-12-02T10:00:00Z',
    },
    {
      providerId: aiProvider.id,
      providerName: aiProvider.name,
      task: null,
      model: null,
      requests: 2,
      failures: 1,
      inputTokens: 0,
      outputTokens: 0,
      lastAt: '2026-12-02T09:00:00Z',
    },
  ],
}

export function fakeApi(overrides: Partial<FakeApi> = {}): FakeApi {
  return {
    setupRequired: false,
    user,
    password: 'correct horse battery',
    projects: [structuredClone(project)],
    scans: [completedScan, failedScan, runningScan],
    details: {
      [completedScan.id]: completedDetail,
      [failedScan.id]: {
        summary: failedScan,
        engineVersion: null,
        viewports: ['desktop'],
        pages: [page(1, failedScan.url, { status: 'failed', reason: 'blocked', httpStatus: null, error: failedScan.error, problem: failedScan.problem })],
        issues: [],
      },
      [runningScan.id]: {
        summary: runningScan,
        engineVersion: '4.11.0',
        viewports: ['desktop', 'mobile'],
        pages: [
          // The start page did not load at the mobile size.
          page(1, 'https://example.org/', {
            title: 'Start',
            issueCount: 1,
            viewports: ['desktop'],
            error: 'Not checked in the mobile viewport: The page did not finish loading within 45 seconds.',
            viewportProblems: [{ viewport: 'mobile', problem: { code: 'timeout', args: { seconds: '45' } } }],
          }),
          page(2, 'https://example.org/a', { status: 'running', httpStatus: null }),
          page(3, 'https://example.org/b', { status: 'queued', httpStatus: null }),
        ],
        issues: [{ ...completedDetail.issues[0]!, pageId: 1, viewports: ['desktop'] }],
      },
      [cancelledScan.id]: {
        summary: cancelledScan,
        engineVersion: '4.11.0',
        viewports: ['desktop'],
        pages: [
          page(1, 'https://example.com/', { title: 'Example Domain' }),
          page(2, 'https://example.com/a', { status: 'cancelled', httpStatus: null }),
        ],
        issues: [],
      },
    },
    issues: structuredClone(issueGroups),
    issueDetails: { [issueDetail.id]: structuredClone(issueDetail), [reviewDetail.id]: structuredClone(reviewDetail) },
    ai: aiSettings(),
    aiUsage: structuredClone(aiUsage),
    aiKeys: {},
    explanation: {
      lines: [
        { type: 'text', text: 'What is wrong: the image has ' },
        { type: 'text', text: 'no text alternative.' },
        {
          type: 'done',
          text: 'What is wrong: the image has no text alternative.',
          cached: false,
          model: 'qwen3:4b-instruct',
          createdAt: '2026-12-03T09:00:00Z',
        },
      ],
    },
    fix: {
      lines: [
        { type: 'status', stage: 'writing', attempt: 1 },
        { type: 'status', stage: 'checking', attempt: 1 },
        { type: 'done', fix: fixSuggestion() },
      ],
    },
    reports: { [completedScan.id]: [readyReport()] },
    apiTokens: [structuredClone(apiToken)],
    appearance: { palette: 'indigo', customColor: null },
    trends: { [project.id]: exampleTrend() },
    mail: noMail(),
    digestSchedule: { day: 'monday', time: '08:00', timeZone: 'UTC' },
    alerts: {},
    webhooks: {},
    issueTrackers: {},
    issueTrackerTokens: {},
    trackerLinks: {},
    siteAuth: {},
    flows: {},
    webhookSecrets: {},
    deliveries: {},
    audits: {},
    auditResults: {},
    auditEvidence: {},
    auditReports: {},
    manualIssues: {},
    reviews: {},
    userTests: {},
    statements: {},
    guidedAnswers: {},
    inventories: { 'https://example.com/': structuredClone(exampleInventory) },
    keyboards: { [`${completedScan.id}/1`]: structuredClone(exampleKeyboard) },
    calls: [],
    ...overrides,
  }
}

/** A stored test session from what the page sent; tasks without an id get one. */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
function fakeSession(id: number, locked: boolean, body: any): TestSession {
  return {
    id,
    locked,
    date: body.date,
    tester: body.tester,
    participant: !!body.participant,
    disabilityCategory: body.consent ? (body.disabilityCategory ?? null) : null,
    consent: !!body.consent,
    assistiveTechnology: body.assistiveTechnology,
    assistiveTechnologyName: body.assistiveTechnologyName || null,
    assistiveTechnologyVersion: body.assistiveTechnologyVersion || null,
    browser: body.browser || null,
    operatingSystem: body.operatingSystem || null,
    device: body.device || null,
    observations: body.observations || null,
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    tasks: (body.tasks ?? []).map((task: any, index: number) => ({
      id: task.id ?? id * 100 + index,
      title: task.title,
      outcome: task.outcome ?? null,
      observation: task.observation || null,
    })),
    files: [],
    issues: [],
    createdBy: 'admin@example.org',
    createdAt: '2026-12-01T10:00:00Z',
    updatedAt: '2026-12-01T10:00:00Z',
  }
}

export function audit(overrides: Partial<Audit> = {}): Audit {
  return {
    id: '0193b0e0-0000-7000-8000-0000000a0d01',
    projectId: project.id,
    name: 'Spring audit',
    date: '2026-12-04',
    wcagVersion: '2.2',
    wcagLevel: 'AA',
    auditor: 'A. Tester',
    status: 'draft',
    standard: 'wcag',
    checklistVersion: null,
    platform: 'web',
    institution: null,
    sample: { scanId: null, seed: null, randomCount: null, frozenAt: null, frozenBy: null, pages: [], changes: [] },
    lockedAt: null,
    lockedBy: null,
    createdAt: '2026-12-04T09:00:00Z',
    updatedAt: '2026-12-04T09:00:00Z',
    ...overrides,
  }
}

/** A result as the fake stores it. */
/** The scanned contents of the example home page. */
/** A keyboard walk of the example page: a skip link, a link whose focus cannot be seen and one under a fixed header. */
export const exampleKeyboard: ScanPageKeyboard = {
  pageId: 1,
  url: 'https://example.com/',
  finalUrl: null,
  title: 'Example Domain',
  viewport: 'desktop',
  hasScreenshot: true,
  walk: {
    stops: [
      keyboardStop(1, 'Skip to main content', { selector: 'body > a', y: 0 }),
      keyboardStop(2, 'Home', { selector: '#nav > a:nth-of-type(1)', fixed: true }),
      keyboardStop(3, 'More information', { selector: '#main > a', y: 400, focusVisible: 'none', changedPixels: 0 }),
      keyboardStop(4, 'Contact', { selector: '#main > p > a', y: 20, obscured: 'entirely', focusVisible: 'notChecked' }),
    ],
    end: 'completed',
    durationMs: 1234,
    viewportWidth: 1280,
    viewportHeight: 800,
    pageWidth: 1280,
    pageHeight: 1600,
    tabbable: 4,
    skipLink: { stop: 1, text: 'Skip to main content', target: 'main', targetExists: true, works: true },
    trap: [],
  },
}

function keyboardStop(number: number, name: string, overrides: Partial<KeyboardStop> = {}): KeyboardStop {
  return {
    number,
    selector: 'a',
    role: 'a',
    name,
    x: 40,
    y: 100,
    width: 120,
    height: 24,
    fixed: false,
    tabIndex: null,
    focusVisible: 'visible',
    changedPixels: null,
    obscured: 'no',
    inFrame: false,
    ...overrides,
  }
}

export const exampleInventory: PageInventory = {
  language: 'en',
  title: 'Home',
  images: [
    { selector: '#logo', kind: 'img', source: 'https://example.com/logo.png', alt: 'Example', name: 'Example', hidden: false, inLink: true, linkText: 'Example' },
    { selector: 'main > img', kind: 'img', source: 'https://example.com/photo.jpg', alt: null, name: null, hidden: false, inLink: false, linkText: null },
  ],
  imagesTruncated: false,
  headings: [
    { selector: 'h1', level: 1, text: 'Welcome' },
    { selector: 'h2', level: 2, text: 'News' },
  ],
  headingsTruncated: false,
  fields: [{ selector: '#email', type: 'input:email', label: 'E-mail', labelSource: 'label', required: true, autocomplete: 'email' }],
  fieldsTruncated: false,
  media: [],
  mediaTruncated: false,
  landmarks: [{ role: 'banner', name: null }, { role: 'main', name: null }],
  skipLinks: [{ text: 'Skip to content', target: 'main', targetExists: true }],
}

export interface StoredResult {
  criterion: string
  pageUrl: string | null
  outcome: AuditOutcome
  note: string | null
  updatedBy: string | null
  updatedAt: string
  version?: number
  /** Every change, oldest first. */
  history?: { outcome: AuditOutcome; noteChanged: boolean; changedAt: string }[]
}

/** The criteria of the fake's checklists: a few of WCAG 2.2, with what the latest scan found for each. */
export const checklistCriteria: (Omit<ChecklistItem, 'outcome' | 'own' | 'suggested' | 'pagesChecked' | 'pagesFailed' | 'evidenceCount' | 'updatedBy' | 'updatedAt'>)[] = [
  { number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0', automation: 'partial', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/non-text-content', automated: { violations: 2, needsReview: 0 }, clause: null },
  { number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', version: '2.0', automation: 'automated', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum', automated: { violations: 0, needsReview: 1 }, clause: null },
  { number: '2.1.2', name: 'No Keyboard Trap', level: 'A', version: '2.0', automation: 'manual', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/no-keyboard-trap', automated: { violations: 0, needsReview: 0 }, clause: null },
]

/**
 * The items of an audit's checklist in the fake: the criteria above, or for EN 301 549 the same criteria with their
 * clause and one clause checked by hand after them, in clause order.
 */
export function auditItems(standard: string): typeof checklistCriteria {
  if (standard === 'rgaa') {
    // Criteria of the RGAA, numbered as an audit addresses them, with their French question as the name.
    return ['1.1', '3.2', '11.1'].map((number) => ({
      number: `RGAA-${number}`,
      name: findRgaa(number)!.title,
      level: '' as const,
      version: rgaaData.version,
      automation: 'manual' as const,
      understandingUrl: null,
      automated: { violations: 0, needsReview: 0 },
      clause: null,
      step: number,
    }))
  }
  if (standard === 'bitv') {
    // Test steps under BITV 2.0: a part of 9.1.1.1, a whole clause of chapter 9, a clause outside it and a check of BITV 2.0.
    return [
      { ...checklistCriteria[0]!, number: '9.1.1.1a', name: 'Image controls have a text alternative', clause: '9.1.1.1', step: '9.1.1.1a' },
      { ...checklistCriteria[1]!, clause: '9.1.4.3', step: '9.1.4.3' },
      { number: '12.1.1', name: 'Accessibility and compatibility features', level: '', version: '3.2.1', automation: 'manual', understandingUrl: null, automated: { violations: 0, needsReview: 0 }, clause: '12.1.1', step: '12.1.1' },
      { number: 'BITV-4.2', name: 'Explanations in Easy Language on the home page', level: '', version: '3.2.1', automation: 'manual', understandingUrl: null, automated: { violations: 0, needsReview: 0 }, clause: null, step: 'BITV-4.2' },
    ]
  }
  if (standard !== 'en301549') {
    return checklistCriteria
  }
  return [
    ...checklistCriteria.map((c) => ({ ...c, clause: `9.${c.number}` })),
    { number: '12.1.1', name: 'Accessibility and compatibility features', level: '', version: '3.2.1', automation: 'manual', understandingUrl: null, automated: { violations: 0, needsReview: 0 }, clause: '12.1.1' },
  ]
}

/** The overall result of a criterion, as the API derives it. */
/**
 * The RGAA rates of an audit as the API computes them: each page's cell is its own result, or the whole criterion's;
 * an audit without sample pages counts as one page.
 */
export function rgaaRates(
  keys: string[],
  own: (key: string) => AuditOutcome,
  pages: string[],
  pageResult: (key: string, url: string) => AuditOutcome,
): RgaaRates {
  const cell = (outcome: AuditOutcome): RgaaStatus =>
    outcome === 'pass' ? 'conforming' : outcome === 'fail' ? 'nonConforming' : outcome === 'notApplicable' ? 'notApplicable' : 'notTested'
  const grid = (pages.length === 0 ? [''] : pages).map((url) => ({
    url,
    cells: keys.map((key) => {
      const result = url ? pageResult(key, url) : 'notChecked'
      return cell(result !== 'notChecked' ? result : own(key))
    }),
  }))
  const statuses = Object.fromEntries(
    keys.map((key, index) => {
      const cells = grid.map((page) => page.cells[index]!)
      const status: RgaaStatus = cells.includes('nonConforming') ? 'nonConforming'
        : cells.includes('conforming') ? 'conforming'
        : cells.includes('notTested') ? 'notTested'
        : 'notApplicable'
      return [key, status]
    }),
  )
  const count = (cells: RgaaStatus[], status: RgaaStatus) => cells.filter((c) => c === status).length
  const pageRates = grid.map((page) => {
    const met = count(page.cells, 'conforming')
    const failed = count(page.cells, 'nonConforming')
    return {
      url: page.url,
      conforming: met,
      nonConforming: failed,
      notApplicable: count(page.cells, 'notApplicable'),
      notTested: count(page.cells, 'notTested'),
      rate: met + failed === 0 ? null : met / (met + failed),
    }
  })
  const values = Object.values(statuses)
  const openCells = pageRates.reduce((sum, page) => sum + page.notTested, 0)
  const met = count(values, 'conforming')
  const failed = count(values, 'nonConforming')
  const rated = pageRates.filter((page) => page.rate !== null).map((page) => page.rate!)
  return {
    statuses,
    pages: pageRates,
    openCells,
    percentage: openCells > 0 || met + failed === 0 ? null : (met * 100) / (met + failed),
    average: openCells > 0 || rated.length === 0 ? null : Math.round((rated.reduce((a, b) => a + b, 0) / rated.length) * 1000) / 10,
    conforming: met,
    nonConforming: failed,
    notApplicable: count(values, 'notApplicable'),
    notTested: count(values, 'notTested'),
    complete: openCells === 0,
  }
}

export function overallOutcome(own: AuditOutcome, pages: AuditOutcome[]): AuditOutcome {
  if (own === 'fail' || pages.includes('fail')) return 'fail'
  if (own !== 'notChecked') return own
  if (pages.length === 0 || pages.includes('notChecked')) return 'notChecked'
  return pages.includes('pass') ? 'pass' : 'notApplicable'
}

export function sampleSuggestion(overrides: Partial<SampleSuggestion> = {}): SampleSuggestion {
  return {
    scanId: completedScan.id,
    scanUrl: 'https://example.com/',
    scanFinishedAt: '2026-12-03T10:00:00Z',
    seed: 1234,
    randomCount: 2,
    pages: [
      { url: 'https://example.com/', title: 'Home', pageType: 'home', reason: 'suggested', note: null },
      { url: 'https://example.com/contact', title: 'Contact us', pageType: 'contact', reason: 'suggested', note: null },
      { url: 'https://example.com/blog/', title: 'Blog', pageType: 'service', reason: 'suggested', note: null },
      { url: 'https://example.com/blog/a', title: 'Post A', pageType: 'other', reason: 'random', note: null },
      { url: 'https://example.com/blog/b', title: 'Post B', pageType: 'other', reason: 'random', note: null },
    ],
    missing: ['signIn', 'search', 'sitemap', 'help', 'legal', 'accessibilityStatement', 'form', 'document'],
    ...overrides,
  }
}

/** Sign-in details as the fake stores them: with their values, which the API never answers with. */
export interface StoredFlow {
  id: string
  name: string
  kind: FlowKind
  steps: FlowStep[]
  secrets: Record<string, string>
  lastRun: FlowRun | null
}

export interface StoredSiteAuth {
  origin: string
  basic: { userName: string; password: string } | null
  headers: { name: string; value: string }[]
  cookies: { name: string; value: string }[]
  signInPattern: string | null
  unreadable?: boolean
}

export function noSingleSignOn(): SingleSignOnSettings {
  return {
    configured: false,
    enabled: false,
    discoveryUrl: null,
    clientId: null,
    hasClientSecret: false,
    clientSecretUnreadable: false,
    scopes: 'openid profile email',
    signUp: 'closed',
    allowedDomains: [],
    roleClaim: null,
    roleMappings: [],
    localSignInDisabled: false,
    redirectUri: 'http://localhost:3000/api/auth/sso/callback',
    updatedAt: null,
  }
}

export function noSaml(): SamlSettings {
  return {
    configured: false,
    enabled: false,
    metadataUrl: null,
    metadataReadAt: null,
    idpEntityId: null,
    singleSignOnUrl: null,
    certificates: [],
    wantsSignedRequests: false,
    metadataError: null,
    emailAttribute: 'email',
    nameAttribute: null,
    roleAttribute: null,
    trustEmail: true,
    signUp: 'closed',
    allowedDomains: [],
    roleMappings: [],
    localSignInDisabled: false,
    serviceProviderEntityId: 'http://localhost:3000/api/auth/saml/metadata',
    acsUrl: 'http://localhost:3000/api/auth/saml/acs',
    serviceProviderMetadataUrl: 'http://localhost:3000/api/auth/saml/metadata',
    updatedAt: null,
  }
}

export function configuredSaml(overrides: Partial<SamlSettings> = {}): SamlSettings {
  return {
    ...noSaml(),
    configured: true,
    enabled: true,
    metadataUrl: 'https://idp.example.org/saml/metadata',
    metadataReadAt: '2026-12-08T09:00:00Z',
    idpEntityId: 'https://idp.example.org/saml',
    singleSignOnUrl: 'https://idp.example.org/saml/sso',
    certificates: [{ subject: 'CN=idp.example.org', thumbprint: 'AB12', notAfter: '2028-01-01T00:00:00Z' }],
    roleAttribute: 'groups',
    roleMappings: [{ value: 'eqlio-admins', role: 'admin' }],
    updatedAt: '2026-12-08T09:00:00Z',
    ...overrides,
  }
}

export function noLdap(): LdapSettings {
  return {
    configured: false,
    enabled: false,
    host: null,
    port: 636,
    security: 'ldaps',
    verifyCertificate: true,
    trustedCertificate: null,
    bindDn: null,
    hasBindPassword: false,
    bindPasswordUnreadable: false,
    searchBase: null,
    userFilter: '(&(objectClass=inetOrgPerson)(uid={username}))',
    emailAttribute: 'mail',
    nameAttribute: 'cn',
    trustEmail: true,
    groupSource: 'none',
    groupAttribute: 'memberOf',
    groupSearchBase: null,
    groupFilter: '(&(objectClass=groupOfNames)(member={dn}))',
    signUp: 'closed',
    allowedDomains: [],
    roleMappings: [],
    localSignInDisabled: false,
    updatedAt: null,
  }
}

export function configuredLdap(overrides: Partial<LdapSettings> = {}): LdapSettings {
  return {
    ...noLdap(),
    configured: true,
    enabled: true,
    host: 'dc1.example.org',
    bindDn: 'cn=eqlio,ou=services,dc=example,dc=org',
    hasBindPassword: true,
    searchBase: 'ou=people,dc=example,dc=org',
    groupSource: 'attribute',
    roleMappings: [{ value: 'eqlio-admins', role: 'admin' }],
    updatedAt: '2026-12-09T09:00:00Z',
    ...overrides,
  }
}

export function configuredSingleSignOn(overrides: Partial<SingleSignOnSettings> = {}): SingleSignOnSettings {
  return {
    ...noSingleSignOn(),
    configured: true,
    enabled: true,
    discoveryUrl: 'https://login.example.org/realms/staff/.well-known/openid-configuration',
    clientId: 'eqlio',
    hasClientSecret: true,
    signUp: 'allowedDomains',
    allowedDomains: ['example.org'],
    roleClaim: 'groups',
    roleMappings: [
      { value: 'eqlio-admins', role: 'admin' },
      { value: 'accessibility-team', role: 'member' },
    ],
    updatedAt: '2026-12-04T09:00:00Z',
    ...overrides,
  }
}

export function noMail(): MailSettings {
  return {
    configured: false,
    host: null,
    port: null,
    security: null,
    userName: null,
    hasPassword: false,
    passwordUnreadable: false,
    fromAddress: null,
    fromName: null,
    updatedAt: null,
  }
}

export function configuredMail(overrides: Partial<MailSettings> = {}): MailSettings {
  return {
    configured: true,
    host: 'smtp.example.org',
    port: 587,
    security: 'startTls',
    userName: 'eqlio@example.org',
    hasPassword: true,
    passwordUnreadable: false,
    fromAddress: 'eqlio@example.org',
    fromName: 'Eqlio',
    updatedAt: '2026-12-04T09:00:00Z',
    ...overrides,
  }
}

export function webhook(overrides: Partial<Webhook> = {}): Webhook {
  return {
    id: '0193c000-0000-7000-8000-0000000000a1',
    kind: 'webhook',
    url: 'https://hooks.example.org/eqlio',
    events: ['scan.completed', 'scan.failed', 'issues.new', 'issues.fixed'],
    enabled: true,
    secretUnreadable: false,
    createdAt: '2026-12-01T09:00:00Z',
    updatedAt: '2026-12-01T09:00:00Z',
    lastDelivery: null,
    ...overrides,
  }
}

export function delivery(overrides: Partial<WebhookDelivery> = {}): WebhookDelivery {
  return {
    id: '0193c000-0000-7000-8000-0000000000d1',
    event: 'issues.new',
    scanId: completedScan.id,
    status: 'succeeded',
    attempts: 1,
    responseStatus: 204,
    error: null,
    createdAt: '2026-12-03T10:00:00Z',
    lastAttemptAt: '2026-12-03T10:00:00Z',
    nextAttemptAt: null,
    ...overrides,
  }
}

export const apiToken: ApiToken = {
  id: '0193b0e0-0000-7000-8000-0000000000f1',
  name: 'CI pipeline',
  hint: 'eqlio_AbCd',
  createdAt: '2026-12-01T10:00:00Z',
  lastUsedAt: '2026-12-02T08:30:00Z',
  revokedAt: null,
  expiresAt: '2027-03-01T10:00:00Z',
  scope: 'readWrite',
}

export const openApiDescription: OpenApiDescription = {
  info: { title: 'Eqlio API', version: 'v1' },
  paths: {
    '/api/projects/{id}/scans': {
      get: { summary: "The project's 50 most recent scans", tags: ['Scans'] },
      post: { summary: 'Queue a scan', tags: ['Scans'] },
    },
    '/api/scans/{id}': { get: { summary: 'One scan with its screen sizes and counts; its pages and findings are listed in pages', tags: ['Scans'] } },
    '/api/tokens': { get: { summary: "The signed-in user's API tokens", tags: ['API tokens'] } },
  },
}

/** A finished scan in a project's trend. */
export function trendPoint(day: number, value: number, issues: [number, number, number, number], changes: [number, number, number] | null, overrides: Partial<TrendPoint> = {}): TrendPoint {
  return {
    scanId: `0193b0e0-0000-7000-8000-0000000007${String(day).padStart(2, '0')}`,
    createdAt: `2026-11-${String(day).padStart(2, '0')}T10:00:00Z`,
    status: 'completed',
    mode: 'site',
    trigger: 'manual',
    checkedPages: 3,
    score: { value, version: 1, issues: { critical: issues[0], serious: issues[1], moderate: issues[2], minor: issues[3] } },
    changes: changes && { comparedScanId: null, new: changes[0], reopened: changes[1], fixed: changes[2] },
    ...overrides,
  }
}

/** Five scans of the example project: the first with nothing to compare with, the third stopped early. */
export function exampleTrend(points?: TrendPoint[]): ProjectTrend {
  const list = points ?? [
    trendPoint(10, 42, [2, 1, 3, 1], null),
    trendPoint(14, 50, [1, 2, 2, 1], [1, 0, 2]),
    trendPoint(18, 55, [1, 1, 2, 1], null, { status: 'cancelled', checkedPages: 1 }),
    trendPoint(22, 58, [1, 1, 1, 0], [0, 1, 3], { trigger: 'scheduled' }),
    trendPoint(26, 62, [0, 1, 1, 0], [0, 0, 1], { mode: 'page', checkedPages: 1 }),
  ]
  return { projectId: project.id, from: null, to: null, scoreVersion: 1, total: list.length, points: list }
}

/** A Turkish report of the completed scan, ready to download. */
export function readyReport(overrides: Partial<ScanReport> = {}): ScanReport {
  return {
    id: '0193b0e0-0000-7000-8000-0000000000e1',
    scanId: completedScan.id,
    language: 'tr',
    status: 'ready',
    detail: 'full',
    includeSummary: false,
    createdAt: '2026-12-01T10:05:00Z',
    finishedAt: '2026-12-01T10:05:03Z',
    issueCount: 2,
    htmlBytes: 30 * 1024,
    pdfBytes: 2.5 * 1024 * 1024,
    htmlMilliseconds: 12,
    pdfMilliseconds: 150,
    ...overrides,
  }
}

function respond(status: number, body?: unknown): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

/** A small part of the API's checks, enough to exercise server-side field errors. */
function validateProject(body: ProjectInput): Record<string, string[]> | undefined {
  const errors: Record<string, string[]> = {}
  if (!body.name?.trim()) {
    errors.name = ['Enter a name.']
  }
  if (!/^https?:\/\/[^\s]+$/.test(body.baseUrl ?? '') || body.baseUrl.includes('@')) {
    errors.baseUrl = ['Enter a full http or https address.']
  }
  if (body.settings.maxPages > 10000) {
    errors['settings.maxPages'] = ['Enter a whole number from 1 to 10000.']
  }
  return Object.keys(errors).length > 0 ? errors : undefined
}

/** The people issues can be assigned to: those set, or the signed-in user and a teammate. */
function assigneesOf(state: FakeApi): IssueUser[] {
  return state.assignees ?? [...(state.user ? [{ id: state.user.id, email: state.user.email }] : []), teammate]
}

/** Replaces `fetch` with an in-memory version of the API. */
export function installFakeApi(state: FakeApi) {
  /** Project names are unique whatever the case, as in the API. */
  /** The team a project request names: a team's id, or `none` (or nothing) for a general project. */
  const teamOf = (id: unknown) => {
    const team = (state.teams ?? []).find((candidate) => candidate.id === id)
    return team ? { id: team.id, name: team.name } : null
  }
  const nameTaken = (name: unknown, except?: string) =>
    typeof name === 'string' &&
    state.projects.some((p) => p.id !== except && p.name.trim().toLowerCase() === name.trim().toLowerCase())

  const handler = async (input: RequestInfo | URL, init?: RequestInit) => {
    const address = new URL(typeof input === 'string' ? input : input.toString(), 'http://localhost')
    const path = address.pathname
    const method = (init?.method ?? 'GET').toUpperCase()
    const body = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined
    state.calls.push({ method, path: path + address.search, body })

    if (path === '/api/session') {
      const sso = state.sso ?? noSingleSignOn()
      const saml = state.saml ?? noSaml()
      const ldap = state.ldap ?? noLdap()
      return respond(200, {
        setupRequired: state.setupRequired,
        user: state.user,
        signIn: {
          local: !sso.localSignInDisabled && !saml.localSignInDisabled && !ldap.localSignInDisabled,
          singleSignOn: sso.configured && sso.enabled,
          saml: saml.configured && saml.enabled,
          ldap: ldap.configured && ldap.enabled,
        },
      })
    }

    if (path === '/api/setup' && method === 'POST') {
      if (!state.setupRequired) {
        return respond(409, { title: 'Setup has already been completed.' })
      }
      state.setupRequired = false
      state.user = { ...user, email: body.email }
      return respond(201, state.user)
    }

    if (path === '/api/auth/login' && method === 'POST') {
      if (state.sso?.localSignInDisabled || state.saml?.localSignInDisabled || state.ldap?.localSignInDisabled) {
        return respond(409, { code: 'localSignInDisabled' })
      }
      if (body.email === user.email && body.password === state.password) {
        state.user = user
        return respond(200, user)
      }
      return respond(401, { title: 'Sign-in failed.' })
    }

    if (path === '/api/auth/ldap/login' && method === 'POST') {
      if (!state.ldap?.configured || !state.ldap.enabled) return respond(409, { code: 'notConfigured' })
      if (body.userName === 'down') return respond(503, { code: 'directoryUnavailable' })
      if (!body.password || state.ldapUsers?.[body.userName] !== body.password) return respond(401, { title: 'Sign-in failed.' })
      if (body.userName === 'stranger') return respond(403, { code: 'noAccount' })
      if (body.userName === 'nomail') return respond(403, { code: 'emailMissing' })
      state.user = user
      return respond(200, user)
    }

    if (path === '/api/appearance' && method === 'GET') {
      return respond(200, state.appearance)
    }

    if (path === '/api/invitations/lookup' && method === 'POST') {
      const found = state.invitations?.[body.token]
      return found ? respond(200, found) : respond(404)
    }

    if (path === '/api/invitations/accept' && method === 'POST') {
      const found = state.invitations?.[body.token]
      if (!found) {
        return respond(404)
      }
      if (typeof body.password !== 'string' || body.password.length < 12) {
        return respond(400, { errors: { password: ['Passwords must be at least 12 characters.'] } })
      }
      delete state.invitations![body.token]
      state.user = { id: '0193b0e0-0000-7000-8000-0000000000f1', email: found.email, role: found.role, hasPassword: true }
      return respond(200, state.user)
    }

    if (path === '/api/digest/unsubscribe' && method === 'POST') {
      if (body.token !== 'valid-token') {
        return respond(400, { title: 'The link is not valid.' })
      }
      state.unsubscribed = (state.unsubscribed ?? 0) + 1
      return respond(204)
    }

    if (!state.user) {
      return respond(401)
    }

    if (path === '/api/teams/overview' && method === 'GET') {
      return respond(200, state.teamOverview ?? {
        teams: (state.teams ?? []).map((team) => ({
          teamId: team.id, name: team.name, projects: team.projects, scoredProjects: 0, averageScore: null, lowestScore: null,
          openIssues: { critical: 0, serious: 0, moderate: 0, minor: 0 }, openTotal: 0,
        })),
        general: {
          teamId: null, name: null, projects: state.projects.length, scoredProjects: 0, averageScore: null, lowestScore: null,
          openIssues: { critical: 0, serious: 0, moderate: 0, minor: 0 }, openTotal: 0,
        },
      })
    }

    if (path === '/api/teams' && method === 'GET') {
      return respond(200, state.teams ?? [])
    }

    if (path === '/api/teams' && method === 'POST') {
      const name = String(body.name ?? '').trim()
      if (!name) {
        return respond(400, { errors: { name: ['Enter a name.'] } })
      }
      if ((state.teams ?? []).some((team) => team.name.toLowerCase() === name.toLowerCase())) {
        return respond(409, { code: 'teamNameTaken' })
      }
      const created: Team = {
        id: `0193b0e0-0000-7000-8000-0000000007${String((state.teams?.length ?? 0) + 10).padStart(2, '0')}`,
        name,
        singleSignOnGroup: body.singleSignOnGroup ?? null,
        singleSignOnRole: body.singleSignOnRole ?? 'member',
        projects: 0,
        members: [],
        createdAt: '2026-12-07T10:00:00Z',
      }
      state.teams = [...(state.teams ?? []), created]
      return respond(201, created)
    }

    const teamMember = /^\/api\/teams\/([^/]+)\/members\/([^/]+)$/.exec(path)
    if (teamMember) {
      const team = (state.teams ?? []).find((candidate) => candidate.id === teamMember[1])
      const member = (state.users ?? []).find((candidate) => candidate.id === teamMember[2])
      if (!team || !member) {
        return respond(404)
      }
      team.members = team.members.filter((existing) => existing.userId !== member.id)
      if (method === 'PUT') {
        team.members.push({ userId: member.id, email: member.email, role: body.role as TeamRole, fromSingleSignOn: false, disabled: false })
      }
      return respond(200, team)
    }

    const teamAction = /^\/api\/teams\/([^/]+)$/.exec(path)
    if (teamAction) {
      const team = (state.teams ?? []).find((candidate) => candidate.id === teamAction[1])
      if (!team) {
        return respond(404)
      }
      if (method === 'DELETE') {
        if (team.projects > 0) {
          return respond(409, { code: 'teamHasProjects' })
        }
        state.teams = state.teams!.filter((candidate) => candidate.id !== team.id)
        return respond(204)
      }
      team.name = String(body.name ?? team.name)
      team.singleSignOnGroup = body.singleSignOnGroup ?? null
      team.singleSignOnRole = body.singleSignOnRole ?? 'member'
      return respond(200, team)
    }

    if (path === '/api/users' && method === 'GET') {
      return respond(200, state.users ?? [])
    }

    if (path === '/api/users' && method === 'POST') {
      if ((state.users ?? []).some((u) => u.email === body.email)) {
        return respond(400, { errors: { email: ['This e-mail address already has an account.'] } })
      }
      const created: UserSummary = {
        id: `0193b0e0-0000-7000-8000-${String((state.users?.length ?? 0) + 100).padStart(12, '0')}`,
        email: body.email,
        role: body.role,
        status: 'invited',
        createdAt: '2026-12-05T10:00:00Z',
        disabledAt: null,
        invitationExpiresAt: '2026-12-12T10:00:00Z',
        isYou: false,
      }
      state.users = [...(state.users ?? []), created]
      state.securityEvents = [
        { id: (state.securityEvents?.length ?? 0) + 1, at: '2026-12-05T10:00:00Z', kind: 'userInvited', actorEmail: state.user.email, targetEmail: body.email, projectId: null, detail: body.role },
        ...(state.securityEvents ?? []),
      ]
      return respond(201, state.mailConfigured
        ? { user: created, mailed: true, link: null, mailError: null }
        : { user: created, mailed: false, link: 'http://localhost/invite#secret-link', mailError: null })
    }

    const userAction = /^\/api\/users\/([^/]+)(?:\/(role|disable|enable|invitation))?$/.exec(path)
    if (userAction) {
      const target = (state.users ?? []).find((u) => u.id === userAction[1])
      if (!target) {
        return respond(404)
      }
      const owners = (state.users ?? []).filter((u) => u.role === 'owner' && u.status === 'active')
      const lastOwner = target.role === 'owner' && target.status === 'active' && owners.length === 1
      const action = userAction[2]
      if (action === 'role' && method === 'PUT') {
        if (lastOwner && body.role !== 'owner') {
          return respond(409, { title: 'Last owner.', code: 'lastOwner' })
        }
        target.role = body.role
        return respond(200, target)
      }
      if (action === 'disable' && method === 'POST') {
        if (lastOwner) {
          return respond(409, { title: 'Last owner.', code: 'lastOwner' })
        }
        target.status = 'disabled'
        return respond(200, target)
      }
      if (action === 'enable' && method === 'POST') {
        target.status = 'active'
        return respond(200, target)
      }
      if (action === 'invitation' && method === 'POST') {
        return respond(200, { user: target, mailed: false, link: 'http://localhost/invite#renewed-link', mailError: null })
      }
      if (!action && method === 'DELETE') {
        if (lastOwner) {
          return respond(409, { title: 'Last owner.', code: 'lastOwner' })
        }
        state.users = state.users!.filter((u) => u.id !== target.id)
        return respond(204)
      }
    }

    if (path === '/api/security-events' && method === 'GET') {
      return respond(200, state.securityEvents ?? [])
    }

    if (path.startsWith('/api/audit-log')) {
      if (state.user && state.user.role !== 'admin' && state.user.role !== 'owner') {
        return respond(403, { title: 'Your role does not allow this.', code: 'role' })
      }
      const entries = state.auditLog ?? []
      if (path === '/api/audit-log' && method === 'GET') {
        const actor = address.searchParams.get('actor')
        const kinds = address.searchParams.get('kind')?.split(',')
        const filtered = entries.filter((e) => (!actor || e.actorEmail === actor) && (!kinds || kinds.includes(e.kind)))
        const page = Number(address.searchParams.get('page') ?? 1)
        return respond(200, { items: filtered.slice((page - 1) * 2, page * 2), total: filtered.length, page, pageSize: 2 })
      }
      if (path === '/api/audit-log/actors') {
        return respond(200, [...new Set(entries.map((e) => e.actorEmail).filter(Boolean))].sort())
      }
      if (path === '/api/audit-log/settings' && method === 'GET') {
        return respond(200, state.auditLogSettings ?? { keepDays: 365, storeIpAddresses: true })
      }
      if (path === '/api/audit-log/settings' && method === 'PUT') {
        const next = body as AuditLogSettings
        if (next.keepDays < 30 || next.keepDays > 3650) {
          return respond(400, { errors: { keepDays: ['Enter a whole number from 30 to 3650.'] } })
        }
        state.auditLogSettings = next
        return respond(200, next)
      }
    }

    if (path.startsWith('/api/storage') || /^\/api\/projects\/[\w-]+\/(retention|scans)$/.test(path)) {
      const answer = storageRoute(state, method, path, body)
      if (answer) {
        return respond(answer.status, answer.body)
      }
    }

    if (path === '/api/report-sharing' && method === 'GET') {
      return respond(200, state.reportSharing ?? { enabled: true, defaultDays: 30, maxDays: 365 })
    }

    const shareCreate = /^\/api\/(reports|audit-reports)\/([\w-]+)\/shares$/.exec(path)
    if (shareCreate && method === 'POST') {
      const [, type, reportId] = shareCreate
      if (state.reportSharing && !state.reportSharing.enabled) return respond(409, { code: 'sharingDisabled' })
      const days = body?.expiresInDays ?? 30
      if (days < 1 || days > 365) return respond(400, { errors: { expiresInDays: ['Choose from 1 to 365 days.'] } })
      if (body?.password && body.password.length < 8) return respond(400, { errors: { password: ['Too short.'] } })
      const scanId = Object.entries(state.reports).find(([, items]) => items.some((report) => report.id === reportId))?.[0]
      const scan = state.scans.find((item) => item.id === scanId)
      const report = scanId ? state.reports[scanId]!.find((item) => item.id === reportId) : undefined
      const now = new Date('2026-12-05T10:00:00Z')
      const share: ReportShare = {
        id: `0193b0e0-0000-7000-8000-${String((state.reportShares?.length ?? 0) + 1).padStart(12, '0')}`,
        projectId: scan?.projectId ?? state.projects[0]?.id ?? '',
        kind: type === 'reports' ? 'scan' : 'audit',
        reportId: reportId!,
        scanId: scanId ?? null,
        auditId: null,
        title: scan?.url ?? 'Audit',
        language: report?.language ?? 'en',
        reportCreatedAt: report?.createdAt ?? now.toISOString(),
        createdBy: state.user?.email ?? null,
        createdAt: now.toISOString(),
        expiresAt: new Date(now.getTime() + days * 86_400_000).toISOString(),
        lastAccessedAt: null,
        accessCount: 0,
        hasPassword: Boolean(body?.password),
      }
      ;(state.reportShares ??= []).push(share)
      const secret = 'q'.repeat(43)
      return respond(201, { share, path: `/shared/${secret}`, url: `https://eqlio.example.org/shared/${secret}` })
    }

    const shareList = /^\/api\/projects\/([\w-]+)\/report-shares$/.exec(path)
    if (shareList && method === 'GET') {
      const items = (state.reportShares ?? []).filter((share) => share.projectId === shareList[1] && !share.revoked)
      return respond(200, { enabled: state.reportSharing?.enabled ?? true, items })
    }

    const shareRevoke = /^\/api\/report-shares\/([\w-]+)$/.exec(path)
    if (shareRevoke && method === 'DELETE') {
      const share = state.reportShares?.find((item) => item.id === shareRevoke[1])
      if (!share) return respond(404)
      share.revoked = true
      return respond(204)
    }

    if (path.startsWith('/api/report-branding') || /^\/api\/projects\/[\w-]+\/report-logo$/.test(path)) {
      state.reportBranding ??= { organisationName: null, logo: null }
      state.projectLogos ??= {}
      const projectId = /^\/api\/projects\/([\w-]+)\/report-logo$/.exec(path)?.[1]
      const current = projectId ? (state.projectLogos[projectId] ?? null) : state.reportBranding.logo
      const store = (logo: ReportLogo | null) => {
        if (projectId) {
          if (logo) state.projectLogos![projectId] = logo
          else delete state.projectLogos![projectId]
        } else {
          state.reportBranding!.logo = logo
        }
      }
      if (path === '/api/report-branding' && method === 'GET') {
        return respond(200, { ...state.reportBranding, color: '#3b3fd8' })
      }
      if (path === '/api/report-branding' && method === 'PUT') {
        state.reportBranding.organisationName = body.organisationName || null
        return respond(200, { ...state.reportBranding, color: '#3b3fd8' })
      }
      if (method === 'GET') {
        return current ? respond(200, current) : respond(404)
      }
      if (method === 'DELETE') {
        store(null)
        return respond(204)
      }
      if (method === 'PUT') {
        const errors: Record<string, string[]> = {}
        if (!body.file && !current) errors.file = ['Upload the logo as a PNG or SVG file.']
        if (body.file && !/^data:image\/(png|svg\+xml);base64,/.test(body.file)) errors.file = ['Upload the logo as a PNG or SVG file.']
        if (!body.altText?.trim()) errors.altText = ['Enter a text alternative.']
        if (Object.keys(errors).length) return respond(400, { errors })
        const logo: ReportLogo = {
          file: body.file ?? current!.file,
          contentType: (body.file ?? current!.file).startsWith('data:image/png') ? 'image/png' : 'image/svg+xml',
          altText: body.altText.trim(),
          updatedAt: '2026-12-05T10:00:00Z',
        }
        store(logo)
        return respond(200, logo)
      }
    }

    if (path === '/api/appearance' && method === 'PUT') {
      if (body.palette === 'custom' && !/^#[0-9a-f]{6}$/.test(body.customColor ?? '')) {
        return respond(400, { errors: { customColor: ['Enter a colour as #rrggbb.'] } })
      }
      state.appearance = { palette: body.palette, customColor: body.palette === 'custom' ? body.customColor : null }
      return respond(200, state.appearance)
    }

    if (path === '/api/auth/logout' && method === 'POST') {
      state.user = null
      return respond(204)
    }

    if (path === '/api/auth/password' && method === 'POST') {
      if (body.currentPassword !== state.password) {
        return respond(400, { errors: { currentPassword: ['Incorrect password.'] } })
      }
      state.password = body.newPassword
      return respond(204)
    }

    if (path === '/api/ai' && method === 'GET') {
      return respond(200, state.ai)
    }

    if (path === '/api/ai/status' && method === 'GET') {
      const tasks = Object.fromEntries(state.ai.tasks.map((task) => [task.task, task.providerId !== null]))
      return respond(200, { enabled: state.ai.enabled, tasks })
    }

    const scanSummary = /^\/api\/scans\/([^/]+)\/summary$/.exec(path)
    if (scanSummary) {
      if (!state.details[scanSummary[1]!]) {
        return respond(404)
      }
      const stored = (state.summaries ??= {})[scanSummary[1]!] ??= []
      const model = state.ai.tasks.find((task) => task.task === 'summary')?.model ?? null
      const lang = method === 'GET' ? (address.searchParams.get('lang') ?? 'en') : (body?.lang ?? 'en')
      if (method === 'GET') {
        return respond(200, {
          enabled: model !== null,
          model,
          summary: stored.find((summary) => summary.language === lang) ?? null,
          languages: stored.map((summary) => summary.language).sort(),
        })
      }
      if (model === null) {
        return respond(409, { code: 'notConfigured' })
      }
      const answer = state.summaryAnswer ?? 'Most important issues\nContrast is too low on 2 pages.'
      if (typeof answer !== 'string') {
        return respond(answer.status, { code: answer.code })
      }
      const summary: ScanAiSummary = { language: lang, text: answer, model, attempts: 1, createdAt: '2026-12-05T09:00:00Z' }
      stored.splice(0, stored.length, ...stored.filter((item) => item.language !== lang), summary)
      return respond(200, summary)
    }

    const scanLinks = /^\/api\/scans\/([^/]+)\/links$/.exec(path)
    if (scanLinks && method === 'GET') {
      const list = state.links?.[scanLinks[1]!]
      if (!list) return respond(404)
      const status = address.searchParams.get('status')
      const scope = address.searchParams.get('scope')
      const links = list.links.filter(
        (l) => (!status || l.status === status) && (!scope || l.external === (scope === 'external')),
      )
      return respond(200, { ...list, total: links.length, links })
    }

    const documents = /^\/api\/scans\/([^/]+)\/documents$/.exec(path)
    if (documents && method === 'GET') {
      const list = state.documents?.[documents[1]!]
      if (!list) return respond(404)
      const type = address.searchParams.get('type')
      return respond(200, { ...list, documents: list.documents.filter((d) => !type || d.type === type) })
    }

    const audioRoute = /^\/api\/projects\/([^/]+)\/audio-versions(?:\/([^/]+))?(?:\/(audio|shares))?$/.exec(path)
    if (audioRoute) {
      const [, projectId, second, action] = audioRoute
      if (!state.projects.some((p) => p.id === projectId)) return respond(404)
      state.audioVersions ??= {}
      const versions = (state.audioVersions[projectId!] ??= [])
      const speech = state.audioSpeech ?? { configured: false, engine: null, host: null, languages: [], anyLanguage: false }
      const summary = (v: AudioVersion) => ({
        id: v.id, title: v.title, language: v.language, source: v.source, fileName: v.fileName, sections: v.sections.length,
        characters: v.sections.reduce((sum, x) => sum + x.text.length, 0), confirmed: v.confirmed, audioStatus: v.audioStatus,
        createdBy: v.createdBy, createdAt: v.createdAt, updatedAt: v.updatedAt,
      })
      const add = (created: AudioVersion) => {
        versions.unshift(created)
        return respond(201, created)
      }
      if (!second && method === 'GET') {
        return respond(200, { items: versions.map(summary), maxBytes: 50 * 1024 * 1024, speech, sharingEnabled: state.reportSharing?.enabled ?? true })
      }
      if (!second && method === 'POST') {
        const form = init?.body as FormData
        const file = form.get('file') as File | null
        if (!file) return respond(400, { errors: { file: ['Choose a document.'] } })
        if (file.name.includes('scan')) return respond(409, { code: 'scanned' })
        return add(audioVersion({
          id: `av-${versions.length + 1}`,
          projectId: projectId!,
          title: (form.get('title') as string | null) || 'Annual report',
          language: (form.get('language') as string | null) || 'en',
          fileName: file.name,
          imageOnlyPages: file.name.includes('partial') ? [3, 4] : [],
        }))
      }
      if (second === 'text' && method === 'POST') {
        if (!body.text?.trim()) return respond(400, { errors: { text: ['Enter the text.'] } })
        return add(audioVersion({
          id: `av-${versions.length + 1}`,
          projectId: projectId!,
          title: body.title || String(body.text).split('\n')[0]!.replace(/^#+\s*/, ''),
          language: body.language || 'en',
          source: body.format ?? 'text',
          fileName: null,
          sections: [{ heading: null, level: 1, text: String(body.text) }],
        }))
      }
      const version = versions.find((v) => v.id === second)
      if (!version) return respond(404)
      if (action === 'shares' && method === 'POST') {
        if (!version.confirmed) return respond(409, { code: 'notConfirmed' })
        const now = new Date('2026-12-05T10:00:00Z')
        const share: ReportShare = {
          id: `0193b0e0-0000-7000-8000-${String((state.reportShares?.length ?? 0) + 1).padStart(12, '0')}`,
          projectId: projectId!,
          kind: 'audioVersion',
          reportId: version.id,
          scanId: null,
          auditId: null,
          title: version.title,
          language: version.language,
          reportCreatedAt: version.updatedAt,
          createdBy: state.user?.email ?? null,
          createdAt: now.toISOString(),
          expiresAt: new Date(now.getTime() + (body?.expiresInDays ?? 30) * 86_400_000).toISOString(),
          lastAccessedAt: null,
          accessCount: 0,
          hasPassword: Boolean(body?.password),
        }
        ;(state.reportShares ??= []).push(share)
        const secret = 'a'.repeat(43)
        return respond(201, { share, path: `/shared/${secret}`, url: `https://eqlio.example.org/shared/${secret}` })
      }
      if (action === 'audio' && method === 'POST') {
        if (!speech.configured) return respond(409, { code: 'notConfigured' })
        Object.assign(version, { audioStatus: 'pending', audioError: null })
        return respond(202, version)
      }
      if (action === 'audio' && method === 'DELETE') {
        Object.assign(version, { audioStatus: 'none', audioVoice: null, audioBytes: 0, audioError: null })
        return respond(200, version)
      }
      if (method === 'GET') return respond(200, version)
      if (method === 'PUT') {
        if (!String(body.title ?? '').trim()) return respond(400, { errors: { title: ['Enter a title.'] } })
        const changed = JSON.stringify(body.sections) !== JSON.stringify(version.sections.map((x) => ({ heading: x.heading, level: x.level, text: x.text })))
        Object.assign(version, { title: body.title, language: body.language, sections: body.sections, confirmed: body.confirmed })
        if (changed && version.audioStatus !== 'none') Object.assign(version, { audioStatus: 'none', audioVoice: null, audioBytes: 0 })
        return respond(200, version)
      }
      if (method === 'DELETE') {
        state.audioVersions[projectId!] = versions.filter((v) => v !== version)
        return respond(204)
      }
    }

    const contentRoute = /^\/api\/projects\/([^/]+)\/content-pages(?:\/([^/]+))?(?:\/(qr))?$/.exec(path)
    if (contentRoute) {
      const [, projectId, pageId, action] = contentRoute
      if (!state.projects.some((p) => p.id === projectId)) return respond(404)
      state.contentPages ??= {}
      const pages = (state.contentPages[projectId!] ??= [])
      const audioVersions = (state.audioVersions?.[projectId!] ?? []).map((v) => ({ id: v.id, title: v.title, language: v.language, confirmed: v.confirmed }))
      const signLanguageVideos = (state.signLanguage?.[projectId!]?.videos ?? []).map((v) => ({ id: v.id, title: v.title, language: v.language }))
      const check = (input: Record<string, unknown>) => {
        const errors: Record<string, string[]> = {}
        if (!String(input.title ?? '').trim()) errors.title = ['Enter a title.']
        const hasText = Boolean(String(input.easyReadText ?? '').trim() || String(input.fullText ?? '').trim())
        if (!input.audioVersionId && !input.signLanguageVideoId && !hasText) errors.alternatives = ['Offer at least one version.']
        return errors
      }
      const apply = (page: ContentPage, input: Record<string, unknown>) => {
        const confirmed = audioVersions.some((v) => v.id === input.audioVersionId && v.confirmed)
        const easy = String(input.easyReadText ?? '').trim()
        const full = String(input.fullText ?? '').trim()
        Object.assign(page, {
          title: String(input.title).trim(),
          language: String(input.language),
          audioVersionId: (input.audioVersionId as string | null) ?? null,
          signLanguageVideoId: (input.signLanguageVideoId as string | null) ?? null,
          easyReadText: easy || null,
          fullText: full || null,
          largePrint: Boolean(input.largePrint),
          indexable: Boolean(input.indexable),
          updatedAt: '2026-12-16T10:00:00Z',
        })
        page.alternatives = [
          ...(confirmed ? (['audio'] as const) : []),
          ...(page.signLanguageVideoId ? (['signLanguage'] as const) : []),
          ...(easy ? (['easyRead'] as const) : []),
          ...(full ? (['fullText'] as const) : []),
          ...(page.largePrint && (easy || full) ? (['largePrint'] as const) : []),
        ]
      }
      if (!pageId && method === 'GET') {
        return respond(200, { items: pages, baseUrl: 'https://access.example.org', baseSource: 'contentPages', audioVersions, signLanguageVideos })
      }
      if (!pageId && method === 'POST') {
        const errors = check(body)
        if (Object.keys(errors).length) return respond(400, { errors })
        const slug = body.unguessable ? 'a'.repeat(26) : `abcd${String(pages.length + 2).padStart(4, '2')}`
        const page = contentPage({ id: `cp-${pages.length + 1}`, slug, path: `/c/${slug}`, address: `https://access.example.org/c/${slug}` })
        apply(page, body)
        pages.unshift(page)
        return respond(201, page)
      }
      const page = pages.find((p) => p.id === pageId)
      if (!page) return respond(404)
      if (action === 'qr') {
        const caption = address.searchParams.get('caption') ?? ''
        const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 33 33"><title>QR code: ${caption} ${page.address}</title></svg>`
        return new Response(svg, { status: 200, headers: { 'Content-Type': 'image/svg+xml' } })
      }
      if (method === 'GET') return respond(200, page)
      if (method === 'PUT') {
        const errors = check(body)
        if (Object.keys(errors).length) return respond(400, { errors })
        apply(page, body)
        return respond(200, page)
      }
      if (method === 'DELETE') {
        state.contentPages[projectId!] = pages.filter((p) => p !== page)
        return respond(204)
      }
    }

    const signLibrary = /^\/api\/projects\/([^/]+)\/sign-language(?:\/([^/]+))?(?:\/bindings(?:\/(\d+))?)?$/.exec(path)
    if (signLibrary) {
      const [, projectId, videoId, bindingId] = signLibrary
      if (!state.projects.some((p) => p.id === projectId)) return respond(404)
      state.signLanguage ??= {}
      const library = (state.signLanguage[projectId!] ??= signLanguageLibrary({ videos: [] }))
      const video = videoId ? library.videos.find((v) => v.id === videoId) : undefined
      if (!videoId && method === 'GET') return respond(200, library)
      if (!videoId && method === 'POST') {
        const form = init?.body as FormData
        const file = form.get('file') as File | null
        if (!file || !['video/mp4', 'video/webm'].includes(file.type)) return respond(400, { errors: { file: ['Use an MP4 or WebM video.'] } })
        const created = signLanguageVideo({
          id: `sv-${library.videos.length + 1}`,
          title: String(form.get('title')),
          language: String(form.get('language')),
          interpreter: (form.get('interpreter') as string | null) || null,
          transcript: String(form.get('transcript')),
          fileName: file.name,
          contentType: file.type as SignLanguageVideo['contentType'],
          fileSize: file.size,
          bindings: [],
        })
        library.videos.unshift(created)
        return respond(201, created)
      }
      if (!video) return respond(404)
      if (path.endsWith('/bindings') && method === 'POST') {
        if (!/^https?:\/\//.test(body.url)) return respond(400, { errors: { url: ['Enter a full http or https address.'] } })
        if (video.bindings.some((b) => b.kind === body.kind && b.url === body.url)) return respond(400, { errors: { url: ['The video is already bound there.'] } })
        video.bindings.push({ id: video.bindings.length + 100, kind: body.kind, url: body.url, selector: body.selector ?? null, heading: body.heading ?? null })
        return respond(201, video)
      }
      if (bindingId && method === 'DELETE') {
        video.bindings = video.bindings.filter((b) => b.id !== Number(bindingId))
        return respond(200, video)
      }
      if (method === 'PUT') {
        Object.assign(video, { title: body.title, language: body.language, interpreter: body.interpreter || null, transcript: body.transcript })
        return respond(200, video)
      }
      if (method === 'DELETE') {
        library.videos = library.videos.filter((v) => v !== video)
        return respond(204)
      }
    }

    const contrastColors = /^\/api\/projects\/([^/]+)\/contrast-colors$/.exec(path)
    if (contrastColors && method === 'GET') {
      if (!state.projects.some((p) => p.id === contrastColors[1])) return respond(404)
      return respond(200, state.contrastColors?.[contrastColors[1]!] ?? { scanId: null, scanCreatedAt: null, pairs: [] })
    }

    const media = /^\/api\/scans\/([^/]+)\/media$/.exec(path)
    if (media && method === 'GET') {
      const list = state.media?.[media[1]!]
      if (!list) return respond(404)
      const kind = address.searchParams.get('kind')
      return respond(200, { ...list, media: list.media.filter((m) => !kind || m.kind === kind) })
    }

    const altText = /^\/api\/scans\/([^/]+)\/alt-text$/.exec(path)
    if (altText && method === 'GET') {
      const list = state.altText?.[altText[1]!]
      return list ? respond(200, list) : respond(404)
    }

    if (altText && method === 'POST') {
      const list = state.altText?.[altText[1]!]
      if (!list) return respond(404)
      if (!list.enabled) return respond(409, { code: 'notConfigured' })
      const request = body as { items?: { pageId: number; selector: string }[]; all?: boolean; confirmSignedIn: boolean }
      if (list.signInRequired && !request.confirmSignedIn) return respond(409, { code: 'signInConfirmationRequired' })
      const targets = list.images.filter(
        (image) => (request.all ? !image.suggestion || image.suggestion.status === 'failed' : request.items?.some((item) => item.pageId === image.pageId && item.selector === image.selector)),
      )
      for (const image of targets) {
        image.suggestion = {
          id: `0193a000-0000-7000-8000-${String(list.images.indexOf(image)).padStart(12, '0')}`,
          status: 'queued',
          error: null,
          language: image.pageLanguage ?? 'en',
          role: null,
          suggestedAlt: null,
          longDescription: null,
          note: null,
          model: null,
          review: 'draft',
          approvedAlt: null,
          reviewedAt: null,
          hasImage: false,
          updatedAt: '2026-12-05T09:00:00Z',
        }
      }
      return respond(202, { queued: targets.length, skipped: 0 })
    }

    const aiReview = /^\/api\/scans\/([^/]+)\/ai-review(\/plan)?$/.exec(path)
    if (aiReview) {
      const overview = state.aiReview?.[aiReview[1]!]
      if (!overview) return respond(404)
      if (method === 'GET') return respond(200, overview)
      const request = body as { kinds: string[]; auditId: string | null; confirmSignedIn?: boolean }
      const pages = request.auditId ? (overview.audits.find((a) => a.id === request.auditId)?.pages ?? 0) : overview.pages
      const plan = {
        pages,
        requests: pages * request.kinds.length,
        byKind: Object.fromEntries(request.kinds.map((kind) => [kind, pages])),
        estimatedInputTokens: pages * request.kinds.length * 2000,
      }
      if (aiReview[2]) return respond(200, plan)
      if (overview.signInRequired && !request.confirmSignedIn) return respond(409, { code: 'signInConfirmationRequired' })
      overview.runs.unshift({
        id: '0193a000-0000-7000-8000-00000000a1a2',
        status: 'reading',
        kinds: request.kinds as AiReviewOverview['runs'][number]['kinds'],
        auditId: request.auditId,
        pages,
        pagesDone: 0,
        pagesFailed: 0,
        requestsPlanned: plan.requests,
        requestsSent: 0,
        createdAt: '2026-12-10T11:00:00Z',
        updatedAt: '2026-12-10T11:00:00Z',
      })
      return respond(202, plan)
    }

    const aiReviewFinding = /^\/api\/ai-review\/findings\/(\d+)\/(status|issue)$/.exec(path)
    if (aiReviewFinding) {
      for (const overview of Object.values(state.aiReview ?? {})) {
        const index = overview.findings.findIndex((f) => f.id === Number(aiReviewFinding[1]))
        if (index < 0) continue
        const finding = overview.findings[index]!
        if (finding.status === 'accepted') return respond(409, { code: 'recorded' })
        if (aiReviewFinding[2] === 'status') {
          overview.findings[index] = { ...finding, status: (body as { status: 'open' | 'dismissed' }).status }
          return respond(200, overview.findings[index])
        }
        overview.findings[index] = { ...finding, status: 'accepted', issueId: 77 }
        return respond(201, { issueId: 77, finding: overview.findings[index] })
      }
      return respond(404)
    }

    if (path === '/api/ai/review') {
      state.aiReviewSettings ??= { altText: true, links: true, headings: true, plainLanguage: true }
      if (method === 'PUT') state.aiReviewSettings = body as AiReviewSettings
      return respond(200, state.aiReviewSettings)
    }

    const altReview = /^\/api\/alt-text\/([^/]+)\/review$/.exec(path)
    if (altReview && method === 'PUT') {
      const request = body as { review: AltTextReview; alt?: string }
      for (const list of Object.values(state.altText ?? {})) {
        const image = list.images.find((i) => i.suggestion?.id === altReview[1])
        if (image?.suggestion) {
          image.suggestion = {
            ...image.suggestion,
            review: request.review,
            approvedAlt: request.review === 'approved' ? (request.alt ?? image.suggestion.suggestedAlt ?? '').trim() : null,
            reviewedAt: request.review === 'draft' ? null : '2026-12-05T10:00:00Z',
          }
          return respond(200, image.suggestion)
        }
      }
      return respond(404)
    }

    const assistantPath = /^\/api\/projects\/([^/]+)\/assistant\/(questions|conversations)(?:\/([^/]+))?$/.exec(path)
    if (assistantPath) {
      const [, , kind, conversationId] = assistantPath
      const conversations = (state.assistantConversations ??= [])
      if (kind === 'questions' && method === 'POST') {
        const answer = state.assistant ?? { status: 409, body: { code: 'notConfigured' } }
        if ('status' in answer) {
          return respond(answer.status, answer.body)
        }
        const done = answer.lines.find((line) => (line as { type?: string }).type === 'done') as
          | { conversation: AssistantConversation; message: AssistantMessage }
          | undefined
        if (done && !conversations.some((c) => c.id === done.conversation.id)) {
          conversations.unshift({ ...done.conversation, messages: [] })
        }
        const text = answer.lines.map((line) => JSON.stringify(line) + '\n').join('')
        return new Response(text, { status: 200, headers: { 'Content-Type': 'application/x-ndjson' } })
      }
      if (!conversationId && method === 'GET') {
        return respond(200, conversations.map(({ messages: _messages, ...conversation }) => conversation))
      }
      if (!conversationId && method === 'DELETE') {
        state.assistantConversations = []
        return respond(204)
      }
      const found = conversations.find((c) => c.id === conversationId)
      if (!found) {
        return respond(404)
      }
      if (method === 'GET') {
        return respond(200, found)
      }
      if (method === 'DELETE') {
        state.assistantConversations = conversations.filter((c) => c.id !== conversationId)
        return respond(204)
      }
    }

    if (path === '/api/ai/assistant') {
      state.assistantSettings ??= { keepDays: 90, dailyRequestsPerUser: null }
      if (method === 'PUT') {
        state.assistantSettings = body as AssistantSettings
      }
      return respond(200, state.assistantSettings)
    }

    if (/^\/api\/issues\/\d+\/(explanation|fix)$/.test(path) && method === 'POST') {
      const answer = path.endsWith('/fix') ? state.fix : state.explanation
      if ('status' in answer) {
        return respond(answer.status, answer.body)
      }
      const body = answer.lines.map((line) => JSON.stringify(line) + '\n').join('')
      return new Response(body, { status: 200, headers: { 'Content-Type': 'application/x-ndjson' } })
    }

    if (path === '/openapi/v1.json' && method === 'GET') {
      return respond(200, openApiDescription)
    }

    if (path === '/api/tokens' && method === 'GET') {
      return respond(200, state.apiTokens)
    }

    if (path === '/api/tokens' && method === 'POST') {
      if (!body.name?.trim()) {
        return respond(400, { errors: { name: ['Enter a name of 1 to 100 characters.'] } })
      }
      const secret = 'eqlio_NewSecretValue0123456789abcdefghijklmnopq'
      const token: ApiToken = {
        id: `0193b0e0-0000-7000-8000-${String(state.apiTokens.length + 0xf2).padStart(12, '0')}`,
        name: body.name.trim(),
        hint: secret.slice(0, 10),
        createdAt: '2026-12-03T09:00:00Z',
        lastUsedAt: null,
        revokedAt: null,
        expiresAt: body.expiresInDays ? new Date(Date.parse('2026-12-03T09:00:00Z') + body.expiresInDays * 86_400_000).toISOString() : null,
        scope: body.scope ?? 'readWrite',
      }
      state.apiTokens.unshift(token)
      return respond(201, { token, secret })
    }

    const tokenMatch = /^\/api\/tokens\/([\w-]+)$/.exec(path)
    if (tokenMatch && method === 'DELETE') {
      const token = state.apiTokens.find((candidate) => candidate.id === tokenMatch[1])
      if (!token) {
        return respond(404)
      }
      token.revokedAt ??= '2026-12-03T10:00:00Z'
      return respond(204)
    }

    if (path === '/api/ai/usage' && method === 'GET') {
      return respond(200, state.aiUsage)
    }

    if (path === '/api/ai/tasks' && method === 'PUT') {
      const errors: Record<string, string[]> = {}
      const changes = body as Record<AiTaskName, { providerId: string; model: string } | null>
      for (const [task, value] of Object.entries(changes)) {
        if (value && !state.ai.providers.some((p) => p.id === value.providerId)) {
          errors[`${task}.providerId`] = ['Choose a provider.']
        }
      }
      if (Object.keys(errors).length > 0) {
        return respond(400, { errors })
      }
      state.ai.tasks = state.ai.tasks.map((task) => {
        const value = changes[task.task]
        return { task: task.task, providerId: value?.providerId ?? null, model: value?.model ?? null }
      })
      state.ai.enabled = state.ai.tasks.some((task) => task.providerId !== null)
      return respond(200, state.ai)
    }

    if (path === '/api/ai/providers' && method === 'POST') {
      if (state.ai.providers.some((p) => p.name.toLowerCase() === String(body.name).toLowerCase())) {
        return respond(400, { errors: { name: ['Another provider has this name.'] } })
      }
      const created: AiProvider = {
        ...aiProvider,
        ...body,
        apiKey: undefined,
        id: `0193b0e0-0000-7000-8000-0000000000e${state.ai.providers.length + 3}`,
        hasApiKey: !!body.apiKey,
      }
      delete (created as Partial<AiProvider & { apiKey: string }>).apiKey
      if (body.apiKey) {
        state.aiKeys[created.id] = body.apiKey
      }
      state.ai.providers = [...state.ai.providers, created]
      return respond(201, created)
    }

    const aiProviderPath = /^\/api\/ai\/providers\/([\w-]+)(\/test)?$/.exec(path)
    if (aiProviderPath) {
      const found = state.ai.providers.find((p) => p.id === aiProviderPath[1])
      if (!found) {
        return respond(404)
      }
      if (aiProviderPath[2] && method === 'POST') {
        return found.kind === 'anthropic'
          ? respond(200, { ok: false, models: null, reply: null, error: 'HTTP 401: invalid x-api-key', durationMs: 120 })
          : respond(200, { ok: true, models: ['bge-m3:latest', 'qwen3:4b-instruct'], reply: null, error: null, durationMs: 40 })
      }
      if (method === 'PUT') {
        const { apiKey, ...rest } = body as { apiKey?: string }
        Object.assign(found, rest)
        if (apiKey === '') {
          found.hasApiKey = false
          delete state.aiKeys[found.id]
        } else if (apiKey) {
          found.hasApiKey = true
          found.apiKeyUnreadable = false
          state.aiKeys[found.id] = apiKey
        }
        return respond(200, found)
      }
      if (method === 'DELETE') {
        state.ai.providers = state.ai.providers.filter((p) => p.id !== found.id)
        state.ai.tasks = state.ai.tasks.map((task) =>
          task.providerId === found.id ? { task: task.task, providerId: null, model: null } : task,
        )
        state.ai.enabled = state.ai.tasks.some((task) => task.providerId !== null)
        return respond(204)
      }
    }

    if (path === '/api/scans' && method === 'GET') {
      return respond(200, state.scans)
    }

    if (path === '/api/projects' && method === 'GET') {
      return respond(200, state.projects.map((p) => {
        const scans = state.scans.filter((scan) => scan.projectId === p.id)
        return { id: p.id, name: p.name, baseUrl: p.baseUrl, scanCount: scans.length, lastScan: scans[0] ?? null, score: p.score ?? null }
      }))
    }

    if (path === '/api/projects' && method === 'POST') {
      const invalid = validateProject(body)
      if (invalid) {
        return respond(400, { errors: invalid })
      }
      if (nameTaken(body.name)) {
        return respond(409, { code: 'projectNameTaken' })
      }
      const { team: chosenTeam, ...fields } = body
      const created: ProjectDetail = {
        ...fields,
        team: teamOf(chosenTeam),
        id: `0193b0e0-0000-7000-8000-0000000000c${state.projects.length + 2}`,
        toolbar: structuredClone(project.toolbar),
        scanCount: 0,
        createdAt: '2026-12-01T10:00:00Z',
        updatedAt: '2026-12-01T10:00:00Z',
      }
      state.projects = [...state.projects, created]
      return respond(201, created)
    }

    const projectIssues = /^\/api\/projects\/([\w-]+)\/issues$/.exec(path)
    if (projectIssues && method === 'GET') {
      return state.projects.some((p) => p.id === projectIssues[1])
        ? respond(200, issueList(state, address.searchParams))
        : respond(404)
    }

    const scanIssues = /^\/api\/scans\/([\w-]+)\/issue-groups$/.exec(path)
    if (scanIssues && method === 'GET') {
      return state.details[scanIssues[1]!] ? respond(200, issueList(state, address.searchParams)) : respond(404)
    }

    const issuePath = /^\/api\/issues\/(\d+)$/.exec(path)
    if (issuePath && method === 'PATCH') {
      const found = state.issueDetails[Number(issuePath[1])]
      if (!found) {
        return respond(404)
      }
      const change = body as { status?: IssueStatus; note?: string; review?: IssueReviewFilter; assignee?: string }
      const people = assigneesOf(state)
      if (change.assignee && change.assignee !== 'none' && !people.some((p) => p.id === change.assignee)) {
        return respond(400, { errors: { assignee: ['Issues can be assigned only to active members, administrators and owners.'] } })
      }
      const fromAssignee = found.state.assignee ?? null
      const toAssignee = change.assignee === undefined ? fromAssignee
        : change.assignee === 'none' ? null : people.find((p) => p.id === change.assignee)!
      const assignmentChanged = (fromAssignee?.id ?? null) !== (toAssignee?.id ?? null)
      const from = found.state.status
      const to = change.status ?? from
      const note = change.note === undefined ? found.state.note : change.note || null
      const noteChanged = note !== found.state.note
      const review = change.review === undefined ? found.state.review : change.review === 'pending' ? null : change.review
      const reviewChanged = review !== found.state.review
      found.state = {
        ...found.state,
        status: to,
        note,
        review,
        assignee: toAssignee,
        reopenedAt: to !== from ? null : found.state.reopenedAt,
        history: [
          {
            fromStatus: from,
            toStatus: to,
            noteChanged,
            note: noteChanged ? note : null,
            reviewChanged,
            review: reviewChanged ? review : null,
            cause: 'manual',
            changedBy: state.user?.email ?? null,
            scanId: null,
            changedAt: '2026-12-02T09:00:00Z',
            assignmentChanged,
            fromAssignee: assignmentChanged ? (fromAssignee?.email ?? null) : null,
            toAssignee: assignmentChanged ? (toAssignee?.email ?? null) : null,
          },
          ...found.state.history,
        ],
      }
      if (reviewChanged) {
        // A problem counts as a failure from now on.
        const kind = review === 'problem' ? 'violation' : 'needsReview'
        found.kind = kind
        state.issues = state.issues.map((issue) => (issue.id === found.id ? { ...issue, kind, review } : issue))
      }
      if (assignmentChanged) {
        state.issues = state.issues.map((issue) => (issue.id === found.id ? { ...issue, assignee: toAssignee } : issue))
      }
      return respond(200, found.state)
    }

    if (path === '/api/issues/assignees' && method === 'GET') {
      return respond(200, assigneesOf(state))
    }

    if (path === '/api/account/notifications') {
      const current = notificationsOf(state)
      if (method === 'PUT') {
        if (typeof body.issues !== 'boolean') {
          return respond(400, { errors: { issues: ['Give true or false.'] } })
        }
        if (body.digestProjects?.some((id: string) => !state.projects.some((p) => p.id === id))) {
          return respond(400, { errors: { digestProjects: ['One of the projects does not exist.'] } })
        }
        state.notificationSettings = {
          ...current,
          issues: body.issues,
          language: body.language ?? current.language,
          digest: body.digest ?? current.digest,
          digestWhenQuiet: body.digestWhenQuiet ?? current.digestWhenQuiet,
          digestProjects: body.digestProjects ?? current.digestProjects,
        }
      }
      return respond(200, notificationsOf(state))
    }

    const activityPath = /^\/api\/issues\/(\d+)\/activity$/.exec(path)
    if (activityPath && method === 'GET') {
      const found = state.issueDetails[Number(activityPath[1])]
      if (!found) {
        return respond(404)
      }
      const role = state.user?.role ?? 'viewer'
      const comments = (state.comments?.[found.id] ?? []).map((comment) => ({
        ...comment,
        canChange: role === 'owner' || role === 'admin' || (role === 'member' && comment.author === state.user?.email),
      }))
      const items = [
        ...[...found.state.history].reverse().map((change) => ({ type: 'change', at: change.changedAt, change, comment: null })),
        ...comments.map((comment) => ({ type: 'comment', at: comment.createdAt, change: null, comment })),
      ].sort((a, b) => a.at.localeCompare(b.at))
      return respond(200, { items, total: items.length, canComment: role !== 'viewer' })
    }

    const commentsPath = /^\/api\/issues\/(\d+)\/comments(?:\/(\d+))?$/.exec(path)
    if (commentsPath) {
      const issueId = Number(commentsPath[1])
      if (!state.issueDetails[issueId]) {
        return respond(404)
      }
      if (state.user?.role === 'viewer') {
        return respond(403, { code: 'role' })
      }
      const comments = (state.comments ??= {})[issueId] ??= []
      if (method === 'POST' && !commentsPath[2]) {
        const text = String(body.body ?? '').trim()
        if (!text || text.length > 5000) {
          return respond(400, { errors: { body: ['Enter a comment.'] } })
        }
        const comment: IssueComment = {
          id: comments.length + 1000 * issueId,
          issueId,
          body: text,
          author: state.user?.email ?? null,
          createdAt: `2026-12-05T1${Math.min(comments.length, 9)}:00:00Z`,
          editedAt: null,
          canChange: true,
        }
        comments.push(comment)
        return respond(201, comment)
      }
      const comment = comments.find((c) => c.id === Number(commentsPath[2]))
      if (!comment) {
        return respond(404)
      }
      if (method === 'PATCH') {
        comment.body = String(body.body ?? '').trim()
        comment.editedAt = '2026-12-05T20:00:00Z'
        return respond(200, comment)
      }
      if (method === 'DELETE') {
        state.comments[issueId] = comments.filter((c) => c !== comment)
        return respond(204)
      }
    }

    if (path === '/api/issues/status' && method === 'POST') {
      const change = body as { ids: number[]; status?: IssueStatus; review?: IssueReviewFilter; assignee?: string }
      let changed = 0
      state.issues = state.issues.map((issue) => {
        const next = change.ids.includes(issue.id) ? changeIssue(issue, change, assigneesOf(state)) : issue
        changed += next === issue ? 0 : 1
        return next
      })
      return respond(200, { changed })
    }

    const matchingChange = /^\/api\/(projects\/[\w-]+\/issues|scans\/[\w-]+\/issue-groups)\/status$/.exec(path)
    if (matchingChange && method === 'POST') {
      const change = body as { status?: IssueStatus; review?: IssueReviewFilter; expected?: number }
      const ids = matchingIssues(state, address.searchParams).map((issue) => issue.id)
      if (change.expected !== undefined && change.expected !== ids.length) {
        return respond(409, { matched: ids.length })
      }
      let changed = 0
      state.issues = state.issues.map((issue) => {
        const next = ids.includes(issue.id) ? changeIssue(issue, change) : issue
        changed += next === issue ? 0 : 1
        return next
      })
      return respond(200, { matched: ids.length, changed })
    }

    if (path === '/api/wcag/criteria' && method === 'GET') {
      if (state.failCriteria) {
        return respond(500, {})
      }
      return respond(200, {
        version: address.searchParams.get('version'),
        level: address.searchParams.get('level'),
        engineVersion: '4.11.0',
        criteria: wcagCriteria,
      })
    }

    if (issuePath && method === 'GET') {
      const found = state.issueDetails[Number(issuePath[1])]
      const scan = address.searchParams.get('scan')
      if (!found || (scan && !found.scans.some((s) => s.id === scan))) {
        return respond(404)
      }
      return respond(200, scan ? { ...found, scanId: scan } : found)
    }

    if (path === '/api/toolbar' && method === 'GET') {
      return respond(200, {
        available: true,
        version: '0.1.0',
        path: '/toolbar/0.1.0-3f2a9c41d0/eqlio-toolbar.js',
        latestPath: '/toolbar/eqlio-toolbar.js',
        integrity: 'sha384-AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA',
        bytes: 28000,
        publicUrl: state.publicUrl ?? null,
      })
    }

    const trendPath = /^\/api\/projects\/([\w-]+)\/trend$/.exec(path)
    if (trendPath && method === 'GET') {
      if (state.failTrend) {
        return respond(500)
      }
      if (!state.projects.some((p) => p.id === trendPath[1])) {
        return respond(404)
      }
      const from = address.searchParams.get('from')
      const trend = state.trends[trendPath[1]!] ?? exampleTrend([])
      const points = from ? trend.points.filter((point) => point.createdAt >= from) : trend.points
      return respond(200, { ...trend, from, total: points.length, points })
    }

    if (path === '/api/settings/sso' && method === 'GET') {
      return respond(200, state.sso ?? noSingleSignOn())
    }

    if (path === '/api/settings/sso' && method === 'PUT') {
      const errors: Record<string, string[]> = {}
      if (!/^https?:\/\/\S+$/.test(body.discoveryUrl ?? '')) errors.discoveryUrl = ['Enter the provider\'s issuer or discovery address.']
      if (!body.clientId) errors.clientId = ['Enter the client ID the provider gave Eqlio.']
      const stored = state.sso ?? noSingleSignOn()
      if (stored.hasClientSecret && body.clientSecret === undefined && !body.discoveryUrl?.startsWith(stored.discoveryUrl?.replace('/.well-known/openid-configuration', '') ?? '-')) {
        errors.clientSecret = ['Enter the client secret again or remove it: a stored secret is only sent to the provider and client it was entered for.']
      }
      if (Object.keys(errors).length > 0) {
        return respond(400, { errors })
      }
      if (body.localSignInDisabled && !stored.localSignInDisabled) {
        if (!body.enabled) return respond(409, { code: 'notEnabled' })
        if (!state.ssoLinked) return respond(409, { code: 'linkFirst' })
      }
      if (body.clientSecret !== undefined) {
        state.ssoSecret = body.clientSecret || undefined
      }
      const discoveryUrl: string = body.discoveryUrl.endsWith('/.well-known/openid-configuration')
        ? body.discoveryUrl
        : `${body.discoveryUrl.replace(/\/$/, '')}/.well-known/openid-configuration`
      state.sso = {
        ...stored,
        configured: true,
        enabled: body.enabled,
        discoveryUrl,
        clientId: body.clientId,
        hasClientSecret: body.clientSecret === undefined ? stored.hasClientSecret : !!body.clientSecret,
        scopes: body.scopes || 'openid profile email',
        signUp: body.signUp,
        allowedDomains: body.allowedDomains,
        roleClaim: body.roleClaim || null,
        roleMappings: body.roleMappings,
        localSignInDisabled: body.localSignInDisabled,
        updatedAt: '2026-12-04T10:00:00Z',
      }
      return respond(200, state.sso)
    }

    if (path === '/api/settings/sso' && method === 'DELETE') {
      state.sso = noSingleSignOn()
      state.ssoSecret = undefined
      return respond(204)
    }

    if (path === '/api/settings/sso/test' && method === 'POST') {
      if (!state.sso?.configured) {
        return respond(409, { code: 'notConfigured' })
      }
      return respond(200, state.sso.discoveryUrl?.includes('unreachable')
        ? { ok: false, issuer: null, error: 'The discovery document could not be read: Connection refused' }
        : { ok: true, issuer: state.sso.discoveryUrl?.replace('/.well-known/openid-configuration', ''), error: null })
    }

    if (path === '/api/settings/saml' && method === 'GET') {
      return respond(200, state.saml ?? noSaml())
    }

    if (path === '/api/settings/saml' && method === 'PUT') {
      const stored = state.saml ?? noSaml()
      const errors: Record<string, string[]> = {}
      if (body.metadataUrl !== undefined && !/^https?:\/\/\S+$/.test(body.metadataUrl)) errors.metadataUrl = ['Enter the metadata address.']
      if (body.metadataXml !== undefined && !body.metadataXml.includes('IDPSSODescriptor')) errors.metadataXml = ['The metadata describes no identity provider.']
      if (body.metadataUrl === undefined && body.metadataXml === undefined && !stored.configured) errors.metadataUrl = ['Enter the metadata address.']
      if (Object.keys(errors).length > 0) {
        return respond(400, { errors })
      }
      if (body.localSignInDisabled && !stored.localSignInDisabled) {
        if (!body.enabled) return respond(409, { code: 'notEnabled' })
        if (!state.samlLinked) return respond(409, { code: 'linkFirst' })
      }
      const base = stored.configured ? stored : configuredSaml()
      state.saml = {
        ...base,
        enabled: body.enabled,
        metadataUrl: body.metadataXml !== undefined ? null : (body.metadataUrl ?? stored.metadataUrl),
        emailAttribute: body.emailAttribute || 'email',
        nameAttribute: body.nameAttribute || null,
        roleAttribute: body.roleAttribute || null,
        trustEmail: body.trustEmail,
        signUp: body.signUp,
        allowedDomains: body.allowedDomains,
        roleMappings: body.roleMappings,
        localSignInDisabled: body.localSignInDisabled,
        updatedAt: '2026-12-09T10:00:00Z',
      }
      return respond(200, state.saml)
    }

    if (path === '/api/settings/saml' && method === 'DELETE') {
      state.saml = noSaml()
      return respond(204)
    }

    if (path === '/api/settings/saml/refresh' && method === 'POST') {
      if (!state.saml?.configured) return respond(409, { code: 'notConfigured' })
      if (!state.saml.metadataUrl) return respond(409, { code: 'noAddress' })
      if (state.saml.metadataUrl.includes('unreachable')) return respond(409, { code: 'provider' })
      state.saml = { ...state.saml, metadataReadAt: '2026-12-09T11:00:00Z' }
      return respond(200, state.saml)
    }

    if (path === '/api/settings/ldap' && method === 'GET') {
      return respond(200, state.ldap ?? noLdap())
    }

    if (path === '/api/settings/ldap' && method === 'PUT') {
      const stored = state.ldap ?? noLdap()
      const errors: Record<string, string[]> = {}
      if (!body.host || /[\s/:]/.test(body.host)) errors.host = ['Enter the host name.']
      if (!body.bindPassword && !stored.hasBindPassword) errors.bindPassword = ['Enter the password.']
      if (body.trustedCertificate && !body.trustedCertificate.includes('BEGIN CERTIFICATE')) errors.trustedCertificate = ['Paste a certificate.']
      if (Object.keys(errors).length > 0) {
        return respond(400, { errors })
      }
      if (body.localSignInDisabled && !stored.localSignInDisabled) {
        if (!body.enabled) return respond(409, { code: 'notEnabled' })
        if (!state.ldapLinked) return respond(409, { code: 'linkFirst' })
      }
      state.ldap = {
        ...stored,
        ...body,
        configured: true,
        hasBindPassword: true,
        bindPasswordUnreadable: false,
        trustedCertificate: body.trustedCertificate || null,
        nameAttribute: body.nameAttribute || null,
        groupSearchBase: body.groupSearchBase || null,
        updatedAt: '2026-12-09T10:00:00Z',
      }
      delete (state.ldap as unknown as Record<string, unknown>).bindPassword
      return respond(200, state.ldap)
    }

    if (path === '/api/settings/ldap' && method === 'DELETE') {
      state.ldap = noLdap()
      return respond(204)
    }

    if (path === '/api/settings/ldap/test' && method === 'POST') {
      if (!state.ldap?.configured) return respond(409, { code: 'notConfigured' })
      return respond(200, state.ldap.host?.includes('unreachable')
        ? { ok: false, error: 'The directory at unreachable.example.org:636 could not be reached: Connection refused' }
        : { ok: true, error: null })
    }

    if (path === '/api/settings/ldap/test-user' && method === 'POST') {
      if (!state.ldap?.configured) return respond(409, { code: 'notConfigured' })
      const known = state.ldapUsers?.[body.userName]
      if (known === undefined) {
        return respond(200, { found: false, passwordChecked: false, failure: 'notFound', error: 'No user matches the user filter.', dn: null, email: null, name: null, groups: [], role: null, teams: [] })
      }
      if (body.password !== undefined && body.password !== known) {
        return respond(200, { found: false, passwordChecked: false, failure: 'wrongPassword', error: 'The password is wrong.', dn: null, email: null, name: null, groups: [], role: null, teams: [] })
      }
      return respond(200, {
        found: true,
        passwordChecked: body.password !== undefined,
        failure: null,
        error: null,
        dn: `uid=${body.userName},ou=people,dc=example,dc=org`,
        email: `${body.userName}@example.org`,
        name: 'Ada Lovelace',
        groups: ['cn=eqlio-admins,ou=groups,dc=example,dc=org', 'eqlio-admins'],
        role: 'admin',
        teams: ['Web'],
      })
    }

    if (path === '/api/settings/digest' && method === 'GET') {
      return respond(200, state.digestSchedule)
    }

    if (path === '/api/settings/digest' && method === 'PUT') {
      if (!/^([01]\d|2[0-3]):[0-5]\d$/.test(body.time ?? '')) {
        return respond(400, { errors: { time: ['Use a time of day as HH:mm, from 00:00 to 23:59.'] } })
      }
      state.digestSchedule = { day: body.day, time: body.time, timeZone: body.timeZone }
      return respond(200, state.digestSchedule)
    }

    if (path === '/api/settings/mail' && method === 'GET') {
      return respond(200, state.mail)
    }

    if (path === '/api/settings/mail' && method === 'PUT') {
      const errors: Record<string, string[]> = {}
      if (!body.host) errors.host = ['Enter the mail server\'s host name or address.']
      if (!/^[^\s@]+@[^\s@]+$/.test(body.fromAddress ?? '')) errors.fromAddress = ['Enter the sender\'s e-mail address.']
      if (
        state.mail.hasPassword &&
        body.password === undefined &&
        body.userName &&
        (body.host !== state.mail.host || body.userName !== state.mail.userName)
      ) {
        errors.password = ['Enter the password again or remove it: a stored password is only sent to the server and user it was entered for.']
      }
      if (Object.keys(errors).length > 0) {
        return respond(400, { errors })
      }
      if (body.password !== undefined) {
        state.mailPassword = body.password || undefined
      }
      if (!body.userName) {
        state.mailPassword = undefined
      }
      state.mail = {
        configured: true,
        host: body.host,
        port: body.port,
        security: body.security,
        userName: body.userName || null,
        hasPassword: state.mailPassword !== undefined,
        passwordUnreadable: false,
        fromAddress: body.fromAddress,
        fromName: body.fromName || null,
        updatedAt: '2026-12-04T10:00:00Z',
      }
      return respond(200, state.mail)
    }

    if (path === '/api/settings/mail' && method === 'DELETE') {
      state.mail = noMail()
      state.mailPassword = undefined
      return respond(204)
    }

    if (path === '/api/settings/mail/test' && method === 'POST') {
      if (!state.mail.configured) {
        return respond(409, { code: 'notConfigured' })
      }
      return respond(200, body.to.endsWith('@unreachable.example')
        ? { sent: false, error: 'Could not reach the mail server: Connection refused' }
        : { sent: true, error: null })
    }

    const flowsPath = /^\/api\/projects\/([\w-]+)\/flows(?:\/([\w-]+))?(\/run)?$/.exec(path)
    if (flowsPath) {
      const [, id, flowId, run] = flowsPath
      if (!state.projects.some((p) => p.id === id)) {
        return respond(404)
      }
      const list = (state.flows[id!] ??= [])
      const toDto = (flow: StoredFlow) => ({
        id: flow.id,
        name: flow.name,
        kind: flow.kind,
        steps: flow.steps,
        secretNames: Object.keys(flow.secrets),
        secretsOrigin: Object.keys(flow.secrets).length > 0 ? 'https://example.com' : null,
        secretsOriginMatches: true,
        secretsUnreadable: false,
        createdAt: '2026-12-04T10:00:00Z',
        updatedAt: '2026-12-04T10:00:00Z',
        lastRun: flow.lastRun,
      })
      if (!flowId && method === 'GET') {
        return respond(200, list.map(toDto))
      }
      const existing = flowId ? list.find((flow) => flow.id === flowId) : undefined
      if (flowId && !existing) {
        return respond(404)
      }
      if (existing && method === 'DELETE') {
        state.flows[id!] = list.filter((flow) => flow !== existing)
        return respond(204)
      }
      if (existing && run && method === 'POST') {
        existing.lastRun = state.flowRun?.(existing) ?? {
          scanId: '0193b0e0-0000-7000-8000-0000000000f9',
          status: 'completed',
          problem: null,
          createdAt: '2026-12-04T11:00:00Z',
          finishedAt: '2026-12-04T11:00:05Z',
          steps: existing.steps.map((step, index) => ({
            position: index, flow: existing.kind, index, action: step.action, description: step.url ?? step.state ?? '',
            status: 'passed', url: 'https://example.com/', durationMs: 1200, problem: null, hasScreenshot: false,
          })),
        }
        return respond(201, { ...completedScan, id: existing.lastRun.scanId, mode: 'flow', status: 'pending', flowId: existing.id, flowName: existing.name })
      }
      if (method === 'POST' || method === 'PUT') {
        const errors: Record<string, string[]> = {}
        if (!body.name) errors.name = ['Enter a name.']
        if (body.kind === 'signIn' && list.some((flow) => flow.kind === 'signIn' && flow !== existing)) {
          errors.kind = ['The project has a sign-in flow already.']
        }
        const secrets: Record<string, string> = {}
        ;(body.secrets as { name: string; value: string | null }[]).forEach((secret, index) => {
          const value = secret.value ?? existing?.secrets[secret.name]
          if (value === undefined) errors[`secrets[${index}].value`] = ['Enter the value.']
          else secrets[secret.name] = value
        })
        const steps = body.steps as FlowStep[]
        if (steps.length === 0) errors.steps = ['Add at least one step.']
        steps.forEach((step, index) => {
          if (index === 0 && step.action !== 'goto') errors[`steps[${index}].action`] = ['The first step opens an address.']
          if (step.action === 'goto' && !step.url) errors[`steps[${index}].url`] = ['Enter an address.']
          if (step.action === 'fill' && step.secret && !(step.secret in secrets)) errors[`steps[${index}].secret`] = ['Choose a secret.']
          if (step.action === 'scan' && !step.state) errors[`steps[${index}].state`] = ['Name the state.']
          if (step.target && !step.target.role && !step.target.label && !step.target.css) errors[`steps[${index}].target`] = ['One way.']
        })
        if (Object.keys(errors).length > 0) {
          return respond(400, { errors })
        }
        const saved: StoredFlow = existing ?? { id: `0193b0e0-0000-7000-8000-${String(900 + list.length).padStart(12, '0')}`, name: '', kind: 'journey', steps: [], secrets: {}, lastRun: null }
        Object.assign(saved, { name: body.name, kind: body.kind, steps, secrets })
        if (!existing) list.push(saved)
        return respond(existing ? 200 : 201, toDto(saved))
      }
      return respond(200, toDto(existing!))
    }

    const authPath = /^\/api\/projects\/([\w-]+)\/authentication$/.exec(path)
    if (authPath) {
      const id = authPath[1]!
      const found = state.projects.find((p) => p.id === id)
      if (!found) {
        return respond(404)
      }
      const origin = new URL(found.baseUrl).origin
      if (method === 'DELETE') {
        delete state.siteAuth[id]
        return respond(204)
      }
      if (method === 'PUT') {
        const stored = state.siteAuth[id]
        const keep = stored && stored.origin === origin && !stored.unreadable ? stored : null
        const errors: Record<string, string[]> = {}
        let basic: StoredSiteAuth['basic'] = null
        if (body.basic) {
          if (body.basic.userName === undefined && body.basic.password === undefined) {
            if (keep?.basic) basic = keep.basic
            else errors['basic.userName'] = ['Enter the value again.']
          } else if (String(body.basic.userName).includes(':')) {
            errors['basic.userName'] = ['No colon.']
          } else {
            basic = { userName: body.basic.userName, password: body.basic.password ?? '' }
          }
        }
        const values = (kind: 'headers' | 'cookies') =>
          ((body[kind] ?? []) as { name: string; value: string | null }[]).map((entry, index) => {
            if (kind === 'headers' && /^(host|cookie|user-agent)$/i.test(entry.name)) {
              errors[`${kind}[${index}].name`] = ['Not allowed.']
            }
            if (entry.value === null) {
              const kept = keep?.[kind].find((item) => item.name.toLowerCase() === entry.name.toLowerCase())
              if (!kept) errors[`${kind}[${index}].value`] = ['Enter the value again.']
              return { name: entry.name, value: kept?.value ?? '' }
            }
            return { name: entry.name, value: entry.value }
          })
        const headers = values('headers')
        const cookies = values('cookies')
        if (body.signInPattern && !String(body.signInPattern).startsWith('/')) {
          errors.signInPattern = ['Start with /.']
        }
        if (Object.keys(errors).length > 0) {
          return respond(400, { errors })
        }
        state.siteAuth[id] = { origin, basic, headers, cookies, signInPattern: body.signInPattern ?? null }
      }
      const saved = state.siteAuth[id]
      const suggestions = ['/*logout*', '/*log-out*', '/*signout*', '/*sign-out*', '/*logoff*', '/*cikis*', '/*abmelden*']
      return respond(200, saved
        ? {
            configured: true,
            origin: saved.origin,
            originMatches: saved.origin === origin,
            hasBasic: !!saved.basic,
            headerNames: saved.headers.map((h) => h.name),
            cookieNames: saved.cookies.map((c) => c.name),
            signInPattern: saved.signInPattern,
            unreadable: !!saved.unreadable,
            updatedAt: '2026-12-04T10:00:00Z',
            suggestedExcludePatterns: suggestions.filter((p) => !found.settings.excludePatterns.includes(p)),
          }
        : {
            configured: false, origin: null, originMatches: true, hasBasic: false, headerNames: [], cookieNames: [],
            signInPattern: null, unreadable: false, updatedAt: null, suggestedExcludePatterns: [],
          })
    }

    const alertsPath = /^\/api\/projects\/([\w-]+)\/alerts$/.exec(path)
    if (alertsPath) {
      const id = alertsPath[1]!
      if (!state.projects.some((p) => p.id === id)) {
        return respond(404)
      }
      if (method === 'PUT') {
        const recipients = (body.recipients as string[]).filter(Boolean)
        if (recipients.some((address) => !/^[^\s@]+@[^\s@]+$/.test(address))) {
          return respond(400, { errors: { recipients: ['Not an e-mail address.'] } })
        }
        state.alerts[id] = { saved: true, recipients, newIssues: body.newIssues, scanFailed: body.scanFailed, scoreDrop: body.scoreDrop }
      }
      const saved = state.alerts[id] ?? { saved: false, recipients: [], newIssues: 'critical', scanFailed: true, scoreDrop: null }
      return respond(200, { mailConfigured: state.mail.configured, ...saved })
    }

    const userTestPath = /^\/api\/projects\/([\w-]+)\/audits\/([\w-]+)\/user-tests(?:\/(\d+)(?:\/(files|issues)(?:\/(\d+))?)?)?$/.exec(path)
    if (userTestPath) {
      const [, projectId, auditId, sessionPart, part, partId] = userTestPath
      const found = state.audits[projectId!]?.find((a) => a.id === auditId)
      if (!found) {
        return respond(404)
      }
      const sessions = (state.userTests[auditId!] ??= [])
      if (method !== 'GET' && found.lockedAt) {
        return respond(409, { title: 'The audit is locked as completed and cannot be changed.', code: 'locked' })
      }
      if (!sessionPart) {
        if (method === 'POST') {
          if (body.disabilityCategory && !(body.participant && body.consent)) {
            return respond(400, { errors: { disabilityCategory: ['Record the participant\'s explicit consent before recording a disability category.'] } })
          }
          const created = fakeSession(sessions.length + 1, !!found.lockedAt, body)
          sessions.push(created)
          return respond(201, created)
        }
        const coverage = new Map<string, TestCoverage>()
        for (const session of sessions) {
          const key = `${session.assistiveTechnology}|${session.assistiveTechnologyName}|${session.browser}|${session.operatingSystem}`
          const row = coverage.get(key) ?? {
            assistiveTechnology: session.assistiveTechnology,
            assistiveTechnologyName: session.assistiveTechnologyName,
            browser: session.browser,
            operatingSystem: session.operatingSystem,
            sessions: 0,
            completed: 0,
            struggled: 0,
            notCompleted: 0,
            notTried: 0,
          }
          row.sessions++
          for (const task of session.tasks) {
            if (task.outcome === 'completed') row.completed++
            else if (task.outcome === 'struggled') row.struggled++
            else if (task.outcome === 'notCompleted') row.notCompleted++
            else row.notTried++
          }
          coverage.set(key, row)
        }
        return respond(200, {
          locked: !!found.lockedAt,
          sessions: sessions.map((session) => ({
            id: session.id,
            date: session.date,
            tester: session.tester,
            participant: session.participant,
            assistiveTechnology: session.assistiveTechnology,
            assistiveTechnologyName: session.assistiveTechnologyName,
            assistiveTechnologyVersion: session.assistiveTechnologyVersion,
            browser: session.browser,
            operatingSystem: session.operatingSystem,
            device: session.device,
            tasks: session.tasks.length,
            completed: session.tasks.filter((t) => t.outcome === 'completed').length,
            struggled: session.tasks.filter((t) => t.outcome === 'struggled').length,
            notCompleted: session.tasks.filter((t) => t.outcome === 'notCompleted').length,
            files: session.files.length,
            issues: session.issues.length,
          })),
          coverage: [...coverage.values()],
        })
      }
      const index = sessions.findIndex((session) => session.id === Number(sessionPart))
      const session = sessions[index]
      if (!session) {
        return respond(404)
      }
      if (part === 'issues' && method === 'POST') {
        if (!body.criterion) {
          return respond(400, { errors: { criterion: ['Choose a success criterion of the audit.'] } })
        }
        session.issues.push({ id: 900 + session.issues.length, taskId: body.taskId ?? null, criterion: body.criterion, title: body.title, impact: body.impact, status: 'open' })
        return respond(201, session)
      }
      if (part === 'files' && method === 'DELETE') {
        session.files = session.files.filter((file) => file.id !== Number(partId))
        return respond(200, session)
      }
      if (part === 'files' && method === 'POST') {
        session.files.push({ id: 700 + session.files.length, name: 'shot.png', contentType: 'image/png', fileSize: 2048, createdAt: '2026-12-01T10:00:00Z' })
        return respond(201, session)
      }
      if (method === 'PUT') {
        if (body.disabilityCategory && !(body.participant && body.consent)) {
          return respond(400, { errors: { disabilityCategory: ['Record the participant\'s explicit consent before recording a disability category.'] } })
        }
        sessions[index] = { ...fakeSession(session.id, !!found.lockedAt, body), files: session.files, issues: session.issues }
        return respond(200, sessions[index])
      }
      if (method === 'DELETE') {
        sessions.splice(index, 1)
        return respond(204)
      }
      return respond(200, session)
    }

    const reviewPath = /^\/api\/projects\/([\w-]+)\/audits\/([\w-]+)\/review(?:\/(questions|commission|tests)(?:\/(\d+))?)?$/.exec(path)
    if (reviewPath) {
      const [, projectId, auditId, part, number] = reviewPath
      const found = state.audits[projectId!]?.find((a) => a.id === auditId)
      if (!found || found.standard !== 'turkeyLevelA') {
        return respond(404)
      }
      const stored = (state.reviews[auditId!] ??= emptyReview())
      if (method !== 'GET' && found.lockedAt) {
        return respond(409, { title: 'The audit is locked as completed and cannot be changed.', code: 'locked' })
      }
      if (part === 'questions' && method === 'PUT') {
        if (!fakeQuestions.some((question) => question.number === Number(number))) {
          return respond(404)
        }
        if (body.answer === 'notApplicable' && !body.note?.trim()) {
          return respond(400, { errors: { note: ['Explain why the question does not apply.'] } })
        }
        if (body.answer || body.note || body.evidence) {
          stored.answers[Number(number)] = { answer: body.answer ?? null, note: body.note || null, evidence: body.evidence || null }
        } else {
          delete stored.answers[Number(number)]
        }
      }
      if (part === 'commission' && method === 'PUT') {
        stored.commission = (body.members as Omit<ReviewMember, 'id'>[]).map((member, index) => ({ id: index + 1, ...member }))
      }
      if (part === 'tests' && method === 'POST') {
        if (body.stage === 'user' && !body.disabilityGroup) {
          return respond(400, { errors: { disabilityGroup: ['Choose the participant\'s disability group.'] } })
        }
        stored.tests.push({
          id: stored.tests.length + 100,
          stage: body.stage,
          date: body.date,
          performedBy: body.performedBy,
          disabilityGroup: body.disabilityGroup ?? null,
          assistiveTechnology: body.assistiveTechnology || null,
          tools: body.tools || null,
          result: body.result || null,
        })
        return respond(201, fakeReview(found, stored))
      }
      if (part === 'tests' && method === 'DELETE') {
        stored.tests = stored.tests.filter((test) => test.id !== Number(number))
      }
      return respond(200, fakeReview(found, stored))
    }

    const guidedPath = /^\/api\/projects\/([\w-]+)\/audits\/([\w-]+)\/guided\/(?:(\w+)(?:\/(answers|apply))?)?$/.exec(path)
    if (guidedPath) {
      const [, projectId, auditId, testId, action] = guidedPath
      const found = state.audits[projectId!]?.find((a) => a.id === auditId)
      if (!found) {
        return respond(404)
      }
      const stored = (state.guidedAnswers[auditId!] ??= [])
      if (!testId) {
        return respond(200, guidedOverview(found, stored, state.inventories))
      }
      const test = findGuidedTest(testId)
      if (!test) {
        return respond(404)
      }
      const results = (state.auditResults[auditId!] ??= [])
      const pageUrl: string = action ? (body?.pageUrl ?? '') : (address.searchParams.get('page') ?? '')
      if (pageUrl && !found.sample.pages.some((p) => p.url === pageUrl)) {
        return respond(400, { errors: { pageUrl: ['Choose a page of the audit\'s sample.'] } })
      }
      if (action && found.lockedAt) {
        return respond(409, { title: 'The audit is locked as completed and cannot be changed.', code: 'locked' })
      }
      if (action === 'answers' && method === 'PUT') {
        const item: string = body.item ?? ''
        const index = stored.findIndex((a) => a.test === testId && a.pageUrl === pageUrl && a.step === body.step && a.item === item)
        if (index >= 0) stored.splice(index, 1)
        if (body.answer) {
          stored.push({ test: testId, pageUrl, step: body.step, item, answer: body.answer, note: body.note || null, updatedAt: new Date().toISOString() })
        }
      }
      if (action === 'apply' && method === 'POST') {
        const applied = applyGuided(found, test, pageUrl, stored, state.inventories[pageUrl], results, state.user?.email ?? '')
        return respond(200, { applied, test: guidedState(found, test, pageUrl, stored, state.inventories[pageUrl], results) })
      }
      return respond(200, guidedState(found, test, pageUrl, stored, state.inventories[pageUrl], results))
    }

    const conformancePath = /^\/api\/projects\/([\w-]+)\/audits\/([\w-]+)\/conformance-reports(?:\/([\w-]+))?$/.exec(path)
    if (conformancePath) {
      const [, projectId, auditId, reportId] = conformancePath
      const found = state.audits[projectId!]?.find((a) => a.id === auditId)
      if (!found) {
        return respond(404)
      }
      const list = ((state.conformanceReports ??= {})[auditId!] ??= [])
      if (!reportId && method === 'GET') {
        return respond(200, list.map(conformanceSummary))
      }
      if (!reportId && method === 'POST') {
        if (found.standard !== 'wcag' && found.standard !== 'en301549') {
          return respond(409, { title: 'A conformance report is drafted from an audit against WCAG or EN 301 549.', code: 'unsupportedStandard' })
        }
        if (!found.lockedAt) {
          return respond(409, { title: 'Complete and lock the audit before drafting a conformance report from it.', code: 'notCompleted' })
        }
        const report = draftConformance(found, list.length + 1, body)
        list.unshift(report)
        return respond(201, report)
      }
      const report = list.find((item) => item.id === reportId)
      if (!report) {
        return respond(404)
      }
      if (method === 'GET') {
        return respond(200, report)
      }
      if (method === 'DELETE') {
        state.conformanceReports![auditId!] = list.filter((item) => item !== report)
        return respond(204)
      }
      if (method === 'PUT') {
        const content = body.content as ConformanceContent
        if (content.contactUrl && !/^https?:\/\//.test(content.contactUrl)) {
          return respond(400, { errors: { contactUrl: ['Enter an address that starts with https:// or http://.'] } })
        }
        applyConformance(report, content)
        report.updatedAt = '2026-12-05T10:00:00Z'
        return respond(200, report)
      }
      return respond(405)
    }

    const statementPath = /^\/api\/projects\/([\w-]+)\/audits\/([\w-]+)\/statements(?:\/([\w-]+))?$/.exec(path)
    if (statementPath) {
      const [, projectId, auditId, statementId] = statementPath
      const found = state.audits[projectId!]?.find((a) => a.id === auditId)
      if (!found) {
        return respond(404)
      }
      const list = (state.statements[auditId!] ??= [])
      if (!statementId && method === 'GET') {
        return respond(200, list.map(statementSummary))
      }
      if (!statementId && method === 'POST') {
        if (!found.lockedAt) {
          return respond(409, { title: 'Complete and lock the audit before drafting a statement from it.', code: 'notCompleted' })
        }
        if ((body.template === 'france') !== (found.standard === 'rgaa')) {
          return respond(400, { errors: { template: ['An audit under the RGAA is declared with the French statement, and only it.'] } })
        }
        const statement = draftStatement(found, list.length + 1, body)
        list.unshift(statement)
        return respond(201, statement)
      }
      const statement = list.find((item) => item.id === statementId)
      if (!statement) {
        return respond(404)
      }
      if (method === 'GET') {
        return respond(200, statement)
      }
      if (method === 'DELETE') {
        state.statements[auditId!] = list.filter((item) => item !== statement)
        return respond(204)
      }
      if (method === 'PUT') {
        const content = body.content as StatementContent
        const errors: Record<string, string[]> = {}
        for (const field of ['feedbackUrl', 'enforcementUrl', 'reportUrl', 'multiYearPlanUrl', 'actionPlanUrl'] as const) {
          if (content[field] && !/^https?:\/\//.test(content[field])) {
            errors[field] = ['Enter an address that starts with https:// or http://.']
          }
        }
        if (Object.keys(errors).length > 0) {
          return respond(400, { errors })
        }
        if (content.status === 'full' && statement.fullNeedsConfirmation && !statement.fullConfirmedAt) {
          if (!body.confirmFullCompliance) {
            return respond(409, { code: 'confirmationRequired', failed: statement.audit.summary.failed, notEvaluated: statement.audit.summary.notEvaluated })
          }
          statement.fullConfirmedAt = '2026-12-05T10:00:00Z'
        } else if (content.status !== 'full') {
          statement.fullConfirmedAt = null
        }
        statement.content = content
        statement.missing = statementMissing(statement.template, content)
        statement.updatedAt = '2026-12-05T10:00:00Z'
        return respond(200, statement)
      }
      return respond(405)
    }

    if (path === '/api/audit-templates') {
      const templates = (state.auditTemplates ??= [])
      if (method === 'GET') return respond(200, templates)
      if (method === 'POST') {
        if (templates.some((t) => t.name === body.name)) return respond(400, { errors: { name: ['A template with this name exists already.'] } })
        const created: AuditTemplate = {
          id: `template-${templates.length + 1}`,
          name: body.name,
          standard: body.standard,
          wcagVersion: body.wcagVersion ?? (body.standard === 'wcag' ? '2.2' : '2.1'),
          wcagLevel: body.wcagLevel ?? 'AA',
          checklistVersion: body.checklistVersion ?? null,
          platform: body.platform ?? 'web',
          randomCount: body.randomCount ?? null,
          requireSecondReview: !!body.requireSecondReview,
          createdAt: '2026-12-09T10:00:00Z',
        }
        templates.push(created)
        return respond(201, created)
      }
    }
    const templatePath = /^\/api\/audit-templates\/([\w-]+)$/.exec(path)
    if (templatePath && method === 'DELETE') {
      const templates = (state.auditTemplates ??= [])
      const index = templates.findIndex((t) => t.id === templatePath[1])
      if (index < 0) return respond(404)
      templates.splice(index, 1)
      return respond(204)
    }

    const workspacePath =
      /^\/api\/projects\/([\w-]+)\/audits\/([\w-]+)\/(workspace(?:\/criteria\/([\w.-]+))?|criteria\/([\w.-]+)\/(steps\/(\w+)|findings|review)|findings(?:\/(\d+)(\/retest)?)?|assignments|retest)$/.exec(path)
    if (workspacePath) {
      const [, projectId, auditId, action, detailNumber, criterionNumber, criterionAction, stepId, findingId, retestAction] = workspacePath
      const found = state.audits[projectId!]?.find((a) => a.id === auditId)
      if (!found) return respond(404)
      const items = auditItems(found.standard)
      const results = (state.auditResults[auditId!] ??= [])
      const steps = ((state.stepResults ??= {})[auditId!] ??= [])
      const findings = ((state.findings ??= {})[auditId!] ??= [])
      const assignments = ((state.assignments ??= {})[auditId!] ??= [])
      const confirmations = ((state.confirmations ??= {})[auditId!] ??= [])
      const locked = () => respond(409, { title: 'The audit is locked as completed and cannot be changed.', code: 'locked' })
      const now = '2026-12-09T10:00:00Z'
      const result = (criterion: string, pageUrl: string | null) => results.find((r) => r.criterion === criterion && r.pageUrl === pageUrl)
      const overall = (criterion: string) =>
        overallOutcome(result(criterion, null)?.outcome ?? 'notChecked', found.sample.pages.map((p) => result(criterion, p.url)?.outcome ?? 'notChecked'))
      const wcagOf = (number: string) => (stepCatalog.criteria[number] ? number : number.replace(/^9\./, '').replace(/[a-z]$/, ''))
      const stepValue = (criterion: string, pageUrl: string | null, step: string): StepResultValue => {
        const stored = steps.find((s) => s.criterion === criterion && s.pageUrl === pageUrl && s.step === step)
        return stored
          ? { outcome: stored.outcome, note: stored.note, version: stored.version, updatedBy: stored.updatedBy, updatedAt: stored.updatedAt }
          : { outcome: 'notChecked', note: null, version: 0, updatedBy: null, updatedAt: null }
      }
      const assignee = (criterion: string | null, pageUrl: string | null) => {
        const a = assignments.find((x) => x.criterion === criterion && x.pageUrl === pageUrl)
        return a ? { id: a.userId, email: a.email } : null
      }

      if (action === 'workspace' && method === 'GET') {
        const workspace: Workspace = {
          auditId: found.id,
          name: found.name,
          status: found.status,
          standard: found.standard,
          wcagVersion: found.wcagVersion,
          wcagLevel: found.wcagLevel,
          locked: !!found.lockedAt,
          requireSecondReview: !!found.requireSecondReview,
          round: found.round ?? 1,
          previousAuditId: found.previousAuditId ?? null,
          previousName: null,
          pages: found.sample.pages.map((p) => ({ url: p.url, title: p.title, pageType: p.pageType, assignee: assignee(null, p.url) })),
          criteria: items.map((c) => {
            const answered = steps.filter((s) => s.criterion === c.number && s.outcome !== 'notChecked')
            return {
              number: c.number,
              name: c.name,
              level: c.level,
              outcome: overall(c.number),
              steps: stepCatalog.criteria[wcagOf(c.number)]?.length ?? 0,
              stepProgress: [...new Set(answered.map((s) => s.pageUrl))].map((pageUrl) => ({ pageUrl, answered: answered.filter((s) => s.pageUrl === pageUrl).length })),
              pagesChecked: found.sample.pages.filter((p) => (result(c.number, p.url)?.outcome ?? 'notChecked') !== 'notChecked').length,
              findings: findings.filter((f) => f.criterion === c.number).length,
              assignee: assignee(c.number, null),
              reviewedBy: confirmations.find((r) => r.criterion === c.number)?.reviewedBy ?? null,
              clause: c.clause,
              step: c.step ?? null,
            }
          }),
          stepsVersion: 1,
        }
        return respond(200, workspace)
      }

      const number = detailNumber ?? criterionNumber
      const item = number ? items.find((c) => c.number === number) : undefined
      if (number && !item) return respond(404)

      if (detailNumber && method === 'GET') {
        const pageUrl = address.searchParams.get('page') || null
        const wcag = wcagOf(item!.number)
        const stepList = (stepCatalog.criteria[wcag] ?? []).map((s) => ({ id: s.id, tools: s.tools, result: stepValue(item!.number, pageUrl, s.id) }))
        const outcomes = stepList.map((s) => s.result.outcome)
        const suggested: AuditOutcome = outcomes.includes('fail')
          ? 'fail'
          : outcomes.length === 0 || outcomes.includes('notChecked')
            ? 'notChecked'
            : outcomes.includes('pass')
              ? 'pass'
              : 'notApplicable'
        const stored = result(item!.number, pageUrl)
        const me = state.user?.email ?? ''
        const recorded = steps.some((s) => s.criterion === item!.number && s.updatedBy === me) || results.some((r) => r.criterion === item!.number && r.updatedBy === me)
        const confirmation = confirmations.find((r) => r.criterion === item!.number)
        const outcome = overall(item!.number)
        const detail: WorkspaceCriterion = {
          number: item!.number,
          name: item!.name,
          level: item!.level,
          wcag,
          understandingUrl: item!.understandingUrl,
          locked: !!found.lockedAt,
          pageUrl,
          steps: stepList,
          suggested,
          result: {
            outcome: stored?.outcome ?? 'notChecked',
            note: stored?.note ?? null,
            version: stored?.version ?? 0,
            updatedBy: stored?.updatedBy ?? null,
            updatedAt: stored?.updatedAt ?? null,
          },
          outcome,
          automated: {
            scanId: completedScan.id,
            scanCreatedAt: completedScan.createdAt,
            violations: item!.automated.violations,
            needsReview: item!.automated.needsReview,
            issues: item!.automated.violations > 0 ? [{ id: 101, ruleId: 'image-alt', help: 'Images must have alternative text', violation: true, pageCount: 2 }] : [],
          },
          evidence: (state.auditEvidence[auditId!] ?? []).filter(
            (e) => (e as AuditEvidence & { criterion?: string }).criterion === item!.number && e.pageUrl === pageUrl,
          ),
          findings: findings.filter((f) => f.criterion === item!.number),
          review: {
            required: !!found.requireSecondReview,
            reviewedBy: confirmation?.reviewedBy ?? null,
            reviewedAt: confirmation?.reviewedAt ?? null,
            canReview: !confirmation && outcome !== 'notChecked' && !recorded,
            reason: confirmation ? 'reviewed' : outcome === 'notChecked' ? 'notChecked' : recorded ? 'ownResults' : null,
          },
          assignee: assignee(item!.number, null),
          checkedBy: [...new Set([...steps, ...results].filter((s) => s.criterion === item!.number && s.updatedBy).map((s) => s.updatedBy!))],
        }
        return respond(200, detail)
      }

      if (criterionAction?.startsWith('steps/') && method === 'PUT') {
        if (found.lockedAt) return locked()
        const pageUrl = body.pageUrl ?? null
        let stored = steps.find((s) => s.criterion === item!.number && s.pageUrl === pageUrl && s.step === stepId)
        if (body.version !== undefined && body.version !== (stored?.version ?? 0)) {
          return respond(409, { code: 'conflict', current: stepValue(item!.number, pageUrl, stepId!) })
        }
        if (!stored) {
          stored = { criterion: item!.number, pageUrl, step: stepId!, outcome: 'notChecked', note: null, version: 0, updatedBy: null, updatedAt: null }
          steps.push(stored)
        }
        Object.assign(stored, { outcome: body.outcome, note: body.note?.trim() || null, version: stored.version + 1, updatedBy: state.user?.email ?? null, updatedAt: now })
        return respond(200, stepValue(item!.number, pageUrl, stepId!))
      }

      if (criterionAction === 'findings' && method === 'POST') {
        if (found.lockedAt) return locked()
        const created: AuditFinding = {
          id: 500 + findings.length,
          criterion: item!.number,
          title: body.title,
          severity: body.severity ?? 'serious',
          affectedUsers: body.affectedUsers ?? [],
          stepsToReproduce: body.stepsToReproduce || null,
          recommendation: body.recommendation || null,
          pages: body.pages ?? [],
          previousId: null,
          retest: null,
          version: 1,
          createdBy: state.user?.email ?? null,
          createdAt: now,
          updatedBy: state.user?.email ?? null,
          updatedAt: now,
        }
        findings.push(created)
        return respond(201, created)
      }

      if (criterionAction === 'review') {
        if (found.lockedAt) return locked()
        if (method === 'POST') {
          confirmations.push({ criterion: item!.number, reviewedBy: state.user?.email ?? '', reviewedAt: now })
          return respond(200, { required: true, reviewedBy: state.user?.email, reviewedAt: now, canReview: false, reason: 'reviewed' })
        }
        confirmations.splice(0, Infinity, ...confirmations.filter((c) => c.criterion !== item!.number))
        return respond(200, { required: true, reviewedBy: null, reviewedAt: null, canReview: true, reason: null })
      }

      if (action === 'findings' && method === 'GET') return respond(200, findings)
      if (findingId) {
        const finding = findings.find((f) => f.id === Number(findingId))
        if (!finding) return respond(404)
        if (found.lockedAt) return locked()
        if (method === 'DELETE') {
          findings.splice(findings.indexOf(finding), 1)
          return respond(204)
        }
        if (body.version !== undefined && body.version !== finding.version) return respond(409, { code: 'conflict', current: finding })
        if (retestAction) Object.assign(finding, { retest: body.retest })
        else Object.assign(finding, { ...body, version: undefined })
        finding.version += 1
        return respond(200, finding)
      }

      if (action === 'assignments' && method === 'PUT') {
        if (found.lockedAt) return locked()
        const criterion = body.criterion ?? null
        const pageUrl = body.pageUrl ?? null
        assignments.splice(0, Infinity, ...assignments.filter((a) => !(a.criterion === criterion && a.pageUrl === pageUrl)))
        if (body.userId) {
          const person = assigneesOf(state).find((u) => u.id === body.userId)
          assignments.push({ criterion, pageUrl, userId: body.userId, email: person?.email ?? 'someone@example.com' })
        }
        return respond(200, { criterion, pageUrl, assignee: assignee(criterion, pageUrl) })
      }

      if (action === 'retest' && method === 'POST') {
        if (!found.lockedAt) return respond(409, { code: 'notLocked' })
        const round: Audit = {
          ...structuredClone(found),
          id: `${found.id}-r${(found.round ?? 1) + 1}`,
          name: `${found.name} – retest ${(found.round ?? 1) + 1}`,
          status: 'draft',
          lockedAt: null,
          lockedBy: null,
          round: (found.round ?? 1) + 1,
          previousAuditId: found.id,
          nextAuditId: null,
        }
        found.nextAuditId = round.id
        state.audits[projectId!]!.unshift(round)
        ;(state.findings ??= {})[round.id] = findings
          .filter((f) => f.retest !== 'fixed')
          .map((f, index) => ({ ...f, id: 700 + index, previousId: f.id, retest: 'pending', version: 1 }))
        return respond(201, round)
      }
      return respond(405)
    }

    const checklistPath = /^\/api\/projects\/([\w-]+)\/audits\/([\w-]+)\/(checklist|table|reports|lock|criteria\/([\w.-]+)(?:\/(result|evidence|issues))?|evidence\/(\d+)(\/file)?)$/.exec(path)
    if (checklistPath) {
      const [, projectId, auditId, action, number, criterionAction, evidenceId] = checklistPath
      const found = state.audits[projectId!]?.find((a) => a.id === auditId)
      if (!found) {
        return respond(404)
      }
      const results = (state.auditResults[auditId!] ??= [])
      const evidence = (state.auditEvidence[auditId!] ??= [])
      const issues = (state.manualIssues[auditId!] ??= [])
      const locked = () => respond(409, { title: 'The audit is locked as completed and cannot be changed.', code: 'locked' })
      const result = (criterion: string, pageUrl: string | null) => results.find((r) => r.criterion === criterion && r.pageUrl === pageUrl)
      const value = (stored?: StoredResult) => ({
        outcome: stored?.outcome ?? 'notChecked',
        note: stored?.note ?? null,
        updatedBy: stored?.updatedBy ?? null,
        updatedAt: stored?.updatedAt ?? null,
      })
      const overall = (criterion: string) =>
        overallOutcome(result(criterion, null)?.outcome ?? 'notChecked', found.sample.pages.map((p) => result(criterion, p.url)?.outcome ?? 'notChecked'))
      const detail = (criterion: (typeof checklistCriteria)[number]): CriterionResult => {
        const outcome = overall(criterion.number)
        const changes = results
          .filter((r) => r.criterion === criterion.number)
          .flatMap((r) => (r.history ?? []).map((h) => ({ pageUrl: r.pageUrl, outcome: h.outcome, noteChanged: h.noteChanged, user: r.updatedBy, changedAt: h.changedAt })))
          .reverse()
        return {
          number: criterion.number,
          name: criterion.name,
          level: criterion.level,
          version: criterion.version,
          automation: criterion.automation,
          understandingUrl: criterion.understandingUrl,
          locked: !!found.lockedAt,
          outcome,
          suggested: outcome === 'notChecked' && criterion.automated.violations > 0 ? 'fail' : null,
          own: value(result(criterion.number, null)),
          pages: found.sample.pages.map((p, index) => ({
            url: p.url,
            title: p.title,
            pageType: p.pageType,
            result: value(result(criterion.number, p.url)),
            automated: index === 0 ? criterion.automated : { violations: 0, needsReview: 0 },
          })),
          automated: {
            scanId: completedScan.id,
            scanCreatedAt: completedScan.createdAt,
            violations: criterion.automated.violations,
            needsReview: criterion.automated.needsReview,
            issues: criterion.automated.violations > 0 ? [{ id: 101, ruleId: 'image-alt', help: 'Images must have alternative text', violation: true, pageCount: 2 }] : [],
          },
          evidence: evidence.filter((e) => (e as AuditEvidence & { criterion?: string }).criterion === criterion.number),
          history: changes,
          issues: issues.filter((i) => i.criterion === criterion.number),
          clause: criterion.clause,
          step: criterion.step ?? null,
        }
      }
      const items = auditItems(found.standard)

      if (action === 'checklist') {
        const criteria = items.map((c): ChecklistItem => {
          const d = detail(c)
          const latest = results.filter((r) => r.criterion === c.number).sort((a, b) => b.updatedAt.localeCompare(a.updatedAt))[0]
          return {
            ...c,
            outcome: d.outcome,
            own: d.own.outcome,
            suggested: d.suggested,
            pagesChecked: d.pages.filter((p) => p.result.outcome !== 'notChecked').length,
            pagesFailed: d.pages.filter((p) => p.result.outcome === 'fail').length,
            evidenceCount: d.evidence.length,
            updatedBy: latest?.updatedBy ?? null,
            updatedAt: latest?.updatedAt ?? null,
          }
        })
        const checklist: AuditChecklist = {
          auditId: found.id,
          wcagVersion: found.wcagVersion,
          wcagLevel: found.wcagLevel,
          lockedAt: found.lockedAt,
          lockedBy: found.lockedBy,
          scanId: completedScan.id,
          scanCreatedAt: completedScan.createdAt,
          pageCount: found.sample.pages.length,
          total: criteria.length,
          checked: criteria.filter((c) => c.outcome !== 'notChecked').length,
          criteria,
          standard: found.standard,
          standardVersion: found.standard === 'en301549' || found.standard === 'bitv' || found.standard === 'rgaa' ? found.checklistVersion : null,
        }
        return respond(200, checklist)
      }
      if (action === 'table') {
        const criteria = items.map((c) => {
          const d = detail(c)
          const status = ({ pass: 'passed', fail: 'failed', notApplicable: 'notApplicable', notChecked: 'notEvaluated' } as const)[d.outcome]
          return {
            number: c.number,
            name: c.name,
            level: c.level,
            version: c.version,
            automation: c.automation,
            understandingUrl: c.understandingUrl,
            automated: c.automated.violations > 0 ? ('violations' as const) : c.automation === 'manual' ? ('notCovered' as const) : ('clean' as const),
            violations: c.automated.violations,
            needsReview: c.automated.needsReview,
            manual: d.outcome,
            own: d.own.outcome,
            note: d.own.note,
            pagesChecked: d.pages.filter((p) => p.result.outcome !== 'notChecked').length,
            pagesFailed: d.pages.filter((p) => p.result.outcome === 'fail').length,
            status,
            evidence: d.evidence.map((e) => ({
              id: e.id,
              kind: e.kind,
              pageUrl: e.pageUrl,
              value: e.value,
              note: e.note,
              filePath: e.kind === 'screenshot' ? `/api/projects/${projectId}/audits/${auditId}/evidence/${e.id}/file` : null,
            })),
            clause: c.clause,
            step: c.step ?? null,
            wcag: found.standard === 'rgaa' ? (findRgaa(c.number)?.wcag ?? []) : null,
            pageOutcomes: found.standard === 'rgaa' ? d.pages.map((p) => p.result.outcome) : null,
          }
        })
        const count = (status: string) => criteria.filter((c) => c.status === status).length
        const notEvaluated = count('notEvaluated')
        const table: AuditTable = {
          auditId: found.id,
          projectId: projectId!,
          auditName: found.name,
          wcagVersion: found.wcagVersion,
          wcagLevel: found.wcagLevel,
          lockedAt: found.lockedAt,
          scanId: completedScan.id,
          scanCreatedAt: completedScan.createdAt,
          pages: found.sample.pages.map((p) => ({ url: p.url, title: p.title, pageType: p.pageType })),
          summary: {
            total: criteria.length,
            passed: count('passed'),
            failed: count('failed'),
            notApplicable: count('notApplicable'),
            notEvaluated,
            metPercent: notEvaluated === 0 ? Math.floor((100 * (count('passed') + count('notApplicable'))) / criteria.length) : null,
          },
          criteria,
          standard: found.standard,
          standardVersion: found.standard === 'en301549' || found.standard === 'bitv' || found.standard === 'rgaa' ? found.checklistVersion : null,
          rgaa:
            found.standard === 'rgaa'
              ? rgaaRates(
                  items.map((c) => c.number),
                  (key) => result(key, null)?.outcome ?? 'notChecked',
                  found.sample.pages.map((p) => p.url),
                  (key, url) => result(key, url)?.outcome ?? 'notChecked',
                )
              : null,
        }
        return respond(200, table)
      }
      if (action === 'reports') {
        const list = (state.auditReports[auditId!] ??= [])
        if (method === 'GET') {
          const statementId = address.searchParams.get('statementId')
          const conformanceReportId = address.searchParams.get('conformanceReportId')
          const items = list.filter(
            (report) => (report.statementId ?? null) === statementId && (report.conformanceReportId ?? null) === conformanceReportId,
          )
          // The report of an audit under the RGAA is written in French.
          return respond(200, { defaultLanguage: found.standard === 'rgaa' ? 'fr' : (state.projects[0]?.defaultLanguage ?? 'en'), items })
        }
        if ((body?.kind ?? 'results') === 'results' && found.standard === 'rgaa' && body?.lang && body.lang !== 'fr') {
          return respond(400, { errors: { lang: ['The report of an audit under the RGAA is written in French only.'] } })
        }
        if (body?.kind === 'statement') {
          const statement = state.statements[auditId!]?.find((item) => item.id === body.statementId)
          if (!statement) {
            return respond(400, { errors: { statementId: ['Name a statement of this audit.'] } })
          }
          if (statement.missing.length > 0) {
            return respond(409, { title: 'The statement still lacks mandatory content.', code: 'incomplete', missing: statement.missing })
          }
        }
        if (body?.kind === 'conformance') {
          const conformance = state.conformanceReports?.[auditId!]?.find((item) => item.id === body.conformanceReportId)
          if (!conformance) {
            return respond(400, { errors: { conformanceReportId: ['Name a conformance report of this audit.'] } })
          }
          if (conformance.missing.length > 0) {
            return respond(409, { title: 'The conformance report still lacks mandatory content.', code: 'incomplete', missing: conformance.missing })
          }
        }
        const report: AuditReport = {
          id: `0193b0e0-0000-7000-9000-${String(list.length + 1).padStart(12, '0')}`,
          auditId: auditId!,
          kind: body?.kind ?? 'results',
          statementId: body?.statementId ?? null,
          conformanceReportId: body?.conformanceReportId ?? null,
          language: body?.kind === 'review' ? 'tr' : (body?.lang ?? 'en'),
          status: 'ready',
          createdAt: '2026-12-04T10:00:00Z',
          finishedAt: '2026-12-04T10:00:05Z',
          htmlBytes: 20480,
          pdfBytes: 81920,
        }
        list.unshift(report)
        return respond(202, report)
      }
      if (action === 'lock' && method === 'POST') {
        if (!found.lockedAt) {
          Object.assign(found, { status: 'completed', lockedAt: '2026-12-05T09:00:00Z', lockedBy: state.user?.email ?? null })
          found.sample.frozenAt ??= '2026-12-05T09:00:00Z'
        }
        return respond(200, found)
      }
      if (evidenceId) {
        const item = evidence.find((e) => e.id === Number(evidenceId))
        if (!item) return respond(404)
        if (method === 'DELETE') {
          if (found.lockedAt) return locked()
          state.auditEvidence[auditId!] = evidence.filter((e) => e !== item)
          return respond(204)
        }
        return new Response(new Uint8Array([0x89, 0x50, 0x4e, 0x47]), { status: 200, headers: { 'Content-Type': 'image/png' } })
      }
      const criterion = items.find((c) => c.number === number)
      if (!criterion) {
        return respond(404)
      }
      if (criterionAction === 'result' && method === 'PUT') {
        if (found.lockedAt) return locked()
        const now = `2026-12-05T10:${String(results.length).padStart(2, '0')}:00Z`
        let stored = result(criterion.number, body.pageUrl ?? null)
        if (body.version !== undefined && body.version !== (stored?.version ?? 0)) {
          return respond(409, { code: 'conflict', current: { ...value(stored), version: stored?.version ?? 0 } })
        }
        if (!stored) {
          stored = { criterion: criterion.number, pageUrl: body.pageUrl ?? null, outcome: 'notChecked', note: null, updatedBy: null, updatedAt: now, history: [] }
          results.push(stored)
        }
        const note = body.note?.trim() || null
        stored.history!.push({ outcome: body.outcome, noteChanged: note !== stored.note, changedAt: now })
        Object.assign(stored, { outcome: body.outcome, note, updatedBy: state.user?.email ?? null, updatedAt: now, version: (stored.version ?? 0) + 1 })
        state.confirmations?.[auditId!]?.splice(0, Infinity, ...state.confirmations[auditId!]!.filter((c) => c.criterion !== criterion.number))
        return respond(200, detail(criterion))
      }
      if (criterionAction === 'evidence' && method === 'POST') {
        if (found.lockedAt) return locked()
        const form = init?.body as FormData
        const kind = form.get('kind') as AuditEvidence['kind']
        const file = form.get('file') as File | null
        if (kind === 'screenshot' && (!file || !['image/png', 'image/jpeg', 'image/webp'].includes(file.type))) {
          return respond(400, { errors: { file: ['Use a PNG, JPEG or WebP image.'] } })
        }
        evidence.push({
          id: evidence.length + 1,
          kind,
          pageUrl: (form.get('pageUrl') as string | null) || null,
          value: kind === 'screenshot' ? file!.name : String(form.get('value')),
          note: (form.get('note') as string | null) || null,
          contentType: kind === 'screenshot' ? file!.type : null,
          fileSize: kind === 'screenshot' ? file!.size : null,
          createdBy: state.user?.email ?? null,
          createdAt: '2026-12-05T11:00:00Z',
          criterion: criterion.number,
        } as AuditEvidence)
        return respond(201, detail(criterion))
      }
      if (criterionAction === 'issues' && method === 'POST') {
        if (overall(criterion.number) !== 'fail') {
          return respond(400, { errors: { outcome: ['Only a failed criterion can be recorded as an issue.'] } })
        }
        const created: ManualIssue = {
          id: 900 + issues.length,
          criterion: criterion.number,
          title: body.title,
          pageUrl: body.pageUrl,
          selector: body.selector || null,
          impact: body.impact,
          status: 'open',
        }
        issues.push(created)
        state.issues.push({
          ...issueGroups[0]!,
          id: created.id,
          scanId: null,
          ruleId: 'manual',
          impact: created.impact,
          help: created.title,
          helpUrl: null,
          criteria: [{ number: criterion.number, name: criterion.name, level: criterion.level, version: criterion.version, en301549: criterion.clause }],
          viewports: [],
          occurrenceCount: 1,
          pageCount: created.pageUrl ? 1 : 0,
          samplePages: [],
          source: 'manual',
          title: created.title,
          pageUrl: created.pageUrl,
          selector: created.selector,
          auditId: found.id,
        })
        state.issueDetails[created.id] = manualIssueDetail({
          id: created.id,
          impact: created.impact,
          help: created.title,
          title: created.title,
          pageUrl: created.pageUrl,
          selector: created.selector,
          auditId: found.id,
          auditName: found.name,
          criteria: [{ number: criterion.number, name: criterion.name, level: criterion.level, version: criterion.version, en301549: criterion.clause }],
        })
        return respond(201, created)
      }
      if (!criterionAction) {
        return respond(200, detail(criterion))
      }
      return respond(405)
    }

    const auditsPath = /^\/api\/projects\/([\w-]+)\/audits(?:\/([\w-]+))?(?:\/(sample(?:\/suggestion|\/freeze)?))?$/.exec(path)
    if (auditsPath) {
      const [, projectId, auditId, action] = auditsPath
      if (!state.projects.some((p) => p.id === projectId)) {
        return respond(404)
      }
      const list = (state.audits[projectId!] ??= [])
      if (!auditId) {
        if (method === 'POST') {
          if (!body.name?.trim()) {
            return respond(400, { errors: { name: ['Enter a name of at most 200 characters.'] } })
          }
          const created = audit({
            id: `0193b0e0-0000-7000-8000-0000000a${String(list.length + 10).padStart(4, '0')}`,
            name: body.name,
            date: body.date,
            wcagVersion: body.wcagVersion,
            wcagLevel: body.wcagLevel,
            auditor: body.auditor || null,
            standard: body.standard ?? 'wcag',
            checklistVersion:
              body.standard === 'turkeyLevelA' ? 'V2.2.30.01'
              : body.standard === 'en301549' || body.standard === 'bitv' ? (body.checklistVersion ?? '3.2.1')
              : body.standard === 'rgaa' ? rgaaData.version
              : null,
            platform: body.platform ?? 'web',
            institution: body.institution || null,
          })
          list.unshift(created)
          return respond(201, created)
        }
        return respond(200, list.map((a) => ({
          id: a.id, name: a.name, date: a.date, wcagVersion: a.wcagVersion, wcagLevel: a.wcagLevel, auditor: a.auditor,
          status: a.status, standard: a.standard, checklistVersion: a.checklistVersion, platform: a.platform, pageCount: a.sample.pages.length, sampleFrozenAt: a.sample.frozenAt, lockedAt: a.lockedAt, updatedAt: a.updatedAt,
        })))
      }
      const found = list.find((a) => a.id === auditId)
      if (!found) {
        return respond(404)
      }
      const freeze = () => {
        found.sample.frozenAt ??= '2026-12-04T11:00:00Z'
        found.sample.frozenBy ??= state.user?.email ?? null
      }
      if (action === 'sample/suggestion') {
        return respond(200, state.suggestion ?? { scanId: null, scanUrl: null, scanFinishedAt: null, seed: body.seed ?? 99, randomCount: body.randomCount, pages: [], missing: [] })
      }
      if (action === 'sample/freeze') {
        freeze()
        return respond(200, found)
      }
      if (action === 'sample') {
        const urls = (body.pages as { url: string }[]).map((p) => p.url)
        if (urls.some((url) => !/^https?:\/\//.test(url))) {
          return respond(400, { errors: { 'pages[0].url': ['Enter a full http or https address.'] } })
        }
        if (found.sample.frozenAt) {
          const before = new Map(found.sample.pages.map((p) => [p.url, p]))
          const now = new Set(urls)
          for (const page of body.pages as Audit['sample']['pages']) {
            const was = before.get(page.url)
            if (!was || was.pageType !== page.pageType || was.note !== page.note) {
              found.sample.changes.unshift({ kind: was ? 'changed' : 'added', url: page.url, pageType: page.pageType, reason: page.reason, user: state.user?.email ?? null, changedAt: '2026-12-04T12:00:00Z' })
            }
          }
          for (const page of found.sample.pages.filter((p) => !now.has(p.url))) {
            found.sample.changes.unshift({ kind: 'removed', url: page.url, pageType: page.pageType, reason: page.reason, user: state.user?.email ?? null, changedAt: '2026-12-04T12:00:00Z' })
          }
        }
        found.sample = { ...found.sample, pages: body.pages, scanId: body.scanId, seed: body.seed, randomCount: body.randomCount }
        return respond(200, found)
      }
      if (method === 'DELETE') {
        state.audits[projectId!] = list.filter((a) => a.id !== auditId)
        return respond(204)
      }
      if (method === 'PUT') {
        if (!body.name?.trim()) {
          return respond(400, { errors: { name: ['Enter a name of at most 200 characters.'] } })
        }
        if (found.lockedAt) {
          return respond(409, { title: 'The audit is locked as completed and cannot be changed.', code: 'locked' })
        }
        Object.assign(found, { name: body.name, date: body.date, wcagVersion: body.wcagVersion, wcagLevel: body.wcagLevel, auditor: body.auditor || null, status: body.status })
        if (found.standard === 'turkeyLevelA') {
          Object.assign(found, { platform: body.platform ?? found.platform, institution: body.institution || null })
        }
        if (found.status !== 'draft') freeze()
      }
      return respond(200, found)
    }

    const trackerPath = /^\/api\/projects\/([\w-]+)\/issue-tracker(?:\/(test|summary|issues))?$/.exec(path)
    if (trackerPath) {
      const [, projectId, action] = trackerPath
      if (!state.projects.some((p) => p.id === projectId)) {
        return respond(404)
      }
      const stored = state.issueTrackers[projectId!]
      const summary = (t: IssueTracker) => ({ kind: t.kind, enabled: t.enabled, supportsAttachments: t.kind !== 'gitHub' })
      if (action === 'summary') {
        return stored ? respond(200, summary(stored)) : respond(204)
      }
      if (action === 'issues' && method === 'POST') {
        if (!stored?.enabled) {
          return respond(400, { errors: { tracker: ['The project is not connected to an issue tracker, or the connection is turned off.'] } })
        }
        let queued = 0
        for (const id of body.ids as number[]) {
          if (!state.trackerLinks[id]) {
            state.trackerLinks[id] = trackerLink(id, stored.kind, { includeScreenshot: !!body.includeScreenshot })
            queued++
          }
        }
        return respond(202, { queued, skipped: (body.ids as number[]).length - queued })
      }
      if (!action && method === 'GET') {
        return stored ? respond(200, stored) : respond(204)
      }
      if (!action && method === 'DELETE') {
        if (!stored) return respond(404)
        delete state.issueTrackers[projectId!]
        delete state.issueTrackerTokens[projectId!]
        return respond(204)
      }
      const errors: Record<string, string[]> = {}
      if (!body.target) errors.target = ['Enter the repository as owner/repository.']
      if (body.baseUrl && /\/\/(10\.|127\.|localhost|192\.168\.)/.test(body.baseUrl)) {
        errors.baseUrl = [`${new URL(body.baseUrl).hostname} is on the internal network. A self-hosted tracker there is reached only when it is listed in Scanner:AllowedPrivateTargets.`]
      }
      const moved = !!stored && (stored.kind !== body.kind || (stored.baseUrl ?? '') !== (body.baseUrl ?? ''))
      if (!body.token && (!stored || moved) && !(action === 'test' && stored && !moved)) {
        errors.token = [stored ? 'Enter the access token again: the service or its address changed.' : 'Enter the access token.']
      }
      if (Object.keys(errors).length > 0) {
        return respond(400, { errors })
      }
      if (action === 'test' && method === 'POST') {
        return respond(200, state.trackerTest ?? { succeeded: true, name: body.target, error: null })
      }
      if (!action && method === 'PUT') {
        const saved: IssueTracker = {
          kind: body.kind,
          baseUrl: body.baseUrl ?? null,
          target: body.target,
          userName: body.userName ?? null,
          issueType: body.issueType ?? null,
          labels: body.labels ?? [],
          severityLabels: !!body.severityLabels,
          assignees: body.assignees ?? [],
          onFixed: body.onFixed ?? 'close',
          autoOpenCritical: !!body.autoOpenCritical,
          enabled: body.enabled ?? true,
          tokenUnreadable: false,
          supportsAttachments: body.kind !== 'gitHub',
          createdAt: stored?.createdAt ?? '2026-12-07T10:00:00Z',
          updatedAt: '2026-12-07T10:00:00Z',
        }
        state.issueTrackers[projectId!] = saved
        if (body.token) state.issueTrackerTokens[projectId!] = body.token
        return respond(200, saved)
      }
    }

    const issueTrackerPath = /^\/api\/issues\/(\d+)\/tracker(?:\/(retry|refresh))?$/.exec(path)
    if (issueTrackerPath) {
      const issueId = Number(issueTrackerPath[1])
      const action = issueTrackerPath[2]
      const projectId = state.issueDetails?.[issueId]?.projectId ?? state.projects[0]?.id
      const tracker = projectId ? state.issueTrackers[projectId] : undefined
      const link = state.trackerLinks[issueId]
      if (!action && method === 'GET') {
        return respond(200, {
          tracker: tracker ? { kind: tracker.kind, enabled: tracker.enabled, supportsAttachments: tracker.kind !== 'gitHub' } : null,
          link: link ?? null,
        })
      }
      if (!action && method === 'POST') {
        if (!tracker?.enabled) {
          return respond(400, { errors: { tracker: ['The project is not connected to an issue tracker, or the connection is turned off.'] } })
        }
        if (link) {
          return respond(409, { title: 'The issue has already been opened in the tracker.' })
        }
        state.trackerLinks[issueId] = trackerLink(issueId, tracker.kind, { includeScreenshot: !!body?.includeScreenshot })
        return respond(202, state.trackerLinks[issueId])
      }
      if (!link) {
        return respond(404)
      }
      if (action === 'retry') {
        Object.assign(link, link.status === 'failed' ? { status: 'pending' } : { fixStatus: 'pending' }, { attempts: 0, error: null, nextAttemptAt: null })
        return respond(202, link)
      }
      if (action === 'refresh') {
        Object.assign(link, { externalClosed: true, stateCheckedAt: '2026-12-07T12:00:00Z' })
        return respond(200, link)
      }
    }

    const webhooksPath = /^\/api\/projects\/([\w-]+)\/webhooks(?:\/([\w-]+))?(?:\/(test|deliveries))?$/.exec(path)
    if (webhooksPath) {
      const [, projectId, hookId, action] = webhooksPath
      if (!state.projects.some((p) => p.id === projectId)) {
        return respond(404)
      }
      const hooks = (state.webhooks[projectId!] ??= [])
      if (!hookId && method === 'GET') {
        return respond(200, hooks)
      }
      const chatHosts: Record<string, RegExp> = {
        slack: /^https:\/\/hooks\.slack\.com\/services\//,
        teams: /^https:\/\/[\w.-]+\.(logic\.azure\.com|environment\.api\.powerplatform\.com)\//,
        discord: /^https:\/\/discord(app)?\.com\/api\/webhooks\//,
      }
      const validate = (isNew: boolean, kind: string) => {
        const errors: Record<string, string[]> = {}
        const chat = kind !== 'webhook'
        if (chat && !isNew && !body.url) {
          // keeps the stored address
        } else if (!/^https?:\/\//.test(body.url ?? '')) errors.url = ['Enter a full http or https address without a user name or fragment.']
        else if (chat && !chatHosts[kind]!.test(body.url)) {
          errors.url = [`${new URL(body.url).hostname} is not an address of ${kind}. Use the address the service gives.`]
        } else if (/\/\/(10\.|127\.|localhost|192\.168\.)/.test(body.url)) {
          errors.url = [`${new URL(body.url).hostname} is on the internal network. Webhooks are sent there only when it is listed in Scanner:AllowedPrivateTargets.`]
        }
        if (chat && body.secret !== undefined) {
          errors.secret = ['A chat channel has no secret: its address is kept secret instead.']
        } else if (!chat && (isNew || body.secret !== undefined) && (typeof body.secret !== 'string' || body.secret.length < 16)) {
          errors.secret = ['Use 16 to 256 characters.']
        }
        if (!body.events?.length) errors.events = ['Choose at least one event.']
        return errors
      }
      if (!hookId && method === 'POST') {
        const kind = body.kind ?? 'webhook'
        const errors = validate(true, kind)
        if (Object.keys(errors).length > 0) {
          return respond(400, { errors })
        }
        const shown = kind === 'webhook' ? body.url : `${new URL(body.url).origin}/…`
        const created = webhook({ id: `0193c000-0000-7000-8000-${String(hooks.length + 100).padStart(12, '0')}`, kind, url: shown, events: body.events, enabled: body.enabled })
        hooks.push(created)
        state.webhookSecrets[created.id] = kind === 'webhook' ? body.secret : body.url
        return respond(201, created)
      }
      const found = hooks.find((hook) => hook.id === hookId)
      if (!found) {
        return respond(404)
      }
      if (!action && method === 'PUT') {
        if (body.kind !== undefined && body.kind !== found.kind) {
          return respond(400, { errors: { kind: ['The kind of a webhook cannot be changed; add a new one instead.'] } })
        }
        const errors = validate(false, found.kind)
        if (Object.keys(errors).length > 0) {
          return respond(400, { errors })
        }
        if (found.kind === 'webhook') {
          Object.assign(found, { url: body.url })
          if (body.secret) state.webhookSecrets[found.id] = body.secret
        } else if (body.url) {
          Object.assign(found, { url: `${new URL(body.url).origin}/…` })
          state.webhookSecrets[found.id] = body.url
        }
        Object.assign(found, { events: body.events, enabled: body.enabled })
        return respond(200, found)
      }
      if (!action && method === 'DELETE') {
        state.webhooks[projectId!] = hooks.filter((hook) => hook.id !== hookId)
        delete state.deliveries[hookId!]
        return respond(204)
      }
      if (action === 'test' && method === 'POST') {
        const result = state.webhookTest ?? { ok: true }
        const made = delivery({
          id: `0193c000-0000-7000-8000-${String((state.deliveries[found.id]?.length ?? 0) + 500).padStart(12, '0')}`,
          event: 'ping',
          scanId: null,
          status: result.ok ? 'succeeded' : 'failed',
          responseStatus: result.ok ? 200 : null,
          error: result.ok ? null : result.error,
          createdAt: '2026-12-04T11:00:00Z',
        })
        state.deliveries[found.id] = [made, ...(state.deliveries[found.id] ?? [])]
        found.lastDelivery = made
        return respond(200, made)
      }
      if (action === 'deliveries' && method === 'GET') {
        return respond(200, state.deliveries[found.id] ?? [])
      }
    }

    const schedulePath = /^\/api\/projects\/([\w-]+)\/schedule$/.exec(path)
    if (schedulePath && method === 'PUT') {
      const found = state.projects.find((p) => p.id === schedulePath[1])
      if (!found) {
        return respond(404)
      }
      if (body.timeZone === 'Mars/Olympus') {
        return respond(400, { errors: { timeZone: ['Choose a time zone by its IANA name.'] } })
      }
      const { frequency, ...rest } = body
      found.schedule = {
        ...(found.schedule ?? { lastRunAt: null, lastOutcome: null, lastScanId: null }),
        schedule: frequency === 'off' ? null : { frequency, ...rest, days: frequency === 'weekly' ? rest.days : [] },
        nextRunAt: frequency === 'off' ? null : '2026-12-07T06:30:00Z',
      }
      return respond(200, found.schedule)
    }

    const toolbarPath = /^\/api\/projects\/([\w-]+)\/toolbar$/.exec(path)
    if (toolbarPath && method === 'PUT') {
      const found = state.projects.find((p) => p.id === toolbarPath[1])
      if (!found) {
        return respond(404)
      }
      found.toolbar = structuredClone(body)
      return respond(200, found.toolbar)
    }

    const projectPath = /^\/api\/projects\/([\w-]+)(\/scans)?$/.exec(path)
    if (projectPath) {
      const found = state.projects.find((p) => p.id === projectPath[1])
      if (!found) {
        return respond(404)
      }

      if (projectPath[2] && method === 'GET') {
        return respond(200, state.scans.filter((scan) => scan.projectId === found.id))
      }

      if (projectPath[2] && method === 'POST') {
        const url = body?.url ?? found.baseUrl
        if (new URL(url, 'http://invalid').host !== new URL(found.baseUrl).host) {
          return respond(400, { errors: { url: ['Enter an address on the project host.'] } })
        }
        const scan: ScanSummary = {
          ...runningScan,
          id: '0193b0e0-0000-7000-8000-0000000000b1',
          projectId: found.id,
          projectName: found.name,
          url,
          mode: body?.url ? 'page' : 'site',
          status: 'pending',
          issueCount: 0,
          pageCount: 0,
          pagesDone: 0,
        }
        state.scans = [scan, ...state.scans]
        state.details[scan.id] = { summary: scan, engineVersion: null, viewports: ['desktop', 'mobile'], pages: [], issues: [] }
        return respond(201, scan)
      }

      if (method === 'GET') {
        return respond(200, found)
      }

      if (method === 'PUT') {
        const invalid = validateProject(body)
        if (invalid) {
          return respond(400, { errors: invalid })
        }
        if (nameTaken(body.name, found.id)) {
          return respond(409, { code: 'projectNameTaken' })
        }
        const { team: chosenTeam, ...fields } = body
        Object.assign(found, fields)
        if (chosenTeam !== undefined) {
          found.team = teamOf(chosenTeam)
        }
        return respond(200, found)
      }

      if (method === 'DELETE') {
        state.projects = state.projects.filter((p) => p.id !== found.id)
        state.scans = state.scans.filter((scan) => scan.projectId !== found.id)
        return respond(204)
      }
    }

    const auditReportDelete = /^\/api\/audit-reports\/([\w-]+)$/.exec(path)
    if (auditReportDelete && method === 'DELETE') {
      for (const list of Object.values(state.auditReports)) {
        const index = list.findIndex((report) => report.id === auditReportDelete[1])
        if (index >= 0) {
          list.splice(index, 1)
          return respond(204)
        }
      }
      return respond(404)
    }

    const reportDelete = /^\/api\/reports\/([\w-]+)$/.exec(path)
    if (reportDelete && method === 'DELETE') {
      for (const list of Object.values(state.reports)) {
        const index = list.findIndex((report) => report.id === reportDelete[1])
        if (index >= 0) {
          list.splice(index, 1)
          return respond(204)
        }
      }
      return respond(404)
    }

    const reports = /^\/api\/scans\/([\w-]+)\/reports$/.exec(path)
    if (reports) {
      const found = state.details[reports[1]!]
      if (!found) {
        return respond(404)
      }
      const list = (state.reports[found.summary.id] ??= [])
      if (method === 'GET') {
        return respond(200, { defaultLanguage: state.projects[0]?.defaultLanguage ?? 'en', items: list })
      }
      if (found.summary.status === 'pending' || found.summary.status === 'running') {
        return respond(409, { code: 'scanNotFinished' })
      }
      const report = readyReport({
        id: `0193b0e0-0000-7000-8000-${String(list.length + 1).padStart(12, '0')}`,
        scanId: found.summary.id,
        language: body?.lang ?? 'en',
        detail: body?.detail ?? 'full',
        includeSummary: body?.includeSummary ?? false,
        status: 'pending',
        createdAt: '2026-12-03T10:00:00Z',
        finishedAt: null,
        issueCount: null,
        htmlBytes: null,
        pdfBytes: null,
      })
      list.unshift(report)
      return respond(202, report)
    }

    const cancel = /^\/api\/scans\/([\w-]+)\/cancel$/.exec(path)
    if (cancel && method === 'POST') {
      const found = state.details[cancel[1]!]
      if (!found) {
        return respond(404)
      }
      if (found.summary.status !== 'pending' && found.summary.status !== 'running') {
        return respond(409)
      }
      found.summary =
        found.summary.status === 'pending'
          ? { ...found.summary, status: 'cancelled', cancelRequested: true }
          : { ...found.summary, cancelRequested: true }
      return respond(202, found.summary)
    }

    const keyboard = /^\/api\/scans\/([\w-]+)\/pages\/(\d+)\/keyboard$/.exec(path)
    if (keyboard && method === 'GET') {
      const found = state.keyboards[`${keyboard[1]}/${keyboard[2]}`]
      return found ? respond(200, found) : respond(404)
    }

    const scanPage = /^\/api\/scans\/([\w-]+)\/pages\/(\d+)$/.exec(path)
    if (scanPage && method === 'GET') {
      const found = state.details[scanPage[1]!]
      const page = found && withIssueCounts(found, address.searchParams).find((p) => String(p.id) === scanPage[2])
      return page ? respond(200, page) : respond(404)
    }

    const scanList = /^\/api\/scans\/([\w-]+)\/(pages|findings|rule-groups)$/.exec(path)
    if (scanList && method === 'GET') {
      const found = state.details[scanList[1]!]
      if (!found) {
        return respond(404)
      }
      const query = address.searchParams
      return respond(
        200,
        scanList[2] === 'pages' ? scanPages(found, query) : scanList[2] === 'findings' ? scanFindings(found, query) : scanRuleGroups(found, query),
      )
    }

    const detail = /^\/api\/scans\/([\w-]+)$/.exec(path)
    if (detail && method === 'GET') {
      const found = state.details[detail[1]!]
      if (!found) {
        return respond(404)
      }
      const { summary, engineVersion, viewports, pages, comparison } = found
      return respond(200, {
        summary,
        engineVersion,
        viewports,
        checkedPageCount: pages.filter((p) => p.status === 'completed').length,
        comparison: comparison ?? null,
        documentCount: state.documents?.[detail[1]!]?.documents.length ?? 0,
        linkCount: state.links?.[detail[1]!]?.links.length ?? 0,
        brokenLinkCount: state.links?.[detail[1]!]?.links.filter((l) => l.status === 'broken').length ?? 0,
        mediaCount: state.media?.[detail[1]!]?.media.reduce((sum, m) => sum + m.pages.length, 0) ?? 0,
        modes: found.modes ?? null,
      })
    }

    if (detail && method === 'DELETE') {
      const found = state.details[detail[1]!]
      if (!found) {
        return respond(404)
      }
      if (state.auditLockedScans?.includes(detail[1]!)) {
        return respond(409, { title: 'The scan belongs to a completed audit.' })
      }

      delete state.details[detail[1]!]
      state.scans = state.scans.filter((scan) => scan.id !== detail[1])
      return respond(204)
    }

    return respond(404)
  }

  vi.stubGlobal('fetch', vi.fn(handler))
}

export interface MountedApp {
  wrapper: VueWrapper
  router: Router
  api: FakeApi
}

/** Mounts the whole app at `path` against a fake API, attached to the document so focus and axe work. */
/** A sign-language video of the project. */
export function signLanguageVideo(overrides: Partial<SignLanguageVideo> = {}): SignLanguageVideo {
  const id = overrides.id ?? 'sv-1'
  return {
    id,
    title: 'Welcome',
    language: 'gsg',
    interpreter: 'A. Interpreter',
    transcript: 'Welcome to our site.\nWe are open on weekdays.',
    fileName: 'welcome.mp4',
    contentType: 'video/mp4',
    fileSize: 3 * 1024 * 1024,
    durationSeconds: 75,
    renditionStatus: 'none',
    renditions: [],
    bindings: [
      { id: 1, kind: 'page', url: 'https://example.com/', selector: null, heading: null },
      { id: 2, kind: 'section', url: 'https://example.com/contact', selector: null, heading: 'Opening hours' },
    ],
    playerPath: `/sign-language/${project.id}/videos/${id}/player`,
    filePath: `/sign-language/${project.id}/videos/${id}/original.mp4`,
    createdAt: '2026-12-10T10:00:00Z',
    updatedAt: '2026-12-10T10:00:00Z',
    ...overrides,
  }
}

/** An audio version made from a PDF with three sections, not checked yet. */
export function audioVersion(overrides: Partial<AudioVersion> = {}): AudioVersion {
  const id = overrides.id ?? 'av-1'
  const projectId = overrides.projectId ?? project.id
  return {
    id,
    projectId,
    title: 'Annual report',
    language: 'en',
    source: 'pdf',
    fileName: 'report.pdf',
    sections: [
      { heading: 'Annual report 2026', level: 1, text: 'Our library opened two new reading rooms this year.' },
      { heading: 'Services', level: 2, text: 'We lend books, films and games.\n\nGroup visits are welcome.' },
      { heading: 'Contact', level: 2, text: 'Write to us at any time.' },
    ],
    confirmed: false,
    units: 7,
    audioStatus: 'none',
    audioVoice: null,
    audioBytes: 0,
    audioError: null,
    pagePath: `/api/projects/${projectId}/audio-versions/${id}/page`,
    createdBy: 'admin@example.org',
    createdAt: '2026-12-10T10:00:00Z',
    updatedAt: '2026-12-10T10:00:00Z',
    imageOnlyPages: [],
    ...overrides,
  }
}

/** A project's sign-language library with one video bound to the home page and a section. */
/** A content page with an easy-to-read text and the full text, opened 12 times. */
export function contentPage(overrides: Partial<ContentPage> = {}): ContentPage {
  return {
    id: 'cp-1',
    slug: 'abcd2345',
    path: '/c/abcd2345',
    address: 'https://access.example.org/c/abcd2345',
    title: 'Bus timetable',
    language: 'en',
    audioVersionId: null,
    signLanguageVideoId: null,
    easyReadText: 'Buses run every day.',
    fullText: 'Line 4 runs every ten minutes.',
    largePrint: false,
    indexable: false,
    alternatives: ['easyRead', 'fullText'],
    openCount: 12,
    createdAt: '2026-12-15T10:00:00Z',
    updatedAt: '2026-12-15T10:00:00Z',
    ...overrides,
  }
}

export function signLanguageLibrary(overrides: Partial<SignLanguageLibrary> = {}): SignLanguageLibrary {
  return {
    videos: [signLanguageVideo()],
    languages: [
      { code: 'tsm', abbreviation: 'TİD' },
      { code: 'gsg', abbreviation: 'DGS' },
      { code: 'ase', abbreviation: 'ASL' },
    ],
    maxBytes: 500 * 1024 * 1024,
    maxSeconds: 1200,
    renditions: false,
    coverage: {
      homePage: 'https://example.com/',
      homePageCovered: true,
      pages: [
        { url: 'https://example.com/', wholePage: true, sections: 0, videos: ['Welcome'] },
        { url: 'https://example.com/contact', wholePage: false, sections: 1, videos: ['Welcome'] },
      ],
      documents: 0,
      videos: 0,
      scanId: completedScan.id,
      scannedAt: '2026-12-01T10:00:00Z',
      scannedPages: 4,
      coveredScannedPages: 1,
    },
    ...overrides,
  }
}

export async function mountApp(path: string, api: FakeApi = fakeApi()): Promise<MountedApp> {
  installFakeApi(api)
  setLocale('en')
  await loadSession(true)

  const router = buildRouter(createMemoryHistory())
  await router.push(path)
  await router.isReady()

  const host = document.createElement('div')
  document.body.appendChild(host)

  const wrapper = mount(App, { attachTo: host, global: { plugins: [i18n, router] } })
  await flushPromises()

  return { wrapper, router, api }
}

export { i18n }

/** The completed scan compared with an earlier one: one new issue, one fixed, one found again. */
export const scanComparison: ScanComparison = {
  scanId: completedScan.id,
  earlierScanId: cancelledScan.id,
  earlierCreatedAt: '2026-11-30T09:00:00Z',
  laterScanId: completedScan.id,
  laterCreatedAt: completedScan.createdAt,
  commonPageCount: 2,
  stored: true,
  new: { count: 3, items: [issueGroups[0]!] },
  reopened: { count: 0, items: [] },
  fixed: { count: 1, items: [{ ...issueGroups[1]!, status: 'fixed' }] },
  recurring: { count: 4, items: [] },
}


/** The fake's statement of an audit with 55 criteria: one failed, 53 not evaluated, one passed. */
export function draftStatement(found: Audit, index: number, input: { template: StatementTemplate; language: ProjectLanguage; basis: GermanBasis | null }): Statement {
  const basis = input.template === 'germany' ? (input.basis ?? 'bitv') : null
  const france = input.template === 'france'
  const content: StatementContent = {
    basis,
    siteName: 'Example',
    organisation: found.institution,
    scope: 'https://example.com/',
    legislation: basis === 'bitv' ? 'dem Behindertengleichstellungsgesetz (BGG) und der Barrierefreie-Informationstechnik-Verordnung (BITV 2.0)' : null,
    standard: input.template === 'unitedKingdom' ? null : 'the Web Content Accessibility Guidelines (WCAG) 2.2, Level AA',
    status: basis === 'bfsg' ? null : 'partial',
    nonCompliances: [{ criterion: '1.1.1', text: 'Non-text Content: Logo without a text alternative' }],
    disproportionateBurden: null,
    outOfScope: null,
    alternatives: null,
    preparedOn: '2026-12-05',
    method: 'selfAssessment',
    methodNote: null,
    lastReviewedOn: null,
    feedbackUrl: null,
    contactEmail: null,
    contactPhone: null,
    contactDetails: null,
    enforcementBody: basis === 'bitv' ? 'Schlichtungsstelle nach dem Behindertengleichstellungsgesetz (BGG)' : null,
    enforcementUrl: basis === 'bitv' ? 'https://www.schlichtungsstelle-bgg.de/' : null,
    enforcementContact: null,
    northernIreland: false,
    serviceDescription: null,
    serviceDelivery: null,
    improvements: null,
    reportUrl: null,
    multiYearPlanUrl: null,
    actionPlanUrl: null,
    technologies: null,
    testEnvironment: null,
    tools: null,
  }
  if (france) {
    // France's draft: the law and the RGAA, the failed criterion with its number, and Eqlio among the tools.
    Object.assign(content, {
      legislation: "l'article 47 de la loi n° 2005-102 du 11 février 2005",
      standard: `le référentiel général d'amélioration de l'accessibilité (RGAA), version ${rgaaData.version}`,
      nonCompliances: [{ criterion: 'RGAA-1.1', text: `Critère 1.1 : ${findRgaa('1.1')!.title} Logo sans alternative textuelle.` }],
      tools: "Eqlio (analyse automatique avec le moteur de règles axe-core, grille d'audit RGAA)",
    })
  }
  return {
    id: `0193b0e0-0000-7000-a000-${String(index).padStart(12, '0')}`,
    auditId: found.id,
    template: input.template,
    language: input.language,
    content,
    fullConfirmedAt: null,
    createdAt: '2026-12-05T09:30:00Z',
    updatedAt: '2026-12-05T09:30:00Z',
    audit: {
      auditId: found.id,
      auditName: found.name,
      date: found.date,
      auditor: found.auditor,
      wcagVersion: found.wcagVersion,
      wcagLevel: found.wcagLevel,
      platform: found.platform,
      lockedAt: found.lockedAt,
      projectName: project.name,
      siteUrl: project.baseUrl,
      samplePages: found.sample.pages.length,
      summary: { total: 55, passed: 1, failed: 1, notApplicable: 0, notEvaluated: 53, metPercent: null },
      pageUrls: found.sample.pages.map((p) => p.url),
      standardVersion: france ? rgaaData.version : null,
      // France's statement reports the audit's rates: 2 criteria met of 3 applicable, pages at 50 % and 100 %.
      rgaa: france
        ? {
            statuses: { 'RGAA-1.1': 'nonConforming', 'RGAA-3.2': 'conforming', 'RGAA-11.1': 'conforming' },
            pages: [],
            openCells: 0,
            percentage: 66.666666666666666,
            average: 75,
            conforming: 2,
            nonConforming: 1,
            notApplicable: 0,
            notTested: 0,
            complete: true,
          }
        : null,
    },
    suggested: basis === 'bfsg' ? null : 'partial',
    fullNeedsConfirmation: true,
    failed: [{ number: '1.1.1', name: 'Non-text Content', note: 'Logo without a text alternative' }],
    missing: statementMissing(input.template, content),
  }
}

/**
 * A conformance report drafted from a fake audit: the WCAG tables hold two criteria each (1.1.1 failed, 2.1.1 passed,
 * 1.4.3 not evaluated), and the Section 508 edition adds a functional performance chapter and a hardware chapter.
 */
export function draftConformance(found: Audit, index: number, input: { edition: ConformanceEdition; language: ProjectLanguage }): ConformanceReport {
  const row = (number: string, name: string, level: string | null, auditStatus: ConformanceChapter['rows'][number]['auditStatus'], suggested: ConformanceChapter['rows'][number]['suggested']) => ({
    number,
    name,
    nameLanguage: null,
    wcagLevel: level,
    wcagVersion: level ? '2.0' : null,
    auditStatus,
    auditNote: number === '1.1.1' ? 'Logo without a text alternative' : null,
    pagesFailed: number === '1.1.1' ? 1 : 0,
    pagesChecked: auditStatus ? 2 : 0,
    suggested,
    level: null,
    remarks: null,
  })
  const chapters: ConformanceChapter[] = [
    {
      id: 'success_criteria_level_a',
      standard: 'wcag',
      seeWcag: false,
      usuallyNotApplicable: false,
      notApplicable: false,
      notes: null,
      rows: [row('1.1.1', 'Non-text Content', 'A', 'failed', 'partiallySupports'), row('2.1.1', 'Keyboard', 'A', 'passed', 'supports')],
    },
    {
      id: 'success_criteria_level_aa',
      standard: 'wcag',
      seeWcag: false,
      usuallyNotApplicable: false,
      notApplicable: false,
      notes: null,
      rows: [row('1.4.3', 'Contrast (Minimum)', 'AA', 'notEvaluated', 'notEvaluated')],
    },
  ]
  if (input.edition === 'section508' || input.edition === 'international') {
    chapters.push(
      {
        id: 'functional_performance_criteria',
        standard: 'section508',
        seeWcag: false,
        usuallyNotApplicable: false,
        notApplicable: false,
        notes: null,
        rows: [{ ...row('302.1', 'Without Vision', null, null, null), nameLanguage: input.language === 'en' ? null : 'en' }],
      },
      {
        id: 'hardware',
        standard: 'section508',
        seeWcag: false,
        usuallyNotApplicable: true,
        notApplicable: false,
        notes: null,
        rows: [{ ...row('402.2.1', 'Information Displayed On-Screen', null, null, null), nameLanguage: input.language === 'en' ? null : 'en' }],
      },
    )
  }
  const report: ConformanceReport = {
    id: `0193b0e0-0000-7000-b000-${String(index).padStart(12, '0')}`,
    auditId: found.id,
    edition: input.edition,
    language: input.language,
    content: {
      productName: project.name,
      productVersion: null,
      productDescription: project.baseUrl,
      reportDate: '2026-12-05',
      vendorName: found.institution,
      contactName: null,
      contactEmail: null,
      contactPhone: null,
      contactUrl: null,
      authorName: found.auditor,
      authorCompany: null,
      authorEmail: null,
      notes: null,
      evaluationMethods: null,
      legalDisclaimer: null,
      chapters: [],
      entries: [],
    },
    createdAt: '2026-12-05T09:30:00Z',
    updatedAt: '2026-12-05T09:30:00Z',
    audit: {
      auditId: found.id,
      auditName: found.name,
      date: found.date,
      auditor: found.auditor,
      standard: found.standard,
      standardVersion: null,
      wcagVersion: found.wcagVersion,
      wcagLevel: found.wcagLevel,
      lockedAt: found.lockedAt,
      projectName: project.name,
      siteUrl: project.baseUrl,
      samplePages: found.sample.pages.length,
      summary: { total: 55, passed: 1, failed: 1, notApplicable: 0, notEvaluated: 53, metPercent: null },
    },
    chapters,
    missing: [],
    undecided: 0,
    notEvaluated: 0,
  }
  applyConformance(report, report.content)
  return report
}

/** Stores the content and works out what is missing, as the API does. */
export function applyConformance(report: ConformanceReport, content: ConformanceContent) {
  report.content = content
  const entries = new Map(content.entries.map((entry) => [`${entry.chapter}|${entry.number}`, entry]))
  const left = new Map(content.chapters.map((chapter) => [chapter.chapter, chapter]))
  let undecided = 0
  let notEvaluated = 0
  for (const chapter of report.chapters) {
    chapter.notApplicable = left.get(chapter.id)?.notApplicable ?? false
    chapter.notes = left.get(chapter.id)?.notes ?? null
    for (const row of chapter.rows) {
      const entry = entries.get(`${chapter.id}|${row.number}`)
      row.level = entry?.level ?? null
      row.remarks = entry?.remarks ?? null
      if (!chapter.notApplicable && !row.level) undecided++
      if (!chapter.notApplicable && row.level === 'notEvaluated') notEvaluated++
    }
  }
  const empty = (value: string | null) => !value?.trim()
  const missing: string[] = []
  if (empty(content.productName)) missing.push('productName')
  if (!content.reportDate) missing.push('reportDate')
  if (empty(content.vendorName)) missing.push('vendorName')
  if (empty(content.contactEmail)) missing.push('contactEmail')
  if (empty(content.evaluationMethods)) missing.push('evaluationMethods')
  if (undecided > 0) missing.push('levels')
  report.missing = missing
  report.undecided = undecided
  report.notEvaluated = notEvaluated
}

function conformanceSummary(report: ConformanceReport): ConformanceReportSummary {
  return {
    id: report.id,
    edition: report.edition,
    language: report.language,
    productName: report.content.productName,
    missing: report.missing.length,
    undecided: report.undecided,
    notEvaluated: report.notEvaluated,
    createdAt: report.createdAt,
    updatedAt: report.updatedAt,
  }
}

/** The same rules as the API's, enough for the pages to show what is missing. */
export function statementMissing(template: StatementTemplate, content: StatementContent): string[] {
  const bfsg = template === 'germany' && content.basis === 'bfsg'
  const missing: string[] = []
  const empty = (value: string | null) => !value?.trim()
  if (empty(content.organisation)) missing.push('organisation')
  if (empty(content.scope)) missing.push('scope')
  if ((template === 'unitedKingdom' || template === 'france') && empty(content.siteName)) missing.push('siteName')
  if (template !== 'unitedKingdom' && !bfsg && empty(content.legislation)) missing.push('legislation')
  if (template !== 'unitedKingdom' && empty(content.standard)) missing.push('standard')
  if (!bfsg && !content.status) missing.push('status')
  if (
    !bfsg &&
    (content.status === 'partial' || content.status === 'notCompliant') &&
    content.nonCompliances.length === 0 &&
    empty(content.disproportionateBurden) &&
    empty(content.outOfScope)
  ) {
    missing.push('nonAccessibleContent')
  }
  if (!content.preparedOn) missing.push('preparedOn')
  if (!bfsg && empty(content.feedbackUrl) && empty(content.contactEmail) && empty(content.contactPhone)) missing.push('feedback')
  if (bfsg && empty(content.serviceDescription)) missing.push('serviceDescription')
  if (bfsg && empty(content.serviceDelivery)) missing.push('serviceDelivery')
  if (template === 'france') {
    // The RGAA's format links the multi-year plan and names the technologies and the test environment; the recourse is fixed.
    if (empty(content.multiYearPlanUrl ?? null)) missing.push('multiYearPlanUrl')
    if (empty(content.technologies ?? null)) missing.push('technologies')
    if (empty(content.testEnvironment ?? null)) missing.push('testEnvironment')
    return missing
  }
  if (template !== 'unitedKingdom' && empty(content.enforcementBody)) missing.push('enforcementBody')
  if (template !== 'unitedKingdom' && !bfsg && empty(content.enforcementUrl)) missing.push('enforcementUrl')
  return missing
}

function statementSummary(statement: Statement): StatementSummary {
  return {
    id: statement.id,
    template: statement.template,
    language: statement.language,
    basis: statement.content.basis,
    status: statement.content.status,
    missing: statement.missing.length,
    createdAt: statement.createdAt,
    updatedAt: statement.updatedAt,
  }
}

/** The signed-in user's notification settings, with what the installation decides. */
function notificationsOf(state: FakeApi): NotificationSettings {
  return {
    issues: true,
    language: 'en',
    digest: false,
    digestWhenQuiet: false,
    digestProjects: [],
    ...state.notificationSettings,
    mailConfigured: state.mail.configured,
    schedule: state.digestSchedule,
  }
}

/** The storage page's data for the fake projects: the first has a rule of its own and removed results. */
export function exampleStorage(state: FakeApi): Storage {
  return {
    retention: { keepScans: null, keepDays: 365 },
    databaseBytes: 48 * 1024 * 1024,
    files: 1240,
    fileBytes: 310 * 1024 * 1024,
    projects: state.projects.map((p, index) => ({
      id: p.id,
      name: p.name,
      retention: index === 0 ? { keepScans: 20, keepDays: null } : null,
      scans: state.scans.filter((scan) => scan.projectId === p.id).length + (index === 0 ? 24 : 0),
      prunedScans: index === 0 ? 6 : 0,
      databaseBytes: (index + 1) * 12 * 1024 * 1024,
      files: index === 0 ? 1200 : 40,
      fileBytes: index === 0 ? 300 * 1024 * 1024 : 10 * 1024 * 1024,
    })),
    cleanups: [
      { id: 2, kind: 'retention', at: '2026-12-05T03:30:00Z', projectId: state.projects[0]?.id ?? null, projectName: state.projects[0]?.name ?? null, scans: 6, pages: 120, findings: 840, reports: 2, files: 360, bytes: 90 * 1024 * 1024 },
      { id: 1, kind: 'project', at: '2026-12-01T10:00:00Z', projectId: null, projectName: null, scans: 3, pages: 30, findings: 210, reports: 0, files: 90, bytes: 20 * 1024 * 1024 },
    ],
  }
}

function retentionErrors(body: { keepScans?: unknown; keepDays?: unknown }) {
  const errors: Record<string, string[]> = {}
  const wrong = (value: unknown, max: number) =>
    value !== null && value !== undefined && (typeof value !== 'number' || !Number.isInteger(value) || value < 1 || value > max)
  if (wrong(body.keepScans, 10000)) errors.keepScans = ['Enter a whole number from 1 to 10000, or leave it empty.']
  if (wrong(body.keepDays, 36500)) errors.keepDays = ['Enter a whole number from 1 to 36500, or leave it empty.']
  return errors
}

/** The storage endpoints; null when the path is not one of them. */
function storageRoute(state: FakeApi, method: string, path: string, body: any): { status: number; body?: unknown } | null {
  const storage = (state.storage ??= exampleStorage(state))
  if (path === '/api/storage' && method === 'GET') {
    return state.failStorage ? { status: 500 } : { status: 200, body: storage }
  }
  if (path === '/api/storage/retention' && method === 'PUT') {
    const errors = retentionErrors(body)
    if (Object.keys(errors).length > 0) return { status: 400, body: { errors } }
    storage.retention = { keepScans: body.keepScans ?? null, keepDays: body.keepDays ?? null }
    return { status: 200, body: storage.retention }
  }
  if (path === '/api/storage/clean-up' && method === 'POST') {
    const counts = { scans: 2, pages: 10, findings: 40, reports: 1, files: 30, bytes: 3 * 1024 * 1024 }
    storage.cleanups.unshift({ id: storage.cleanups.length + 1, kind: 'retention', at: '2026-12-05T12:00:00Z', projectId: storage.projects[0]?.id ?? null, projectName: storage.projects[0]?.name ?? null, ...counts })
    return { status: 200, body: counts }
  }
  const projectPath = /^\/api\/projects\/([\w-]+)\/(retention|scans)$/.exec(path)
  const row = storage.projects.find((p) => p.id === projectPath?.[1])
  if (projectPath?.[2] === 'retention' && method === 'PUT') {
    if (!row) return { status: 404 }
    const errors = body.followInstallation ? {} : retentionErrors(body)
    if (Object.keys(errors).length > 0) return { status: 400, body: { errors } }
    row.retention = body.followInstallation ? null : { keepScans: body.keepScans ?? null, keepDays: body.keepDays ?? null }
    return { status: 200, body: { projectId: row.id, retention: row.retention } }
  }
  if (projectPath?.[2] === 'scans' && method === 'DELETE') {
    if (!row) return { status: 404 }
    const counts = { scans: row.scans, pages: row.scans * 5, findings: row.scans * 20, reports: 0, files: row.files, bytes: row.fileBytes }
    state.scans = state.scans.filter((scan) => scan.projectId !== row.id || scan.status === 'running' || scan.status === 'pending')
    storage.cleanups.unshift({ id: storage.cleanups.length + 1, kind: 'project', at: '2026-12-05T12:00:00Z', projectId: row.id, projectName: row.name, ...counts })
    Object.assign(row, { scans: 0, prunedScans: 0, files: 0, fileBytes: 0 })
    return { status: 200, body: counts }
  }
  return null
}

/** A link to the tracker, opened unless the fields say otherwise. */
export function trackerLink(issueId: number, kind: IssueTrackerLink['kind'], fields: Partial<IssueTrackerLink> = {}): IssueTrackerLink {
  return {
    issueId,
    kind,
    status: 'pending',
    fixStatus: 'none',
    externalId: null,
    url: null,
    externalClosed: null,
    stateCheckedAt: null,
    includeScreenshot: false,
    automatic: false,
    attempts: 0,
    error: null,
    nextAttemptAt: null,
    fixedSentAt: null,
    createdAt: '2026-12-07T10:00:00Z',
    ...fields,
  }
}

/** A connection to a tracker as the API answers it. */
export function issueTracker(fields: Partial<IssueTracker> = {}): IssueTracker {
  return {
    kind: 'gitLab',
    baseUrl: null,
    target: 'acme/website',
    userName: null,
    issueType: null,
    labels: ['accessibility'],
    severityLabels: false,
    assignees: [],
    onFixed: 'close',
    autoOpenCritical: false,
    enabled: true,
    tokenUnreadable: false,
    supportsAttachments: true,
    createdAt: '2026-12-07T10:00:00Z',
    updatedAt: '2026-12-07T10:00:00Z',
    ...fields,
  }
}
