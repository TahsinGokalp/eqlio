<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon, ListFilterIcon, SquareIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import ElementScreenshot from '@/components/scans/ElementScreenshot.vue'
import { useRoute, useRouter, type LocationQuery, type LocationQueryRaw } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  NotFoundError,
  UnauthorizedError,
  type PagedList,
  type ProjectLanguage,
  type ScanDetail,
  type ScanFindingFilter,
  type ScanIssue,
  type ScanPage,
  type ScanRuleGroupList,
  type DisplayMode,
  type Viewport,
} from '@/api'
import RuleHelpLink from '@/components/help/RuleHelpLink.vue'
import ListPager from '@/components/ListPager.vue'
import PageHeading from '@/components/PageHeading.vue'
import FlowStepResults from '@/components/flows/FlowStepResults.vue'
import DeleteScanDialog from '@/components/scans/DeleteScanDialog.vue'
import PageStatus from '@/components/scans/PageStatus.vue'
import ScanAiSummary from '@/components/scans/ScanAiSummary.vue'
import ScanChanges from '@/components/scans/ScanChanges.vue'
import ScanReports from '@/components/scans/ScanReports.vue'
import ScoreSummary from '@/components/score/ScoreSummary.vue'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useAiStatus } from '@/composables/useAiStatus'
import { usePolling } from '@/composables/usePolling'
import { commonErrorMessage } from '@/lib/errors'
import { useDocumentTitle } from '@/lib/documentTitle'
import { displayModes, viewports } from '@/lib/issueQuery'
import { scanProblemText } from '@/lib/scanProblem'
import { useRuleText } from '@/rules/ruleText'
import { hasRole } from '@/session'

const ai = useAiStatus()
/** The languages the scan's AI summary is stored in, for the report option. */
const summaryLanguages = ref<ProjectLanguage[]>([])
const { t, te, d, locale } = useLocaleFormats()
const { ruleHelp, ruleDescription } = useRuleText()
const route = useRoute()
const router = useRouter()

const scan = ref<ScanDetail | null>(null)
/** One page of the scan's pages. */
const pages = ref<PagedList<ScanPage> | null>(null)
/** The page of the page table being shown. */
const pagesPage = ref(1)
/** The failing elements counted by rule, with the filters below. */
const rules = ref<ScanRuleGroupList | null>(null)
/** The elements read so far of each rule whose list is open. */
const elements = ref(new Map<string, PagedList<ScanIssue>>())
/** The rules whose element list is open. */
const openRules = new Set<string>()
const error = ref<'notFound' | 'loadFailed' | null>(null)
const cancelling = ref(false)
const deleteOpen = ref(false)
/**
 * The page whose issues are shown, from the address bar (`pageId`), so a reload or a shared link opens the same view;
 * null for all pages.
 */
const pageFilterId = computed<number | null>(() => {
  const value = Number(firstQueryValue(route.query.pageId))
  return Number.isSafeInteger(value) && value > 0 ? value : null
})
/** The filtered page itself, to name it; read from the page table or, for a shared link, from the API. */
const pageFilter = ref<ScanPage | null>(null)
/** The screen size whose issues are shown, from the address bar (`viewport`); empty for all sizes. */
const viewportFilter = computed<Viewport | ''>({
  get: () => {
    const value = firstQueryValue(route.query.viewport)
    return viewports.includes(value as Viewport) ? (value as Viewport) : ''
  },
  set: (value) => setFilters({ viewport: value || undefined }),
})
/** The mode whose issues are shown, from the address bar (`mode`); empty for all modes. */
const modeFilter = computed<DisplayMode | ''>({
  get: () => {
    const value = firstQueryValue(route.query.mode)
    return displayModes.includes(value as DisplayMode) ? (value as DisplayMode) : ''
  },
  set: (value) => setFilters({ mode: value || undefined }),
})
const issuesHeading = ref<HTMLElement | null>(null)

const id = computed(() => String(route.params.id))

