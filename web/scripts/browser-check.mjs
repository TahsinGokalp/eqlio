// Opens the built interface in a real browser and checks every page in the light and dark theme,
// at desktop width, at 320 px and at 200 % zoom: axe-core (including colour contrast and target
// size), horizontal scrolling, and a visible focus indicator on every element reached with Tab.
//
// Usage: npm run build && npm run check:browser [-- <screenshot directory>]
// ONLY=<regular expression> checks only some pages; SHARD=<k>/<n> checks the k-th of n parts.
// LOCALE=<language> shows the pages that do not name a language in that one instead of English, to check a
// translation for text that does not fit.
// Needs Chromium for playwright-core (npx playwright-core install chromium).

import { createReadStream, existsSync, mkdirSync, readdirSync, readFileSync, statSync } from 'node:fs'
import { createServer } from 'node:http'
import { createRequire } from 'node:module'
import { extname, join, resolve } from 'node:path'
import { chromium } from 'playwright-core'

const require = createRequire(import.meta.url)
const root = resolve(import.meta.dirname, '..')
const dist = join(root, 'dist')
const shots = process.argv[2] ? resolve(process.argv[2]) : undefined
const axeSource = readFileSync(require.resolve('axe-core/axe.min.js'), 'utf8')

if (!existsSync(join(dist, 'index.html'))) {
  console.error('Build the interface first: npm run build')
  process.exit(2)
}

if (shots) {
  mkdirSync(shots, { recursive: true })
}

// --- static server for dist, with the single-page fallback the API also uses ---------------

const types = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.svg': 'image/svg+xml' }

const server = createServer((request, response) => {
  const path = decodeURIComponent(new URL(request.url, 'http://localhost').pathname)
  let file = join(dist, path)
  if (!file.startsWith(dist) || !existsSync(file) || statSync(file).isDirectory()) {
    file = join(dist, 'index.html')
  }
  response.writeHead(200, { 'Content-Type': types[extname(file)] ?? 'application/octet-stream' })
  createReadStream(file).pipe(response)
})
await new Promise((done) => server.listen(0, '127.0.0.1', done))
const origin = `http://127.0.0.1:${server.address().port}`

// --- fake API -------------------------------------------------------------------------------

const apiTokens = [
  { id: 't1', name: 'Continuous integration pipeline for the main website', hint: 'eqlio_AbCd', scope: 'readWrite', createdAt: '2026-12-01T10:00:00Z', expiresAt: '2027-03-01T10:00:00Z', lastUsedAt: '2026-12-02T08:30:00Z', revokedAt: null },
  { id: 't2', name: 'Old script', hint: 'eqlio_XyZ1', scope: 'read', createdAt: '2026-11-01T10:00:00Z', expiresAt: null, lastUsedAt: null, revokedAt: '2026-11-20T10:00:00Z' },
]
const openApi = {
  info: { title: 'Eqlio API', version: 'v1' },
  paths: {
    '/api/projects/{id}/scans': {
      get: { summary: "The project's 50 most recent scans", tags: ['Scans'] },
      post: { summary: 'Queue a scan: the whole site, one page (url), or a crawl from a page (url and mode site)', tags: ['Scans'] },
    },
    '/api/scans/{id}/issue-groups/export': { get: { summary: "The scan's whole filtered issue list as a CSV or JSON download", tags: ['Issues'] } },
    '/api/tokens/{id}': { delete: { summary: 'Revoke an API token; requests signed with it are refused from then on', tags: ['API tokens'] } },
  },
}

const user = { id: '1', email: 'admin@example.com', role: 'owner', hasPassword: true }
const sso = {
  configured: true,
  enabled: true,
  discoveryUrl: 'https://login.identity-provider.example.org/realms/accessibility-team/.well-known/openid-configuration',
  clientId: 'eqlio-production',
  hasClientSecret: true,
  clientSecretUnreadable: false,
  scopes: 'openid profile email',
  signUp: 'allowedDomains',
  allowedDomains: ['example.org', 'accessibility.example.org'],
  roleClaim: 'groups',
  roleMappings: [
    { value: 'eqlio-administrators-of-the-accessibility-team', role: 'admin' },
    { value: 'web-team', role: 'member' },
  ],
  localSignInDisabled: false,
  redirectUri: 'https://eqlio.example.org/api/auth/sso/callback',
  updatedAt: '2026-12-04T09:00:00Z',
}
const ldap = {
  configured: true,
  enabled: true,
  host: 'domain-controller-01.corporate-directory.example.org',
  port: 636,
  security: 'ldaps',
  verifyCertificate: true,
  trustedCertificate: null,
  bindDn: 'CN=Eqlio service account,OU=Service accounts,OU=Accessibility team,DC=corporate-directory,DC=example,DC=org',
  hasBindPassword: true,
  bindPasswordUnreadable: false,
  searchBase: 'OU=People,DC=corporate-directory,DC=example,DC=org',
  userFilter: '(&(objectClass=user)(sAMAccountName={username})(!(userAccountControl:1.2.840.113556.1.4.803:=2)))',
  emailAttribute: 'mail',
  nameAttribute: 'displayName',
  trustEmail: true,
  groupSource: 'search',
  groupAttribute: 'memberOf',
  groupSearchBase: 'OU=Groups,DC=corporate-directory,DC=example,DC=org',
  groupFilter: '(&(objectClass=group)(member:1.2.840.113556.1.4.1941:={dn}))',
  signUp: 'allowedDomains',
  allowedDomains: ['example.org'],
  roleMappings: [{ value: 'CN=Eqlio administrators of the accessibility team,OU=Groups,DC=corporate-directory,DC=example,DC=org', role: 'admin' }],
  localSignInDisabled: false,
  updatedAt: '2026-12-09T09:00:00Z',
}
const saml = {
  configured: true,
  enabled: true,
  metadataUrl: 'https://login.identity-provider.example.org/realms/accessibility-team/protocol/saml/descriptor',
  metadataReadAt: '2026-12-08T09:00:00Z',
  idpEntityId: 'https://login.identity-provider.example.org/realms/accessibility-team',
  singleSignOnUrl: 'https://login.identity-provider.example.org/realms/accessibility-team/protocol/saml',
  certificates: [
    { subject: 'CN=accessibility-team, OU=Identity and access management, O=Example Organisation', thumbprint: 'A1B2C3', notAfter: '2028-01-01T00:00:00Z' },
    { subject: 'CN=accessibility-team-previous-key', thumbprint: 'D4E5F6', notAfter: '2026-01-01T00:00:00Z' },
  ],
  wantsSignedRequests: true,
  metadataError: null,
  emailAttribute: 'email',
  nameAttribute: 'displayName',
  roleAttribute: 'http://schemas.microsoft.com/ws/2008/06/identity/claims/groups',
  trustEmail: true,
  signUp: 'allowedDomains',
  allowedDomains: ['example.org'],
  roleMappings: [{ value: 'eqlio-administrators-of-the-accessibility-team', role: 'admin' }],
  localSignInDisabled: false,
  serviceProviderEntityId: 'https://eqlio.example.org/api/auth/saml/metadata',
  acsUrl: 'https://eqlio.example.org/api/auth/saml/acs',
  serviceProviderMetadataUrl: 'https://eqlio.example.org/api/auth/saml/metadata',
  updatedAt: '2026-12-08T09:00:00Z',
}
const reportShares = [
  { id: 's1', projectId: 'p1', kind: 'scan', reportId: 'r1', scanId: 'a1', auditId: null, title: 'https://www.example.com/a/rather/long/start/address/for/narrow/screens', language: 'tr', reportCreatedAt: '2026-12-02T10:00:00Z', createdBy: 'accessibility-lead-with-a-long-address@example.org', createdAt: '2026-12-03T09:00:00Z', expiresAt: '2027-01-02T09:00:00Z', lastAccessedAt: '2026-12-04T12:30:00Z', accessCount: 4, hasPassword: true },
  { id: 's2', projectId: 'p1', kind: 'audit', reportId: 'ar1', scanId: null, auditId: 'au1', title: 'Accessibility audit of the customer portal before the spring release', language: 'en', reportCreatedAt: '2026-12-05T10:00:00Z', createdBy: null, createdAt: '2026-12-05T11:00:00Z', expiresAt: '2027-12-05T11:00:00Z', lastAccessedAt: null, accessCount: 0, hasPassword: false },
]

const reportLogo = {
  file: `data:image/svg+xml;base64,${Buffer.from('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 40"><rect width="120" height="40" fill="#0f766e"/><text x="10" y="27" fill="#ffffff" font-size="20">Kurum</text></svg>').toString('base64')}`,
  contentType: 'image/svg+xml',
  altText: 'Örnek Kurum logosu',
  updatedAt: '2026-12-05T10:00:00Z',
}

