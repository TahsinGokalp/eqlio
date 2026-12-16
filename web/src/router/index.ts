import { createRouter, createWebHistory, type Router, type RouterHistory } from 'vue-router'
import AppLayout from '@/layouts/AppLayout.vue'
import AiProviderFormPage from '@/pages/AiProviderFormPage.vue'
import AiSettingsPage from '@/pages/AiSettingsPage.vue'
import ApiAccessPage from '@/pages/ApiAccessPage.vue'
import AppearancePage from '@/pages/AppearancePage.vue'
import AuditChecklistPage from '@/pages/AuditChecklistPage.vue'
import AuditCriterionPage from '@/pages/AuditCriterionPage.vue'
import AuditGuidedPage from '@/pages/AuditGuidedPage.vue'
import AuditGuidedTestPage from '@/pages/AuditGuidedTestPage.vue'
import AuditResultsPage from '@/pages/AuditResultsPage.vue'
import AuditReviewCriterionPage from '@/pages/AuditReviewCriterionPage.vue'
import AuditReviewPage from '@/pages/AuditReviewPage.vue'
import AuditReviewTeamPage from '@/pages/AuditReviewTeamPage.vue'
import AuditConformanceReportPage from '@/pages/AuditConformanceReportPage.vue'
import AuditConformanceReportsPage from '@/pages/AuditConformanceReportsPage.vue'
import AuditStatementPage from '@/pages/AuditStatementPage.vue'
import AuditStatementsPage from '@/pages/AuditStatementsPage.vue'
import AuditUserTestPage from '@/pages/AuditUserTestPage.vue'
import AuditUserTestsPage from '@/pages/AuditUserTestsPage.vue'
import AuditWorkspacePage from '@/pages/AuditWorkspacePage.vue'
import AuditPage from '@/pages/AuditPage.vue'
import AuditsPage from '@/pages/AuditsPage.vue'
import AuditLogPage from '@/pages/AuditLogPage.vue'
import ColorToolPage from '@/pages/ColorToolPage.vue'
import PublicLayout from '@/layouts/PublicLayout.vue'
import LoginPage from '@/pages/LoginPage.vue'
import MailSettingsPage from '@/pages/MailSettingsPage.vue'
import NotFoundPage from '@/pages/NotFoundPage.vue'
import ForbiddenPage from '@/pages/ForbiddenPage.vue'
import InvitePage from '@/pages/InvitePage.vue'
import IssuePage from '@/pages/IssuePage.vue'
import IssuesPage from '@/pages/IssuesPage.vue'
import ScanDetailPage from '@/pages/ScanDetailPage.vue'
import ScanAltTextPage from '@/pages/ScanAltTextPage.vue'
import ScanAiReviewPage from '@/pages/ScanAiReviewPage.vue'
import ScanDocumentsPage from '@/pages/ScanDocumentsPage.vue'
import ScanLinksPage from '@/pages/ScanLinksPage.vue'
import ProjectSignLanguagePage from '@/pages/ProjectSignLanguagePage.vue'
import ProjectAudioVersionsPage from '@/pages/ProjectAudioVersionsPage.vue'
import AudioVersionPage from '@/pages/AudioVersionPage.vue'
import ProjectContentPagesPage from '@/pages/ProjectContentPagesPage.vue'
import ContentPagePage from '@/pages/ContentPagePage.vue'
import ScanMediaPage from '@/pages/ScanMediaPage.vue'
import ScanKeyboardPage from '@/pages/ScanKeyboardPage.vue'
import FlowEditorPage from '@/pages/FlowEditorPage.vue'
import ProjectFormPage from '@/pages/ProjectFormPage.vue'
import ProjectPage from '@/pages/ProjectPage.vue'
import ProjectsPage from '@/pages/ProjectsPage.vue'
import ScansPage from '@/pages/ScansPage.vue'
import SetupPage from '@/pages/SetupPage.vue'
import SingleSignOnSettingsPage from '@/pages/SingleSignOnSettingsPage.vue'
import StoragePage from '@/pages/StoragePage.vue'
import UnsubscribePage from '@/pages/UnsubscribePage.vue'
import TeamsPage from '@/pages/TeamsPage.vue'
import UsersPage from '@/pages/UsersPage.vue'
import type { UserRole } from '@/api'
import { projectRoleFor } from '@/lib/projectRole'
import { hasRole, loadSession, session, setProjectRole } from '@/session'