function firstQueryValue(value: LocationQuery[string]): string | undefined {
  const first = Array.isArray(value) ? value[0] : value
  return typeof first === 'string' && first !== '' ? first : undefined
}

/** Changes the filters in the address bar, keeping the rest of its query. */
function setFilters(change: { pageId?: number; viewport?: Viewport; mode?: DisplayMode }) {
  const query: LocationQueryRaw = { ...route.query }
  for (const [key, value] of Object.entries(change)) {
    if (value === undefined) {
      delete query[key]
    } else {
      query[key] = String(value)
    }
  }
  return router.push({ query })
}
const summary = computed(() => scan.value?.summary)
useDocumentTitle(() => summary.value?.pageTitle || summary.value?.url)
const active = computed(() => summary.value?.status === 'pending' || summary.value?.status === 'running')
const stopping = computed(() => active.value && summary.value?.cancelRequested)
const checkedPageCount = computed(() => scan.value?.checkedPageCount ?? 0)
const hasResults = computed(() => checkedPageCount.value > 0)

/** The scan checks more than one screen size, so issues name the sizes they were found at. */
const manyViewports = computed(() => (scan.value?.viewports.length ?? 0) > 1)

/** Only elements that failed a rule; results the engine could not decide on are counted separately. */
const findingFilter = computed<ScanFindingFilter>(() => ({
  kind: 'violation',
  pageId: pageFilterId.value,
  viewport: viewportFilter.value || null,
  mode: modeFilter.value || null,
}))

/** The scan checks extra modes, so issues name the modes they were found in. */
const manyModes = computed(() => (scan.value?.modes?.length ?? 0) > 0)
const modeOptions = computed(() => rules.value?.modes ?? [])
/** Checked pages not checked again in the dark mode because they look the same in it (no dark colour scheme). */
const darkSkipped = computed(() => scan.value?.modes?.find((mode) => mode.mode === 'dark')?.skippedPageCount ?? 0)

function modeNames(modes: string[]): string {
  return modes.map((mode) => t(`projects.mode.${mode}`)).join(', ')
}

const shownCount = computed(() => rules.value?.total ?? 0)

function pageIssueCount(page: ScanPage): number {
  return page.issueCount
}

const viewportOptions = computed(() => rules.value?.viewports ?? [])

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


async function deleted() {
  const projectId = summary.value?.projectId
  toast.success(t('results.delete.done'))
  await router.push(projectId ? { name: 'project', params: { id: projectId } } : { name: 'scans' })
}

