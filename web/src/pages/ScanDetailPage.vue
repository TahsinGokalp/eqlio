<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon, ListFilterIcon, SquareIcon, Trash2Icon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import { api, NotFoundError, UnauthorizedError, type ScanDetail, type ScanIssue, type ScanPage, type Viewport } from '@/api'
import RuleHelpLink from '@/components/help/RuleHelpLink.vue'
import PageHeading from '@/components/PageHeading.vue'
import DeleteScanDialog from '@/components/scans/DeleteScanDialog.vue'
import PageStatus from '@/components/scans/PageStatus.vue'
import ScanReports from '@/components/scans/ScanReports.vue'
import ScoreSummary from '@/components/score/ScoreSummary.vue'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { usePolling } from '@/composables/usePolling'
import { commonErrorMessage } from '@/lib/errors'
import { useDocumentTitle } from '@/lib/documentTitle'
import { scanProblemText } from '@/lib/scanProblem'
import { useRuleText } from '@/rules/ruleText'

const { t, te, d, locale } = useI18n()
const { ruleHelp, ruleDescription } = useRuleText()
const route = useRoute()
const router = useRouter()

const scan = ref<ScanDetail | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const cancelling = ref(false)
const deleteOpen = ref(false)
/** The page whose issues are shown; empty for all pages. */
const pageFilter = ref('')
/** The screen size whose issues are shown; empty for all sizes. */
const viewportFilter = ref<Viewport | ''>('')

const id = computed(() => String(route.params.id))
const summary = computed(() => scan.value?.summary)
useDocumentTitle(() => summary.value?.pageTitle || summary.value?.url)
const active = computed(() => summary.value?.status === 'pending' || summary.value?.status === 'running')
const stopping = computed(() => active.value && summary.value?.cancelRequested)
const hasResults = computed(() => (scan.value?.pages ?? []).some((page) => page.status === 'completed'))

const pagesById = computed(() => new Map((scan.value?.pages ?? []).map((page) => [page.id, page])))
const checkedPages = computed(() => (scan.value?.pages ?? []).filter((page) => page.status === 'completed'))

const impactOrder: ScanIssue['impact'][] = ['critical', 'serious', 'moderate', 'minor']

/** The scan checks more than one screen size, so issues name the sizes they were found at. */
const manyViewports = computed(() => (scan.value?.viewports.length ?? 0) > 1)

/** Elements that failed a rule on the chosen page; results the engine could not decide on are counted separately. */
const pageIssues = computed(() => {
  const issues = (scan.value?.issues ?? []).filter((issue) => issue.kind === 'violation')
  return pageFilter.value ? issues.filter((issue) => String(issue.pageId) === pageFilter.value) : issues
})

const shownIssues = computed(() => {
  const viewport = viewportFilter.value
  return viewport ? pageIssues.value.filter((issue) => issue.viewports.includes(viewport)) : pageIssues.value
})

/** Failures per page at the chosen screen size, so the page filter and the page table count what the list shows. */
const viewportIssuesByPage = computed(() => {
  const viewport = viewportFilter.value
  if (!viewport) {
    return null
  }
  const counts = new Map<number, number>()
  for (const issue of scan.value?.issues ?? []) {
    if (issue.kind === 'violation' && issue.pageId !== null && issue.viewports.includes(viewport)) {
      counts.set(issue.pageId, (counts.get(issue.pageId) ?? 0) + 1)
    }
  }
  return counts
})

function pageIssueCount(page: ScanPage): number {
  return viewportIssuesByPage.value ? (viewportIssuesByPage.value.get(page.id) ?? 0) : page.issueCount
}

const viewportOptions = computed(() =>
  (scan.value?.viewports ?? []).map((viewport) => ({
    value: viewport,
    count: pageIssues.value.filter((issue) => issue.viewports.includes(viewport)).length,
  })),
)

function viewportNames(viewports: Viewport[]): string {
  return viewports.map((viewport) => t(`projects.viewport.${viewport}`)).join(', ')
}

/** The scan's screen sizes a checked page could not be checked at. */
function missedViewports(page: ScanPage): Viewport[] {
  return page.status === 'completed' ? (scan.value?.viewports ?? []).filter((v) => !page.viewports.includes(v)) : []
}