declare module 'vue-router' {
  interface RouteMeta {
    /** Translation key of the page name, used in the document title. */
    title: string
    /** Reachable without signing in. */
    public?: boolean
    /** Reachable whether signed in or not, and before first-run setup. */
    anyone?: boolean
    /** Menu entry to mark as current. */
    section?: string
    /**
     * The lowest role the page is for; others see a page saying so. Only the interface: the server checks every
     * request on its own.
     */
    role?: UserRole
  }
}

export function buildRouter(history: RouterHistory = createWebHistory()): Router {
  const router = createRouter({
    history,
    routes: [
      {
        path: '/login',
        component: PublicLayout,
        children: [{ path: '', name: 'login', component: LoginPage, meta: { title: 'auth.login.title', public: true } }],
      },
      {
        path: '/setup',
        component: PublicLayout,
        children: [{ path: '', name: 'setup', component: SetupPage, meta: { title: 'auth.setup.title', public: true } }],
      },
      {
        path: '/unsubscribe',
        component: PublicLayout,
        children: [{ path: '', name: 'unsubscribe', component: UnsubscribePage, meta: { title: 'shell.unsubscribe.title', anyone: true } }],
      },
      {
        path: '/invite',
        component: PublicLayout,
        children: [{ path: '', name: 'invite', component: InvitePage, meta: { title: 'users.accept.title', public: true } }],
      },
      {
        path: '/',
        component: AppLayout,
        children: [
          { path: '', name: 'projects', component: ProjectsPage, meta: { title: 'projects.title', section: 'projects' } },
          {
            path: 'projects/new',
            name: 'project-new',
            component: ProjectFormPage,
            meta: { role: 'admin', title: 'projects.form.createTitle', section: 'projects' },
          },
          {
            path: 'projects/:id',
            name: 'project',
            component: ProjectPage,
            meta: { title: 'projects.detail.title', section: 'projects' },
          },
          {
            path: 'projects/:id/edit',
            name: 'project-edit',
            component: ProjectFormPage,
            meta: { role: 'admin', title: 'projects.form.editTitle', section: 'projects' },
          },
          {
            path: 'projects/:id/flows/new',
            name: 'flow-new',
            component: FlowEditorPage,
            meta: { role: 'admin', title: 'flows.editor.createTitle', section: 'projects' },
          },
          {
            path: 'projects/:id/flows/:flowId',
            name: 'flow',
            component: FlowEditorPage,
            meta: { title: 'flows.editor.editTitle', section: 'projects' },
          },
          {
            path: 'projects/:id/issues',
            name: 'project-issues',
            component: IssuesPage,
            meta: { title: 'issues.title', section: 'projects' },
          },
          {
            path: 'scans/:id/issues',
            name: 'scan-issues',
            component: IssuesPage,
            meta: { title: 'issues.title', section: 'scans' },
          },
          {
            path: 'projects/:id/audio-versions',
            name: 'project-audio-versions',
            component: ProjectAudioVersionsPage,
            meta: { title: 'audioVersions.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audio-versions/:versionId',
            name: 'project-audio-version',
            component: AudioVersionPage,
            meta: { title: 'audioVersions.title', section: 'projects' },
          },
          {
            path: 'projects/:id/content-pages',
            name: 'project-content-pages',
            component: ProjectContentPagesPage,
            meta: { title: 'contentPages.title', section: 'projects' },
          },
          {
            path: 'projects/:id/content-pages/:pageId',
            name: 'project-content-page',
            component: ContentPagePage,
            meta: { title: 'contentPages.title', section: 'projects' },
          },
          {
            path: 'projects/:id/sign-language',
            name: 'project-sign-language',
            component: ProjectSignLanguagePage,
            meta: { title: 'signLanguage.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits',
            name: 'project-audits',
            component: AuditsPage,
            meta: { title: 'audits.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId',
            name: 'audit',
            component: AuditPage,
            meta: { title: 'audits.detailTitle', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/checklist',
            name: 'audit-checklist',
            component: AuditChecklistPage,
            meta: { title: 'checklist.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/workspace',
            name: 'audit-workspace',
            component: AuditWorkspacePage,
            meta: { title: 'workspace.titleLoading', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/guided',
            name: 'audit-guided',
            component: AuditGuidedPage,
            meta: { title: 'guided.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/guided/:test',
            name: 'audit-guided-test',
            component: AuditGuidedTestPage,
            meta: { title: 'guided.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/results',
            name: 'audit-results',
            component: AuditResultsPage,
            meta: { title: 'auditResults.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/review',
            name: 'audit-review',
            component: AuditReviewPage,
            meta: { title: 'review.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/review/criteria/:criterion(\\d+)',
            name: 'audit-review-criterion',
            component: AuditReviewCriterionPage,
            meta: { title: 'review.criterion.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/review/team',
            name: 'audit-review-team',
            component: AuditReviewTeamPage,
            meta: { title: 'review.team.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/user-tests',
            name: 'audit-user-tests',
            component: AuditUserTestsPage,
            meta: { title: 'userTests.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/user-tests/:sessionId(new|\\d+)',
            name: 'audit-user-test',
            component: AuditUserTestPage,
            meta: { title: 'userTests.session.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/statements',
            name: 'audit-statements',
            component: AuditStatementsPage,
            meta: { title: 'statements.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/statements/:statementId',
            name: 'audit-statement',
            component: AuditStatementPage,
            meta: { title: 'statements.editor.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/conformance-reports',
            name: 'audit-conformance-reports',
            component: AuditConformanceReportsPage,
            meta: { title: 'conformance.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/conformance-reports/:reportId',
            name: 'audit-conformance-report',
            component: AuditConformanceReportPage,
            meta: { title: 'conformance.editor.title', section: 'projects' },
          },
          {
            path: 'projects/:id/audits/:auditId/criteria/:criterion',
            name: 'audit-criterion',
            component: AuditCriterionPage,
            meta: { title: 'checklist.criterion.title', section: 'projects' },
          },
          {
            path: 'projects/:id/review',
            name: 'project-review',
            component: IssuesPage,
            meta: { title: 'issues.review.title', section: 'projects' },
          },
          {
            path: 'scans/:id/review',
            name: 'scan-review',
            component: IssuesPage,
            meta: { title: 'issues.review.title', section: 'scans' },
          },
          {
            path: 'issues/:issueId(\\d+)',
            name: 'issue',
            component: IssuePage,
            meta: { title: 'issues.detailTitle', section: 'projects' },
          },
          { path: 'scans', name: 'scans', component: ScansPage, meta: { title: 'scans.title', section: 'scans' } },
          {
            path: 'scans/:id',
            name: 'scan',
            component: ScanDetailPage,
            meta: { title: 'results.title', section: 'scans' },
          },
          {
            path: 'scans/:id/alt-text',
            name: 'scan-alt-text',
            component: ScanAltTextPage,
            meta: { title: 'altText.title', section: 'scans' },
          },
          {
            path: 'scans/:id/ai-review',
            name: 'scan-ai-review',
            component: ScanAiReviewPage,
            meta: { title: 'aiReview.title', section: 'scans' },
          },
          {
            path: 'scans/:id/documents',
            name: 'scan-documents',
            component: ScanDocumentsPage,
            meta: { title: 'documents.title', section: 'scans' },
          },
          {
            path: 'scans/:id/links',
            name: 'scan-links',
            component: ScanLinksPage,
            meta: { title: 'links.title', section: 'scans' },
          },
          {
            path: 'scans/:id/media',
            name: 'scan-media',
            component: ScanMediaPage,
            meta: { title: 'media.title', section: 'scans' },
          },
          {
            path: 'scans/:id/pages/:pageId(\\d+)/keyboard',
            name: 'scan-keyboard',
            component: ScanKeyboardPage,
            meta: { title: 'keyboard.title', section: 'scans' },
          },
          {
            path: 'tools/colors',
            name: 'color-tool',
            component: ColorToolPage,
            meta: { title: 'colors.title', section: 'colors' },
          },
          {
            path: 'settings/appearance',
            name: 'appearance',
            component: AppearancePage,
            meta: { role: 'admin', title: 'appearance.title', section: 'appearance' },
          },
          {
            path: 'settings/ai',
            name: 'ai-settings',
            component: AiSettingsPage,
            meta: { role: 'admin', title: 'ai.title', section: 'ai' },
          },
          {
            path: 'settings/ai/providers/new',
            name: 'ai-provider-new',
            component: AiProviderFormPage,
            meta: { role: 'admin', title: 'ai.form.createTitle', section: 'ai' },
          },
          {
            path: 'settings/ai/providers/:id/edit',
            name: 'ai-provider-edit',
            component: AiProviderFormPage,
            meta: { role: 'admin', title: 'ai.form.editTitle', section: 'ai' },
          },
          {
            path: 'rules/:ruleId/help',
            name: 'rule-help',
            // Loaded on demand: the Markdown renderer is only needed here.
            component: () => import('@/pages/RuleHelpPage.vue'),
            meta: { title: 'help.title' },
          },
          {
            path: 'guides',
            name: 'guides',
            component: () => import('@/pages/GuidesPage.vue'),
            meta: { title: 'guides.title', section: 'guides' },
          },
          {
            path: 'guides/:guide',
            name: 'guide',
            // Loaded on demand, like the rule help pages.
            component: () => import('@/pages/GuidePage.vue'),
            meta: { title: 'guides.title', section: 'guides' },
          },
          {
            path: 'settings/mail',
            name: 'mail-settings',
            component: MailSettingsPage,
            meta: { role: 'admin', title: 'mail.title', section: 'mail' },
          },
          {
            path: 'settings/api',
            name: 'api-access',
            component: ApiAccessPage,
            meta: { title: 'api.title', section: 'api' },
          },
          {
            path: 'settings/storage',
            name: 'storage',
            component: StoragePage,
            meta: { role: 'admin', title: 'storage.title', section: 'storage' },
          },
          {
            path: 'settings/users',
            name: 'users',
            component: UsersPage,
            meta: { role: 'admin', title: 'users.title', section: 'users' },
          },
          {
            path: 'settings/teams',
            name: 'teams',
            component: TeamsPage,
            meta: { role: 'admin', title: 'teams.title', section: 'teams' },
          },
          {
            path: 'settings/audit-log',
            name: 'audit-log',
            component: AuditLogPage,
            meta: { role: 'admin', title: 'auditLog.title', section: 'audit-log' },
          },
          {
            path: 'settings/sso',
            name: 'sso-settings',
            component: SingleSignOnSettingsPage,
            meta: { role: 'owner', title: 'sso.title', section: 'sso' },
          },
          {
            path: 'forbidden',
            name: 'forbidden',
            component: ForbiddenPage,
            meta: { title: 'users.forbidden.title' },
          },
          {
            path: ':pathMatch(.*)*',
            name: 'not-found',
            component: NotFoundPage,
            meta: { title: 'shell.notFound.title' },
          },
        ],
      },
    ],
  })

  router.beforeEach(async (to) => {
    try {
      await loadSession()
    } catch {
      // The API could not be reached; continue as signed out, and sign-in will report the error.
    }

    if (to.meta.anyone) {
      return true
    }

    if (session.setupRequired) {
      return to.name === 'setup' ? true : { name: 'setup' }
    }

    if (to.name === 'setup') {
      return session.user ? { name: 'projects' } : { name: 'login' }
    }

    if (to.meta.public) {
      return session.user ? { name: 'projects' } : true
    }

    if (!session.user) {
      return to.fullPath === '/' ? { name: 'login' } : { name: 'login', query: { redirect: to.fullPath } }
    }

    // On a page of a team's project, what the user may do there depends on their team role.
    setProjectRole(await projectRoleFor(to))

    if (to.meta.role && !hasRole(to.meta.role)) {
      return { name: 'forbidden' }
    }

    return true
  })

  return router
}