function pageLabel(page: ScanPage | null | undefined): string {
  return page ? page.state || page.title || page.url : ''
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

/** Counts the requests for findings, so an answer to an older filter does not replace a newer one. */
let findingsRequest = 0

/** Reads the elements of a rule: the first `pageCount` pages of them, or one more page after those read. */
async function loadElements(ruleId: string, pageCount: number, more = false): Promise<number> {
  const request = findingsRequest
  const read: ScanIssue[] = more ? [...(elements.value.get(ruleId)?.items ?? [])] : []
  let last: PagedList<ScanIssue> | null = null
  for (let page = more ? pageCount : 1; page <= pageCount; page++) {
    last = await api.listScanFindings(id.value, ruleId, findingFilter.value, page, locale.value)
    read.push(...last.items)
  }
  if (last && request === findingsRequest && openRules.has(ruleId)) {
    elements.value = new Map(elements.value).set(ruleId, { ...last, items: read })
  }
  return read.length
}

/** Pages of elements read so far for a rule. */
function elementPages(ruleId: string): number {
  const list = elements.value.get(ruleId)
  return list ? Math.max(1, Math.ceil(list.items.length / list.pageSize)) : 1
}

async function loadFindings() {
  const request = findingsRequest
  const list = await api.listScanRuleGroups(id.value, findingFilter.value, locale.value)
  if (request !== findingsRequest) {
    return
  }
  rules.value = list
  for (const ruleId of [...openRules]) {
    if (list.items.some((group) => group.ruleId === ruleId)) {
      await loadElements(ruleId, elementPages(ruleId))
    }
  }
}

async function loadPages() {
  const page = pagesPage.value
  const list = await api.listScanPages(id.value, page, viewportFilter.value || null)
  if (page === pagesPage.value) {
    pages.value = list
  }
}

async function load() {
  try {
    scan.value = await api.getScan(id.value)
    await Promise.all([loadPages(), hasResults.value ? loadFindings() : Promise.resolve()])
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

/** A new filter starts the element lists over. */
function resetFindings() {
  findingsRequest++
  elements.value = new Map()
  openRules.clear()
  rules.value = null
}

// Success criterion names come from the API in the interface language.
watch(locale, () => void refreshNow())

watch([id, pageFilterId, viewportFilter, modeFilter], ([newId], [oldId]) => {
  if (newId !== oldId) {
    scan.value = null
    pages.value = null
    pagesPage.value = 1
  }
  resetFindings()
  void refreshNow()
})

/** Names the filtered page: from the page table when it is there, otherwise from the API. */
watch(
  [id, pageFilterId],
  async ([scanId, pageId]) => {
    if (pageId === null) {
      pageFilter.value = null
      return
    }
    if (pageFilter.value?.id === pageId) {
      return
    }
    const shown = pages.value?.items.find((page) => page.id === pageId)
    if (shown) {
      pageFilter.value = shown
      return
    }
    try {
      const page = await api.getScanPage(scanId, pageId)
      if (pageId === pageFilterId.value && scanId === id.value) {
        pageFilter.value = page
      }
    } catch (failure) {
      // A page that is not in this scan: show all pages instead.
      if (failure instanceof NotFoundError && pageId === pageFilterId.value) {
        const query: LocationQueryRaw = { ...route.query }
        delete query.pageId
        await router.replace({ query })
      }
    }
  },
  { immediate: true },
)

watch(pagesPage, () => void loadPages().catch(() => (error.value = 'loadFailed')))

/** Opens or closes the element list of a rule; its elements are read when it first opens. */
async function toggleRule(ruleId: string, event: Event) {
  if (!(event.target as HTMLDetailsElement).open) {
    openRules.delete(ruleId)
    return
  }
  openRules.add(ruleId)
  if (!elements.value.has(ruleId)) {
    await loadElements(ruleId, 1).catch(() => toast.error(t('results.loadFailed')))
  }
}

/** Reads the next elements of a rule and moves focus to the first of them. */
async function moreElements(ruleId: string) {
  const before = elements.value.get(ruleId)?.items.length ?? 0
  try {
    await loadElements(ruleId, elementPages(ruleId) + 1, true)
  } catch {
    toast.error(t('results.loadFailed'))
    return
  }
  await nextTick()
  document.querySelector<HTMLElement>(`[data-rule="${CSS.escape(ruleId)}"] [data-element-index="${before}"]`)?.focus()
}

/** Shows the issues of one page and moves focus to them. */
async function showPageIssues(page: ScanPage) {
  pageFilter.value = page
  await setFilters({ pageId: page.id })
  await nextTick()
  issuesHeading.value?.focus()
}

async function showAllPages() {
  await setFilters({ pageId: undefined })
  await nextTick()
  issuesHeading.value?.focus()
}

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
          <span v-if="summary.mode === 'flow' && summary.flowName" class="wrap-anywhere" data-testid="scan-flow">
            <RouterLink
              v-if="summary.flowId"
              :to="{ name: 'flow', params: { id: summary.projectId, flowId: summary.flowId } }"
              class="text-primary underline underline-offset-4"
            >{{ summary.flowName }}</RouterLink>
            <template v-else>{{ summary.flowName }}</template>
          </span>
          <span data-testid="scan-trigger">{{ t(`scans.trigger.${summary.trigger ?? 'manual'}`) }}</span>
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
          v-if="!stopping && hasRole('member')"
          variant="outline"
          :disabled="cancelling"
          data-testid="cancel-scan"
          @click="cancel"
        >
          <SquareIcon aria-hidden="true" />
          {{ t('results.cancel') }}
        </Button>
      </div>
      <div v-else-if="hasRole('admin')">
        <Button variant="outline" data-testid="delete-scan" @click="deleteOpen = true">
          <Trash2Icon aria-hidden="true" />
          {{ t('results.delete.button') }}
        </Button>
        <DeleteScanDialog v-model:open="deleteOpen" :scan-id="summary.id" @deleted="deleted" />
      </div>

      <Alert v-if="summary.prunedAt" data-testid="scan-pruned">
        <AlertDescription>{{ t('results.pruned', { date: d(new Date(summary.prunedAt), { dateStyle: 'medium' }) }) }}</AlertDescription>
      </Alert>

      <Alert v-if="summary.status === 'failed'" variant="destructive">
        <AlertTitle>{{ t('results.failed') }}</AlertTitle>
        <AlertDescription data-testid="scan-problem">{{ problemText(summary.problem, summary.error) }}</AlertDescription>
      </Alert>

      <section v-if="scan.flowSteps && scan.flowSteps.length > 0" aria-labelledby="flow-steps-heading" class="grid max-w-3xl gap-3">
        <h2 id="flow-steps-heading" class="text-lg font-semibold">{{ t('results.flowSteps') }}</h2>
        <FlowStepResults :scan-id="summary.id" :steps="scan.flowSteps" />
      </section>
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
        <ScanChanges v-if="scan.comparison && !active" :comparison="scan.comparison" />
        <ScanAiSummary v-if="!active" :scan-id="summary.id" @languages="summaryLanguages = $event" />
        <ScanReports v-if="!active" :scan-id="summary.id" :summary-languages="summaryLanguages" />
        <div class="flex flex-wrap items-center justify-between gap-3">
          <h2 id="issues-heading" ref="issuesHeading" tabindex="-1" class="text-lg font-semibold outline-hidden">
            {{ t('results.issueCount', shownCount) }}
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
        <p v-if="(scan?.documentCount ?? 0) > 0">
          <RouterLink
            :to="{ name: 'scan-documents', params: { id: summary.id } }"
            class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
            data-testid="scan-documents"
          >{{ t('documents.link', scan?.documentCount ?? 0) }}</RouterLink>
        </p>
        <p v-if="(scan?.linkCount ?? 0) > 0">
          <RouterLink
            :to="{ name: 'scan-links', params: { id: summary.id } }"
            class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
            data-testid="scan-links"
          >{{ t('links.link', { count: scan?.linkCount ?? 0, broken: scan?.brokenLinkCount ?? 0 }, scan?.brokenLinkCount ?? 0) }}</RouterLink>
        </p>
        <p v-if="(scan?.mediaCount ?? 0) > 0">
          <RouterLink
            :to="{ name: 'scan-media', params: { id: summary.id } }"
            class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
            data-testid="scan-media"
          >{{ t('media.link', scan?.mediaCount ?? 0) }}</RouterLink>
        </p>
        <p v-if="ai.enabled('altText') && !active">
          <RouterLink
            :to="{ name: 'scan-alt-text', params: { id: summary.id } }"
            class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
            data-testid="scan-alt-text"
          >{{ t('altText.link') }}</RouterLink>
        </p>
        <p v-if="(ai.enabled('review') || ai.enabled('altText')) && !active">
          <RouterLink
            :to="{ name: 'scan-ai-review', params: { id: summary.id } }"
            class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
            data-testid="scan-ai-review"
          >{{ t('aiReview.link') }}</RouterLink>
        </p>

        <div v-if="pageFilter" class="flex flex-wrap items-center gap-3" data-testid="page-filter">
          <p class="min-w-0 wrap-anywhere">{{ t('results.pageFilterShown', { page: pageLabel(pageFilter) }) }}</p>
          <Button variant="outline" data-testid="all-pages" @click="showAllPages">{{ t('results.showAllPages') }}</Button>
        </div>

        <div v-if="manyViewports" class="grid w-full max-w-60 gap-2">
          <label for="viewport-filter" class="text-sm font-medium">{{ t('results.viewportFilter') }}</label>
          <select
            id="viewport-filter"
            v-model="viewportFilter"
            class="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2"
          >
            <option value="">{{ t('results.allViewports') }} ({{ rules?.anyViewportTotal ?? 0 }})</option>
            <option v-for="option in viewportOptions" :key="option.viewport" :value="option.viewport">
              {{ t(`projects.viewport.${option.viewport}`) }} ({{ option.count }})
            </option>
          </select>
        </div>

        <div v-if="manyModes" class="grid w-full max-w-60 gap-2">
          <label for="mode-filter" class="text-sm font-medium">{{ t('results.modeFilter') }}</label>
          <select
            id="mode-filter"
            v-model="modeFilter"
            class="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2"
          >
            <option value="">{{ t('results.allModes') }} ({{ rules?.anyModeTotal ?? 0 }})</option>
            <option v-for="option in modeOptions" :key="option.mode" :value="option.mode">
              {{ t(`projects.mode.${option.mode}`) }} ({{ option.count }})
            </option>
          </select>
        </div>
        <p v-if="darkSkipped" class="text-sm" data-testid="dark-skipped">
          {{ t('results.darkSkipped', { count: darkSkipped, total: checkedPageCount }, darkSkipped) }}
        </p>

        <p v-if="rules && shownCount === 0">
          {{ pageFilterId !== null || checkedPageCount === 1 ? t('results.noIssues') : t('results.noIssuesSite') }}
        </p>

        <ul class="grid gap-4" aria-labelledby="issues-heading">
          <li
            v-for="group in rules?.items ?? []"
            :key="group.ruleId"
            class="bg-card text-card-foreground grid gap-2 rounded-xl border p-4"
            :data-rule="group.ruleId"
          >
            <h3 class="flex flex-wrap items-center gap-2 font-semibold">
              <Badge :variant="group.impact === 'critical' || group.impact === 'serious' ? 'destructive' : 'secondary'">
                {{ t(`results.impact.${group.impact}`) }}
              </Badge>
              <span class="min-w-0 break-words" :lang="ruleHelp(group).lang" data-testid="rule-help-text">{{ ruleHelp(group).text }}</span>
            </h3>
            <p v-if="ruleDescription(group)" class="text-sm" :lang="ruleDescription(group)!.lang" data-testid="rule-description">
              {{ ruleDescription(group)!.text }}
            </p>
            <ul v-if="group.criteria.length > 0" class="grid gap-1 text-sm" :aria-label="t('results.criteria')">
              <li v-for="criterion in group.criteria" :key="criterion.number">
                {{ t('results.criterion', { number: criterion.number, name: criterion.name, level: criterion.level }) }}
              </li>
            </ul>
            <p v-else-if="group.bestPractice" class="text-sm">{{ t('results.bestPractice') }}</p>
            <p class="flex flex-wrap items-center gap-3 text-sm">
              <code class="bg-muted rounded px-1.5 py-0.5 text-xs">{{ group.ruleId }}</code>
              <span v-if="pageFilterId === null && checkedPageCount > 1" class="text-muted-foreground">
                {{ t('results.onPages', group.pageCount) }}
              </span>
              <span v-if="manyViewports" class="text-muted-foreground" data-testid="group-viewports">
                {{ t('results.foundAt', { viewports: viewportNames(group.viewports) }) }}
              </span>
              <RuleHelpLink :rule-id="group.ruleId" :help="ruleHelp(group).text" :help-url="group.helpUrl" />
            </p>
            <details class="text-sm" @toggle="toggleRule(group.ruleId, $event)">
              <summary class="min-h-6 cursor-pointer py-1 font-medium">
                {{ t('results.element') }} ({{ group.elementCount }})
              </summary>
              <p v-if="!elements.has(group.ruleId)" class="text-muted-foreground mt-2">{{ t('common.loading') }}</p>
              <ul v-else class="mt-2 grid gap-3">
                <li
                  v-for="(element, index) in elements.get(group.ruleId)!.items"
                  :key="element.id"
                  class="grid gap-1 outline-hidden focus-visible:ring-ring focus-visible:ring-2 rounded-sm"
                  tabindex="-1"
                  :data-element-index="index"
                >
                  <span
                    v-if="pageFilterId === null && checkedPageCount > 1 && element.pageUrl"
                    class="text-muted-foreground text-xs break-all"
                  >
                    {{ t('results.onPage', { page: element.pageUrl }) }}
                  </span>
                  <span v-if="manyViewports" class="text-muted-foreground text-xs" data-testid="element-viewports">
                    {{ t('results.foundAt', { viewports: viewportNames(element.viewports) }) }}
                  </span>
                  <span v-if="manyModes && element.modes" class="text-muted-foreground text-xs" data-testid="element-modes">
                    {{ t('results.foundIn', { modes: modeNames(element.modes) }) }}
                  </span>
                  <code class="text-xs break-all">{{ element.selector }}</code>
                  <pre
                    v-if="element.html"
                    class="bg-muted overflow-x-auto rounded-md p-2 text-xs whitespace-pre-wrap break-all"
                  ><code>{{ element.html }}</code></pre>
                  <ElementScreenshot
                    :scan-id="summary.id"
                    :rule-id="group.ruleId"
                    :rule="ruleHelp(group).text"
                    :element="element"
                  />
                </li>
              </ul>
              <div
                v-if="elements.has(group.ruleId) && elements.get(group.ruleId)!.items.length < elements.get(group.ruleId)!.total"
                class="mt-3 flex flex-wrap items-center gap-3"
              >
                <Button variant="outline" data-testid="more-elements" @click="moreElements(group.ruleId)">
                  {{ t('results.moreElements') }}
                </Button>
                <span class="text-muted-foreground text-xs">
                  {{ t('results.elementsShown', { shown: elements.get(group.ruleId)!.items.length, total: elements.get(group.ruleId)!.total }) }}
                </span>
              </div>
            </details>
          </li>
        </ul>
      </template>

      <section v-if="pages && (pages.total > 1 || summary.mode !== 'page')" class="grid grid-cols-1 gap-3" aria-labelledby="pages-heading">
        <h2 id="pages-heading" class="text-lg font-semibold">{{ t('results.pages.heading', pages.total) }}</h2>
        <p v-if="pages.total === 0" class="text-muted-foreground">{{ t('results.pages.none') }}</p>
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
              <TableRow v-for="page in pages.items" :key="page.id" :data-page-status="page.status">
                <TableCell class="min-w-40 whitespace-normal sm:w-2/3">
                  <span class="font-medium wrap-anywhere">{{ pageLabel(page) }}</span>
                  <span v-if="page.state && page.title" class="text-muted-foreground block text-xs wrap-anywhere">{{ page.title }}</span>
                  <span v-if="page.title || page.state" class="text-muted-foreground block text-xs break-all">{{ page.url }}</span>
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
                  <RouterLink
                    v-if="page.hasKeyboard"
                    :to="{ name: 'scan-keyboard', params: { id: summary.id, pageId: page.id } }"
                    class="text-primary flex min-h-6 w-fit items-center text-xs underline underline-offset-4"
                    data-testid="page-keyboard"
                  >
                    {{ t('results.pages.keyboard') }}<span class="sr-only">: {{ pageLabel(page) }}</span>
                  </RouterLink>
                  <Button
                    v-if="page.status === 'completed' && checkedPageCount > 1 && pageFilterId !== page.id"
                    variant="link"
                    class="block h-auto min-h-6 p-0 text-left text-xs whitespace-normal"
                    data-testid="show-page-issues"
                    @click="showPageIssues(page)"
                  >
                    {{ t('results.showPageIssues') }}<span class="sr-only">: {{ pageLabel(page) }}</span>
                  </Button>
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
        <ListPager
          v-if="pages.total > pages.pageSize"
          v-model:page="pagesPage"
          :total="pages.total"
          :page-size="pages.pageSize"
          :label="t('results.pages.pagination')"
        />
      </section>
    </section>
  </div>
</template>