/** A missed screen size with the reason, when the scan stored one (older scans did not). */
function missedViewportReasons(page: ScanPage): { viewport: Viewport; reason: string | null }[] {
  return missedViewports(page).map((viewport) => {
    const missed = page.viewportProblems?.find((entry) => entry.viewport === viewport)
    return { viewport, reason: missed ? problemText(missed.problem, null) : null }
  })
}

function missedText(missed: { viewport: Viewport; reason: string | null }): string {
  const viewport = t(`projects.viewport.${missed.viewport}`)
  return missed.reason
    ? t('results.pages.notCheckedAtBecause', { viewport, reason: missed.reason })
    : t('results.pages.notCheckedAt', { viewports: viewport })
}

function problemText(problem: ScanPage['problem'], error: string | null): string {
  return scanProblemText(problem, error, t, te)
}

const groupedIssues = computed(() => {
  const groups = new Map<string, { rule: ScanIssue; elements: ScanIssue[]; pages: Set<number>; viewports: Set<Viewport> }>()

  for (const issue of shownIssues.value) {
    const group = groups.get(issue.ruleId) ?? { rule: issue, elements: [], pages: new Set<number>(), viewports: new Set<Viewport>() }
    group.elements.push(issue)
    if (issue.pageId !== null) {
      group.pages.add(issue.pageId)
    }
    issue.viewports.forEach((viewport) => group.viewports.add(viewport))
    groups.set(issue.ruleId, group)
  }

  return [...groups.values()].sort((a, b) => impactOrder.indexOf(a.rule.impact) - impactOrder.indexOf(b.rule.impact))
})

/** The text alternative of an element's screenshot: which element, and which rule it fails. */
function screenshotAlt(element: ScanIssue, rule: string): string {
  return element.selector
    ? t('results.screenshot.alt', { selector: element.selector, rule })
    : t('results.screenshot.altNoSelector', { rule })
}

async function deleted() {
  const projectId = summary.value?.projectId
  toast.success(t('results.delete.done'))
  await router.push(projectId ? { name: 'project', params: { id: projectId } } : { name: 'scans' })
}

function pageLabel(page: ScanPage | undefined): string {
  return page ? page.title || page.url : ''
}

/** Why a page was not checked, in the interface language. */
function reasonText(page: ScanPage): string {
  if (page.problem) {
    return problemText(page.problem, page.error)
  }
  if (!page.reason) {
    return ''
  }
  return page.reason === 'httpError' && page.httpStatus
    ? t('results.reason.httpError', { status: page.httpStatus })
    : t(`results.reason.${page.reason}`)
}

