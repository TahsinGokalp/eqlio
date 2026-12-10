<script setup lang="ts">
import { ArrowLeftIcon, ChevronLeftIcon, ChevronRightIcon, ExternalLinkIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import ElementScreenshot from '@/components/scans/ElementScreenshot.vue'
import { useRoute, useRouter, type RouteLocationRaw } from 'vue-router'
import { api, NotFoundError, UnauthorizedError, type IssueDetail, type IssueState, type WcagCriterion } from '@/api'
import IssueExplanationPanel from '@/components/issues/IssueExplanationPanel.vue'
import IssueFixPanel from '@/components/issues/IssueFixPanel.vue'
import IssueStatusBadge from '@/components/issues/IssueStatusBadge.vue'
import IssueReviewPanel from '@/components/issues/IssueReviewPanel.vue'
import IssueStatusPanel from '@/components/issues/IssueStatusPanel.vue'
import IssueActivityPanel from '@/components/issues/IssueActivityPanel.vue'
import IssueAssigneePanel from '@/components/issues/IssueAssigneePanel.vue'
import IssuePriorityPanel from '@/components/issues/IssuePriorityPanel.vue'
import IssueTrackerPanel from '@/components/issues/IssueTrackerPanel.vue'
import GuideHint from '@/components/help/GuideHint.vue'
import RuleHelpLink from '@/components/help/RuleHelpLink.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { refreshAiStatus, useAiStatus } from '@/composables/useAiStatus'
import { useRuleText } from '@/rules/ruleText'
import { useDocumentTitle } from '@/lib/documentTitle'
import { isBitvCheck } from '@/lib/en301549'
import { findRgaa, frenchLang, isRgaaKey } from '@/lib/rgaa'
import { hasRole } from '@/session'

const { t, d, locale } = useLocaleFormats()
const { ruleHelp, ruleDescription } = useRuleText()
const route = useRoute()
const router = useRouter()
const ai = useAiStatus()
// Read again on each visit, so a model set or removed in the meantime shows or hides the AI sections.
void refreshAiStatus()

const issue = ref<IssueDetail | null>(null)
useDocumentTitle(() => (issue.value ? title(issue.value) : ''))
const error = ref<'notFound' | 'loadFailed' | null>(null)

const id = computed(() => Number(route.params.issueId))
const manual = computed(() => issue.value?.source === 'manual')

/** A manual issue is named by what was entered; a scan issue by its rule's text in the interface language. */
function title(detail: IssueDetail) {
  return detail.source === 'manual' ? (detail.title ?? '') : ruleHelp(detail).text
}
const scanId = computed(() => (typeof route.query.scan === 'string' && route.query.scan ? route.query.scan : undefined))
const page = computed(() => {
  const value = Number(route.query.page)
  return Number.isInteger(value) && value > 1 ? value : undefined
})
/** A result the engine could not decide on, or one a person has since called a problem. */
const reviewable = computed(() => !!issue.value && (issue.value.kind === 'needsReview' || issue.value.state.review === 'problem'))
/** Undecided results belong to the review list, failures to the issue list. */
const inReviewList = computed(() => issue.value?.kind === 'needsReview')

/** A decision can turn the result into a failure or back, so the whole issue is read again. */
function reviewed(state: IssueState) {
  issue.value!.state = state
  activityVersion.value++
  void load()
}

/** Counts the changes made on this page, so the activity list is read again after each. */
const activityVersion = ref(0)

function updated(state: IssueState) {
  issue.value!.state = state
  activityVersion.value++
}

const pageCount = computed(() => (issue.value ? Math.max(1, Math.ceil(issue.value.pages.total / issue.value.pages.pageSize)) : 1))

let request = 0

async function load() {
  const current = ++request
  try {
    const loaded = await api.getIssue(id.value, { scanId: scanId.value, page: page.value }, locale.value)
    if (current === request) {
      issue.value = loaded
      error.value = null
    }
  } catch (failure) {
    if (current !== request) {
      return
    }
    if (failure instanceof NotFoundError || Number.isNaN(id.value)) {
      error.value = 'notFound'
      issue.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([() => route.fullPath, locale], () => {
  if (route.name === 'issue') {
    void load()
  }
}, { immediate: true })

function chooseScan(event: Event) {
  void router.push({ query: { scan: (event.target as HTMLSelectElement).value } })
}

function pageLink(target: number): RouteLocationRaw {
  return { query: { ...route.query, page: target > 1 ? String(target) : undefined } }
}

function dateTime(value: string): string {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

function viewportNames(viewports: string[]): string {
  return viewports.map((viewport) => t(`projects.viewport.${viewport}`)).join(', ')
}

/** Modes are named only when an extra mode is among them; findings of the default mode alone say nothing new. */
function hasExtraMode(modes: string[] | null | undefined): modes is string[] {
  return !!modes && modes.some((mode) => mode !== 'default')
}

function modeNames(modes: string[]): string {
  return modes.map((mode) => t(`projects.mode.${mode}`)).join(', ')
}


const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full max-w-sm rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2'

const fr = computed(() => frenchLang(locale.value))

/**
 * The RGAA criteria of the issue that its criteria do not already name, with their questions (an issue recorded from an
 * RGAA criterion has it among its criteria).
 */
const rgaaCriteria = computed(() =>
  (issue.value?.rgaa ?? [])
    .filter((number) => !issue.value?.criteria.some((c) => c.number === `RGAA-${number}`))
    .map((number) => ({ number, title: findRgaa(number)?.title ?? '' })),
)

/** A criterion of the issue with the EN 301 549 clause that requires it, or the clause checked by hand it was recorded from. */
function criterionText(criterion: WcagCriterion): string {
  if (isBitvCheck(criterion.number)) {
    return t('bitv.issueCheck', { check: criterion.number, name: criterion.name })
  }
  if (!criterion.level) {
    return t('en301549.issueClause', { clause: criterion.en301549 ?? criterion.number, name: criterion.name })
  }
  const text = t('results.criterion', { number: criterion.number, name: criterion.name, level: criterion.level })
  return criterion.en301549 ? t('en301549.issueCriterion', { text, clause: criterion.en301549 }) : text
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      v-if="issue"
      :to="{ name: inReviewList ? 'project-review' : 'project-issues', params: { id: issue.projectId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ inReviewList ? t('issues.review.backToList', { name: issue.projectName }) : t('issues.detail.backToList', { name: issue.projectName }) }}
    </RouterLink>

    <div class="grid gap-2">
      <PageHeading>
        <span class="sr-only">{{ t('issues.detailTitle') }}: </span><span v-if="issue" :lang="manual ? undefined : ruleHelp(issue).lang">{{ title(issue) }}</span><template v-else>{{ t('issues.detailTitle') }}</template>
      </PageHeading>
      <div v-if="issue" class="flex flex-wrap items-center gap-2">
        <Badge :variant="issue.impact === 'critical' || issue.impact === 'serious' ? 'destructive' : 'secondary'">
          {{ t(`results.impact.${issue.impact}`) }}
        </Badge>
        <Badge variant="outline">{{ manual ? (issue.aiReview ? t('issues.source.aiReview') : issue.testSessionId ? t('issues.source.userTest') : t('issues.source.manual')) : t(`issues.kind.${issue.kind}`) }}</Badge>
        <IssueStatusBadge :status="issue.state.status" :reopened="issue.state.reopenedAt !== null" />
        <span class="text-sm" data-testid="issue-assignee">
          {{ t('issues.assign.current') }}: {{ issue.state.assignee?.email ?? t('issues.assign.nobody') }}
        </span>
      </div>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('issues.detail.notFound') : t('issues.detail.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!issue && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="issue && manual">
      <section class="grid gap-3" aria-labelledby="manual-heading" data-testid="manual-issue-detail">
        <h2 id="manual-heading" class="text-lg font-semibold">{{ issue.aiReview ? t('issues.manual.aiReviewHeading') : t('issues.manual.heading') }}</h2>
        <p class="max-w-3xl text-sm">{{ issue.aiReview ? t('issues.manual.aiReviewIntro', { kind: t(`aiReview.kind.${issue.aiReview}`) }) : t('issues.manual.intro') }}</p>
        <dl class="grid gap-x-6 gap-y-3 text-sm sm:grid-cols-[max-content_1fr]">
          <template v-if="issue.criteria.length > 0">
            <dt class="text-muted-foreground">{{ t('results.criteria') }}</dt>
            <dd>
              <template v-for="criterion in issue.criteria" :key="criterion.number">
                <template v-if="isRgaaKey(criterion.number)">
                  {{ t('rgaa.issues.label', { number: criterion.number.slice('RGAA-'.length) }) }}
                  <span :lang="fr" data-testid="issue-rgaa-name">{{ criterion.name }}</span>
                </template>
                <template v-else>{{ criterionText(criterion) }}</template>
              </template>
            </dd>
          </template>
          <template v-if="issue.pageUrl">
            <dt class="text-muted-foreground">{{ t('issues.manual.page') }}</dt>
            <dd>
              <a
                :href="issue.pageUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 w-fit items-center gap-1 break-all underline underline-offset-4"
              >
                {{ issue.pageUrl }}
                <span class="sr-only">{{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
              </a>
            </dd>
          </template>
          <template v-if="issue.selector">
            <dt class="text-muted-foreground">{{ t('issues.manual.selector') }}</dt>
            <dd><code class="text-xs break-all">{{ issue.selector }}</code></dd>
          </template>
          <template v-if="!issue.aiReview || issue.auditId">
            <dt class="text-muted-foreground">{{ t('issues.manual.audit') }}</dt>
            <dd>
              <RouterLink
                v-if="issue.auditId && issue.criteria[0]"
                :to="{ name: 'audit-criterion', params: { id: issue.projectId, auditId: issue.auditId, criterion: issue.criteria[0].number } }"
                class="text-primary underline underline-offset-4"
              >
                {{ issue.auditName }}
              </RouterLink>
              <template v-else>{{ t('issues.manual.auditGone') }}</template>
            </dd>
          </template>
          <template v-if="issue.testSessionId && issue.auditId">
            <dt class="text-muted-foreground">{{ t('issues.manual.userTest') }}</dt>
            <dd>
              <RouterLink
                :to="{ name: 'audit-user-test', params: { id: issue.projectId, auditId: issue.auditId, sessionId: issue.testSessionId } }"
                class="text-primary underline underline-offset-4"
                data-testid="issue-user-test"
              >
                {{ t('issues.manual.userTestLink') }}
              </RouterLink>
            </dd>
          </template>
          <dt class="text-muted-foreground">{{ t('issues.manual.recorded') }}</dt>
          <dd>{{ dateTime(issue.firstSeenAt) }}</dd>
        </dl>
      </section>

      <IssuePriorityPanel v-if="issue.priority" :priority="issue.priority" />

      <IssueStatusPanel v-if="hasRole('member')" :issue-id="issue.id" :project-id="issue.projectId" :state="issue.state" @updated="updated" />

      <IssueAssigneePanel v-if="hasRole('member')" :issue-id="issue.id" :project-id="issue.projectId" :state="issue.state" @updated="updated" />

      <IssueTrackerPanel :key="`tracker-${issue.id}`" :issue-id="issue.id" />

      <IssueActivityPanel :issue-id="issue.id" :version="activityVersion" />
    </template>

    <template v-else-if="issue">
      <section class="grid gap-3" aria-labelledby="rule-heading">
        <h2 id="rule-heading" class="text-lg font-semibold">{{ t('issues.detail.rule') }}</h2>
        <p v-if="ruleDescription(issue)" :lang="ruleDescription(issue)!.lang" data-testid="rule-description">{{ ruleDescription(issue)!.text }}</p>
        <p class="flex flex-wrap items-center gap-3 text-sm">
          <code class="bg-muted rounded px-1.5 py-0.5 text-xs">{{ issue.ruleId }}</code>
          <RuleHelpLink :rule-id="issue.ruleId" :help="ruleHelp(issue).text" :help-url="issue.helpUrl" />
        </p>
        <template v-if="issue.criteria.length > 0">
          <h3 class="font-medium">{{ t('results.criteria') }}</h3>
          <ul class="grid gap-1 text-sm" data-testid="issue-criteria">
            <li v-for="criterion in issue.criteria" :key="criterion.number">
              {{ criterionText(criterion) }}
            </li>
          </ul>
        </template>
        <p v-else-if="issue.bestPractice" class="text-sm">{{ t('results.bestPractice') }}</p>
        <template v-if="rgaaCriteria.length > 0">
          <h3 class="font-medium">{{ t('rgaa.issues.filter') }}</h3>
          <ul class="grid gap-1 text-sm" data-testid="issue-rgaa">
            <li v-for="criterion in rgaaCriteria" :key="criterion.number">
              {{ t('rgaa.issues.label', { number: criterion.number }) }}
              <span v-if="criterion.title" :lang="fr">{{ criterion.title }}</span>
            </li>
          </ul>
        </template>
        <GuideHint :rule-id="issue.ruleId" />
      </section>

      <IssuePriorityPanel v-if="issue.priority" :priority="issue.priority" />

      <IssueExplanationPanel v-if="ai.enabled('explain')" :issue-id="issue.id" :scan-id="issue.scanId!" />

      <IssueFixPanel v-if="ai.enabled('fix')" :issue-id="issue.id" :scan-id="issue.scanId!" />

      <IssueReviewPanel v-if="reviewable && hasRole('member')" :issue-id="issue.id" :state="issue.state" @updated="reviewed" />

      <IssueStatusPanel v-if="hasRole('member')" :issue-id="issue.id" :project-id="issue.projectId" :state="issue.state" @updated="updated" />

      <IssueAssigneePanel v-if="hasRole('member')" :issue-id="issue.id" :project-id="issue.projectId" :state="issue.state" @updated="updated" />

      <IssueTrackerPanel :key="`tracker-${issue.id}`" :issue-id="issue.id" />

      <IssueActivityPanel :issue-id="issue.id" :version="activityVersion" />

      <dl class="grid gap-x-6 gap-y-3 text-sm sm:grid-cols-[max-content_1fr]">
        <dt class="text-muted-foreground">{{ t('issues.table.pages') }}</dt>
        <dd class="tabular-nums" data-testid="issue-pages">{{ issue.pageCount }}</dd>
        <dt class="text-muted-foreground">{{ t('issues.table.occurrences') }}</dt>
        <dd class="tabular-nums">{{ issue.occurrenceCount }}</dd>
        <dt class="text-muted-foreground">{{ t('issues.detail.viewports') }}</dt>
        <dd>{{ viewportNames(issue.viewports) }}</dd>
        <template v-if="hasExtraMode(issue.modes)">
          <dt class="text-muted-foreground">{{ t('issues.detail.modes') }}</dt>
          <dd data-testid="issue-modes">{{ modeNames(issue.modes) }}</dd>
        </template>
        <dt class="text-muted-foreground">{{ t('issues.detail.firstSeen') }}</dt>
        <dd>{{ dateTime(issue.firstSeenAt) }}</dd>
        <dt class="text-muted-foreground">{{ t('issues.detail.lastSeen') }}</dt>
        <dd>{{ dateTime(issue.lastSeenAt) }}</dd>
      </dl>

      <div class="grid gap-2">
        <label for="issue-scan" class="text-sm font-medium">{{ t('issues.detail.scan') }}</label>
        <select
          id="issue-scan"
          :class="selectClass"
          :value="issue.scanId!"
          aria-describedby="issue-scan-hint"
          @change="chooseScan"
        >
          <option v-if="!issue.scans.some((s) => s.id === issue!.scanId!)" :value="issue.scanId!">
            {{ dateTime(issue.scanCreatedAt!) }}
          </option>
          <option v-for="scan in issue.scans" :key="scan.id" :value="scan.id">{{ dateTime(scan.createdAt) }}</option>
        </select>
        <p id="issue-scan-hint" class="text-muted-foreground text-xs">
          {{ t('issues.detail.scanHint') }}
          <RouterLink :to="{ name: 'scan', params: { id: issue.scanId! } }" class="text-primary underline underline-offset-4">
            {{ t('results.title') }}
          </RouterLink>
        </p>
      </div>

      <section class="grid gap-3" aria-labelledby="affected-heading">
        <h2 id="affected-heading" class="text-lg font-semibold">{{ t('issues.detail.pagesHeading', issue.pages.total) }}</h2>
        <ul class="grid gap-4">
          <li
            v-for="affected in issue.pages.items"
            :key="affected.id"
            class="bg-card text-card-foreground grid gap-3 rounded-xl border p-4"
            data-testid="affected-page"
          >
            <h3 class="grid gap-1">
              <span v-if="affected.title" class="font-medium wrap-anywhere">{{ affected.title }}</span>
              <a
                :href="affected.url"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-xs break-all underline underline-offset-4"
              >
                {{ affected.url }}
                <span class="sr-only">{{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
              </a>
            </h3>
            <ul class="grid gap-3 text-sm">
              <li v-for="element in affected.elements" :key="element.id" class="grid gap-1">
                <span class="text-muted-foreground text-xs">
                  {{ t('results.foundAt', { viewports: viewportNames(element.viewports) }) }}
                  <template v-if="hasExtraMode(element.modes)">
                    · {{ t('results.foundIn', { modes: modeNames(element.modes) }) }}
                  </template>
                </span>
                <code class="text-xs break-all">{{ element.selector }}</code>
                <pre
                  v-if="element.html"
                  class="bg-muted overflow-x-auto rounded-md p-2 text-xs whitespace-pre-wrap break-all"
                ><code>{{ element.html }}</code></pre>
                <ElementScreenshot
                  :scan-id="issue.scanId!"
                  :rule-id="issue.ruleId"
                  :rule="ruleHelp(issue).text"
                  :element="element"
                />
              </li>
            </ul>
          </li>
        </ul>

        <nav v-if="pageCount > 1" :aria-label="t('issues.detail.pagesLabel')" class="flex flex-wrap items-center gap-3">
          <Button v-if="issue.pages.page > 1" as-child variant="outline">
            <RouterLink :to="pageLink(issue.pages.page - 1)">
              <ChevronLeftIcon aria-hidden="true" />
              {{ t('issues.pagination.previous') }}
            </RouterLink>
          </Button>
          <span class="text-sm">{{ t('issues.pagination.pageOf', { page: issue.pages.page, pages: pageCount }) }}</span>
          <Button v-if="issue.pages.page < pageCount" as-child variant="outline">
            <RouterLink :to="pageLink(issue.pages.page + 1)">
              {{ t('issues.pagination.next') }}
              <ChevronRightIcon aria-hidden="true" />
            </RouterLink>
          </Button>
        </nav>
      </section>
    </template>
  </div>
</template>