const users = [
  { id: '1', email: 'admin@example.com', role: 'owner', status: 'active', createdAt: '2026-12-01T10:00:00Z', disabledAt: null, invitationExpiresAt: null, isYou: true },
  { id: '2', email: 'accessibility-lead-with-a-long-address@example.org', role: 'admin', status: 'active', createdAt: '2026-12-02T10:00:00Z', disabledAt: null, invitationExpiresAt: null, isYou: false },
  { id: '3', email: 'editor@example.org', role: 'member', status: 'invited', createdAt: '2026-12-04T10:00:00Z', disabledAt: null, invitationExpiresAt: '2026-12-11T10:00:00Z', isYou: false },
  { id: '4', email: 'former@example.org', role: 'viewer', status: 'disabled', createdAt: '2026-11-04T10:00:00Z', disabledAt: '2026-12-03T10:00:00Z', invitationExpiresAt: null, isYou: false },
]
const storage = {
  retention: { keepScans: null, keepDays: 365 },
  databaseBytes: 48 * 1024 * 1024,
  files: 1240,
  fileBytes: 310 * 1024 * 1024,
  projects: [
    { id: 'p1', name: 'Example site with a rather long project name', retention: { keepScans: 20, keepDays: 90 }, scans: 28, prunedScans: 6, databaseBytes: 36 * 1024 * 1024, files: 1200, fileBytes: 300 * 1024 * 1024 },
    { id: 'p2', name: 'Docs', retention: null, scans: 0, prunedScans: 0, databaseBytes: 12 * 1024, files: 0, fileBytes: 0 },
  ],
  cleanups: [
    { id: 2, kind: 'retention', at: '2026-12-05T03:30:00Z', projectId: 'p1', projectName: 'Example site with a rather long project name', scans: 6, pages: 120, findings: 840, reports: 2, files: 360, bytes: 90 * 1024 * 1024 },
    { id: 1, kind: 'project', at: '2026-12-01T10:00:00Z', projectId: null, projectName: null, scans: 3, pages: 30, findings: 210, reports: 0, files: 90, bytes: 20 * 1024 * 1024 },
  ],
}
const securityEvents = [
  { id: 3, at: '2026-12-04T10:00:00Z', kind: 'userInvited', actorEmail: 'admin@example.com', targetEmail: 'editor@example.org', projectId: null, detail: 'member' },
  { id: 2, at: '2026-12-03T10:00:00Z', kind: 'roleChanged', actorEmail: 'admin@example.com', targetEmail: 'accessibility-lead-with-a-long-address@example.org', projectId: null, detail: 'member → admin' },
  { id: 1, at: '2026-12-02T10:00:00Z', kind: 'mailSettingsChanged', actorEmail: 'admin@example.com', targetEmail: null, projectId: null, detail: 'mail.example.org (password changed)' },
]
/** Audit log entries with long addresses, a token, a failed sign-in without an address and a before and after summary. */
const auditLogEntries = [
  { id: 6, at: '2026-12-05T10:00:00Z', kind: 'projectChanged', actorEmail: 'accessibility-lead-with-a-long-address@example.org', actorTokenName: 'Deploy pipeline of the main web shop', ipAddress: '2001:db8:85a3:0000:0000:8a2e:0370:7334', targetEmail: null, projectId: 'p1', projectName: 'Example shop', recordType: 'project', recordId: '0193b0e0-0000-7000-8000-000000000001', detail: 'Example shop: settings', before: '{"baseUrl":"https://example.com/","settings.maxPages":100}', after: '{"baseUrl":"https://www.example.com/a/very/long/path/that/has/to/wrap/on/small/screens","settings.maxPages":500}' },
  { id: 5, at: '2026-12-05T09:00:00Z', kind: 'signInFailed', actorEmail: null, actorTokenName: null, ipAddress: '203.0.113.7', targetEmail: null, projectId: null, projectName: null, recordType: null, recordId: null, detail: 'unknown account', before: null, after: null },
  { id: 4, at: '2026-12-05T08:00:00Z', kind: 'signedIn', actorEmail: 'admin@example.com', actorTokenName: null, ipAddress: null, targetEmail: 'admin@example.com', projectId: null, projectName: null, recordType: 'user', recordId: '1', detail: 'password', before: null, after: null },
  { id: 3, at: '2026-12-04T10:00:00Z', kind: 'scanDeleted', actorEmail: 'admin@example.com', actorTokenName: null, ipAddress: '198.51.100.4', targetEmail: null, projectId: 'gone', projectName: null, recordType: 'scan', recordId: '0193b0e0-0000-7000-8000-000000000009', detail: null, before: '{"pages":12,"findings":40,"reports":1,"files":13}', after: null },
]
const project = {
  id: 'p1',
  name: 'Example site with a fairly long name for narrow screens',
  baseUrl: 'https://example.com/',
  defaultLanguage: 'en',
  toolbar: { position: 'right', color: '#1d4ed8', language: 'en', features: ['text', 'spacing', 'font', 'colors', 'links', 'motion', 'guide', 'read'] },
  schedule: {
    schedule: { frequency: 'weekly', days: ['monday', 'wednesday', 'friday'], dayOfMonth: 1, time: '02:30', timeZone: 'America/Argentina/Buenos_Aires' },
    nextRunAt: '2026-12-07T05:30:00Z',
    lastRunAt: '2026-12-04T05:30:00Z',
    lastOutcome: 'skipped',
    lastScanId: 'a2',
  },
  settings: {
    maxPages: 100,
    useSitemap: true,
    followLinks: true,
    maxDepth: 10,
    respectRobotsTxt: true,
    requestDelayMs: 500,
    includePatterns: ['/guide/*'],
    excludePatterns: ['/admin/*', '/a/very/long/path/pattern/that/has/to/wrap/on/narrow/screens/*'],
    viewports: ['desktop', 'mobile'],
    wcagVersion: '2.2',
    wcagLevel: 'AA',
    concurrency: 2,
    fullPageScreenshots: true,
  },
  scanCount: 4,
  createdAt: '2026-11-30T10:00:00Z',
  updatedAt: '2026-11-30T10:00:00Z',
  score: { scanId: 'a1', scannedAt: '2026-12-01T10:00:00Z', value: 46, version: 1, issues: { critical: 1, serious: 1, moderate: 0, minor: 0 } },
}
const completed = {
  id: 'a1',
  projectId: project.id,
  projectName: project.name,
  url: 'https://example.com/',
  mode: 'site',
  status: 'completed',
  pageTitle: 'Example Domain',
  error: null,
  problem: null,
  issueCount: 3,
  needsReviewCount: 2,
  pageCount: 3,
  pagesDone: 3,
  limitReached: true,
  cancelRequested: false,
  createdAt: '2026-12-01T10:00:00Z',
  finishedAt: '2026-12-01T10:00:20Z',
  trigger: 'scheduled',
  score: { value: 46, version: 1, issues: { critical: 1, serious: 1, moderate: 0, minor: 0 } },
}
const failed = { ...completed, id: 'a2', mode: 'page', url: 'https://unreachable.example/', status: 'failed', pageTitle: null, error: 'The host name unreachable.example could not be found.', problem: { code: 'hostNotFound', args: { host: 'unreachable.example' } }, issueCount: 0, pageCount: 1, pagesDone: 1, limitReached: false }
const running = { ...completed, id: 'a3', url: 'https://example.org/a/very/long/path/that/has/to/wrap/on/narrow/screens?with=query', status: 'running', pageTitle: null, issueCount: 1, pageCount: 40, pagesDone: 12, limitReached: false }
const pending = { ...completed, id: 'a4', url: 'https://example.net/', status: 'pending', pageTitle: null, issueCount: 0, pageCount: 0, pagesDone: 0, limitReached: false }
const cancelled = { ...completed, id: 'a5', status: 'cancelled', pageCount: 2, pagesDone: 2, limitReached: false }
const page = (id, url, extra = {}) => ({ id, url, finalUrl: null, status: 'completed', reason: null, httpStatus: 200, title: null, error: null, problem: null, viewportProblems: null, depth: 1, viewports: (extra.status ?? 'completed') === 'completed' ? ['desktop', 'mobile'] : [], issueCount: 0, hasScreenshot: id === 1, ...extra })
const issues = [
  { id: 1, hasScreenshot: true, screenshotSkip: null, pageId: 1, ruleId: 'image-alt', impact: 'critical', help: 'Images must have alternative text', description: 'Ensure <img> elements have alternative text or a role of none or presentation', helpUrl: 'https://example.com/rules/image-alt', kind: 'violation', bestPractice: false, criteria: [{ number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0', en301549: '9.1.1.1' }], viewports: ['desktop', 'mobile'], selector: 'img.logo', html: '<img class="logo" src="/assets/images/a-very-long-file-name-that-should-wrap.png">' },
  { id: 2, hasScreenshot: false, screenshotSkip: 'limit', pageId: 2, ruleId: 'color-contrast', impact: 'serious', help: 'Elements must meet minimum color contrast ratio thresholds', description: null, helpUrl: 'https://example.com/rules/color-contrast', kind: 'violation', bestPractice: false, criteria: [{ number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', version: '2.0', en301549: '9.1.4.3' }], viewports: ['mobile'], selector: 'footer > p', html: '<p>Fine print</p>' },
  { id: 3, hasScreenshot: false, screenshotSkip: 'hidden', pageId: 1, ruleId: 'region', impact: 'moderate', help: 'All page content should be contained by landmarks', description: null, helpUrl: null, kind: 'violation', bestPractice: true, criteria: [], viewports: ['desktop'], selector: 'body > p', html: '<p>Hello</p>' },
]
const sitePages = [
  page(1, 'https://example.com/', { title: 'Example Domain', depth: 0, issueCount: 2, hasKeyboard: true }),
  page(2, 'https://example.com/a/very/long/path/that/has/to/wrap/on/narrow/screens/about', { title: 'About us', issueCount: 1, viewports: ['desktop'], viewportProblems: [{ viewport: 'mobile', problem: { code: 'networkError', args: { detail: 'net::ERR_CONNECTION_RESET at https://example.com/a/very/long/path/that/has/to/wrap/on/narrow/screens/about' } } }], finalUrl: 'https://example.com/a/very/long/path/that/has/to/wrap/on/narrow/screens/about/' }),
  page(3, 'https://example.com/private/', { status: 'skipped', reason: 'robots', httpStatus: null, problem: { code: 'robotsDisallowed' } }),
  page(4, 'https://example.com/missing', { status: 'failed', reason: 'httpError', httpStatus: 404, problem: { code: 'httpStatus', args: { status: '404' } } }),
]
// User flows: a sign-in flow, and a journey whose latest run stopped at a step.
const flowRunSteps = [
  { position: 0, flow: 'signIn', index: 0, action: 'goto', description: '/account/sign-in', status: 'passed', url: 'https://example.com/account/sign-in', durationMs: 900, problem: null, hasScreenshot: false },
  { position: 1, flow: 'signIn', index: 1, action: 'fill', description: 'label "Email address of the customer account"', status: 'passed', url: 'https://example.com/account/sign-in', durationMs: 120, problem: null, hasScreenshot: false },
  { position: 2, flow: 'journey', index: 0, action: 'goto', description: '/checkout/a/very/long/path/that/has/to/wrap/on/narrow/screens', status: 'passed', url: 'https://example.com/checkout', durationMs: 1400, problem: null, hasScreenshot: false },
  { position: 3, flow: 'journey', index: 1, action: 'scan', description: 'Cart — error shown', status: 'passed', url: 'https://example.com/checkout', durationMs: 5200, problem: null, hasScreenshot: false },
  {
    position: 4, flow: 'journey', index: 2, action: 'click', description: 'button "Continue to payment and delivery options"', status: 'failed', url: 'https://example.com/checkout',
    durationMs: 15000, problem: { code: 'flowElementNotFound', args: { target: 'button "Continue to payment and delivery options"', seconds: '15' } }, hasScreenshot: true,
  },
  { position: 5, flow: 'journey', index: 3, action: 'scan', description: 'Payment', status: 'notRun', url: null, durationMs: 0, problem: null, hasScreenshot: false },
]
const flowRun = { scanId: 'a7', status: 'failed', problem: { code: 'flowStepFailed', args: { flow: 'Checkout', step: '3', action: 'click' } }, createdAt: '2026-12-04T11:00:00Z', finishedAt: '2026-12-04T11:00:25Z', steps: flowRunSteps }
const flows = [
  {
    id: 'fl1', name: 'Sign in to the customer portal', kind: 'signIn',
    steps: [
      { action: 'goto', url: '/account/sign-in' },
      { action: 'fill', target: { label: 'Email address of the customer account' }, text: 'accessibility-tester@example.org' },
      { action: 'fill', target: { label: 'Password' }, secret: 'password' },
      { action: 'click', target: { role: 'button', name: 'Sign in' } },
    ],
    secretNames: ['password'], secretsOrigin: 'https://example.com', secretsOriginMatches: true, secretsUnreadable: false,
    createdAt: '2026-12-04T10:00:00Z', updatedAt: '2026-12-04T10:00:00Z', lastRun: null,
  },
  {
    id: 'fl2', name: 'Checkout', kind: 'journey',
    steps: [
      { action: 'goto', url: '/checkout/a/very/long/path/that/has/to/wrap/on/narrow/screens' },
      { action: 'scan', state: 'Cart — error shown' },
      { action: 'click', target: { role: 'button', name: 'Continue to payment and delivery options' } },
      { action: 'select', target: { css: '#delivery-option' }, option: 'Express' },
      { action: 'wait', milliseconds: 500 },
      { action: 'scan', state: 'Payment' },
    ],
    secretNames: [], secretsOrigin: null, secretsOriginMatches: true, secretsUnreadable: false,
    createdAt: '2026-12-04T10:00:00Z', updatedAt: '2026-12-04T10:00:00Z', lastRun: flowRun,
  },
]
const flowScan = { ...completed, id: 'a7', mode: 'flow', status: 'failed', trigger: 'manual', pageTitle: 'Checkout', flowId: 'fl2', flowName: 'Checkout', pageCount: 1, pagesDone: 1, limitReached: false, problem: flowRun.problem, error: 'The flow stopped.' }

const details = {
  a1: { summary: completed, engineVersion: '4.11.0', viewports: ['desktop', 'mobile'], pages: sitePages, issues },
  a2: { summary: failed, engineVersion: null, viewports: ['desktop'], pages: [page(1, failed.url, { status: 'failed', reason: 'blocked', httpStatus: null, problem: failed.problem })], issues: [] },
  a3: {
    summary: running,
    engineVersion: '4.11.0',
    viewports: ['desktop', 'mobile'],
    pages: [{ ...sitePages[0], viewports: ['desktop'] }, page(2, 'https://example.org/b', { status: 'running', httpStatus: null }), page(3, 'https://example.org/c', { status: 'queued', httpStatus: null })],
    issues: [issues[0]],
  },
  a5: { summary: cancelled, engineVersion: '4.11.0', viewports: ['desktop'], pages: [sitePages[0], page(2, 'https://example.com/b', { status: 'cancelled', httpStatus: null })], issues: issues.filter((issue) => issue.pageId === 1) },
  a7: {
    summary: flowScan,
    engineVersion: '4.11.0',
    viewports: ['desktop'],
    pages: [page(1, 'https://example.com/checkout#state=Cart%20%E2%80%94%20error%20shown', { title: 'Checkout', state: 'Cart — error shown', depth: 0, issueCount: 1, hasScreenshot: false })],
    issues: issues.filter((issue) => issue.pageId === 1).slice(0, 1),
    flowSteps: flowRunSteps,
  },
  // A long scan, read a page at a time.
  a6: {
    summary: { ...completed, id: 'a6', pageCount: 120, pagesDone: 120, limitReached: false },
    engineVersion: '4.11.0',
    viewports: ['desktop', 'mobile'],
    pages: Array.from({ length: 120 }, (_, index) => page(index + 1, `https://example.com/docs/${index + 1}`, { title: `Guide ${index + 1}`, issueCount: 1, hasScreenshot: false })),
    issues: Array.from({ length: 120 }, (_, index) => ({ ...issues[0], id: 100 + index, pageId: index + 1, selector: `img.n${index}` })),
  },
}

/** The scan lists the scan page reads a page at a time, as the API answers them. */
function scanList(scan, kind, query) {
  const paged = (items) => {
    const number = Number(query.get('page') ?? 1)
    return { items: items.slice((number - 1) * 50, number * 50), total: items.length, page: number, pageSize: 50 }
  }
  const viewport = query.get('viewport')
  const pageId = query.get('pageId')
  const unsized = scan.issues
    .filter((issue) => (!pageId || String(issue.pageId) === pageId) && (!query.get('kind') || issue.kind === query.get('kind')))
    .map((issue) => ({ ...issue, pageUrl: scan.pages.find((p) => p.id === issue.pageId)?.url ?? null }))
  const shown = unsized.filter((issue) => !viewport || issue.viewports.includes(viewport))
  if (kind === 'pages') {
    return paged(scan.pages.map((p) => (viewport ? { ...p, issueCount: scan.issues.filter((i) => i.pageId === p.id && i.viewports.includes(viewport)).length } : p)))
  }
  if (kind === 'findings') return paged(shown.filter((issue) => issue.ruleId === query.get('rule')))
  const rules = [...new Set(shown.map((issue) => issue.ruleId))].map((ruleId) => {
    const ofRule = shown.filter((issue) => issue.ruleId === ruleId)
    const { impact, help, description, helpUrl, bestPractice, criteria } = ofRule[0]
    return {
      ruleId, impact, help, description, helpUrl, bestPractice, criteria,
      viewports: scan.viewports.filter((v) => ofRule.some((issue) => issue.viewports.includes(v))),
      elementCount: ofRule.length,
      pageCount: new Set(ofRule.map((issue) => issue.pageId)).size,
    }
  })
  return {
    items: rules,
    total: shown.length,
    anyViewportTotal: unsized.length,
    viewports: scan.viewports.map((v) => ({ viewport: v, count: unsized.filter((issue) => issue.viewports.includes(v)).length })),
  }
}

const issueGroups = issues.map((issue, index) => ({
  id: 101 + index,
  scanId: 'a1',
  kind: index === 2 ? 'needsReview' : 'violation',
  ruleId: issue.ruleId,
  impact: issue.impact,
  help: issue.help,
  helpUrl: issue.helpUrl,
  bestPractice: issue.bestPractice,
  criteria: issue.criteria,
  viewports: issue.viewports,
  occurrenceCount: 12 - index * 5,
  pageCount: 8 - index * 3,
  samplePages: [{ id: 1, url: 'https://example.com/' }],
  firstSeenAt: '2026-11-30T10:00:00Z',
  lastSeenAt: '2026-12-01T10:00:00Z',
  status: ['open', 'ignored', 'falsePositive'][index] ?? 'open',
  reopenedAt: index === 0 ? '2026-12-01T10:00:00Z' : null,
  review: index === 2 ? 'later' : null,
  // A long address, to check that it wraps in the narrow table.
  assignee: index === 0 ? { id: '2', email: 'accessibility-lead-with-a-long-address@example.org' } : null,
}))
const manualIssueGroup = {
  ...issueGroups[0],
  id: 900,
  scanId: null,
  ruleId: 'manual',
  impact: 'serious',
  help: 'The map of branch offices has no text alternative',
  helpUrl: null,
  criteria: [{ number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0' }],
  viewports: [],
  occurrenceCount: 1,
  pageCount: 1,
  samplePages: [],
  status: 'open',
  reopenedAt: null,
  review: null,
  source: 'manual',
  title: 'The map of branch offices has no text alternative',
  pageUrl: 'https://www.example.com/customer-service/contact-us-and-opening-hours-for-every-branch',
  selector: null,
  auditId: 'au1',
}
/** A priority in the API's shape: the longest explanation it can have, so the layout is checked at its fullest. */
const priority = (value, extra = {}) => ({
  value,
  version: 1,
  impact: 'critical',
  pages: 60,
  checkedPages: 120,
  shared: true,
  level: 'A',
  groups: ['blind', 'lowVision', 'colour', 'deaf', 'motor', 'cognitive', 'seizures'],
  important: true,
  ...extra,
})
const issueList = (url) => ({
  items: url.searchParams.get('level') === 'AAA'
    ? []
    : [...issueGroups, manualIssueGroup]
        .map((issue, index) => ({ ...issue, priority: priority(180 - index * 37, index > 0 ? { shared: false, pages: 1, important: false } : {}) }))
        .slice(0, Number(url.searchParams.get('pageSize') ?? 50)),
  total: url.searchParams.get('level') === 'AAA' ? 0 : 120,
  page: Number(url.searchParams.get('page') ?? 1),
  pageSize: 50,
  criteria: [issues[0].criteria[0], issues[1].criteria[0]],
})
// The completed scan compared with the scan before: new and fixed issues listed, with more new ones than shown.
const comparison = {
  scanId: 'a1',
  earlierScanId: 'a5',
  earlierCreatedAt: '2026-11-30T09:00:00Z',
  laterScanId: 'a1',
  laterCreatedAt: '2026-12-01T10:00:00Z',
  commonPageCount: 2,
  stored: true,
  new: { count: 12, items: issueGroups },
  reopened: { count: 1, items: [issueGroups[0]] },
  fixed: { count: 1, items: [{ ...issueGroups[1], status: 'fixed' }] },
  recurring: { count: 4, items: [] },
}
const issueDetail = {
  ...issueGroups[0],
  projectId: project.id,
  projectName: project.name,
  scanCreatedAt: completed.createdAt,
  description: issues[0].description,
  state: {
    status: 'open',
    note: 'Checked with the content team; the logo needs a text alternative.',
    statusChangedAt: '2026-12-01T10:00:00Z',
    reopenedAt: '2026-12-01T10:00:00Z',
    review: null,
    assignee: { id: '2', email: 'accessibility-lead-with-a-long-address@example.org' },
    history: [
      { fromStatus: 'fixed', toStatus: 'open', noteChanged: false, note: null, reviewChanged: false, review: null, cause: 'foundAgain', changedBy: null, scanId: 'a1', changedAt: '2026-12-01T10:00:00Z' },
      { fromStatus: 'open', toStatus: 'fixed', noteChanged: false, note: null, reviewChanged: false, review: null, cause: 'notFound', changedBy: null, scanId: 'a5', changedAt: '2026-11-30T10:00:00Z' },
      { fromStatus: 'open', toStatus: 'open', noteChanged: true, note: 'Checked with the content team; the logo needs a text alternative.', reviewChanged: false, review: null, cause: 'manual', changedBy: 'admin@example.org', scanId: null, changedAt: '2026-11-29T10:00:00Z' },
    ],
  },
  scans: [{ id: 'a1', createdAt: completed.createdAt }, { id: 'a5', createdAt: '2026-11-30T10:00:00Z' }],
  pages: {
    items: [
      { id: 1, url: 'https://example.com/', title: 'Example Domain', elements: [{ id: 1, impact: 'critical', viewports: ['desktop', 'mobile'], selector: issues[0].selector, html: issues[0].html, hasScreenshot: true, screenshotSkip: null, hasBeforeScreenshot: true }] },
      { id: 2, url: sitePages[1].url, title: null, elements: [{ id: 4, impact: 'critical', viewports: ['mobile'], selector: 'header > a > img', html: '<img src="logo.png">', hasScreenshot: false, screenshotSkip: 'hidden' }] },
    ],
    total: 60,
    page: 1,
    pageSize: 50,
  },
}

/** An undecided result a person put aside for later. */
const reviewDetail = {
  ...issueDetail,
  ...issueGroups[2],
  id: 103,
  kind: 'needsReview',
  state: {
    status: 'open',
    note: null,
    statusChangedAt: '2026-12-01T10:00:00Z',
    reopenedAt: null,
    review: 'later',
    history: [
      { fromStatus: 'open', toStatus: 'open', noteChanged: false, note: null, reviewChanged: true, review: 'later', cause: 'manual', changedBy: 'admin@example.org', scanId: null, changedAt: '2026-12-01T10:00:00Z' },
    ],
  },
}
issueDetail.priority = priority(218)
const manualIssueDetail = {
  ...issueDetail,
  priority: priority(18, { impact: 'serious', pages: 1, checkedPages: 0, shared: false, groups: ['blind', 'deaf', 'cognitive'] }),
  id: 900,
  scanId: null,
  scanCreatedAt: null,
  kind: 'violation',
  ruleId: 'manual',
  impact: 'serious',
  help: 'The map of branch offices has no text alternative',
  description: null,
  helpUrl: null,
  criteria: [{ number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0' }],
  viewports: [],
  occurrenceCount: 1,
  pageCount: 1,
  state: { status: 'open', note: 'Found in the spring audit', statusChangedAt: '2026-12-05T10:00:00Z', reopenedAt: null, review: null, history: [] },
  scans: [],
  pages: { items: [], total: 0, page: 1, pageSize: 50 },
  source: 'manual',
  title: 'The map of branch offices has no text alternative',
  pageUrl: 'https://www.example.com/customer-service/contact-us-and-opening-hours-for-every-branch',
  selector: '#main > section.branches > figure.map-of-every-branch-office > img',
  auditId: 'au1',
  auditName: 'Accessibility audit of the customer portal before the spring release',
}
const criterion = (number, name, level, automation) => ({
  number, name, level, version: '2.0', automation, rules: [],
  understandingUrl: `https://www.w3.org/WAI/WCAG22/Understanding/${name.toLowerCase().replaceAll(' ', '-')}`,
})
const wcagCriteria = [
  criterion('1.1.1', 'Non-text Content', 'A', 'partial'),
  criterion('1.2.1', 'Audio-only and Video-only (Prerecorded)', 'A', 'manual'),
  criterion('1.2.2', 'Captions (Prerecorded)', 'A', 'manual'),
  criterion('1.4.3', 'Contrast (Minimum)', 'AA', 'automated'),
  criterion('2.4.7', 'Focus Visible', 'AA', 'manual'),
  criterion('3.3.7', 'Redundant Entry', 'A', 'manual'),
]

const aiProviders = [
  { id: 'e2', name: 'Cloud', kind: 'anthropic', baseUrl: 'https://api.anthropic.com', hasApiKey: true, apiKeyUnreadable: false, timeoutSeconds: 60, maxRetries: 2, maxConcurrency: 2, createdAt: '2026-12-01T10:00:00Z', updatedAt: '2026-12-01T10:00:00Z' },
  { id: 'e1', name: 'Local models on a very long host name that has to wrap', kind: 'openAiCompatible', baseUrl: 'http://models.internal.example.org:11434/a/very/long/path/v1', hasApiKey: true, apiKeyUnreadable: true, timeoutSeconds: 120, maxRetries: 1, maxConcurrency: 4, createdAt: '2026-12-01T10:00:00Z', updatedAt: '2026-12-01T10:00:00Z' },
]
const aiSettings = {
  enabled: true,
  providers: aiProviders,
  tasks: [
    { task: 'explain', providerId: 'e1', model: 'qwen3:4b-instruct' },
    { task: 'fix', providerId: null, model: null },
  ],
}
const aiUsage = {
  since: '2026-11-03T10:00:00Z',
  totals: [
    { providerId: 'e1', providerName: aiProviders[1].name, task: 'explain', model: 'qwen3:4b-instruct-a-very-long-model-name-2507', requests: 1200, failures: 3, inputTokens: 845000, outputTokens: 212000, lastAt: '2026-12-02T10:00:00Z' },
    { providerId: 'e2', providerName: 'Cloud', task: null, model: null, requests: 2, failures: 1, inputTokens: 0, outputTokens: 0, lastAt: '2026-12-02T09:00:00Z' },
  ],
}

/** Six scans of the example project; with `versions`, the last two use a newer score formula. */
function trend(kind) {
  const point = (day, value, issues, changes, extra = {}) => ({
    scanId: `t${day}`,
    createdAt: `2026-11-${String(day).padStart(2, '0')}T10:00:00Z`,
    status: 'completed',
    mode: 'site',
    trigger: 'manual',
    checkedPages: 12,
    score: { value, version: 1, issues: { critical: issues[0], serious: issues[1], moderate: issues[2], minor: issues[3] } },
    changes: changes && { comparedScanId: null, new: changes[0], reopened: changes[1], fixed: changes[2] },
    ...extra,
  })
  let points = [
    point(3, 31, [4, 6, 9, 3], null),
    point(8, 38, [3, 6, 8, 3], [2, 0, 4]),
    point(12, 44, [2, 5, 8, 2], null, { status: 'cancelled', checkedPages: 4 }),
    point(17, 52, [1, 5, 6, 2], [1, 1, 5], { trigger: 'scheduled' }),
    point(22, 61, [1, 3, 5, 1], [0, 0, 4], { trigger: 'scheduled' }),
    point(27, 70, [0, 3, 3, 1], [0, 1, 3], { mode: 'page', checkedPages: 1 }),
  ]
  if (kind === 'none') points = []
  if (kind === 'one') points = points.slice(0, 1)
  if (kind === 'versions') points = points.map((p, i) => (i >= 4 ? { ...p, score: { ...p.score, version: 2 } } : p))
  return { projectId: 'p1', from: null, to: null, scoreVersion: kind === 'versions' ? 2 : 1, total: points.length, points }
}

const deliveries = [
  { id: 'd1', event: 'issues.new', scanId: 'a1', status: 'succeeded', attempts: 1, responseStatus: 204, error: null, createdAt: '2026-12-03T10:00:00Z', lastAttemptAt: '2026-12-03T10:00:00Z', nextAttemptAt: null },
  { id: 'd2', event: 'scan.completed', scanId: 'a1', status: 'pending', attempts: 3, responseStatus: 503, error: 'The receiver answered 503.', createdAt: '2026-12-03T10:00:00Z', lastAttemptAt: '2026-12-03T10:36:00Z', nextAttemptAt: '2026-12-03T12:36:00Z' },
  { id: 'd3', event: 'ping', scanId: null, status: 'failed', attempts: 1, responseStatus: null, error: 'Address refused: hooks.internal.example.org is on the internal network. Webhooks are sent there only when it is listed in Scanner:AllowedPrivateTargets.', createdAt: '2026-12-02T10:00:00Z', lastAttemptAt: '2026-12-02T10:00:00Z', nextAttemptAt: null },
]
const webhooks = [
  { id: 'w1', kind: 'webhook', url: 'https://hooks.example.org/services/eqlio/a-rather-long-path-that-has-to-wrap-on-narrow-screens?team=web', events: ['scan.completed', 'scan.failed', 'issues.new', 'issues.fixed'], enabled: true, secretUnreadable: false, createdAt: '2026-12-01T09:00:00Z', updatedAt: '2026-12-01T09:00:00Z', lastDelivery: deliveries[0] },
  { id: 'w2', kind: 'webhook', url: 'https://ci.example.org/hooks/eqlio', events: ['issues.new'], enabled: false, secretUnreadable: true, createdAt: '2026-12-01T09:00:00Z', updatedAt: '2026-12-01T09:00:00Z', lastDelivery: null },
  { id: 'w3', kind: 'teams', url: 'https://prod-12.westeurope.logic.azure.com/…', events: ['scan.failed', 'issues.new'], enabled: true, secretUnreadable: true, createdAt: '2026-12-01T09:00:00Z', updatedAt: '2026-12-01T09:00:00Z', lastDelivery: deliveries[0] },
]

const auditPages = [
  { url: 'https://www.example.com/', title: 'Home', pageType: 'home', reason: 'suggested', note: null },
  { url: 'https://www.example.com/customer-service/contact-us-and-opening-hours-for-every-branch', title: 'Contact us and opening hours for every branch office', pageType: 'contact', reason: 'suggested', note: 'Has the appointment form too' },
  { url: 'https://www.example.com/products/', title: 'Products', pageType: 'service', reason: 'suggested', note: null },
  { url: 'https://www.example.com/news/2026/a-rather-long-news-article-address-that-has-to-wrap', title: null, pageType: 'other', reason: 'random', note: null },
  { url: 'https://www.example.com/search?q=opening', title: 'Search', pageType: 'search', reason: 'manual', note: null },
]
const auditBase = {
  id: 'au1', projectId: 'p1', name: 'Accessibility audit of the customer portal before the spring release', date: '2026-12-04', standard: 'wcag', wcagVersion: '2.2', wcagLevel: 'AA',
  auditor: 'Accessibility team', lockedAt: null, lockedBy: null, createdAt: '2026-12-04T09:00:00Z', updatedAt: '2026-12-04T09:00:00Z',
}
function auditOf(state) {
  return state.auditFrozen
    ? { ...auditBase, status: 'inProgress', sample: { scanId: 'a1', seed: 1234567890, randomCount: 1, frozenAt: '2026-12-04T11:00:00Z', frozenBy: 'accessibility-lead-with-a-long-address@example.org', pages: auditPages, changes: [
      { kind: 'added', url: 'https://www.example.com/search?q=opening', pageType: 'search', reason: 'manual', user: 'accessibility-lead-with-a-long-address@example.org', changedAt: '2026-12-04T12:00:00Z' },
      { kind: 'removed', url: 'https://www.example.com/news/2026/an-older-article', pageType: 'other', reason: 'random', user: null, changedAt: '2026-12-04T11:30:00Z' },
    ] } }
    : { ...auditBase, status: 'draft', sample: { scanId: null, seed: null, randomCount: null, frozenAt: null, frozenBy: null, pages: [], changes: [] } }
}
const auditSuggestion = {
  scanId: 'a1', scanUrl: 'https://www.example.com/', scanFinishedAt: '2026-12-03T10:00:00Z', seed: 1234567890, randomCount: 1, pages: auditPages.slice(0, 4),
  missing: ['signIn', 'search', 'sitemap', 'help', 'legal', 'accessibilityStatement', 'form', 'document'],
}

// Assistive technology and user test sessions of audit au1, with long values to check wrapping.
const userTestSession = {
  id: 1,
  locked: false,
  date: '2026-12-01',
  tester: 'Tester A (screen reader user)',
  participant: true,
  disabilityCategory: 'vision',
  consent: true,
  assistiveTechnology: 'screenReader',
  assistiveTechnologyName: 'NVDA',
  assistiveTechnologyVersion: '2024.4.1',
  browser: 'Firefox 133',
  operatingSystem: 'Windows 11',
  device: 'Laptop',
  observations: 'Moved through the page with headings and landmarks; the search results were not announced.',
  tasks: [
    { id: 11, title: 'Sign in with an existing account', outcome: 'completed', observation: null },
    { id: 12, title: 'Fill in and send a form, including correcting an error', outcome: 'notCompleted', observation: 'The error message after sending the contact form is not announced, so the participant did not know the form had failed.' },
    { id: 13, title: 'Search for something and open a result', outcome: null, observation: null },
  ],
  files: [{ id: 21, name: 'nvda-speech-viewer-contact-form-error.png', contentType: 'image/png', fileSize: 48213, createdAt: '2026-12-01T10:00:00Z' }],
  issues: [{ id: 31, taskId: 12, criterion: '4.1.3', title: 'Form errors are not announced to screen readers', impact: 'serious', status: 'open' }],
  createdBy: 'auditor@example.org',
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: '2026-12-01T10:00:00Z',
}
const userTestList = {
  locked: false,
  sessions: [
    { id: 1, date: '2026-12-01', tester: 'Tester A (screen reader user)', participant: true, assistiveTechnology: 'screenReader', assistiveTechnologyName: 'NVDA', assistiveTechnologyVersion: '2024.4.1', browser: 'Firefox 133', operatingSystem: 'Windows 11', device: 'Laptop', tasks: 3, completed: 1, struggled: 0, notCompleted: 1, files: 1, issues: 1 },
    { id: 2, date: '2026-12-02', tester: 'Tester B', participant: false, assistiveTechnology: 'magnifier', assistiveTechnologyName: 'ZoomText', assistiveTechnologyVersion: null, browser: 'Chrome 131', operatingSystem: 'Windows 11', device: null, tasks: 0, completed: 0, struggled: 0, notCompleted: 0, files: 0, issues: 0 },
  ],
  coverage: [
    { assistiveTechnology: 'screenReader', assistiveTechnologyName: 'NVDA', browser: 'Firefox 133', operatingSystem: 'Windows 11', sessions: 1, completed: 1, struggled: 0, notCompleted: 1, notTried: 1 },
    { assistiveTechnology: 'magnifier', assistiveTechnologyName: 'ZoomText', browser: 'Chrome 131', operatingSystem: null, sessions: 1, completed: 0, struggled: 0, notCompleted: 0, notTried: 0 },
  ],
}

const checklistCriteria = [
  { number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0', automation: 'partial', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/non-text-content', outcome: 'fail', own: 'notChecked', suggested: null, pagesChecked: 5, pagesFailed: 1, automated: { violations: 3, needsReview: 1 }, evidenceCount: 2, updatedBy: 'accessibility-lead-with-a-long-address@example.org', updatedAt: '2026-12-05T10:00:00Z' },
  { number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', version: '2.0', automation: 'automated', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum', outcome: 'notChecked', own: 'notChecked', suggested: 'fail', pagesChecked: 0, pagesFailed: 0, automated: { violations: 12, needsReview: 4 }, evidenceCount: 0, updatedBy: null, updatedAt: null },
  { number: '1.2.1', name: 'Audio-only and Video-only (Prerecorded)', level: 'A', version: '2.0', automation: 'manual', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/audio-only-and-video-only-prerecorded', outcome: 'notApplicable', own: 'notApplicable', suggested: null, pagesChecked: 0, pagesFailed: 0, automated: { violations: 0, needsReview: 0 }, evidenceCount: 0, updatedBy: null, updatedAt: '2026-12-05T09:00:00Z' },
  { number: '2.1.2', name: 'No Keyboard Trap', level: 'A', version: '2.0', automation: 'manual', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/no-keyboard-trap', outcome: 'pass', own: 'pass', suggested: null, pagesChecked: 5, pagesFailed: 0, automated: { violations: 0, needsReview: 0 }, evidenceCount: 0, updatedBy: 'admin@example.org', updatedAt: '2026-12-05T08:00:00Z' },
]
// An audit against EN 301 549 V4.1.1: the same criteria with their clauses, and a clause checked by hand with a long name.
const enManualClause = { number: '7.3', name: 'User control of audiovisual accessibility features', level: '', version: '4.1.1', automation: 'manual', understandingUrl: null, outcome: 'notChecked', own: 'notChecked', suggested: null, pagesChecked: 0, pagesFailed: 0, automated: { violations: 0, needsReview: 0 }, evidenceCount: 0, updatedBy: null, updatedAt: null, clause: '7.3' }
const itemsOf = (state) => state.enAudit
  ? [enManualClause, ...checklistCriteria.map((c) => ({ ...c, clause: `9.${c.number}` }))]
  : checklistCriteria.map((c) => ({ ...c, clause: null }))
function checklistOf(state) {
  return {
    standard: state.enAudit ? 'en301549' : 'wcag', standardVersion: state.enAudit ? '4.1.1' : null,
    auditId: 'au1', wcagVersion: '2.2', wcagLevel: 'AA',
    lockedAt: state.auditLocked ? '2026-12-06T09:00:00Z' : null, lockedBy: state.auditLocked ? 'accessibility-lead-with-a-long-address@example.org' : null,
    scanId: 'a1', scanCreatedAt: '2026-12-03T10:00:00Z', pageCount: auditPages.length, total: 55, checked: 3, criteria: itemsOf(state),
  }
}
const resultOf = (outcome, note, at) => ({ outcome, note, updatedBy: at ? 'accessibility-lead-with-a-long-address@example.org' : null, updatedAt: at })
const stepCatalog = JSON.parse(readFileSync(new URL('../src/workspace/steps.json', import.meta.url), 'utf8'))
const workspaceCriteria = [
  { number: '1.1.1', name: 'Non-text Content', level: 'A', outcome: 'fail' },
  { number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', outcome: 'pass' },
  { number: '2.4.11', name: 'Focus Not Obscured (Minimum)', level: 'AA', outcome: 'notChecked' },
]
const longReviewer = 'accessibility-lead-with-a-long-address@example.org'

function workspaceOf(state) {
  return {
    auditId: 'au1', name: auditBase.name, status: 'inProgress', standard: 'wcag', wcagVersion: '2.2', wcagLevel: 'AA', locked: !!state.auditLocked,
    requireSecondReview: true, round: 2, previousAuditId: 'au0', previousName: 'Autumn audit',
    pages: auditPages.map((page, index) => ({ url: page.url, title: page.title, pageType: page.pageType, assignee: index === 1 ? { id: '2', email: longReviewer } : null })),
    criteria: workspaceCriteria.map((c, index) => ({
      ...c, steps: stepCatalog.criteria[c.number].length, stepProgress: index === 0 ? [{ pageUrl: auditPages[1].url, answered: 2 }] : [],
      pagesChecked: index === 0 ? 1 : 0, findings: index === 0 ? 2 : 0, assignee: index === 0 ? { id: '2', email: longReviewer } : null,
      reviewedBy: index === 1 ? 'admin@example.com' : null, clause: null, step: null,
    })),
    stepsVersion: 1,
  }
}

function workspaceCriterionOf(state) {
  const step = (outcome, note) => ({ outcome, note, version: outcome === 'notChecked' ? 0 : 1, updatedBy: outcome === 'notChecked' ? null : longReviewer, updatedAt: outcome === 'notChecked' ? null : '2026-12-09T09:00:00Z' })
  const finding = (id, title, retest) => ({
    id, criterion: '1.1.1', title, severity: 'serious', affectedUsers: ['blind', 'lowVision'],
    stepsToReproduce: 'Open the contact page with a screen reader and move to the logo in the header of the page.',
    recommendation: 'Give the logo an alt text naming the organisation.', pages: [auditPages[0].url, auditPages[1].url],
    previousId: retest ? 3 : null, retest, version: 1, createdBy: longReviewer, createdAt: '2026-12-09T09:00:00Z', updatedBy: longReviewer, updatedAt: '2026-12-09T09:00:00Z',
  })
  return {
    number: '1.1.1', name: 'Non-text Content', level: 'A', wcag: '1.1.1', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/non-text-content',
    locked: !!state.auditLocked, pageUrl: auditPages[1].url,
    steps: stepCatalog.criteria['1.1.1'].map((s, index) => ({ id: s.id, tools: s.tools, result: index === 0 ? step('pass', 'Every image found') : index === 1 ? step('fail', 'The logo has no text alternative') : step('notChecked', null) })),
    suggested: 'fail',
    result: { outcome: 'notChecked', note: null, version: 0, updatedBy: null, updatedAt: null },
    outcome: 'fail',
    automated: { scanId: 'a1', scanCreatedAt: '2026-12-04T10:00:00Z', violations: 1, needsReview: 0, issues: [{ id: 3, ruleId: 'image-alt', help: 'Images must have alternative text', violation: true, pageCount: 2 }] },
    evidence: [
      { id: 1, kind: 'selector', pageUrl: auditPages[1].url, value: 'header > a.logo > img', note: 'The logo', contentType: null, fileSize: null, createdBy: longReviewer, createdAt: '2026-12-09T09:00:00Z', step: stepCatalog.criteria['1.1.1'][1].id },
      { id: 2, kind: 'url', pageUrl: auditPages[1].url, value: 'https://www.example.com/recordings/screen-reader-run-on-the-contact-page.mp4', note: null, contentType: null, fileSize: null, createdBy: longReviewer, createdAt: '2026-12-09T09:00:00Z', step: null },
    ],
    findings: [finding(10, 'Logo has no text alternative', 'pending'), finding(11, 'The map of the branch offices has no text alternative describing where they are', null)],
    review: { required: true, reviewedBy: null, reviewedAt: null, canReview: true, reason: null },
    assignee: { id: '2', email: longReviewer },
    checkedBy: [longReviewer, 'admin@example.com'],
  }
}

function criterionOf(state) {
  return {
    number: '1.1.1', name: 'Non-text Content', level: 'A', version: '2.0', automation: 'partial', understandingUrl: 'https://www.w3.org/WAI/WCAG22/Understanding/non-text-content',
    locked: !!state.auditLocked, outcome: 'fail', suggested: null,
    own: resultOf('notChecked', null, null),
    pages: auditPages.map((page, index) => ({
      url: page.url, title: page.title, pageType: page.pageType,
      result: index === 1 ? resultOf('fail', 'The map of branch offices is an image without a text alternative; the opening hours are only in the image.', '2026-12-05T10:00:00Z') : resultOf(index < 3 ? 'pass' : 'notChecked', null, index < 3 ? '2026-12-05T09:30:00Z' : null),
      automated: { violations: index === 1 ? 3 : 0, needsReview: index === 0 ? 1 : 0 },
    })),
    automated: {
      scanId: 'a1', scanCreatedAt: '2026-12-03T10:00:00Z', violations: 3, needsReview: 1,
      issues: [
        { id: 101, ruleId: 'image-alt', help: 'Images must have alternative text', violation: true, pageCount: 2 },
        { id: 103, ruleId: 'svg-img-alt', help: 'svg elements with an img role must have an alternative text', violation: false, pageCount: 1 },
      ],
    },
    evidence: [
      { id: 1, kind: 'screenshot', pageUrl: auditPages[1].url, value: 'branch-map-without-alternative-text.png', note: 'The map image', contentType: 'image/png', fileSize: 120000, createdBy: 'accessibility-lead-with-a-long-address@example.org', createdAt: '2026-12-05T10:05:00Z' },
      { id: 2, kind: 'selector', pageUrl: null, value: '#main > section.branches > figure.map-of-every-branch-office > img', note: null, createdBy: null, createdAt: '2026-12-05T10:06:00Z' },
    ],
    history: [
      { pageUrl: auditPages[1].url, outcome: 'fail', noteChanged: true, user: 'accessibility-lead-with-a-long-address@example.org', changedAt: '2026-12-05T10:00:00Z' },
      { pageUrl: null, outcome: 'pass', noteChanged: false, user: null, changedAt: '2026-12-05T09:00:00Z' },
    ],
    issues: [{ id: 900, criterion: '1.1.1', title: 'The map of branch offices has no text alternative', pageUrl: auditPages[1].url, selector: null, impact: 'serious', status: 'open' }],
  }
}
const tableStatus = { pass: 'passed', fail: 'failed', notApplicable: 'notApplicable', notChecked: 'notEvaluated' }
function auditTableOf(state = {}) {
  const criteria = itemsOf(state).map((c) => ({
    clause: c.clause,
    number: c.number, name: c.name, level: c.level, version: c.version, automation: c.automation, understandingUrl: c.understandingUrl,
    automated: c.automated.violations > 0 ? 'violations' : c.automation === 'manual' ? 'notCovered' : 'clean',
    violations: c.automated.violations, needsReview: c.automated.needsReview,
    manual: c.outcome, own: c.own, note: c.number === '2.1.2' ? 'Checked the map, the video player and the appointment form with the keyboard only.' : null,
    pagesChecked: c.pagesChecked, pagesFailed: c.pagesFailed, status: tableStatus[c.outcome],
    evidence: c.number === '1.1.1' ? [
      { id: 1, kind: 'screenshot', pageUrl: auditPages[1].url, value: 'branch-map-without-alternative-text.png', note: 'The map image', filePath: '/api/projects/p1/audits/au1/evidence/1/file' },
      { id: 2, kind: 'selector', pageUrl: null, value: '#main > section.branches > figure.map-of-every-branch-office > img', note: null, filePath: null },
      { id: 3, kind: 'url', pageUrl: null, value: 'https://recordings.example.org/screen-reader-session-of-the-branch-map', note: null, filePath: null },
    ] : [],
  }))
  return {
    standard: state.enAudit ? 'en301549' : 'wcag', standardVersion: state.enAudit ? '4.1.1' : null,
    auditId: 'au1', projectId: 'p1', auditName: auditBase.name, wcagVersion: '2.2', wcagLevel: 'AA', lockedAt: null,
    scanId: 'a1', scanCreatedAt: '2026-12-03T10:00:00Z', pages: auditPages.map(({ url, title, pageType }) => ({ url, title, pageType })),
    summary: { total: 55, passed: 1, failed: 1, notApplicable: 1, notEvaluated: 52, metPercent: null },
    criteria,
  }
}
// An audit against the Turkish Level A checklist: criterion 1 with a precondition, a failed, a skipped and an
// unanswered question; long names to test wrapping.
/** Accessibility statements of the locked audit au1: the EU model in German, the United Kingdom's and the German service information. */
const statementContent = {
  basis: null, siteName: 'Customer portal', organisation: 'Example Municipal Services Department of Digital Accessibility and Inclusion',
  scope: 'https://www.example.com/ and https://portal.example.com/, including every page reached after signing in to the customer portal',
  legislation: 'dem Gesetz über die barrierefreie Gestaltung von Websites und mobilen Anwendungen öffentlicher Stellen', standard: 'den Web Content Accessibility Guidelines (WCAG) 2.2, Konformitätsstufe AA',
  status: 'partial',
  nonCompliances: [
    { criterion: '1.1.1', text: 'Nicht-Text-Inhalt: Das Logo im Kopfbereich hat keine Textalternative, und die Diagramme im Jahresbericht werden nicht beschrieben.' },
    { criterion: '2.1.1', text: 'Tastatur: Das Menü der Kundenkonto-Seite öffnet sich nur mit der Maus.' },
  ],
  disproportionateBurden: '', outOfScope: 'Archived documents published before 23 September 2018.', alternatives: '',
  preparedOn: '2026-12-06', method: 'selfAssessment', methodNote: '', lastReviewedOn: null, feedbackUrl: 'https://www.example.com/barrierefreiheit/feedback',
  contactEmail: 'accessibility-feedback-with-a-long-address@example.org', contactPhone: '+49 30 123456789', contactDetails: '',
  enforcementBody: '', enforcementUrl: '', enforcementContact: '', northernIreland: false, serviceDescription: '', serviceDelivery: '', improvements: '', reportUrl: '',
}
const statementAudit = {
  auditId: 'au1', auditName: 'Accessibility audit of the customer portal before the spring release', date: '2026-12-04', auditor: 'Accessibility team',
  wcagVersion: '2.2', wcagLevel: 'AA', platform: 'web', lockedAt: '2026-12-06T09:00:00Z', projectName: 'Example', siteUrl: 'https://www.example.com/', samplePages: 5,
  summary: { total: 55, passed: 30, failed: 2, notApplicable: 3, notEvaluated: 20, metPercent: null },
}
const statements = [
  { id: 'st1', template: 'eu', language: 'de', content: statementContent, missing: ['enforcementBody', 'enforcementUrl'] },
  { id: 'st2', template: 'unitedKingdom', language: 'en', content: { ...statementContent, status: 'full', northernIreland: true }, missing: [], fullConfirmedAt: '2026-12-06T10:00:00Z' },
  { id: 'st3', template: 'germany', language: 'de', content: { ...statementContent, basis: 'bfsg', status: null }, missing: ['serviceDescription', 'serviceDelivery', 'enforcementBody'] },
]
function statementOf(id) {
  const found = statements.find((s) => s.id === id)
  return found && {
    auditId: 'au1', fullConfirmedAt: null, createdAt: '2026-12-06T09:30:00Z', updatedAt: '2026-12-06T09:30:00Z', audit: statementAudit,
    suggested: found.content.basis === 'bfsg' ? null : 'partial', fullNeedsConfirmation: true,
    failed: [{ number: '1.1.1', name: 'Non-text Content', note: null }, { number: '2.1.1', name: 'Keyboard', note: null }],
    ...found,
  }
}
const statementSummaries = statements.map((s) => ({ id: s.id, template: s.template, language: s.language, basis: s.content.basis, status: s.content.status, missing: s.missing.length, createdAt: '2026-12-06T09:30:00Z', updatedAt: '2026-12-06T09:30:00Z' }))

/** A Section 508 conformance report of the locked audit au1, with long names, a chapter left out and criteria not yet decided. */
const conformanceRow = (number, name, wcagLevel, auditStatus, suggested, level, remarks) => ({
  number, name, nameLanguage: wcagLevel ? null : 'en', wcagLevel, wcagVersion: wcagLevel ? '2.0' : null, auditStatus,
  auditNote: number === '1.1.1' ? 'The logo in the header of every page of the customer portal has no text alternative at all.' : null,
  pagesFailed: number === '1.1.1' ? 2 : 0, pagesChecked: auditStatus ? 5 : 0, suggested, level, remarks,
})
const conformanceReport = {
  id: 'cr1', auditId: 'au1', edition: 'section508', language: 'de', createdAt: '2026-12-06T09:30:00Z', updatedAt: '2026-12-06T09:30:00Z',
  content: {
    productName: 'Customer portal of the Example Municipal Services Department', productVersion: '2026.12.1', productDescription: 'https://portal.example.com/',
    reportDate: '2026-12-06', vendorName: 'Example Municipal Services Department of Digital Accessibility and Inclusion', contactName: '',
    contactEmail: '', contactPhone: '', contactUrl: '', authorName: 'Accessibility team', authorCompany: '', authorEmail: '',
    notes: '', evaluationMethods: '', legalDisclaimer: '', chapters: [{ chapter: 'hardware', notApplicable: true, notes: null }], entries: [],
  },
  audit: { ...statementAudit, standard: 'wcag', standardVersion: null },
  chapters: [
    { id: 'success_criteria_level_a', standard: 'wcag', seeWcag: false, usuallyNotApplicable: false, notApplicable: false, notes: null, rows: [
      conformanceRow('1.1.1', 'Non-text Content', 'A', 'failed', 'partiallySupports', 'partiallySupports', 'The logo has no text alternative; the charts of the annual report are not described.'),
      conformanceRow('2.1.1', 'Keyboard', 'A', 'passed', 'supports', null, null),
    ] },
    { id: 'success_criteria_level_aa', standard: 'wcag', seeWcag: false, usuallyNotApplicable: false, notApplicable: false, notes: null, rows: [
      conformanceRow('1.4.3', 'Contrast (Minimum)', 'AA', 'notEvaluated', 'notEvaluated', 'notEvaluated', null),
    ] },
    { id: 'functional_performance_criteria', standard: 'section508', seeWcag: false, usuallyNotApplicable: false, notApplicable: false, notes: null, rows: [
      conformanceRow('302.9', 'With Limited Language, Cognitive, and Learning Abilities', null, null, null, null, null),
    ] },
    { id: 'hardware', standard: 'section508', seeWcag: false, usuallyNotApplicable: true, notApplicable: true, notes: null, rows: [
      conformanceRow('402.2.1', 'Information Displayed On-Screen', null, null, null, null, null),
    ] },
  ],
  missing: ['contactEmail', 'evaluationMethods', 'levels'], undecided: 2, notEvaluated: 1,
}
const conformanceSummaries = [{ id: 'cr1', edition: 'section508', language: 'de', productName: conformanceReport.content.productName, missing: 3, undecided: 2, notEvaluated: 1, createdAt: '2026-12-06T09:30:00Z', updatedAt: '2026-12-06T09:30:00Z' }]

const reviewAudit = {
  ...auditBase, id: 'au3', wcagLevel: 'A', standard: 'turkeyLevelA', checklistVersion: 'V2.2.30.01', platform: 'web',
  institution: 'T.C. Örnek Büyükşehir Belediyesi Bilgi İşlem Dairesi Başkanlığı', status: 'inProgress',
  sample: { scanId: null, seed: null, randomCount: null, frozenAt: null, frozenBy: null, pages: [], changes: [] },
}
const reviewWcag = ['1.1.1', '1.2.1', '1.2.2', '1.2.3', '1.3.1', '1.3.2', '1.3.3', '1.4.1', '1.4.2', '2.1.1', '2.1.2', '2.1.4', '2.2.1', '2.2.2', '2.3.1', '2.4.1', '2.4.2', '2.4.3', '2.4.4', '2.5.1', '2.5.2', '2.5.3', '2.5.4', '3.1.1', '3.2.1', '3.2.2', '3.2.6', '3.3.1', '3.3.2', '3.3.7', '4.1.2']
function reviewOf(state) {
  const question = (number, kind, text, answer, result, extra = {}) => ({ number, kind, text, branch: null, exception: false, answer, result, note: null, evidence: null, updatedAt: null, ...extra })
  const first = [
    question(1, 'precondition', 'Web sayfasında metin dışı içerik (görsel, grafik, simge, video, ses, animasyon, CAPTCHA vb.) var mı?', 'yes', 'answered', { branch: { on: 'no', to: 17 } }),
    question(2, 'precondition', 'Web sayfasında bilgi taşıyan metin dışı içerik (grafik, harita, diyagram, veri görselleştirmesi vb.) var mı?', 'no', 'answered', { branch: { on: 'no', to: 4 } }),
    question(3, 'required', 'Bilgi taşıyan metin dışı içeriğin anlamını veren ve yardımcı teknolojilerin okuyabildiği bir metin alternatifi var mı?', 'no', 'skipped', { note: 'Önceki yanıt', evidence: 'https://www.example.com/branches/istanbul-avrupa-yakasi-subeleri-haritasi #map' }),
    question(4, 'precondition', 'Web sayfasında yalnızca süs amaçlı metin dışı içerik var mı?', null, 'unanswered', { branch: { on: 'no', to: 6 } }),
    question(5, 'required', 'Süs amaçlı içerik yardımcı teknolojilerden gizlenmiş mi (boş alt metin, sunum rolü ya da platformun eşdeğeri)?', 'no', 'notMet', { note: 'Logo süs görseli olarak işaretlenmemiş', evidence: 'https://www.example.com/ header img.logo' }),
  ]
  const criteria = reviewWcag.map((wcag, index) => ({
    number: index + 1, principle: Number(wcag[0]), wcag, name: index === 0 ? 'Metin Dışı İçerik' : `Başarı ölçütü ${wcag}`,
    understandingUrl: `https://www.w3.org/WAI/WCAG22/Understanding/${wcag}`,
    status: index === 0 ? 'notMet' : index === 23 ? 'met' : 'open', automated: index === 0 ? 'violations' : 'notCovered', violations: index === 0 ? 3 : 0, needsReview: index === 0 ? 1 : 0,
    questions: index === 0 ? first : [question(index + 100, index === 24 ? 'unwanted' : 'required', 'Bileşenlerin durumu, özellikleri ve değeri program tarafından belirlenebiliyor ve yardımcı teknolojilere doğru iletiliyor mu?', index === 23 ? 'yes' : null, index === 23 ? 'met' : 'unanswered')],
  }))
  return {
    auditId: 'au3', projectId: 'p1', projectName: 'Customer portal', siteUrl: 'https://www.example.com/', auditName: auditBase.name, date: '2026-12-04',
    auditor: 'Accessibility team', institution: reviewAudit.institution, platform: 'web', auditStatus: 'inProgress',
    lockedAt: state.auditLocked ? '2026-12-06T09:00:00Z' : null, scanId: 'a1', scanCreatedAt: '2026-12-03T10:00:00Z',
    source: { version: 'V2.2.30.01', title: 'Web Siteleri ve Mobil Uygulamaların Erişilebilirliği Kontrol Listesi – A Seviyesi', publisher: 'T.C. Aile ve Sosyal Hizmetler Bakanlığı, Engelli ve Yaşlı Hizmetleri Genel Müdürlüğü', sourceUrl: 'https://www.aile.gov.tr/media/325317/kontrol_listesi_a_seviyesi_web_siteleri_ve_mobil_uygulamalar.pdf', documentDate: '2026-06-03', accessedOn: '2026-12-04' },
    summary: { criteria: 31, met: 1, notMet: 1, notApplicable: 0, open: 29, questions: 126, unanswered: 98, questionsNotMet: 1 },
    criteria,
    commission: [
      { id: 1, name: 'Ayşe Yılmaz-Karaosmanoğlu', title: 'Bilgi İşlem Daire Başkanı', unit: 'Bilgi İşlem Dairesi Başkanlığı', webMobileUnit: true },
      { id: 2, name: 'Çağrı Öztürk', title: null, unit: 'Engelli ve Yaşlı Hizmetleri Şube Müdürlüğü', webMobileUnit: false },
    ],
    tests: [
      { id: 1, stage: 'automated', date: '2026-12-01', performedBy: 'Ayşe Yılmaz-Karaosmanoğlu', disabilityGroup: null, assistiveTechnology: null, tools: 'Eqlio', result: null },
      { id: 2, stage: 'user', date: '2026-12-03', performedBy: 'Katılımcı 1', disabilityGroup: 'visual', assistiveTechnology: 'NVDA 2025.3, Firefox', tools: null, result: 'Başvuru formu tamamlandı; hata iletileri ekran okuyucuya bildirilmedi.' },
    ],
    pages: [],
    checks: { commissionWarnings: ['tooFewMembers'], missingGroups: ['hearing', 'physical'], missingStages: ['manual'] },
  }
}

// Guided tests on the contact page: an image list with long text alternatives, a heading outline, landmarks.
const guidedDefinitions = JSON.parse(readFileSync(join(root, 'src/guided/tests.json'), 'utf8')).tests
const guidedInventory = {
  language: 'en', title: 'Contact us and opening hours for every branch office – Example',
  images: [
    { selector: 'header > a > img', kind: 'img', source: 'https://www.example.com/assets/logo-header-final-version-2.png', alt: 'Example home', name: 'Example home', hidden: false, inLink: true, linkText: 'Example home' },
    { selector: '#branch-map', kind: 'img', source: 'https://www.example.com/assets/maps/branch-offices-in-the-city-centre-and-the-suburbs.png', alt: null, name: null, hidden: false, inLink: false, linkText: null },
    { selector: 'main > section:nth-of-type(2) > svg', kind: 'svg', source: null, alt: null, name: 'Opening hours of every branch office from Monday to Sunday, including holidays', hidden: false, inLink: false, linkText: null },
    { selector: 'footer img.badge', kind: 'img', source: 'https://www.example.com/badge.png', alt: '', name: null, hidden: true, inLink: false, linkText: null },
  ],
  imagesTruncated: false,
  headings: [
    { selector: 'h1', level: 1, text: 'Contact us and opening hours for every branch office' },
    { selector: 'main > h2:nth-of-type(1)', level: 2, text: 'Branch offices' },
    { selector: 'main > h3', level: 3, text: 'City centre' },
    { selector: 'main > h2:nth-of-type(2)', level: 2, text: '' },
  ],
  headingsTruncated: false,
  fields: [{ selector: '#appointment-email', type: 'input:email', label: 'E-mail', labelSource: 'placeholder', required: true, autocomplete: null }],
  fieldsTruncated: false,
  media: [{ selector: 'main video', kind: 'video', source: 'https://www.example.com/media/how-to-find-us.mp4', captions: false, autoplay: true, muted: false, controls: true }],
  mediaTruncated: false,
  landmarks: [{ role: 'banner', name: null }, { role: 'navigation', name: 'Main menu' }, { role: 'main', name: null }, { role: 'contentinfo', name: null }],
  skipLinks: [{ text: 'Skip to content', target: 'content', targetExists: false }],
}
function guidedOf(state, testId) {
  const test = guidedDefinitions.find((t) => t.id === testId)
  if (!test) return null
  const statuses = test.steps.map((_, index) => (index === 0 ? 'yes' : index === 1 ? 'no' : 'open'))
  const criteria = [...new Set(test.steps.flatMap((step) => [...(step.criteria ?? []), ...(step.partial ?? [])]))]
  return {
    test: testId, pageUrl: auditPages[1].url, pageTitle: auditPages[1].title, lockedAt: state.auditLocked ? '2026-12-06T09:00:00Z' : null,
    answered: 2, total: test.steps.length, nextStep: test.steps[2]?.id ?? null, complete: false,
    steps: test.steps.map((step, index) => ({
      id: step.id, status: statuses[index], answer: index < 2 ? statuses[index] : null,
      note: index === 1 ? 'The appointment form cannot be sent with the keyboard because the date picker opens only with a mouse click.' : null,
      updatedAt: index < 2 ? '2026-12-05T10:00:00Z' : null,
      items: step.list === 'images' ? [{ item: '#branch-map', answer: 'no', note: null }] : [],
    })),
    criteria: criteria.map((number, index) => ({
      number, name: `Criterion ${number} with a long name`, level: index % 3 === 2 ? 'AA' : 'A', inAudit: true,
      outcome: index === 0 ? 'fail' : index === 1 ? 'pass' : 'notChecked', combined: index === 0 ? 'fail' : index === 1 ? 'pass' : 'notApplicable', checklist: 'notChecked',
    })),
    inventory: { scanId: 'a1', scanCreatedAt: '2026-12-03T10:00:00Z', url: auditPages[1].url, data: guidedInventory },
  }
}
function linksOf() {
  const home = { pageId: 1, pageUrl: 'https://www.example.com/', pageTitle: 'Ana sayfa' }
  const long = { pageId: 2, pageUrl: 'https://www.example.com/hakkimizda/kurumsal-yayinlar/faaliyet-raporlari', pageTitle: 'Faaliyet raporları' }
  const link = (id, url, status, problem, httpStatus, occurrences, extra) => ({
    id, url, external: false, status, problem, httpStatus, finalUrl: null, redirects: 0, criterion: null, occurrences, ...extra,
  })
  return {
    counts: { pending: 0, ok: 1, warning: 1, broken: 3, unverified: 1, skipped: 1 },
    pending: false,
    total: 7,
    links: [
      link(1, 'https://www.example.com/#icerik', 'broken', 'missingAnchor', 200, [{ ...home, text: 'İçeriğe geç', skipLink: true }], { criterion: '2.4.1' }),
      link(2, 'https://www.example.com/dosyalar/2026-yili-faaliyet-raporu-tam-metin-ve-ekleri-erisilebilir-surum', 'broken', 'httpError', 404, [
        { ...home, text: 'Faaliyet raporu', skipLink: false },
        { ...long, text: null, skipLink: false },
      ]),
      link(3, 'https://yavas.example.org/duyurular', 'broken', 'timeout', null, [{ ...long, text: 'Duyurular', skipLink: false }], { external: true }),
      link(4, 'https://haber.example.org/son-dakika', 'unverified', 'botBlocked', 429, [{ ...home, text: 'Haberler', skipLink: false }], { external: true }),
      link(5, 'https://www.example.com/eski-adres', 'warning', 'redirectChain', 200, [{ ...home, text: 'Eski adres', skipLink: false }], {
        redirects: 3, finalUrl: 'https://www.example.com/yeni/adres/ve/cok/uzun/bir/yol/ile/sona/eren/sayfa',
      }),
      link(6, 'https://www.example.com/iletisim', 'ok', null, 200, [{ ...home, text: 'İletişim', skipLink: false }]),
      link(7, 'https://www.example.com/private/', 'skipped', 'robots', null, [{ ...home, text: 'Özel', skipLink: false }]),
    ],
  }
}
function documentsOf() {
  const link = (pageId, pageUrl, pageTitle, text, namesType, namesSize) => ({ pageId, pageUrl, pageTitle, text, namesType, namesSize })
  const home = 'https://www.example.com/'
  const long = 'https://www.example.com/hakkimizda/kurumsal-yayinlar/faaliyet-raporlari'
  const doc = (id, url, type, extra) => ({
    id, url, type, status: 'checked', problem: null, httpStatus: 200, contentType: null, size: null, tagged: null, hasTitle: null,
    hasLanguage: null, language: null, linkTextSuggestion: true, links: [], ...extra,
  })
  return {
    counts: { pdf: 3, word: 1, excel: 1, powerPoint: 0 },
    pending: false,
    documents: [
      doc(1, 'https://www.example.com/dosyalar/2026-yili-faaliyet-raporu-tam-metin-ve-ekleri-erisilebilir-surum.pdf', 'pdf', {
        size: 1258291, tagged: true, hasTitle: null, hasLanguage: true, language: 'tr-TR',
        links: [link(1, home, 'Ana sayfa', '2026 faaliyet raporu (PDF, 1,2 MB)', true, true), link(2, long, 'Faaliyet raporları', 'Raporu indir', false, false)],
      }),
      doc(2, 'https://www.example.com/dosyalar/fiyat-listesi.pdf', 'pdf', { size: 98304, tagged: false, hasTitle: false, hasLanguage: false, links: [link(1, home, 'Ana sayfa', null, false, false)] }),
      doc(3, 'https://www.example.com/dosyalar/eski-brosur.pdf', 'pdf', { status: 'failed', problem: 'httpError', httpStatus: 404, links: [link(2, long, 'Faaliyet raporları', 'Broşür', false, false)] }),
      doc(4, 'https://www.example.com/dosyalar/basvuru-formu.docx', 'word', { size: 20480, links: [link(2, long, 'Faaliyet raporları', 'Başvuru formu (Word)', true, false)] }),
      doc(5, 'https://cdn.example.org/butce.xlsx', 'excel', { status: 'skipped', problem: 'offSite', httpStatus: null, links: [link(1, home, 'Ana sayfa', 'Bütçe', false, false)] }),
    ],
  }
}
function signLanguageOf() {
  return {
    videos: [
      {
        id: 'sv1',
        title: 'Welcome to the town hall',
        language: 'gsg',
        interpreter: 'A. Interpreter',
        transcript: 'Welcome to our site.\nWe are open on weekdays.',
        fileName: 'welcome.mp4',
        contentType: 'video/mp4',
        fileSize: 3145728,
        durationSeconds: 75,
        renditionStatus: 'done',
        renditions: [{ height: 720, fileSize: 2097152 }, { height: 360, fileSize: 786432 }],
        bindings: [
          { id: 1, kind: 'page', url: 'https://example.com/', selector: null, heading: null },
          { id: 2, kind: 'section', url: 'https://example.com/contact', selector: null, heading: 'Opening hours' },
          { id: 3, kind: 'document', url: 'https://example.com/files/application-form-for-a-very-long-document-name.pdf', selector: null, heading: null },
        ],
        playerPath: '/sign-language/p1/videos/sv1/player',
        filePath: '/sign-language/p1/videos/sv1/original.mp4',
        createdAt: '2026-12-10T10:00:00Z',
        updatedAt: '2026-12-10T10:00:00Z',
      },
    ],
    languages: [{ code: 'tsm', abbreviation: 'TİD' }, { code: 'gsg', abbreviation: 'DGS' }, { code: 'ase', abbreviation: 'ASL' }],
    maxBytes: 524288000,
    maxSeconds: 1200,
    renditions: true,
    coverage: {
      homePage: 'https://example.com/',
      homePageCovered: true,
      pages: [
        { url: 'https://example.com/', wholePage: true, sections: 0, videos: ['Welcome to the town hall'] },
        { url: 'https://example.com/contact', wholePage: false, sections: 1, videos: ['Welcome to the town hall'] },
      ],
      documents: 1,
      videos: 0,
      scanId: 'a1',
      scannedAt: '2026-12-01T10:00:00Z',
      scannedPages: 4,
      coveredScannedPages: 1,
    },
  }
}

function mediaOf() {
  const page = (pageId, pageUrl, pageTitle, selector) => ({ pageId, pageUrl, pageTitle, selector })
  const home = page(1, 'https://www.example.com/', 'Ana sayfa', '#tanitim')
  const long = page(2, 'https://www.example.com/hakkimizda/kurumsal-yayinlar/tanitim-filmleri-ve-roportajlar', 'Tanıtım filmleri', 'main > video')
  const base = {
    source: null, provider: null, name: null, captions: false, descriptions: false, autoplay: false, muted: false, controls: true,
    loop: false, duration: null, hidden: false, pauseNearby: false, transcript: null,
  }
  return {
    counts: { video: 2, audio: 1, embed: 1 },
    failures: 2,
    truncated: false,
    media: [
      {
        ...base, kind: 'video', source: 'https://www.example.com/medya/2026-tanitim-filmi-uzun-surum-erisilebilir-olmayan-kopya.mp4', duration: 184.2,
        transcript: 'Filmin metin dökümünü okuyun', verdict: 'failure',
        findings: [{ code: 'captions', failure: true, criteria: ['1.2.2'] }, { code: 'descriptions', failure: false, criteria: ['1.2.3', '1.2.5'] }],
        pages: [home, long],
      },
      {
        ...base, kind: 'audio', source: 'https://www.example.com/medya/karsilama.mp3', autoplay: true, loop: true, controls: false, hidden: true,
        verdict: 'failure',
        findings: [{ code: 'transcript', failure: false, criteria: ['1.2.1'] }, { code: 'audioControl', failure: true, criteria: ['1.4.2'] }],
        pages: [home],
      },
      {
        ...base, kind: 'video', source: 'https://www.example.com/medya/arka-plan.mp4', autoplay: true, muted: true, loop: true, controls: false,
        verdict: 'review',
        findings: [
          { code: 'captions', failure: false, criteria: ['1.2.2'] },
          { code: 'descriptions', failure: false, criteria: ['1.2.3', '1.2.5'] },
          { code: 'pause', failure: false, criteria: ['2.2.2'] },
        ],
        pages: [home],
      },
      {
        ...base, kind: 'embed', source: 'https://www.youtube-nocookie.com/embed/abc', provider: 'youtube', name: 'Genel müdürümüzle röportaj',
        verdict: 'review', findings: [{ code: 'embed', failure: false, criteria: ['1.2.1', '1.2.2', '1.2.3', '1.2.5'] }],
        pages: [long],
      },
    ],
  }
}
function altTextOf(state) {
  const suggestion = (id, extra) => ({
    id, status: 'ready', error: null, language: 'tr', role: 'informative', suggestedAlt: null, longDescription: null, note: null,
    model: 'qwen2.5vl:3b', review: 'draft', approvedAlt: null, reviewedAt: null, hasImage: true, updatedAt: '2026-12-05T09:00:00Z', ...extra,
  })
  const image = (selector, extra) => ({
    pageId: 1, pageUrl: 'https://www.example.com/hakkimizda/ekibimiz-ve-gonullulerimiz', selector, kind: 'img',
    source: `https://www.example.com/assets/${selector.replace(/\W+/g, '-')}.jpg`, currentAlt: null, reason: 'missing',
    inLink: false, linkText: null, pageLanguage: 'tr', suggestion: null, ...extra,
  })
  return {
    enabled: true, provider: 'Local models', model: 'qwen2.5vl:3b', signInRequired: !!state.altTextSignIn, estimatedInputTokensPerImage: 1500,
    images: [
      image('header > a > img.logo', { inLink: true, linkText: '' }),
      image('main > article > p > img:nth-of-type(2)', { currentAlt: 'IMG_2041.jpg', reason: 'fileName', suggestion: suggestion('s1', { suggestedAlt: 'Bahçede top oynayan altın renkli bir köpek', note: 'The photo shows the dog the text is about.' }) }),
      image('main > section > img.chart', { currentAlt: 'grafik', reason: 'generic', suggestion: suggestion('s2', { role: 'complex', suggestedAlt: 'Bu haftaki sunucu yükü: çarşamba günü zirve yapıyor', longDescription: 'Pazartesi %20, salı %35, çarşamba %80, perşembe %40, cuma %25.', review: 'approved', approvedAlt: 'Bu haftaki sunucu yükü, çarşamba en yüksek' }) }),
      image('main > hr + img', { suggestion: suggestion('s3', { role: 'decorative', suggestedAlt: '', review: 'rejected' }) }),
      image('footer img', { suggestion: suggestion('s4', { status: 'failed', error: 'requestFailed', model: null, role: null }) }),
      image('aside img', { suggestion: suggestion('s5', { status: 'suggesting', role: null }) }),
    ],
  }
}

function guidedOverviewOf(state) {
  return {
    wcagVersion: '2.2', wcagLevel: 'AA', lockedAt: state.auditLocked ? '2026-12-06T09:00:00Z' : null,
    tests: guidedDefinitions.map((t) => ({ id: t.id, steps: t.steps.length, criteria: [...new Set(t.steps.flatMap((s) => [...(s.criteria ?? []), ...(s.partial ?? [])]))] })),
    pages: auditPages.map(({ url, title, pageType }) => ({ url, title, pageType })),
    progress: [
      { pageUrl: auditPages[0].url, test: 'keyboard', answered: 8, total: 8, complete: true, failed: 2 },
      { pageUrl: auditPages[0].url, test: 'images', answered: 2, total: 5, complete: false, failed: 0 },
    ],
  }
}

const auditReports = [
  { id: 'ar1', auditId: 'au1', language: 'tr', status: 'ready', createdAt: '2026-12-05T10:00:00Z', finishedAt: '2026-12-05T10:00:05Z', htmlBytes: 24000, pdfBytes: 96000 },
  { id: 'ar2', auditId: 'au1', language: 'de', status: 'running', createdAt: '2026-12-05T10:01:00Z', finishedAt: null, htmlBytes: null, pdfBytes: null },
]
// A keyboard walk of the start page: long names, a stop whose focus cannot be seen, one under fixed content, a trap.
const keyboardStop = (number, name, extra = {}) => ({ number, selector: `#main > p:nth-of-type(${number}) > a.a-rather-long-class-name-that-has-to-wrap`, role: 'a', name, x: 40, y: number * 90, width: 220, height: 28, fixed: false, tabIndex: null, focusVisible: 'visible', changedPixels: 140, obscured: 'no', inFrame: false, ...extra })
const keyboardWalk = {
  pageId: 1, url: 'https://example.com/', finalUrl: null, title: 'Example Domain', viewport: 'desktop', hasScreenshot: true,
  walk: {
    stops: [
      keyboardStop(1, 'Skip to main content', { y: 0 }),
      keyboardStop(2, 'Home', { fixed: true, y: 10 }),
      keyboardStop(3, 'Read the whole annual report of the organisation for the year 2026', { focusVisible: 'none', changedPixels: 0 }),
      keyboardStop(4, 'Contact', { obscured: 'entirely', focusVisible: 'notChecked' }),
      keyboardStop(5, '', { role: 'input:email', focusVisible: 'faint', changedPixels: 4, tabIndex: 2 }),
      keyboardStop(6, 'Close', { role: 'button' }),
    ],
    end: 'trapped', durationMs: 2345, viewportWidth: 1280, viewportHeight: 800, pageWidth: 1280, pageHeight: 1280, tabbable: 9,
    skipLink: { stop: 1, text: 'Skip to main content', target: 'main', targetExists: true, works: false },
    trap: [5, 6],
  },
}

const evidencePng = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==', 'base64')

const trackerConnection = {
  kind: 'jiraCloud', baseUrl: 'https://example-with-a-long-site-name.atlassian.net', target: 'WEB', userName: 'ada@example.org', issueType: null,
  labels: ['accessibility'], severityLabels: true, assignees: [], onFixed: 'close', autoOpenCritical: true, enabled: true,
  tokenUnreadable: false, supportsAttachments: true, createdAt: '2026-12-07T09:00:00Z', updatedAt: '2026-12-07T09:00:00Z',
}
function trackerLinkOf(state) {
  const base = { issueId: 101, kind: 'jiraCloud', includeScreenshot: false, automatic: false, createdAt: '2026-12-07T09:00:00Z', fixedSentAt: null, nextAttemptAt: null }
  if (state.trackerLink === 'open') {
    return { ...base, status: 'open', fixStatus: 'done', externalId: 'WEB-1234', url: 'https://example-with-a-long-site-name.atlassian.net/browse/WEB-1234', externalClosed: false, stateCheckedAt: '2026-12-07T10:00:00Z', attempts: 0, error: null, fixedSentAt: '2026-12-07T11:00:00Z', automatic: true }
  }
  if (state.trackerLink === 'failed') {
    return { ...base, status: 'failed', fixStatus: 'none', externalId: null, url: null, externalClosed: null, stateCheckedAt: null, attempts: 6, error: 'Failed opening the issue: the token may not do this (403). You do not have permission to create issues in this project.' }
  }
  return null
}

async function fakeApi(route, state) {
  const url = new URL(route.request().url())
  const json = (status, body) =>
    route.fulfill({ status, contentType: 'application/json', body: body === undefined ? '' : JSON.stringify(body) })

  if (url.pathname === '/api/session') {
    return json(200, {
      setupRequired: state.setup,
      user: state.signedIn ? { ...user, role: state.role ?? 'owner' } : null,
      signIn: { local: !state.passwordsOff, singleSignOn: !!state.sso, saml: !!state.saml, ldap: !!state.ldap },
    })
  }
  if (url.pathname === '/api/appearance' && route.request().method() === 'GET') return json(200, state.appearance ?? { palette: 'indigo', customColor: null })
  if (url.pathname === '/api/invitations/lookup') return state.badInvitation ? json(404) : json(200, { email: 'editor@example.org', role: 'member' })
  if (url.pathname === '/api/digest/unsubscribe') return state.badUnsubscribe ? json(400, { title: 'The link is not valid.' }) : route.fulfill({ status: 204 })
  if (url.pathname === '/api/auth/ldap/login') return json(503, { code: 'directoryUnavailable' })
  if (!state.signedIn) return json(401)
  if (url.pathname === '/api/users' && route.request().method() === 'GET') return json(200, users)
  if (url.pathname === '/api/users' && route.request().method() === 'POST') {
    const invited = { ...users[2], id: '5', email: 'new-colleague@example.org', role: 'member', status: 'invited' }
    return json(201, { user: invited, mailed: false, link: `${origin}/invite#Zm9vYmFyLXNlY3JldC1saW5rLXRoYXQtaXMtbG9uZw`, mailError: null })
  }
  if (url.pathname === '/api/security-events') return json(200, securityEvents)
  if (url.pathname === '/api/audit-log') {
    const items = state.emptyAuditLog ? [] : auditLogEntries
    return json(200, { items, total: state.emptyAuditLog ? 0 : 120, page: Number(url.searchParams.get('page') ?? 1), pageSize: 50 })
  }
  if (url.pathname === '/api/audit-log/actors') return json(200, ['admin@example.com', 'accessibility-lead-with-a-long-address@example.org'])
  if (url.pathname === '/api/audit-log/settings' && route.request().method() === 'GET') return json(200, { keepDays: 365, storeIpAddresses: true })
  if (url.pathname === '/api/audit-log/settings') return json(400, { errors: { keepDays: ['Enter a whole number from 30 to 3650.'] } })
  if (url.pathname === '/api/report-branding') {
    return json(200, {
      organisationName: 'Örnek Kurum',
      logo: state.reportLogo ? reportLogo : null,
      color: '#3b3fd8',
    })
  }
  if (url.pathname === '/api/report-branding/logo') return json(400, { errors: { file: ['Upload the logo as a PNG or SVG file.'], altText: ['Enter a text alternative.'] } })
  if (/^\/api\/projects\/[\w-]+\/report-logo$/.test(url.pathname)) return state.reportLogo ? json(200, reportLogo) : json(404)
  if (url.pathname === '/api/storage') return json(200, storage)
  if (url.pathname === '/api/storage/retention') return json(400, { errors: { keepScans: ['Enter a whole number from 1 to 10000, or leave it empty.'] } })
  if (url.pathname === '/api/scans') return json(200, [pending, running, completed, failed])
  if (url.pathname === '/api/projects') {
    return json(200, [
      { id: project.id, name: project.name, baseUrl: project.baseUrl, scanCount: 4, lastScan: pending, score: project.score },
      { id: 'p2', name: 'Docs', baseUrl: 'https://docs.example.org/', scanCount: 0, lastScan: null, score: null },
    ])
  }
  if (url.pathname === '/api/projects/p1') return json(200, project)
  if (url.pathname === '/api/projects/p1/trend') return json(200, trend(state.trend))
  if (url.pathname === '/api/projects/p1/contrast-colors') {
    return json(200, { scanId: 'a1', scanCreatedAt: '2026-12-01T09:00:00Z', pairs: [{ foreground: '#999999', background: '#ffffff', occurrences: 4 }, { foreground: '#ffffff', background: '#f59e0b', occurrences: 1 }] })
  }
  if (url.pathname === '/api/projects/p1/schedule') return json(400, { errors: { timeZone: ['Choose a time zone by its IANA name.'] } })
  if (url.pathname === '/api/projects/p1/toolbar') return json(400, { errors: { color: ['Choose a darker colour.'] } })
  if (url.pathname === '/api/settings/sso' && route.request().method() === 'GET') {
    return json(200, state.noSso
      ? { ...sso, configured: false, enabled: false, discoveryUrl: null, clientId: null, hasClientSecret: false, signUp: 'closed', allowedDomains: [], roleClaim: null, roleMappings: [], updatedAt: null }
      : sso)
  }
  if (url.pathname === '/api/settings/sso/test') return json(200, { ok: false, issuer: null, error: 'The discovery document could not be read: Connection refused' })
  if (url.pathname === '/api/settings/sso' && route.request().method() === 'PUT') return json(409, { code: 'linkFirst' })
  if (url.pathname === '/api/settings/saml' && route.request().method() === 'GET') {
    return json(200, state.noSaml
      ? { ...saml, configured: false, enabled: false, metadataUrl: null, metadataReadAt: null, idpEntityId: null, singleSignOnUrl: null, certificates: [], wantsSignedRequests: false, nameAttribute: null, roleAttribute: null, signUp: 'closed', allowedDomains: [], roleMappings: [], updatedAt: null }
      : saml)
  }
  if (url.pathname === '/api/settings/saml/refresh') return json(409, { code: 'provider' })
  if (url.pathname === '/api/settings/ldap' && route.request().method() === 'GET') {
    return json(200, state.noLdap
      ? { ...ldap, configured: false, enabled: false, host: null, bindDn: null, hasBindPassword: false, searchBase: null, groupSource: 'none', groupSearchBase: null, signUp: 'closed', allowedDomains: [], roleMappings: [], updatedAt: null }
      : ldap)
  }
  if (url.pathname === '/api/settings/ldap' && route.request().method() === 'PUT') return json(409, { code: 'linkFirst' })
  if (url.pathname === '/api/settings/ldap/test') return json(200, { ok: false, error: 'The TLS connection failed; check the certificate and the trusted CA: The remote certificate was rejected by the provided RemoteCertificateValidationCallback.' })
  if (url.pathname === '/api/settings/ldap/test-user') {
    return json(200, {
      found: true, passwordChecked: true, failure: null, error: null,
      dn: 'CN=Ada Lovelace-Byron with a long name,OU=People,DC=corporate-directory,DC=example,DC=org',
      email: 'ada.lovelace-byron@example.org', name: 'Ada Lovelace-Byron',
      groups: ['CN=Eqlio administrators of the accessibility team,OU=Groups,DC=corporate-directory,DC=example,DC=org', 'Eqlio administrators of the accessibility team'],
      role: 'admin', teams: ['Web', 'Mobile applications'],
    })
  }
  if (url.pathname === '/api/settings/saml' && route.request().method() === 'PUT') {
    return state.noSaml ? json(400, { errors: { metadataXml: ['The metadata describes no identity provider.'] } }) : json(409, { code: 'linkFirst' })
  }
  if (url.pathname === '/api/settings/mail' && route.request().method() === 'GET') {
    return json(200, state.noMail
      ? { configured: false, host: null, port: null, security: null, userName: null, hasPassword: false, passwordUnreadable: false, fromAddress: null, fromName: null, updatedAt: null }
      : { configured: true, host: 'smtp.mail-relay.internal.example.org', port: 587, security: 'startTls', userName: 'accessibility-alerts@example.org', hasPassword: true, passwordUnreadable: false, fromAddress: 'accessibility-alerts@example.org', fromName: 'Eqlio', updatedAt: '2026-12-04T09:00:00Z' })
  }
  if (url.pathname === '/api/settings/mail') return json(400, { errors: { host: ['Enter the mail server host.'], fromAddress: ['Enter the sender.'] } })
  if (url.pathname === '/api/settings/mail/test') return json(200, { sent: false, error: 'The mail server did not accept the user name and password.' })
  if (url.pathname === '/api/projects/p1/flows' && route.request().method() === 'GET') return json(200, state.noFlows ? [] : flows)
  if (url.pathname === '/api/projects/p1/flows' || (url.pathname.startsWith('/api/projects/p1/flows/') && route.request().method() === 'PUT')) {
    return json(400, { errors: { name: ['Enter a name.'], 'steps[1].target': ['One way.'], 'steps[2].url': ['Enter an address.'], 'secrets[0].value': ['Enter the value.'] } })
  }
  if (url.pathname.startsWith('/api/projects/p1/flows/')) {
    const found = flows.find((flow) => flow.id === url.pathname.split('/')[5])
    return found ? json(200, found) : json(404, {})
  }
  if (url.pathname === '/api/projects/p1/authentication' && route.request().method() === 'GET') {
    return json(200, state.noAuth
      ? { configured: false, origin: null, originMatches: true, hasBasic: false, headerNames: [], cookieNames: [], signInPattern: null, unreadable: false, updatedAt: null, suggestedExcludePatterns: [] }
      : { configured: true, origin: 'https://www.example.com', originMatches: !state.authMoved, hasBasic: true, headerNames: ['Authorization', 'X-Customer-Portal-Api-Key'], cookieNames: ['portal_session_identifier'], signInPattern: '/account/sign-in*', unreadable: false, updatedAt: '2026-12-04T10:00:00Z', suggestedExcludePatterns: ['/*logout*', '/*log-out*', '/*signout*', '/*sign-out*', '/*logoff*', '/*cikis*', '/*abmelden*'] })
  }
  if (url.pathname === '/api/projects/p1/authentication') return json(400, { errors: { 'headers[0].name': ['Not allowed.'], signInPattern: ['Start with /.'] } })
  if (url.pathname === '/api/projects/p1/alerts' && route.request().method() === 'GET') {
    return json(200, { mailConfigured: !state.noMail, saved: true, recipients: ['web-team@example.org', 'accessibility-lead-with-a-long-address@example.org'], newIssues: 'critical', scanFailed: true, scoreDrop: 5 })
  }
  if (url.pathname === '/api/projects/p1/alerts') return json(400, { errors: { recipients: ['Not an address.'] } })
  if (url.pathname === '/api/projects/p1/issue-tracker/summary') return state.tracker ? json(200, { kind: 'jiraCloud', enabled: true, supportsAttachments: true }) : json(204)
  if (url.pathname === '/api/projects/p1/issue-tracker/test') return json(200, { succeeded: true, name: 'Website (WEB)', error: null })
  if (url.pathname === '/api/projects/p1/issue-tracker' && route.request().method() === 'GET') return state.tracker ? json(200, trackerConnection) : json(204)
  if (url.pathname === '/api/projects/p1/issue-tracker') return json(400, { errors: { baseUrl: ['10.0.0.5 is on the internal network. A self-hosted tracker there is reached only when it is listed in Scanner:AllowedPrivateTargets.'], token: ['Enter the access token.'] } })
  if (/^\/api\/issues\/\d+\/tracker$/.test(url.pathname)) return json(200, { tracker: state.tracker ? { kind: 'jiraCloud', enabled: true, supportsAttachments: true } : null, link: trackerLinkOf(state) })
  if (url.pathname === '/api/projects/p1/webhooks' && route.request().method() === 'GET') return json(200, state.noWebhooks ? [] : webhooks)
  if (url.pathname === '/api/projects/p1/webhooks' && route.request().postDataJSON()?.kind === 'teams') return json(400, { errors: { url: ['example.org is not an address of Microsoft Teams. Use the address the service gives.'] } })
  if (url.pathname === '/api/projects/p1/webhooks') return json(400, { errors: { url: ['10.0.0.5 is on the internal network. Webhooks are sent there only when it is listed in Scanner:AllowedPrivateTargets.'] } })
  if (url.pathname === '/api/projects/p1/webhooks/w1/deliveries') return json(200, deliveries)
  if (url.pathname === '/api/projects/p1/webhooks/w1/test') return json(200, deliveries[0])
  if (url.pathname === '/api/projects/p1/audits' && route.request().method() === 'GET') {
    return json(200, state.noAudits ? [] : [
      { ...auditBase, status: 'inProgress', pageCount: 5, sampleFrozenAt: '2026-12-04T11:00:00Z' },
      { ...auditBase, id: 'au2', name: 'Quick check', auditor: null, status: 'completed', pageCount: 0, sampleFrozenAt: null },
    ])
  }
  if (url.pathname === '/api/projects/p1/audits') return json(400, { errors: { name: ['Enter a name.'] } })
  if (url.pathname === '/api/projects/p1/audits/au1') {
    return json(200, state.auditCompleted ? { ...auditOf(state), status: 'completed', lockedAt: '2026-12-06T09:00:00Z' } : auditOf(state))
  }
  if (url.pathname === '/api/projects/p1/audits/au3') return json(200, { ...reviewAudit, lockedAt: state.auditLocked ? '2026-12-06T09:00:00Z' : null })
  if (url.pathname === '/api/projects/p1/audits/au3/review') return json(200, reviewOf(state))
  if (url.pathname === '/api/projects/p1/audits/au3/reports') return json(200, { defaultLanguage: 'en', items: [{ id: 'ar3', auditId: 'au3', kind: 'review', language: 'tr', status: 'ready', createdAt: '2026-12-05T10:00:00Z', finishedAt: '2026-12-05T10:00:05Z', htmlBytes: 64000, pdfBytes: 220000 }] })
  if (url.pathname === '/api/projects/p1/audits/au1/sample/suggestion') return json(200, auditSuggestion)
  if (url.pathname === '/api/projects/p1/audits/au1/guided/') return json(200, guidedOverviewOf(state))
  if (url.pathname.startsWith('/api/projects/p1/audits/au1/guided/')) {
    const found = guidedOf(state, url.pathname.split('/')[7])
    return found ? json(200, found) : json(404)
  }
  if (url.pathname === '/api/projects/p1/audits/au1/workspace') return json(200, workspaceOf(state))
  if (url.pathname.startsWith('/api/projects/p1/audits/au1/workspace/criteria/')) return json(200, workspaceCriterionOf(state))
  if (url.pathname.startsWith('/api/projects/p1/audits/au1/criteria/1.1.1/steps/')) {
    return json(409, { code: 'conflict', current: { outcome: 'pass', note: 'Checked again with a screen reader on the contact page', version: 2, updatedBy: longReviewer, updatedAt: '2026-12-09T10:00:00Z' } })
  }
  if (url.pathname === '/api/audit-templates') {
    return json(200, [
      { id: 't1', name: 'EN 301 549 for public bodies with a second person confirming', standard: 'en301549', wcagVersion: '2.1', wcagLevel: 'AA', checklistVersion: '3.2.1', platform: 'web', randomCount: 8, requireSecondReview: true, createdAt: '2026-12-09T09:00:00Z' },
    ])
  }
  if (url.pathname === '/api/projects/p1/audits/au1/checklist') return json(200, checklistOf(state))
  if (url.pathname === '/api/projects/p1/audits/au1/criteria/1.1.1') return json(200, criterionOf(state))
  if (url.pathname === '/api/projects/p1/audits/au1/table') return json(200, auditTableOf(state))
  if (url.pathname === '/api/projects/p1/audits/au1/reports' && url.searchParams.get('statementId')) {
    return json(200, { defaultLanguage: 'en', items: [{ id: 'sr1', auditId: 'au1', kind: 'statement', statementId: url.searchParams.get('statementId'), language: 'de', status: 'ready', createdAt: '2026-12-06T10:00:00Z', finishedAt: '2026-12-06T10:00:05Z', htmlBytes: 9000, pdfBytes: 64000 }] })
  }
  if (url.pathname === '/api/projects/p1/audits/au1/reports' && route.request().method() === 'POST' && route.request().postDataJSON()?.kind === 'statement') {
    return json(409, { title: 'The statement still lacks mandatory content.', code: 'incomplete', missing: ['organisation'] })
  }
  if (url.pathname === '/api/projects/p1/audits/au1/reports') return json(200, { defaultLanguage: 'en', items: auditReports })
  if (url.pathname === '/api/projects/p1/audits/au1/user-tests') return json(200, userTestList)
  if (url.pathname.startsWith('/api/projects/p1/audits/au1/user-tests/')) return json(200, userTestSession)
  if (url.pathname === '/api/projects/p1/audits/au1/reports' && url.searchParams.get('conformanceReportId')) return json(200, { defaultLanguage: 'en', items: [] })
  if (url.pathname === '/api/projects/p1/audits/au1/conformance-reports') return json(200, conformanceSummaries)
  if (url.pathname === '/api/projects/p1/audits/au1/conformance-reports/cr1') {
    if (route.request().method() === 'PUT') return json(400, { errors: { contactUrl: ['Enter an address that starts with https:// or http://.'] } })
    return json(200, conformanceReport)
  }
  if (url.pathname === '/api/projects/p1/audits/au1/statements') return json(200, statementSummaries)
  if (url.pathname.startsWith('/api/projects/p1/audits/au1/statements/')) {
    const found = statementOf(url.pathname.split('/').pop())
    if (route.request().method() === 'PUT') return json(400, { errors: { feedbackUrl: ['Enter an address that starts with https:// or http://.'] } })
    return found ? json(200, found) : json(404, {})
  }
  if (url.pathname === '/api/projects/p1/audits/au1/evidence/1/file') return route.fulfill({ status: 200, contentType: 'image/png', body: evidencePng })
  if (url.pathname === '/api/scans/a1/pages/1/keyboard') return json(200, keyboardWalk)
  if (url.pathname === '/api/scans/a1/pages/1/keyboard/screenshot') return route.fulfill({ status: 200, contentType: 'image/png', body: evidencePng })
  // A finding shown before and after a layout check's change.
  if (/^\/api\/scans\/a1\/issues\/1\/screenshot(\/before)?$/.test(url.pathname)) return route.fulfill({ status: 200, contentType: 'image/png', body: evidencePng })
  if (url.pathname === '/api/issues/900') return json(200, manualIssueDetail)
  if (url.pathname === '/api/issues/assignees') return json(200, [{ id: '1', email: 'admin@example.com' }, { id: '2', email: 'accessibility-lead-with-a-long-address@example.org' }])
  if (url.pathname === '/api/account/notifications') {
    return json(200, {
      issues: true,
      language: 'en',
      digest: !!state.digest,
      digestWhenQuiet: false,
      digestProjects: state.digest ? ['p1'] : [],
      mailConfigured: !state.noMail,
      schedule: { day: 'wednesday', time: '08:30', timeZone: 'America/Argentina/ComodRivadavia' },
    })
  }
  if (url.pathname === '/api/settings/digest' && route.request().method() === 'GET') return json(200, { day: 'monday', time: '08:00', timeZone: 'Europe/Istanbul' })
  if (url.pathname === '/api/settings/digest') return json(400, { errors: { time: ['Use a time of day as HH:mm.'], timeZone: ['Use a time zone.'] } })
  if (/^\/api\/issues\/\d+\/activity$/.test(url.pathname)) {
    const detail = url.pathname.includes('/900') ? manualIssueDetail : url.pathname.includes('/103') ? reviewDetail : issueDetail
    return json(200, issueActivityOf(detail, state))
  }
  if (url.pathname === '/api/toolbar') {
    return json(200, { available: !state.noToolbar, version: '0.1.0', path: state.noToolbar ? null : '/toolbar/0.1.0-3f2a9c41d0/eqlio-toolbar.js', latestPath: '/toolbar/eqlio-toolbar.js', integrity: state.noToolbar ? null : 'sha384-oqVuAfXRKap7fdgcCY5uykM6+R9GqQ8K/uxy9rx7HNQlGYl1kPzQho1wx4JwY8wC', bytes: 28_300 })
  }
  if (url.pathname === '/api/ai') return json(200, state.noAi ? { enabled: false, providers: [], tasks: aiSettings.tasks.map((t) => ({ ...t, providerId: null, model: null })) } : aiSettings)
  if (url.pathname === '/api/ai/status') return json(200, { enabled: !state.noAi, tasks: { explain: !state.noAi, fix: !state.noAi, altText: !state.noAi, summary: !state.noAi } })
  if (url.pathname === '/api/scans/a1/alt-text') return json(200, altTextOf(state))
  if (url.pathname === '/api/scans/a1/media') {
    const list = mediaOf()
    const kind = url.searchParams.get('kind')
    return json(200, { ...list, media: list.media.filter((m) => !kind || m.kind === kind) })
  }
  if (url.pathname === '/api/scans/a1/links') {
    const list = linksOf()
    const status = url.searchParams.get('status')
    const scope = url.searchParams.get('scope')
    const links = list.links.filter((l) => (!status || l.status === status) && (!scope || l.external === (scope === 'external')))
    return json(200, { ...list, total: links.length, links })
  }
  if (/^\/api\/projects\/\w+\/sign-language$/.test(url.pathname)) {
    return json(200, signLanguageOf())
  }
  if (url.pathname === '/api/scans/a1/documents') {
    const list = documentsOf()
    const type = url.searchParams.get('type')
    return json(200, { ...list, documents: list.documents.filter((d) => !type || d.type === type) })
  }
  if (/^\/api\/scans\/\w+\/summary$/.test(url.pathname)) {
    if (route.request().method() === 'POST') return json(502, { code: 'unverified' })
    const lang = url.searchParams.get('lang') ?? 'en'
    const texts = {
      en: 'Most important issues\nImages without a text alternative and text with too little contrast are the most important issues; the contrast problem is in a shared part of the site, so one fix covers all 12 pages.\nWho is affected most\nBlind people and screen reader users, and people with low vision.\nThree fixes that gain the most\nFixing the contrast would add 9 points to the score.\nChange since the last scan\n2 issues are new and 3 were fixed.',
      tr: 'En önemli sorunlar\nAlt metni olmayan görseller ve kontrastı düşük metinler en önemli sorunlar; kontrast sorunu sitenin ortak bir bölümünde, bu yüzden tek düzeltme 12 sayfanın hepsini kapsıyor.\nEn çok etkilenenler\nGörme engelliler ve ekran okuyucu kullananlar ile az görenler.\nEn çok kazandıran üç düzeltme\nKontrastı düzeltmek puana 9 puan ekler.\nSon taramadan bu yana değişim\n2 sorun yeni, 3 sorun düzeltildi.',
      de: 'Wichtigste Probleme\nBilder ohne Textalternative und Text mit zu geringem Kontrast sind die wichtigsten Probleme; das Kontrastproblem liegt in einem gemeinsamen Teil der Website, daher behebt eine Korrektur alle 12 Seiten.\nWer am stärksten betroffen ist\nBlinde Menschen und Nutzende von Screenreadern sowie Menschen mit Sehbehinderung.\nDrei Korrekturen mit der größten Wirkung\nDie Korrektur des Kontrasts würde den Wert um 9 Punkte erhöhen.\nVeränderung seit dem letzten Scan\n2 Probleme sind neu und 3 wurden behoben.',
    }
    return json(200, {
      enabled: !state.noAi,
      model: 'qwen3:4b-instruct-a-very-long-model-name-2507',
      summary: { language: lang, text: texts[lang] ?? texts.en, model: 'qwen3:4b-instruct-a-very-long-model-name-2507', attempts: 1, createdAt: '2026-12-05T09:00:00Z' },
      languages: ['de', 'en', 'tr'],
    })
  }
  if (url.pathname.startsWith('/api/alt-text/') && url.pathname.endsWith('/image')) return route.fulfill({ status: 200, contentType: 'image/svg+xml', body: '<svg xmlns="http://www.w3.org/2000/svg" width="160" height="90"><rect width="160" height="90" fill="#d9c6a0"/><circle cx="80" cy="45" r="30" fill="#8a5a2b"/></svg>' })
  if (url.pathname === '/api/issues/101/explanation') {
    if (state.explainFails) return json(502, { code: 'failed' })
    const text = 'What is wrong: the logo image has no text alternative, so its meaning is lost.\n\nWho is affected: people who use a screen reader hear only “image” or the file name, such as logo-header-final-version-2.png.\n\nWhy it matters: they cannot tell that the image links to the home page.'
    return route.fulfill({
      status: 200,
      contentType: 'application/x-ndjson',
      body: [{ type: 'text', text }, { type: 'done', text, cached: true, model: 'qwen3:4b-instruct-a-very-long-model-name-2507', createdAt: '2026-12-02T10:00:00Z' }]
        .map((line) => JSON.stringify(line) + '\n')
        .join(''),
    })
  }
  if (url.pathname === '/api/issues/101/fix') {
    const original = '<a href="/" class="site-logo header-logo-link"><img src="/images/logo-header-final-version-2.png" class="logo logo--large" width="240" height="60"></a>'
    const fix = state.fixUnverified
      ? { verification: 'notVerified', check: 'failed', checkMessage: 'Element does not have an alt attribute; aria-label attribute does not exist or is empty', attempt: 2, contextDependent: true, draft: false, fixed: original.replace('<img ', '<img title="Logo" ') }
      : { verification: 'verified', check: 'passed', checkMessage: null, attempt: 1, contextDependent: false, draft: true, fixed: original.replace('<img ', '<img alt="Example company, home page" ') }
    return route.fulfill({
      status: 200,
      contentType: 'application/x-ndjson',
      body: [
        { type: 'status', stage: 'writing', attempt: 1 },
        { type: 'status', stage: 'checking', attempt: 1 },
        { type: 'done', fix: { id: 'f1', ruleId: 'image-alt', original, rationale: 'Added a text alternative that says where the logo link goes, because the image is the only content of the link.', model: 'qwen3:4b-instruct-a-very-long-model-name-2507', cached: true, createdAt: '2026-12-02T10:00:00Z', ...fix } },
      ]
        .map((line) => JSON.stringify(line) + '\n')
        .join(''),
    })
  }
  if (url.pathname === '/api/tokens' && route.request().method() === 'POST') {
    return json(201, { token: { ...apiTokens[0], id: 't9', name: 'Nightly build', lastUsedAt: null }, secret: 'eqlio_k7Qm2xVb9LrT4nWp8YsZ1cHd6FgJ3aEu5oNiK0tRwq' })
  }
  if (url.pathname === '/api/tokens') return json(200, state.noTokens ? [] : apiTokens)
  if (url.pathname === '/openapi/v1.json') return json(200, openApi)
  if (url.pathname === '/api/ai/usage') return json(200, state.noAi ? { since: aiUsage.since, totals: [] } : aiUsage)
  if (url.pathname === '/api/ai/providers/e1/test') return json(200, { ok: false, models: null, reply: null, error: 'Could not connect: Connection refused (models.internal.example.org:11434)', durationMs: 12 })
  if (url.pathname === '/api/ai/providers') return json(400, { errors: { name: ['Enter a name.'] } })
  if (url.pathname === '/api/projects/p1/issues' || url.pathname === '/api/scans/a1/issue-groups') return json(200, issueList(url))
  if (url.pathname === '/api/issues/101') return json(200, issueDetail)
  if (url.pathname === '/api/issues/103') return json(200, reviewDetail)
  if (url.pathname === '/api/wcag/criteria') return json(200, { version: '2.2', level: 'AA', engineVersion: '4.11.0', criteria: wcagCriteria })
  if (url.pathname === '/api/projects/p1/scans') {
    return route.request().method() === 'POST'
      ? json(400, { errors: { url: ['Enter an address on example.com.'] } })
      : json(200, [pending, running, completed, failed])
  }
  if (url.pathname === '/api/report-sharing') return json(200, { enabled: !state.sharingOff, defaultDays: 30, maxDays: 365 })
  if (/^\/api\/(reports|audit-reports)\/\w+\/shares$/.test(url.pathname)) {
    return json(201, { share: { ...reportShares[0], id: 's9', accessCount: 0, lastAccessedAt: null }, path: '/shared/Xk3pQ9vT2mL8nR5wY1zA7cB4dF6gH0jK2sE9uI3oP5q', url: 'https://eqlio.example.org/shared/Xk3pQ9vT2mL8nR5wY1zA7cB4dF6gH0jK2sE9uI3oP5q' })
  }
  if (url.pathname === '/api/projects/p1/report-shares') return json(200, { enabled: !state.sharingOff, items: reportShares })
  if (/^\/api\/report-shares\/\w+$/.test(url.pathname)) return json(204)
  if (/^\/api\/scans\/\w+\/reports$/.test(url.pathname)) {
    const report = (overrides) => ({ id: 'r1', scanId: 'a1', language: 'tr', status: 'ready', detail: 'full', includeSummary: false, createdAt: '2026-12-02T10:00:00Z', finishedAt: '2026-12-02T10:00:04Z', issueCount: 12, htmlBytes: 31_000, pdfBytes: 2_600_000, htmlMilliseconds: 12, pdfMilliseconds: 140, ...overrides })
    return json(200, { defaultLanguage: 'de', items: [report({ id: 'r3', language: 'de', status: 'running', issueCount: null, htmlBytes: null, pdfBytes: null }), report({ id: 'r2', language: 'en', status: 'failed' }), report({ includeSummary: true })] })
  }
  // A screenshot as wide as the desktop viewport, to check that it shrinks on narrow screens.
  if (/^\/api\/scans\/\w+\/(issues|pages|flow-steps)\/\d+\/screenshot$/.test(url.pathname)) {
    return route.fulfill({
      status: 200,
      contentType: 'image/svg+xml',
      body: '<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="600"><rect width="1200" height="600" fill="#eee"/><rect x="560" y="280" width="80" height="40" fill="none" stroke="#d1006a" stroke-width="3"/></svg>',
    })
  }
  const list = /^\/api\/scans\/(\w+)\/(pages|findings|rule-groups)$/.exec(url.pathname)
  if (list) return details[list[1]] ? json(200, scanList(details[list[1]], list[2], url.searchParams)) : json(404)
  const id = /^\/api\/scans\/(\w+)$/.exec(url.pathname)?.[1]
  if (id && details[id]) {
    const { summary, engineVersion, viewports, pages: scanPages } = details[id]
    return json(200, {
      summary,
      engineVersion,
      viewports,
      checkedPageCount: scanPages.filter((p) => p.status === 'completed').length,
      flowSteps: details[id].flowSteps ?? null,
      ...(id === 'a1' ? { linkCount: 7, brokenLinkCount: 3 } : {}),
      comparison: id === 'a1' ? comparison : summary.status === 'completed' ? { ...comparison, scanId: id, earlierScanId: null, earlierCreatedAt: null, laterScanId: null, laterCreatedAt: null } : null,
    })
  }
  if (id) return json(404)
  return json(404)
}

// --- what to check --------------------------------------------------------------------------

const signedIn = { setup: false, signedIn: true }

/** An issue's changes and two comments, one with a long address and markup that must show as text. */
function issueActivityOf(detail, state) {
  const changes = [...(detail.state?.history ?? [])].reverse().map((change) => ({ type: 'change', at: change.changedAt, change, comment: null }))
  const comments = [
    { id: 1, issueId: detail.id, body: 'The logo comes from the shared header: https://example.com/design-system/components/header/logo-with-a-very-long-path?variant=dark&size=large\nSee <img> in the template.', author: 'accessibility-lead-with-a-long-address@example.org', createdAt: '2026-11-30T12:00:00Z', editedAt: '2026-11-30T13:00:00Z', canChange: state.role !== 'viewer' },
    { id: 2, issueId: detail.id, body: '@admin@example.com can you check this?', author: 'admin@example.com', createdAt: '2026-12-01T12:00:00Z', editedAt: null, canChange: state.role !== 'viewer' },
  ].map((comment) => ({ type: 'comment', at: comment.createdAt, change: null, comment }))
  const items = [...changes, ...comments, { type: 'change', at: '2026-12-02T09:00:00Z', comment: null, change: { fromStatus: 'open', toStatus: 'open', noteChanged: false, note: null, reviewChanged: false, review: null, cause: 'manual', changedBy: 'admin@example.com', scanId: null, changedAt: '2026-12-02T09:00:00Z', assignmentChanged: true, fromAssignee: null, toAssignee: 'accessibility-lead-with-a-long-address@example.org' } }]
    .sort((a, b) => a.at.localeCompare(b.at))
  return { items, total: items.length, canComment: state.role !== 'viewer' }
}

// The ready palettes, read from the source so a new one is checked without changing this script.
const paletteIds = [...readFileSync(join(root, 'src/lib/palette.ts'), 'utf8').match(/paletteIds = \[([^\]]+)\]/)[1].matchAll(/'(\w+)'/g)].map((match) => match[1])

const pages = [
  { name: 'login', path: '/login', state: { setup: false, signedIn: false } },
  { name: 'setup', path: '/setup', state: { setup: true, signedIn: false } },
  { name: 'invite', path: '/invite#c2VjcmV0', state: { setup: false, signedIn: false } },
  { name: 'login-sso', path: '/login', state: { setup: false, signedIn: false, sso: true } },
  { name: 'login-sso-only', path: '/login?ssoError=emailNotVerified', state: { setup: false, signedIn: false, sso: true, passwordsOff: true } },
  { name: 'invite-sso', path: '/invite#c2VjcmV0', state: { setup: false, signedIn: false, sso: true, passwordsOff: true } },
  { name: 'login-saml', path: '/login', state: { setup: false, signedIn: false, sso: true, saml: true } },
  {
    name: 'login-ldap-unavailable',
    path: '/login',
    state: { setup: false, signedIn: false, saml: true, ldap: true },
    act: async (page) => {
      await page.locator('#login-userName').fill('ada')
      await page.locator('#login-directoryPassword').fill('secret')
      await page.getByTestId('ldap-submit').click()
      await page.getByTestId('ldap-error').waitFor()
    },
  },
  { name: 'login-ldap-errors', path: '/login', state: { setup: false, signedIn: false, ldap: true, passwordsOff: true }, act: (page) => page.getByTestId('ldap-submit').click() },
  { name: 'invite-ldap', path: '/invite#c2VjcmV0', state: { setup: false, signedIn: false, ldap: true, passwordsOff: true } },
  { name: 'invite-saml', path: '/invite#c2VjcmV0', state: { setup: false, signedIn: false, saml: true, passwordsOff: true } },
  { name: 'invite-errors', path: '/invite#c2VjcmV0', state: { setup: false, signedIn: false }, act: (page) => page.getByTestId('invite-submit').click() },
  { name: 'invite-invalid', path: '/invite#c2VjcmV0', state: { setup: false, signedIn: false, badInvitation: true } },
  { name: 'setup-errors', path: '/setup', state: { setup: true, signedIn: false }, act: (page) => page.getByRole('button', { name: 'Create account' }).click() },
  { name: 'projects', path: '/', state: signedIn },
  { name: 'project-new', path: '/projects/new', state: signedIn },
  { name: 'project-new-errors', path: '/projects/new', state: signedIn, act: (page) => page.getByRole('button', { name: 'Create project' }).click() },
  { name: 'project-edit', path: '/projects/p1/edit', state: signedIn },
  { name: 'project', path: '/projects/p1', state: signedIn },
  { name: 'audits', path: '/projects/p1/audits', state: signedIn },
  { name: 'audits-empty-errors', path: '/projects/p1/audits', state: { ...signedIn, noAudits: true }, act: async (page) => { await page.getByTestId('audit-create').click(); await page.locator('#audit-new-name-error').waitFor() } },
  { name: 'audit-frozen', path: '/projects/p1/audits/au1', state: { ...signedIn, auditFrozen: true } },
  { name: 'audit-suggested', path: '/projects/p1/audits/au1', state: signedIn, act: async (page) => { await page.getByTestId('sample-suggest').click(); await page.getByTestId('sample-missing').waitFor() } },
  { name: 'audit-checklist', path: '/projects/p1/audits/au1/checklist', state: { ...signedIn, auditFrozen: true } },
  { name: 'audit-checklist-lock', path: '/projects/p1/audits/au1/checklist', state: { ...signedIn, auditFrozen: true }, act: async (page) => { await page.getByTestId('checklist-lock-open-dialog').click(); await page.getByTestId('checklist-lock-confirm').waitFor() } },
  { name: 'audit-checklist-locked', path: '/projects/p1/audits/au1/checklist', state: { ...signedIn, auditFrozen: true, auditLocked: true } },
  { name: 'audit-guided', path: '/projects/p1/audits/au1/guided', state: { ...signedIn, auditFrozen: true } },
  { name: 'audit-guided-images', path: `/projects/p1/audits/au1/guided/images?page=${encodeURIComponent(auditPages[1].url)}&step=alt`, state: { ...signedIn, auditFrozen: true } },
  { name: 'audit-guided-headings', path: `/projects/p1/audits/au1/guided/headings?page=${encodeURIComponent(auditPages[1].url)}&step=structure`, state: { ...signedIn, auditFrozen: true } },
  { name: 'audit-guided-errors', path: `/projects/p1/audits/au1/guided/keyboard?page=${encodeURIComponent(auditPages[1].url)}&step=trap`, state: { ...signedIn, auditFrozen: true }, act: async (page) => { await page.getByTestId('guided-save').click(); await page.locator('#guided-answer-error').waitFor() } },
  { name: 'audit-guided-summary', path: `/projects/p1/audits/au1/guided/media?page=${encodeURIComponent(auditPages[1].url)}&step=summary`, state: { ...signedIn, auditFrozen: true } },
  { name: 'audit-guided-locked', path: `/projects/p1/audits/au1/guided/forms?page=${encodeURIComponent(auditPages[1].url)}&step=labels`, state: { ...signedIn, auditFrozen: true, auditLocked: true } },
  { name: 'audit-results', path: '/projects/p1/audits/au1/results', state: { ...signedIn, auditFrozen: true } },
  { name: 'audit-workspace', path: `/projects/p1/audits/au1/workspace?criterion=1.1.1&page=${encodeURIComponent(auditPages[1].url)}`, state: { ...signedIn, auditFrozen: true }, ready: '[data-testid="workspace-steps"]', act: (page) => page.getByTestId('workspace-shortcuts').locator('summary').click() },
  { name: 'audit-workspace-finding', path: `/projects/p1/audits/au1/workspace?criterion=1.1.1&page=${encodeURIComponent(auditPages[1].url)}`, state: { ...signedIn, auditFrozen: true }, ready: '[data-testid="workspace-steps"]', act: async (page) => { await page.getByTestId('finding-new').click(); await page.getByTestId('finding-save').click(); await page.locator('#finding-new-title-error').waitFor() } },
  { name: 'audit-workspace-conflict', path: `/projects/p1/audits/au1/workspace?criterion=1.1.1&page=${encodeURIComponent(auditPages[1].url)}`, state: { ...signedIn, auditFrozen: true }, ready: '[data-testid="workspace-steps"]', act: async (page) => { await page.locator('[data-testid="workspace-step"]').nth(2).locator('input[type="radio"]').nth(2).check(); await page.getByTestId('step-conflict').waitFor() } },
  { name: 'audit-workspace-locked', path: `/projects/p1/audits/au1/workspace?criterion=1.1.1&page=${encodeURIComponent(auditPages[1].url)}`, state: { ...signedIn, auditFrozen: true, auditLocked: true }, ready: '[data-testid="workspace-steps"]' },
  { name: 'audits-templates', path: '/projects/p1/audits', state: signedIn, ready: '[data-testid="audit-new-template"]' },
  { name: 'audit-criterion', path: '/projects/p1/audits/au1/criteria/1.1.1', state: { ...signedIn, auditFrozen: true }, act: (page) => page.getByTestId('evidence-image').evaluate((image) => image.complete || new Promise((resolve) => image.addEventListener('load', resolve))) },
  { name: 'audit-criterion-errors', path: '/projects/p1/audits/au1/criteria/1.1.1', state: { ...signedIn, auditFrozen: true }, act: async (page) => { await page.getByTestId('evidence-add').click(); await page.locator('#evidence-file-error').waitFor(); await page.getByTestId('issue-create').click(); await page.locator('#issue-title-error').waitFor() } },
  { name: 'audit-review-standard', path: '/projects/p1/audits', state: signedIn, act: (page) => page.locator('#audit-new-standard-1').check() },
  { name: 'audit-en-standard', path: '/projects/p1/audits', state: signedIn, act: async (page) => { await page.locator('#audit-new-standard-2').check(); await page.locator('#audit-new-en-version-1').check() } },
  { name: 'audit-en-checklist', path: '/projects/p1/audits/au1/checklist', state: { ...signedIn, auditFrozen: true, enAudit: true } },
  { name: 'audit-en-results', path: '/projects/p1/audits/au1/results', state: { ...signedIn, auditFrozen: true, enAudit: true } },
  { name: 'issues-clause', path: '/projects/p1/issues?clause=9.1.1.1', state: signedIn },
  { name: 'audit-review-detail', path: '/projects/p1/audits/au3', state: signedIn },
  { name: 'audit-review', path: '/projects/p1/audits/au3/review', state: signedIn },
  { name: 'audit-review-criterion', path: '/projects/p1/audits/au3/review/criteria/1', state: signedIn },
  { name: 'audit-review-criterion-locked', path: '/projects/p1/audits/au3/review/criteria/1', state: { ...signedIn, auditLocked: true } },
  { name: 'audit-review-team', path: '/projects/p1/audits/au3/review/team', state: signedIn, act: (page) => page.locator('#test-stage-2').check() },
  { name: 'audit-criterion-locked', path: '/projects/p1/audits/au1/criteria/1.1.1', state: { ...signedIn, auditFrozen: true, auditLocked: true } },
  { name: 'audit-user-tests', path: '/projects/p1/audits/au1/user-tests', state: signedIn, ready: '[data-testid="user-test-coverage"]' },
  { name: 'audit-user-test', path: '/projects/p1/audits/au1/user-tests/1', state: signedIn, ready: '[data-testid="user-test-issues"]' },
  { name: 'audit-user-test-new', path: '/projects/p1/audits/au1/user-tests/new', state: signedIn, ready: '[data-testid="user-test-form"]', act: (page) => page.locator('#session-kind-1').check() },
  { name: 'audit-statements-unlocked', path: '/projects/p1/audits/au1/statements', state: signedIn, ready: '[data-testid="statement-not-completed"]' },
  { name: 'audit-conformance-reports', path: '/projects/p1/audits/au1/conformance-reports', state: { ...signedIn, auditFrozen: true, auditCompleted: true }, ready: '[data-testid="conformance-list"]', act: (page) => page.locator('#conformance-edition-3').check() },
  { name: 'audit-conformance-report', path: '/projects/p1/audits/au1/conformance-reports/cr1', state: { ...signedIn, auditFrozen: true, auditLocked: true }, ready: '[data-testid="conformance-missing"]' },
  {
    name: 'audit-conformance-report-errors',
    path: '/projects/p1/audits/au1/conformance-reports/cr1',
    state: { ...signedIn, auditFrozen: true, auditLocked: true },
    act: async (page) => {
      await page.locator('#conformance-contactUrl').fill('portal/contact')
      await page.getByTestId('conformance-save').click()
    },
  },
  { name: 'audit-statements', path: '/projects/p1/audits/au1/statements', state: { ...signedIn, auditFrozen: true, auditCompleted: true }, act: (page) => page.locator('#statement-template-1').check() },
  { name: 'audit-statement-eu', path: '/projects/p1/audits/au1/statements/st1', state: { ...signedIn, auditFrozen: true, auditLocked: true }, ready: '[data-testid="statement-missing"]' },
  {
    name: 'audit-statement-full-errors',
    path: '/projects/p1/audits/au1/statements/st1',
    state: { ...signedIn, auditFrozen: true, auditLocked: true },
    act: async (page) => {
      await page.locator('#statement-status').check()
      await page.locator('#statement-feedbackUrl').fill('portal/feedback')
      await page.getByTestId('statement-save').click()
      await page.locator('#statement-confirmFull-error').waitFor()
    },
  },
  {
    name: 'audit-statement-server-errors',
    path: '/projects/p1/audits/au1/statements/st1',
    state: { ...signedIn, auditFrozen: true, auditLocked: true },
    act: async (page) => {
      await page.getByTestId('statement-save').click()
      await page.locator('#statement-feedbackUrl-error').waitFor()
    },
  },
  { name: 'audit-statement-uk', path: '/projects/p1/audits/au1/statements/st2', state: { ...signedIn, auditFrozen: true, auditLocked: true }, ready: '[data-testid="statement-full-confirmed"]' },
  { name: 'audit-statement-bfsg', path: '/projects/p1/audits/au1/statements/st3', state: { ...signedIn, auditFrozen: true, auditLocked: true }, ready: '[data-testid="statement-missing"]' },
  { name: 'audit-statement-delete', path: '/projects/p1/audits/au1/statements/st1', state: { ...signedIn, auditFrozen: true, auditLocked: true }, act: async (page) => { await page.getByTestId('statement-delete').click(); await page.getByTestId('statement-delete-dialog').waitFor() } },
  { name: 'issue-manual', path: '/issues/900', state: signedIn },
  {
    name: 'project-trend-tables',
    path: '/projects/p1',
    state: { ...signedIn, trend: 'versions' },
    act: async (page) => {
      await page.getByTestId('chart-table').first().waitFor()
      for (const summary of await page.locator('[data-testid="chart-table"] summary').all()) await summary.click()
      await page.getByTestId('chart-point').first().focus()
      await page.keyboard.press('End')
    },
  },
  { name: 'project-trend-one', path: '/projects/p1', state: { ...signedIn, trend: 'one' }, ready: '[data-testid="trends-one"]' },
  { name: 'project-trend-none', path: '/projects/p1', state: { ...signedIn, trend: 'none' }, ready: '[data-testid="trends-empty"]' },
  { name: 'project-toolbar-errors', path: '/projects/p1', state: signedIn, act: async (page) => { await page.locator('#toolbar-color').fill('#facc15'); await page.locator('#toolbar-features').uncheck(); await page.getByTestId('toolbar-save').click() } },
  { name: 'project-schedule-monthly-error', path: '/projects/p1', state: signedIn, act: async (page) => { await page.locator('#schedule-frequency-3').check(); await page.getByTestId('schedule-save').click(); await page.locator('#schedule-time-zone-error').waitFor() } },
  { name: 'project-schedule-days-error', path: '/projects/p1', state: signedIn, act: async (page) => { for (const index of ['', '-2', '-4']) await page.locator(`#schedule-days${index}`).uncheck(); await page.getByTestId('schedule-save').click() } },
  { name: 'project-sign-in-moved', path: '/projects/p1', state: { ...signedIn, authMoved: true }, ready: '[data-testid="auth-moved"]' },
  {
    name: 'project-sign-in-errors',
    path: '/projects/p1',
    state: { ...signedIn, noAuth: true },
    act: async (page) => {
      await page.getByTestId('auth-headers-add').click()
      await page.getByTestId('auth-headers').locator('input').first().fill('Host')
      await page.getByTestId('auth-headers').locator('input').nth(1).fill('example.org')
      await page.locator('#auth-sign-in-pattern').fill('login')
      await page.getByTestId('auth-save').click()
      await page.locator('#auth-sign-in-pattern-error').waitFor()
    },
  },
  { name: 'project-sign-in-remove', path: '/projects/p1', state: signedIn, act: async (page) => { await page.getByTestId('auth-remove').click(); await page.getByRole('alertdialog').waitFor() } },
  { name: 'project-alerts-errors', path: '/projects/p1', state: signedIn, act: async (page) => { await page.locator('#alerts-recipients').fill('nobody'); await page.getByTestId('alerts-mail-save').click() } },
  { name: 'project-webhook-deliveries', path: '/projects/p1', state: signedIn, act: async (page) => { await page.getByTestId('webhook-deliveries-toggle').first().click(); await page.getByTestId('webhook-deliveries').locator('table').waitFor() } },
  { name: 'project-webhook-form-errors', path: '/projects/p1', state: { ...signedIn, noMail: true, noWebhooks: true }, act: async (page) => { await page.getByTestId('webhook-add').click(); await page.locator('#webhook-url').fill('http://10.0.0.5/hook'); await page.getByTestId('webhook-generate').click(); await page.getByTestId('webhook-save').click(); await page.locator('#webhook-url-error').waitFor() } },
  { name: 'project-chat-form', path: '/projects/p1', state: { ...signedIn, noMail: true, noWebhooks: true }, act: async (page) => { await page.getByTestId('webhook-add').click(); await page.locator('#webhook-kind-2').check(); await page.locator('#webhook-url').fill('https://example.org/x'); await page.getByTestId('webhook-save').click(); await page.locator('#webhook-url-error').waitFor() } },
  { name: 'project-chat-edit', path: '/projects/p1', state: signedIn, act: async (page) => { await page.locator('#webhook-edit-w3').click(); await page.getByTestId('webhook-kind-shown').waitFor() } },
  { name: 'project-webhook-remove', path: '/projects/p1', state: signedIn, act: async (page) => { await page.getByTestId('webhook-remove').nth(1).click(); await page.getByRole('alertdialog').waitFor() } },
  { name: 'project-share-revoke', path: '/projects/p1', state: signedIn, act: async (page) => { await page.getByTestId('revoke-share-s1').click(); await page.getByRole('alertdialog').waitFor() } },
  { name: 'project-shares-off', path: '/projects/p1', state: { ...signedIn, sharingOff: true }, ready: '[data-testid="report-shares-disabled"]' },
  { name: 'project-toolbar-unavailable', path: '/projects/p1', state: { ...signedIn, noToolbar: true }, ready: '[data-testid="toolbar-unavailable"]' },
  { name: 'project-scan-error', path: '/projects/p1', state: signedIn, act: async (page) => { await page.locator('#scan-url').fill('https://example.org/'); await page.locator('#scan-url').press('Enter') } },
  {
    name: 'project-delete',
    path: '/projects/p1',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('delete-project').click()
      await page.getByRole('alertdialog').waitFor()
    },
  },
  { name: 'flow-new', path: '/projects/p1/flows/new', state: signedIn },
  {
    name: 'flow-new-errors',
    path: '/projects/p1/flows/new',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('flow-add-step').click()
      await page.getByTestId('flow-step').nth(2).locator('select').first().selectOption('fill')
      await page.getByTestId('flow-step').nth(2).locator('input[type="radio"][value="secret"]').check()
      await page.getByTestId('flow-add-secret').click()
      await page.getByTestId('flow-secrets').locator('input').first().fill('password')
      await page.getByTestId('flow-step').nth(1).locator('select').first().selectOption('click')
      await page.getByTestId('flow-save').click()
    },
  },
  { name: 'flow-sign-in', path: '/projects/p1/flows/fl1', state: signedIn },
  { name: 'flow-journey', path: '/projects/p1/flows/fl2', state: signedIn, act: (page) => page.getByTestId('flow-step-screenshot').evaluate((image) => image.complete || new Promise((resolve) => image.addEventListener('load', resolve))) },
  { name: 'flow-delete', path: '/projects/p1/flows/fl2', state: signedIn, act: async (page) => { await page.getByTestId('flow-delete').click(); await page.getByRole('alertdialog').waitFor() } },
  { name: 'results-flow', path: '/scans/a7', state: signedIn, ready: '[data-testid="flow-steps"]' },
  { name: 'project-flows-none', path: '/projects/p1', state: { ...signedIn, noFlows: true }, ready: '[data-testid="flow-add"]' },
  { name: 'scans', path: '/scans', state: signedIn },
  { name: 'issues', path: '/projects/p1/issues?page=2&sort=impact&dir=desc', state: signedIn },
  { name: 'issues-none', path: '/projects/p1/issues?level=AAA', state: signedIn },
  {
    name: 'issues-all-matching',
    path: '/projects/p1/issues',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('select-all').check()
      await page.getByTestId('select-all-matching').click()
      await page.getByTestId('select-page-only').waitFor()
    },
  },
  {
    name: 'issues-all-matching-confirm',
    path: '/projects/p1/issues',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('select-all').check()
      await page.getByTestId('select-all-matching').click()
      await page.locator('#bulk-status').selectOption('ignored')
      await page.getByTestId('bulk-form').getByRole('button').click()
      await page.getByRole('alertdialog').waitFor()
    },
  },
  { name: 'scan-issues', path: '/scans/a1/issues', state: signedIn },
  { name: 'project-tracker', path: '/projects/p1', state: { ...signedIn, tracker: true }, ready: '[data-testid="tracker-summary"]' },
  { name: 'project-tracker-form-errors', path: '/projects/p1', state: { ...signedIn, noWebhooks: true }, act: async (page) => { await page.getByTestId('tracker-connect').click(); await page.locator('#tracker-kind-2').check(); await page.locator('#tracker-baseUrl').fill('https://10.0.0.5'); await page.locator('#tracker-target').fill('WEB'); await page.locator('#tracker-userName').fill('ada@example.org'); await page.locator('#tracker-token').fill('token-value'); await page.getByTestId('tracker-save').click(); await page.locator('#tracker-baseUrl-error').waitFor() } },
  { name: 'issue-tracker-open', path: '/issues/101', state: { ...signedIn, tracker: true }, ready: '[data-testid="tracker-open-form"]' },
  { name: 'issue-tracker-opened', path: '/issues/101', state: { ...signedIn, tracker: true, trackerLink: 'open' }, ready: '[data-testid="tracker-opened"]' },
  { name: 'issue-tracker-failed', path: '/issues/101', state: { ...signedIn, tracker: true, trackerLink: 'failed' }, ready: '[data-testid="tracker-failed"]' },
  { name: 'issues-tracker', path: '/projects/p1/issues', state: { ...signedIn, tracker: true }, ready: '[data-testid="bulk-tracker-form"]' },
  { name: 'issue', path: '/issues/101', state: signedIn },
  { name: 'issue-viewer', path: '/issues/101', state: { ...signedIn, role: 'viewer' } },
  { name: 'issue-comment-edit', path: '/issues/101', state: signedIn, act: async (page) => { await page.getByTestId('comment-edit').first().click(); await page.locator('#comment-edit-1').waitFor() } },
  { name: 'issue-comment-delete', path: '/issues/101', state: signedIn, act: async (page) => { await page.getByTestId('comment-delete').first().click(); await page.getByTestId('comment-confirm').waitFor() } },
  { name: 'issue-comment-errors', path: '/issues/101', state: signedIn, act: async (page) => { await page.getByTestId('comment-form').getByRole('button').click(); await page.locator('#issue-comment-error').waitFor() } },
  { name: 'issue-tr', path: '/issues/101', state: signedIn, locale: 'tr' },
  { name: 'issue-de', path: '/issues/101', state: signedIn, locale: 'de' },
  { name: 'notification-settings', path: '/', state: signedIn, act: async (page) => { await page.getByTestId('user-menu').click(); await page.getByTestId('open-notifications').click(); await page.getByTestId('notify-issues').waitFor() } },
  { name: 'notification-settings-digest', path: '/', state: { ...signedIn, digest: true }, act: async (page) => { await page.getByTestId('user-menu').click(); await page.getByTestId('open-notifications').click(); await page.locator('#notify-digest-projects').waitFor() } },
  { name: 'notification-settings-no-mail', path: '/', state: { ...signedIn, noMail: true }, act: async (page) => { await page.getByTestId('user-menu').click(); await page.getByTestId('open-notifications').click(); await page.getByTestId('notify-issues').waitFor() } },
  { name: 'unsubscribe', path: '/unsubscribe#dG9rZW4', state: { setup: false, signedIn: false } },
  { name: 'unsubscribe-done', path: '/unsubscribe#dG9rZW4', state: { setup: false, signedIn: false }, act: async (page) => { await page.getByTestId('unsubscribe-submit').click(); await page.getByTestId('unsubscribe-done').waitFor() } },
  { name: 'unsubscribe-invalid', path: '/unsubscribe#dG9rZW4', state: { ...signedIn, badUnsubscribe: true }, act: async (page) => { await page.getByTestId('unsubscribe-submit').click(); await page.getByTestId('unsubscribe-invalid').waitFor() } },
  { name: 'issue-explained', path: '/issues/101', state: signedIn, act: async (page) => { await page.getByTestId('explain').click(); await page.getByTestId('explanation-text').waitFor() } },
  { name: 'issue-explain-error', path: '/issues/101', state: { ...signedIn, explainFails: true }, act: async (page) => { await page.getByTestId('explain').click(); await page.getByTestId('explain-error').waitFor() } },
  { name: 'issue-fixed', path: '/issues/101', state: signedIn, act: async (page) => { await page.getByTestId('suggest-fix').click(); await page.getByTestId('fix-result').waitFor() } },
  { name: 'issue-fix-unverified', path: '/issues/101', state: { ...signedIn, fixUnverified: true }, act: async (page) => { await page.getByTestId('suggest-fix').click(); await page.getByTestId('fix-result').waitFor() } },
  { name: 'review', path: '/projects/p1/review', state: signedIn },
  { name: 'review-issue', path: '/issues/103', state: signedIn },
  { name: 'alt-text', path: '/scans/a1/alt-text', state: signedIn, ready: '[data-testid="alt-list"]' },
  { name: 'alt-text-tr', path: '/scans/a1/alt-text', state: signedIn, locale: 'tr', ready: '[data-testid="alt-list"]' },
  { name: 'alt-text-de', path: '/scans/a1/alt-text', state: signedIn, locale: 'de', ready: '[data-testid="alt-list"]' },
  {
    name: 'alt-text-ask-sign-in',
    path: '/scans/a1/alt-text',
    state: { ...signedIn, altTextSignIn: true },
    act: async (page) => {
      await page.getByTestId('alt-suggest-all').click()
      await page.getByRole('dialog').waitFor()
      await page.getByTestId('alt-ask-confirm').click()
      await page.getByTestId('alt-ask-error').waitFor()
    },
  },
  { name: 'sign-language', path: '/projects/p1/sign-language', state: signedIn, ready: '[data-testid="sign-videos"]' },
  { name: 'sign-language-tr', path: '/projects/p1/sign-language', state: signedIn, locale: 'tr', ready: '[data-testid="sign-videos"]' },
  { name: 'sign-language-de', path: '/projects/p1/sign-language', state: signedIn, locale: 'de', ready: '[data-testid="sign-videos"]' },
  { name: 'sign-language-section', path: '/projects/p1/sign-language', state: signedIn, ready: '[data-testid="sign-videos"]', act: async (page) => { await page.locator('#binding-sv1-kind').selectOption('section'); await page.getByTestId('sign-bind').click(); await page.locator('#binding-sv1-section-error').waitFor() } },
  { name: 'documents', path: '/scans/a1/documents', state: signedIn, ready: '[data-testid="documents-list"]' },
  { name: 'documents-tr', path: '/scans/a1/documents', state: signedIn, locale: 'tr', ready: '[data-testid="documents-list"]' },
  { name: 'documents-de', path: '/scans/a1/documents', state: signedIn, locale: 'de', ready: '[data-testid="documents-list"]' },
  { name: 'documents-fr', path: '/scans/a1/documents', state: signedIn, locale: 'fr', ready: '[data-testid="documents-list"]' },
  { name: 'links', path: '/scans/a1/links', state: signedIn, ready: '[data-testid="links-list"]' },
  { name: 'links-tr', path: '/scans/a1/links', state: signedIn, locale: 'tr', ready: '[data-testid="links-list"]' },
  { name: 'links-de', path: '/scans/a1/links', state: signedIn, locale: 'de', ready: '[data-testid="links-list"]' },
  { name: 'links-fr', path: '/scans/a1/links', state: signedIn, locale: 'fr', ready: '[data-testid="links-list"]' },
  { name: 'links-es', path: '/scans/a1/links', state: signedIn, locale: 'es', ready: '[data-testid="links-list"]' },
  {
    name: 'links-all',
    path: '/scans/a1/links',
    state: signedIn,
    ready: '[data-testid="links-list"]',
    act: async (page) => {
      await page.getByTestId('links-status').selectOption('')
      await page.getByText('https://www.example.com/iletisim').waitFor()
    },
  },
  { name: 'colors', path: '/tools/colors?c=--text:777777&c=--background:ffffff&c=--brand:2563eb&c=--error:d32f2f&c=--success:388e3c&c=--muted:9ca3af', state: signedIn, ready: '[data-testid="colors-matrix"]' },
  { name: 'colors-tr', path: '/tools/colors?c=--text:777777&c=--background:ffffff&c=--brand:2563eb&c=--error:d32f2f&c=--success:388e3c&c=--muted:9ca3af', state: signedIn, locale: 'tr', ready: '[data-testid="colors-matrix"]' },
  { name: 'colors-de', path: '/tools/colors?c=--text:777777&c=--background:ffffff&c=--brand:2563eb&c=--error:d32f2f&c=--success:388e3c&c=--muted:9ca3af', state: signedIn, locale: 'de', ready: '[data-testid="colors-matrix"]' },
  { name: 'colors-fr', path: '/tools/colors?c=--text:777777&c=--background:ffffff&c=--brand:2563eb&c=--error:d32f2f&c=--success:388e3c&c=--muted:9ca3af', state: signedIn, locale: 'fr', ready: '[data-testid="colors-matrix"]' },
  { name: 'colors-es', path: '/tools/colors?c=--text:777777&c=--background:ffffff&c=--brand:2563eb&c=--error:d32f2f&c=--success:388e3c&c=--muted:9ca3af', state: signedIn, locale: 'es', ready: '[data-testid="colors-matrix"]' },
  {
    name: 'colors-import',
    path: '/tools/colors?project=p1',
    state: signedIn,
    ready: '[data-testid="colors-matrix"]',
    act: async (page) => {
      await page.getByTestId('colors-import-message').getByText(/Added/).waitFor()
    },
  },
  { name: 'media', path: '/scans/a1/media', state: signedIn, ready: '[data-testid="media-list"]' },
  { name: 'media-tr', path: '/scans/a1/media', state: signedIn, locale: 'tr', ready: '[data-testid="media-list"]' },
  { name: 'media-de', path: '/scans/a1/media', state: signedIn, locale: 'de', ready: '[data-testid="media-list"]' },
  { name: 'media-fr', path: '/scans/a1/media', state: signedIn, locale: 'fr', ready: '[data-testid="media-list"]' },
  { name: 'keyboard', path: '/scans/a1/pages/1/keyboard', state: signedIn, ready: '[data-testid="keyboard-stops"]' },
  { name: 'keyboard-tr', path: '/scans/a1/pages/1/keyboard', state: signedIn, locale: 'tr', ready: '[data-testid="keyboard-stops"]' },
  { name: 'keyboard-de', path: '/scans/a1/pages/1/keyboard', state: signedIn, locale: 'de', ready: '[data-testid="keyboard-stops"]' },
  { name: 'results', path: '/scans/a1', state: signedIn, act: async (page) => { await page.locator('details summary').first().click(); await page.locator('[data-element-index]').first().waitFor() } },
  { name: 'results-share', path: '/scans/a1', state: signedIn, act: async (page) => { await page.getByTestId('share-report-r1').click(); await page.getByTestId('share-report-dialog').waitFor() } },
  { name: 'results-share-errors', path: '/scans/a1', state: signedIn, act: async (page) => { await page.getByTestId('share-report-r1').click(); await page.getByTestId('share-days').fill('400'); await page.getByTestId('share-password').fill('short'); await page.getByTestId('share-create').click(); await page.locator('[aria-invalid="true"]').first().waitFor() } },
  { name: 'results-share-created', path: '/scans/a1', state: signedIn, act: async (page) => { await page.getByTestId('share-report-r1').click(); await page.getByTestId('share-password').fill('a shared password'); await page.getByTestId('share-create').click(); await page.getByTestId('share-link').waitFor() } },
  { name: 'results-failed', path: '/scans/a2', state: signedIn },
  { name: 'results-running', path: '/scans/a3', state: signedIn },
  { name: 'results-cancelled', path: '/scans/a5', state: signedIn },
  { name: 'results-summary-unverified', path: '/scans/a1', state: signedIn, act: async (page) => { await page.getByTestId('ai-summary-create').click(); await page.getByTestId('ai-summary-error').waitFor() } },
  { name: 'results-delete-report', path: '/scans/a1', state: signedIn, act: async (page) => { await page.getByTestId('delete-report-r1').click(); await page.getByTestId('delete-report-dialog').waitFor() } },
  { name: 'results-one-page', path: '/scans/a1', state: signedIn, act: async (page) => { await page.getByTestId('show-page-issues').nth(1).click(); await page.getByTestId('page-filter').waitFor() } },
  { name: 'results-long', path: '/scans/a6', state: signedIn, act: async (page) => { await page.getByTestId('pager-next').click(); await page.getByText('Page 2 of 3').waitFor(); await page.locator('details summary').first().click(); await page.getByTestId('more-elements').waitFor() } },
  { name: 'ai', path: '/settings/ai', state: signedIn },
  { name: 'ai-none', path: '/settings/ai', state: { ...signedIn, noAi: true } },
  { name: 'ai-test', path: '/settings/ai', state: signedIn, act: (page) => page.getByRole('button', { name: /^Test connection to Local/ }).click() },
  { name: 'ai-delete', path: '/settings/ai', state: signedIn, act: (page) => page.getByRole('button', { name: 'Delete Cloud' }).click() },
  { name: 'ai-task-errors', path: '/settings/ai', state: signedIn, act: async (page) => { await page.locator('#ai-task-fix-providerId').selectOption('e2'); await page.getByRole('button', { name: 'Save models' }).click() } },
  { name: 'ai-provider-new', path: '/settings/ai/providers/new', state: signedIn },
  { name: 'ai-provider-new-errors', path: '/settings/ai/providers/new', state: signedIn, act: (page) => page.getByRole('button', { name: 'Add provider' }).click() },
  { name: 'ai-provider-edit', path: '/settings/ai/providers/e1/edit', state: signedIn },
  { name: 'users', path: '/settings/users', state: signedIn },
  { name: 'users-admin', path: '/settings/users', state: { ...signedIn, role: 'admin' } },
  { name: 'users-invited', path: '/settings/users', state: signedIn, act: async (page) => { await page.locator('#invite-email').fill('new-colleague@example.org'); await page.getByTestId('invite-submit').click(); await page.getByTestId('invitation-link').waitFor() } },
  { name: 'users-invite-errors', path: '/settings/users', state: signedIn, act: (page) => page.getByTestId('invite-submit').click() },
  { name: 'forbidden', path: '/settings/users', state: { ...signedIn, role: 'viewer' } },
  { name: 'audit-log', path: '/settings/audit-log', state: signedIn },
  { name: 'audit-log-empty', path: '/settings/audit-log', state: { ...signedIn, role: 'admin', emptyAuditLog: true } },
  {
    name: 'audit-log-changes',
    path: '/settings/audit-log',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('audit-log-changes').first().locator('summary').click()
    },
  },
  {
    name: 'audit-log-settings-error',
    path: '/settings/audit-log',
    state: signedIn,
    act: async (page) => {
      await page.locator('#audit-log-keep-days').fill('5')
      await page.getByTestId('audit-log-save').click()
    },
  },
  { name: 'project-viewer', path: '/projects/p1', state: { ...signedIn, role: 'viewer' } },
  { name: 'sso', path: '/settings/sso', state: signedIn },
  { name: 'sso-none-errors', path: '/settings/sso', state: { ...signedIn, noSso: true }, act: (page) => page.getByTestId('sso-save').click() },
  {
    name: 'sso-link-first',
    path: '/settings/sso',
    state: signedIn,
    act: async (page) => {
      await page.locator('#sso-localSignInDisabled').check()
      await page.getByTestId('sso-save').click()
      await page.locator('#sso-localSignInDisabled-error').waitFor()
      await page.getByTestId('sso-test').click()
      await page.getByTestId('sso-test-result').locator('[data-slot="alert"]').waitFor()
    },
  },
  {
    name: 'saml-link-first',
    path: '/settings/sso',
    state: signedIn,
    act: async (page) => {
      await page.locator('#saml-localSignInDisabled').check()
      await page.getByTestId('saml-save').click()
      await page.locator('#saml-localSignInDisabled-error').waitFor()
      await page.getByTestId('saml-refresh').click()
      await page.getByTestId('saml-refresh-result').locator('[data-slot="alert"]').waitFor()
    },
  },
  {
    name: 'saml-none-file-errors',
    path: '/settings/sso',
    state: { ...signedIn, noSaml: true },
    act: async (page) => {
      await page.locator('#saml-source-1').check()
      await page.locator('#saml-metadataXml').fill('<EntityDescriptor/>')
      await page.getByTestId('saml-save').click()
      await page.locator('#saml-metadataXml-error').waitFor()
    },
  },
  {
    name: 'ldap-tests',
    path: '/settings/sso',
    state: signedIn,
    act: async (page) => {
      await page.locator('#ldap-localSignInDisabled').check()
      await page.getByTestId('ldap-save').click()
      await page.locator('#ldap-localSignInDisabled-error').waitFor()
      await page.getByTestId('ldap-test-connection').click()
      await page.getByTestId('ldap-connection-result').locator('[data-slot="alert"]').waitFor()
      await page.locator('#ldap-test-userName').fill('ada')
      await page.getByTestId('ldap-test-user').click()
      await page.getByTestId('ldap-user-result').locator('dl').waitFor()
    },
  },
  {
    name: 'ldap-none-errors',
    path: '/settings/sso',
    state: { ...signedIn, noLdap: true },
    act: async (page) => {
      await page.locator('#ldap-security-2').check()
      await page.locator('#ldap-verifyCertificate').waitFor({ state: 'detached' })
      await page.getByTestId('ldap-save').click()
      await page.locator('#ldap-host-error').waitFor()
    },
  },
  { name: 'mail', path: '/settings/mail', state: signedIn },
  { name: 'mail-none', path: '/settings/mail', state: { ...signedIn, noMail: true } },
  { name: 'mail-errors', path: '/settings/mail', state: { ...signedIn, noMail: true }, act: (page) => page.getByTestId('mail-save').click() },
  { name: 'mail-digest-errors', path: '/settings/mail', state: signedIn, act: async (page) => { await page.getByTestId('digest-save').click(); await page.locator('#digest-time-zone-error').or(page.locator('[id^="digest-time-zone"][aria-invalid="true"]')).first().waitFor() } },
  { name: 'mail-test-failed', path: '/settings/mail', state: signedIn, act: async (page) => { await page.locator('#mail-test-to').fill('me@example.org'); await page.getByTestId('mail-test-send').click(); await page.getByTestId('mail-test-result').getByRole('alert').or(page.getByTestId('mail-test-result').locator('[data-slot="alert"]')).first().waitFor() } },
  { name: 'api-access', path: '/settings/api', state: signedIn },
  { name: 'api-access-none', path: '/settings/api', state: { ...signedIn, noTokens: true } },
  { name: 'api-token-created', path: '/settings/api', state: signedIn, act: async (page) => { await page.locator('#token-name').fill('Nightly build'); await page.getByTestId('create-token').click(); await page.getByTestId('created-token').waitFor() } },
  { name: 'api-token-errors', path: '/settings/api', state: signedIn, act: (page) => page.getByTestId('create-token').click() },
  { name: 'api-token-revoke', path: '/settings/api', state: signedIn, act: (page) => page.getByTestId('revoke-token').first().click() },
  { name: 'appearance', path: '/settings/appearance', state: signedIn },
  { name: 'appearance-report-logo', path: '/settings/appearance', state: { ...signedIn, reportLogo: true } },
  {
    name: 'appearance-report-logo-errors',
    path: '/settings/appearance',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('report-logo-save').click()
      await page.locator('#report-logo-alt-error').waitFor()
    },
  },
  { name: 'project-edit-report-logo', path: '/projects/p1/edit', state: { ...signedIn, reportLogo: true } },
  { name: 'storage', path: '/settings/storage', state: signedIn },
  {
    name: 'storage-errors',
    path: '/settings/storage',
    state: signedIn,
    act: async (page) => {
      await page.locator('#retention-keep-scans').fill('0')
      await page.getByTestId('retention-save').click()
      await page.locator('#retention-keep-scans-error').waitFor()
    },
  },
  {
    name: 'storage-project-rule',
    path: '/settings/storage',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('edit-retention').locator('visible=true').first().click()
      await page.locator('#project-retention-keep-days').waitFor()
    },
  },
  {
    name: 'storage-delete',
    path: '/settings/storage',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('delete-project-scans').locator('visible=true').first().click()
      await page.getByRole('alertdialog').waitFor()
    },
  },
  {
    name: 'appearance-custom-errors',
    path: '/settings/appearance',
    state: signedIn,
    act: async (page) => {
      await page.locator('#palette-custom').check()
      await page.locator('#appearance-custom').fill('#ffcc00')
      await page.getByTestId('save-appearance').click()
      await page.getByTestId('use-suggestion').waitFor()
    },
  },
  { name: 'not-found', path: '/nowhere', state: signedIn },
  { name: 'user-menu', path: '/', state: signedIn, act: (page) => page.getByTestId('user-menu').click() },
  { name: 'language-menu', path: '/', state: signedIn, act: (page) => page.getByTestId('language-menu').click() },
  {
    name: 'password-dialog',
    path: '/',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('user-menu').click()
      await page.getByRole('menuitem', { name: 'Change password' }).click()
      await page.getByRole('dialog').waitFor()
    },
  },
  { name: 'menu-collapsed', path: '/', state: signedIn, wideOnly: true, act: (page) => page.locator('[data-sidebar="trigger"]').click() },
  {
    name: 'password-dialog-errors',
    path: '/',
    state: signedIn,
    act: async (page) => {
      await page.getByTestId('user-menu').click()
      await page.getByRole('menuitem', { name: 'Change password' }).click()
      await page.getByRole('dialog').getByRole('button', { name: 'Change password' }).click()
    },
  },
  { name: 'menu-drawer', path: '/', state: signedIn, narrowOnly: true, act: (page) => page.locator('[data-sidebar="trigger"]').click() },
  { name: 'rule-help-missing', path: '/rules/no-such-rule/help', state: signedIn, ready: '[role="alert"]' },
  { name: 'guide-missing', path: '/guides/no-such-guide', state: signedIn, ready: '[role="alert"]' },
  ...['en', 'tr', 'de', 'fr', 'es'].map((language) => ({ name: `guides-${language}`, path: '/guides', state: signedIn, locale: language, ready: '[data-testid="guide-list"]' })),
  // scan results with the rule names and descriptions in the other interface languages
  { name: 'results-tr', path: '/scans/a1', state: signedIn, locale: 'tr' },
  { name: 'flow-journey-tr', path: '/projects/p1/flows/fl2', state: signedIn, locale: 'tr' },
  { name: 'flow-journey-de', path: '/projects/p1/flows/fl2', state: signedIn, locale: 'de' },
  { name: 'results-de', path: '/scans/a1', state: signedIn, locale: 'de' },
  // every ready palette, and an organisation's own colour, on the pages that use the theme colour most
  ...[...paletteIds.map((palette) => ({ palette, customColor: null })), { palette: 'custom', customColor: '#7a1fa2' }].flatMap((appearance) =>
    [
      { page: 'projects', path: '/' },
      { page: 'project', path: '/projects/p1' },
      { page: 'issues', path: '/projects/p1/issues' },
      { page: 'issue', path: '/issues/101' },
      { page: 'appearance', path: '/settings/appearance' },
      { page: 'user-menu', path: '/', open: (page) => page.getByTestId('user-menu').click() },
    ].map(({ page: name, path, open }) => ({
      name: `palette-${appearance.palette}-${name}`,
      path,
      state: { ...signedIn, appearance },
      wideOnly: true,
      act: async (page) => {
        await page.locator(appearance.palette === 'indigo' ? 'head' : 'style#eqlio-theme-colour').waitFor({ state: 'attached' })
        if (open) await open(page)
      },
    })),
  ),
  // every guide in every language, as shipped
  ...readdirSync(join(root, 'src/help/guides'))
    .flatMap((language) =>
      readdirSync(join(root, 'src/help/guides', language))
        .filter((file) => file.endsWith('.md'))
        .map((file) => ({ language, guide: file.slice(0, -3) })),
    )
    .map(({ language, guide }) => ({
      name: `guide-${language}-${guide}`,
      path: `/guides/${guide}`,
      state: signedIn,
      locale: language,
      ready: `[data-testid="guide"][lang="${language}"] .guide-related`,
    })),
  // every rule help page in every language, as shipped
  ...readdirSync(join(root, 'src/help/rules'))
    .flatMap((language) =>
      readdirSync(join(root, 'src/help/rules', language))
        .filter((file) => file.endsWith('.md'))
        .map((file) => ({ language, rule: file.slice(0, -3) })),
    )
    .map(({ language, rule }) => ({
      name: `rule-help-${language}-${rule}`,
      path: `/rules/${rule}/help`,
      state: signedIn,
      locale: language,
      ready: `[data-testid="rule-help"][lang="${language}"]`,
    })),
]

const viewports = [
  { name: 'desktop', width: 1280, height: 800, scale: 1 },
  { name: '320px', width: 320, height: 640, scale: 1, narrow: true },
  // 1280 CSS pixels at 200 % zoom leave 640 CSS pixels of layout width.
  { name: 'zoom200', width: 640, height: 400, scale: 2, narrow: true },
]

const themes = ['light', 'dark']

// --- run ------------------------------------------------------------------------------------

// ONLY=<regular expression> checks only the pages whose name matches. SHARD=<k>/<n> checks every n-th page
// state starting with the k-th, so CI can run the whole set in n parts at once.
const [shard, shards] = (process.env.SHARD ?? '1/1').split('/').map(Number)
if (!(shards >= 1 && shard >= 1 && shard <= shards)) {
  console.error(`SHARD must be <k>/<n> with 1 <= k <= n, not ${process.env.SHARD}`)
  process.exit(2)
}
const runs = themes.flatMap((theme) =>
  viewports.flatMap((viewport) =>
    pages
      .filter((spec) => !process.env.ONLY || new RegExp(process.env.ONLY).test(spec.name))
      // the steps of a page with actions find controls by their English names
      .filter((spec) => !process.env.LOCALE || spec.locale || !spec.act)
      .filter((spec) => !(spec.narrowOnly && !viewport.narrow) && !(spec.wideOnly && viewport.narrow))
      .map((spec) => ({ theme, viewport, spec })),
  ),
).filter((_, index) => index % shards === shard - 1)

const browser = await chromium.launch()
const problems = []
let checked = 0
let focused = 0

for (const { theme, viewport, spec } of runs) {
  {
    {

      const context = await browser.newContext({
        viewport: { width: viewport.width, height: viewport.height },
        deviceScaleFactor: viewport.scale,
        colorScheme: theme,
        locale: 'en-GB',
        reducedMotion: 'reduce',
      })
      await context.addInitScript(([choice, language]) => {
        localStorage.setItem('eqlio.theme', choice)
        localStorage.setItem('eqlio.locale', language)
      }, [theme, spec.locale ?? process.env.LOCALE ?? 'en'])
      await context.route('**/api/**', (route) => fakeApi(route, spec.state))
      await context.route('**/openapi/**', (route) => fakeApi(route, spec.state))

      const page = await context.newPage()
      const label = `${theme} ${viewport.name} ${spec.name}`
      // The interface works without internet access: nothing may be requested from another origin.
      await context.route((url) => url.origin !== origin, (route) => {
        problems.push(`${label}: requested ${route.request().url()}`)
        return route.abort()
      })
      await page.goto(origin + spec.path)
      await page.locator('[data-page-heading]').waitFor()
      if (spec.ready) await page.locator(spec.ready).first().waitFor()
      if (spec.act) await spec.act(page)
      await page.waitForTimeout(300)

      // axe-core, WCAG 2.0–2.2 A and AA plus best practices
      await page.addScriptTag({ content: axeSource })
      const violations = await page.evaluate(async () => {
        const result = await window.axe.run(document, {
          runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice'] },
          resultTypes: ['violations'],
        })
        return result.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)
      })
      for (const violation of violations) problems.push(`${label}: axe ${violation}`)

      // no horizontal scrolling
      const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
      if (overflow > 0) problems.push(`${label}: scrolls sideways by ${overflow}px`)
      // nor inside a table: at narrow widths a table reflows instead of scrolling within its box, unless it is
      // marked as one whose meaning needs its rows and columns (the reflow exception for data tables)
      if (viewport.narrow) {
        const tables = await page.evaluate(() =>
          [...document.querySelectorAll('[data-slot="table-container"]:not([data-two-dimensional])')]
            .map((box) => ({ name: box.getAttribute('aria-label') ?? '', overflow: box.scrollWidth - box.clientWidth }))
            .filter((box) => box.overflow > 0),
        )
        for (const table of tables) problems.push(`${label}: table "${table.name}" scrolls sideways by ${table.overflow}px`)
      }

      if (shots) await page.screenshot({ path: join(shots, `${theme}-${viewport.name}-${spec.name}.png`), fullPage: true })

      // every element reached with Tab shows a focus indicator: an outline or ring it does not have at rest
      if (!spec.act) {
        await page.evaluate(() => {
          const look = (element) => {
            const style = getComputedStyle(element)
            const outline = style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) > 0 && !/rgba\(0, 0, 0, 0\)|transparent/.test(style.outlineColor)
            return { outline: outline ? `${style.outlineWidth} ${style.outlineColor}` : '', shadow: style.boxShadow }
          }
          window.__look = look
          window.__rest = new Map([...document.querySelectorAll('*')].map((element) => [element, look(element)]))
        })
        const seen = new Set()
        for (let step = 0; step < 40; step++) {
          await page.keyboard.press('Tab')
          const focus = await page.evaluate(() => {
            const element = document.activeElement
            if (!element || element === document.body) return null
            const now = window.__look(element)
            const rest = window.__rest.get(element) ?? { outline: '', shadow: 'none' }
            const name = `${element.tagName.toLowerCase()}${element.id ? `#${element.id}` : ''} "${(element.getAttribute('aria-label') ?? element.textContent ?? '').trim().slice(0, 40)}"`
            return { name, visible: (now.outline !== '' && now.outline !== rest.outline) || now.shadow !== rest.shadow }
          })
          if (!focus || seen.has(focus.name)) break
          seen.add(focus.name)
          focused++
          if (!focus.visible) problems.push(`${label}: no visible focus on ${focus.name}`)
        }
      }

      checked++
      if (checked % 50 === 0) console.log(`${checked} of ${runs.length} page states checked`)
      await context.close()
    }
  }
}

await browser.close()
server.close()

console.log(`Checked ${checked} page states and ${focused} focus stops.`)
if (problems.length) {
  console.log(problems.join('\n'))
  process.exit(1)
}
console.log('No problems found.')