async function load() {
  try {
    scan.value = await api.getScan(id.value, locale.value)
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
      scan.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

const { refreshNow } = usePolling(async () => {
  await load()
  return active.value ? 2000 : 60000
})

// Success criterion names come from the API in the interface language.
watch(locale, () => void refreshNow())

watch(id, () => {
  scan.value = null
  pageFilter.value = ''
  viewportFilter.value = ''
  void refreshNow()
})

async function cancel() {
  if (!scan.value) {
    return
  }

  cancelling.value = true
  try {
    scan.value.summary = await api.cancelScan(scan.value.summary.id)
    toast.success(t(scan.value.summary.status === 'cancelled' ? 'results.cancelled' : 'results.stopping'))
    await refreshNow()
  } catch (failure) {
    toast.error(commonErrorMessage(failure, t, 'results.cancelFailed'))
    await refreshNow()
  } finally {
    cancelling.value = false
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="summary ? { name: 'project', params: { id: summary.projectId } } : { name: 'scans' }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ summary ? t('projects.backTo', { name: summary.projectName }) : t('results.back') }}
    </RouterLink>

    <div class="grid grid-cols-1 gap-2">
      <PageHeading>{{ t('results.title') }}</PageHeading>
      <template v-if="summary">
        <p class="font-medium wrap-anywhere">{{ summary.pageTitle || summary.url }}</p>
        <p v-if="summary.pageTitle" class="text-muted-foreground text-sm break-all">{{ summary.url }}</p>
        <div class="text-muted-foreground flex flex-wrap items-center gap-2 text-sm" role="status">
          <StatusBadge :status="summary.status" />
          <span>{{ t(`results.mode.${summary.mode}`) }}</span>
          <span>{{ d(new Date(summary.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</span>
          <span v-if="summary.pageCount > 0" data-testid="progress">
            {{ t('results.progress', { done: summary.pagesDone, total: summary.pageCount }) }}
          </span>
          <span v-if="stopping">{{ t('results.stopping') }}</span>
        </div>
      </template>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('results.notFound') : t('results.loadFailed') }}</AlertDescription>
    </Alert>

    <div v-if="!scan && !error" class="text-muted-foreground">{{ t('common.loading') }}</div>

    <section v-if="scan && summary" class="grid grid-cols-1 gap-4">
      <div v-if="active" class="flex flex-wrap items-center gap-3">
        <p class="text-muted-foreground">{{ t('results.inProgress') }}</p>
        <Button
          v-if="!stopping"
          variant="outline"
          :disabled="cancelling"
          data-testid="cancel-scan"
          @click="cancel"
        >
          <SquareIcon aria-hidden="true" />
          {{ t('results.cancel') }}
        </Button>
      </div>
      <div v-else>
        <Button variant="outline" data-testid="delete-scan" @click="deleteOpen = true">
          <Trash2Icon aria-hidden="true" />
          {{ t('results.delete.button') }}
        </Button>
        <DeleteScanDialog v-model:open="deleteOpen" :scan-id="summary.id" @deleted="deleted" />
      </div>

      <Alert v-if="summary.status === 'failed'" variant="destructive">
        <AlertTitle>{{ t('results.failed') }}</AlertTitle>
        <AlertDescription data-testid="scan-problem">{{ problemText(summary.problem, summary.error) }}</AlertDescription>
      </Alert>
      <Alert v-else-if="summary.status === 'cancelled'">
        <AlertDescription>{{ t('results.cancelledNotice') }}</AlertDescription>
      </Alert>
      <Alert v-else-if="summary.status === 'interrupted'" variant="destructive">
        <AlertTitle>{{ t('results.interrupted') }}</AlertTitle>
        <AlertDescription data-testid="scan-problem">{{ problemText(summary.problem, summary.error) }}</AlertDescription>
      </Alert>
      <Alert v-if="summary.limitReached">
        <AlertDescription>{{ t('results.limitReached') }}</AlertDescription>
      </Alert>

      <template v-if="hasResults">
        <ScoreSummary v-if="summary.score && !active" :score="summary.score" :heading="t('score.heading')" />
        <ScanReports v-if="!active" :scan-id="summary.id" />
        <div class="flex flex-wrap items-center justify-between gap-3">
          <h2 id="issues-heading" class="text-lg font-semibold">
            {{ t('results.issueCount', shownIssues.length) }}
          </h2>
          <Button as-child variant="outline">
            <RouterLink :to="{ name: 'scan-issues', params: { id: summary.id } }" data-testid="scan-issues">
              <ListFilterIcon aria-hidden="true" />
              {{ t('issues.openList') }}
            </RouterLink>
          </Button>
        </div>
        <Alert>
          <AlertDescription>{{ t('results.notice') }}</AlertDescription>
        </Alert>
        <p v-if="summary.needsReviewCount > 0" data-testid="needs-review">
          {{ t('results.needsReview', summary.needsReviewCount) }}
          <RouterLink
            :to="{ name: 'scan-review', params: { id: summary.id } }"
            class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
            data-testid="scan-review"
          >{{ t('results.reviewThem') }}</RouterLink>
        </p>

        <div v-if="checkedPages.length > 1 || manyViewports" class="flex flex-wrap gap-4">
          <div v-if="checkedPages.length > 1" class="grid w-full max-w-xl gap-2">
            <label for="page-filter" class="text-sm font-medium">{{ t('results.pageFilter') }}</label>
            <select
              id="page-filter"
              v-model="pageFilter"
              class="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2"
            >
              <option value="">{{ t('results.allPages', checkedPages.length) }}</option>
              <option v-for="page in checkedPages" :key="page.id" :value="String(page.id)">
                {{ pageLabel(page) }} ({{ pageIssueCount(page) }})
              </option>
            </select>
          </div>
          <div v-if="manyViewports" class="grid w-full max-w-60 gap-2">
            <label for="viewport-filter" class="text-sm font-medium">{{ t('results.viewportFilter') }}</label>
            <select
              id="viewport-filter"
              v-model="viewportFilter"
              class="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2"
            >
              <option value="">{{ t('results.allViewports') }} ({{ pageIssues.length }})</option>
              <option v-for="option in viewportOptions" :key="option.value" :value="option.value">
                {{ t(`projects.viewport.${option.value}`) }} ({{ option.count }})
              </option>
            </select>
          </div>
        </div>

        <p v-if="shownIssues.length === 0">
          {{ pageFilter || checkedPages.length === 1 ? t('results.noIssues') : t('results.noIssuesSite') }}
        </p>

        <ul class="grid gap-4" aria-labelledby="issues-heading">
          <li
            v-for="group in groupedIssues"
            :key="group.rule.ruleId"
            class="bg-card text-card-foreground grid gap-2 rounded-xl border p-4"
          >
            <h3 class="flex flex-wrap items-center gap-2 font-semibold">
              <Badge :variant="group.rule.impact === 'critical' || group.rule.impact === 'serious' ? 'destructive' : 'secondary'">
                {{ t(`results.impact.${group.rule.impact}`) }}
              </Badge>
              <span class="min-w-0 break-words" :lang="ruleHelp(group.rule).lang" data-testid="rule-help-text">{{ ruleHelp(group.rule).text }}</span>
            </h3>
            <p v-if="ruleDescription(group.rule)" class="text-sm" :lang="ruleDescription(group.rule)!.lang" data-testid="rule-description">
              {{ ruleDescription(group.rule)!.text }}
            </p>
            <ul v-if="group.rule.criteria.length > 0" class="grid gap-1 text-sm" :aria-label="t('results.criteria')">
              <li v-for="criterion in group.rule.criteria" :key="criterion.number">
                {{ t('results.criterion', { number: criterion.number, name: criterion.name, level: criterion.level }) }}
              </li>
            </ul>
            <p v-else-if="group.rule.bestPractice" class="text-sm">{{ t('results.bestPractice') }}</p>
            <p class="flex flex-wrap items-center gap-3 text-sm">
              <code class="bg-muted rounded px-1.5 py-0.5 text-xs">{{ group.rule.ruleId }}</code>
              <span v-if="!pageFilter && checkedPages.length > 1" class="text-muted-foreground">
                {{ t('results.onPages', group.pages.size) }}
              </span>
              <span v-if="manyViewports" class="text-muted-foreground" data-testid="group-viewports">
                {{ t('results.foundAt', { viewports: viewportNames(scan.viewports.filter((v) => group.viewports.has(v))) }) }}
              </span>
              <RuleHelpLink :rule-id="group.rule.ruleId" :help="ruleHelp(group.rule).text" :help-url="group.rule.helpUrl" />
            </p>
            <details class="text-sm">
              <summary class="min-h-6 cursor-pointer py-1 font-medium">
                {{ t('results.element') }} ({{ group.elements.length }})
              </summary>
              <ul class="mt-2 grid gap-3">
                <li v-for="(element, index) in group.elements" :key="index" class="grid gap-1">
                  <span
                    v-if="!pageFilter && checkedPages.length > 1 && element.pageId !== null"
                    class="text-muted-foreground text-xs break-all"
                  >
                    {{ t('results.onPage', { page: pagesById.get(element.pageId)?.url ?? '' }) }}
                  </span>
                  <span v-if="manyViewports" class="text-muted-foreground text-xs" data-testid="element-viewports">
                    {{ t('results.foundAt', { viewports: viewportNames(element.viewports) }) }}
                  </span>
                  <code class="text-xs break-all">{{ element.selector }}</code>
                  <pre
                    v-if="element.html"
                    class="bg-muted overflow-x-auto rounded-md p-2 text-xs whitespace-pre-wrap break-all"
                  ><code>{{ element.html }}</code></pre>
                  <img
                    v-if="element.hasScreenshot"
                    :src="api.issueScreenshotUrl(summary.id, element.id)"
                    :alt="screenshotAlt(element, ruleHelp(group.rule).text)"
                    loading="lazy"
                    decoding="async"
                    class="h-auto max-w-full justify-self-start rounded-md border"
                    data-testid="element-screenshot"
                  />
                  <p v-else-if="element.screenshotSkip" class="text-muted-foreground text-xs" data-testid="screenshot-skip">
                    {{ t(`results.screenshot.skip.${element.screenshotSkip}`) }}
                  </p>
                </li>
              </ul>
            </details>
          </li>
        </ul>
      </template>

      <section v-if="scan.pages.length > 1 || summary.mode === 'site'" class="grid grid-cols-1 gap-3" aria-labelledby="pages-heading">
        <h2 id="pages-heading" class="text-lg font-semibold">{{ t('results.pages.heading', scan.pages.length) }}</h2>
        <p v-if="scan.pages.length === 0" class="text-muted-foreground">{{ t('results.pages.none') }}</p>
        <div v-else class="rounded-xl border">
          <Table :label="t('results.pages.label')">
            <TableHeader>
              <TableRow>
                <TableHead scope="col">{{ t('results.pages.page') }}</TableHead>
                <TableHead scope="col" class="hidden sm:table-cell">{{ t('results.pages.status') }}</TableHead>
                <TableHead scope="col" class="hidden text-right sm:table-cell" data-testid="page-issues-heading">
                  {{ viewportFilter ? t('results.pages.issuesAt', { viewport: t(`projects.viewport.${viewportFilter}`) }) : t('scans.list.issues') }}
                </TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              <TableRow v-for="page in scan.pages" :key="page.id" :data-page-status="page.status">
                <TableCell class="min-w-40 whitespace-normal sm:w-2/3">
                  <span class="font-medium wrap-anywhere">{{ pageLabel(page) }}</span>
                  <span v-if="page.title" class="text-muted-foreground block text-xs break-all">{{ page.url }}</span>
                  <span v-if="page.finalUrl" class="text-muted-foreground block text-xs break-all">
                    {{ t('results.pages.redirected', { url: page.finalUrl }) }}
                  </span>
                  <a
                    v-if="page.hasScreenshot"
                    :href="api.pageScreenshotUrl(summary.id, page.id)"
                    target="_blank"
                    rel="noopener"
                    class="text-primary inline-flex min-h-6 items-center gap-1 text-xs underline underline-offset-4"
                    data-testid="page-screenshot"
                  >
                    {{ t('results.pages.screenshot') }}
                    <span class="sr-only">{{ t('results.pages.screenshotOf', { page: pageLabel(page) }) }} {{ t('results.newTab') }}</span>
                    <ExternalLinkIcon class="size-3.5" aria-hidden="true" />
                  </a>
                  <!-- At narrow widths the other columns are hidden and their values follow here, so the table never scrolls sideways. -->
                  <span class="mt-1 block sm:hidden">
                    <PageStatus :status="page.status" />
                    <span v-if="page.reason || page.problem" class="text-muted-foreground block text-xs wrap-anywhere">{{ reasonText(page) }}</span>
                    <span v-for="missed in missedViewportReasons(page)" :key="missed.viewport" class="text-muted-foreground block text-xs wrap-anywhere">
                      {{ missedText(missed) }}
                    </span>
                    <span v-if="page.status === 'completed'" class="block text-xs tabular-nums">
                      {{
                        viewportFilter
                          ? t('results.pages.issuesAtInline', { viewport: t(`projects.viewport.${viewportFilter}`), value: pageIssueCount(page) })
                          : t('scans.list.issuesInline', { value: pageIssueCount(page) })
                      }}
                    </span>
                  </span>
                </TableCell>
                <TableCell class="hidden whitespace-normal sm:table-cell">
                  <PageStatus :status="page.status" />
                  <span v-if="page.reason || page.problem" class="text-muted-foreground block text-xs wrap-anywhere" data-testid="page-problem">
                    {{ reasonText(page) }}
                  </span>
                  <span
                    v-for="missed in missedViewportReasons(page)"
                    :key="missed.viewport"
                    class="text-muted-foreground block text-xs wrap-anywhere"
                    data-testid="viewport-problem"
                  >
                    {{ missedText(missed) }}
                  </span>
                </TableCell>
                <TableCell class="hidden text-right tabular-nums sm:table-cell" data-testid="page-issue-count">{{ page.status === 'completed' ? pageIssueCount(page) : '–' }}</TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </div>
      </section>
    </section>
  </div>
</template>
