<script setup lang="ts">
import { ArrowDownIcon, ArrowLeftIcon, ArrowUpDownIcon, ArrowUpIcon, ChevronLeftIcon, ChevronRightIcon, DownloadIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute, useRouter, type RouteLocationRaw } from 'vue-router'
import {
  api,
  ConflictError,
  NotFoundError,
  UnauthorizedError,
  type IssueGroup,
  type IssueList,
  type IssueQuery,
  type IssueReviewFilter,
  type IssueSort,
  type IssueStatus,
  type IssueTrackerSummary,
  type ProjectDetail,
  type ScanSummary,
} from '@/api'
import IssueStatusBadge from '@/components/issues/IssueStatusBadge.vue'
import { useAssignees } from '@/composables/useAssignees'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { compareClauses, criterionLabel } from '@/lib/en301549'
import { frenchLang, isRgaaKey, rgaaCriteria } from '@/lib/rgaa'
import { commonErrorMessage } from '@/lib/errors'
import { useDocumentTitle } from '@/lib/documentTitle'
import {
  defaultDirection,
  filterKeys,
  impacts,
  issueStatuses,
  allStatuses,
  changeValues,
  levels,
  readIssueQuery,
  reviewDecisions,
  reviewFilters,
  viewports,
  displayModes,
  writeIssueQuery,
} from '@/lib/issueQuery'
import { useRuleText } from '@/rules/ruleText'
import { hasRole } from '@/session'

const { t, d, locale } = useLocaleFormats()
const { ruleHelp } = useRuleText()

/** A manual issue is named by what was entered; a scan issue by its rule's text in the interface language. */
function issueText(item: IssueGroup) {
  return item.source === 'manual' ? (item.title ?? '') : ruleHelp(item).text
}
const route = useRoute()
const router = useRouter()
const { assignees, load: loadAssignees } = useAssignees(() =>
  route.name === 'project-issues' || route.name === 'project-review' ? String(route.params.id) : undefined,
)
void loadAssignees()

const list = ref<IssueList | null>(null)
const project = ref<ProjectDetail | null>(null)
/** The mode filter is offered when the project checks extra modes, or across projects, or when it is set. */
const showModeFilter = computed(() => !!query.value.mode || !project.value || (project.value.settings.modes?.length ?? 0) > 0)
/** The scan of a scan's list, to name it in the document title. */
const scan = ref<ScanSummary | null>(null)
useDocumentTitle(() =>
  project.value?.name ??
  (scan.value
    ? t('issues.scanName', {
        project: scan.value.projectName,
        date: d(new Date(scan.value.createdAt), { dateStyle: 'medium', timeStyle: 'short' }),
      })
    : ''),
)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const loading = ref(false)

const listRoutes = ['project-issues', 'scan-issues', 'project-review', 'scan-review']

/**
 * The review list shows the results the rule engine could not decide on, apart from the failures, with a decision
 * on each instead of a status.
 */
const reviewMode = computed(() => route.name === 'project-review' || route.name === 'scan-review')
const tr = (key: string) => (reviewMode.value ? `issues.review.${key}` : `issues.${key}`)

/** The issues of a project, or of one scan. */
const scope = computed(() =>
  route.name === 'project-issues' || route.name === 'project-review'
    ? { projectId: String(route.params.id) }
    : { scanId: String(route.params.id) },
)
/** The filters of this list: a review decision in the review list, a status in the issue list. */
const scanList = computed(() => 'scanId' in scope.value)
/** The filters of this list; changes since the scan before only in a scan's list. */
const keys = computed(() =>
  filterKeys.filter((key) => key !== (reviewMode.value ? 'status' : 'review') && (scanList.value || key !== 'change')),
)
/** The issue list shows open issues unless another status, or every status, is chosen; the review list has no status. */
const defaultStatus = computed<IssueStatus | undefined>(() => (reviewMode.value ? undefined : 'open'))
const query = computed<IssueQuery>(() => {
  const read = readIssueQuery(route.query, defaultStatus.value)
  const scoped = scanList.value ? read : { ...read, change: undefined }
  return reviewMode.value ? { ...scoped, status: undefined } : { ...scoped, review: undefined }
})
/** The address bar query for `next`. */
const addressQuery = (next: IssueQuery) => writeIssueQuery(next, defaultStatus.value)
const sort = computed<IssueSort>(() => query.value.sort ?? 'priority')
const direction = computed(() => query.value.dir ?? defaultDirection(sort.value))
const filtered = computed(() =>
  keys.value.some((key) => (key === 'status' ? query.value.status !== defaultStatus.value : query.value[key] !== undefined)),
)
/** The list's filters and order as the API takes them, with the finding type this list shows. */
const apiQuery = computed<IssueQuery>(() => ({ ...query.value, kind: reviewMode.value ? 'needsReview' : 'violation' }))
const pageCount = computed(() => (list.value ? Math.max(1, Math.ceil(list.value.total / list.value.pageSize)) : 1))

/** The page address filter is applied on submit, not on every key press. */
const urlInput = ref('')
watch(() => query.value.url, (url) => (urlInput.value = url ?? ''), { immediate: true })
/** The element filter, like the page address filter, is applied on submit. */
const elementInput = ref('')
watch(() => query.value.element, (element) => (elementInput.value = element ?? ''), { immediate: true })

/** Criteria to choose from: those in the list's scope, and one from a shared link even if it is not. */
const criterionOptions = computed(() => {
  const options = (list.value?.criteria ?? []).map((c) => ({ value: c.number, label: `${c.number} ${c.name} (${c.level})` }))
  const chosen = query.value.criterion
  return chosen && !options.some((o) => o.value === chosen) ? [{ value: chosen, label: chosen }, ...options] : options
})

/** EN 301 549 clauses to choose from: those of the criteria in the list's scope, and one from a shared link. */
const clauseOptions = computed(() => {
  const options = (list.value?.criteria ?? [])
    .filter((c) => c.en301549)
    .map((c) => ({
      value: c.en301549!,
      label: c.level ? t('issues.filters.clauseOption', { clause: c.en301549, number: c.number, name: c.name }) : `${c.en301549} ${c.name}`,
    }))
    .sort((a, b) => compareClauses(a.value, b.value))
  const chosen = query.value.clause
  return chosen && !options.some((o) => o.value === chosen) ? [{ value: chosen, label: chosen }, ...options] : options
})

/** RGAA criteria to choose from: every criterion of the referential, and a list of several from a shared link. */
const rgaaOptions = computed(() => {
  const options = rgaaCriteria.map((c) => ({ value: c.number, label: `${c.number} ${c.title}` }))
  const chosen = query.value.rgaa
  return chosen && !options.some((o) => o.value === chosen) ? [{ value: chosen, label: chosen.replaceAll(',', ', ') }, ...options] : options
})
const fr = computed(() => frenchLang(locale.value))

/** The RGAA criteria of an issue that its criteria do not already name (an issue recorded from one has it among them). */
function rgaaExtra(item: IssueGroup): string[] {
  return (item.rgaa ?? []).filter((number) => !item.criteria.some((c) => c.number === `RGAA-${number}`))
}

/** People to filter by: everyone issues can be assigned to, and one from a shared link even if they cannot any more. */
const assigneeOptions = computed(() => {
  const options = assignees.value.map((person) => ({ value: person.id, label: person.email }))
  const chosen = query.value.assignee
  return chosen && chosen !== 'me' && chosen !== 'none' && !options.some((o) => o.value === chosen)
    ? [{ value: chosen, label: chosen }, ...options]
    : options
})

/** Assigning the ticked issues to a person, or to nobody. */
const bulkAssignee = ref('')
const assignSaving = ref(false)

async function applyAssign() {
  if (assignSaving.value || selected.value.length === 0 || !bulkAssignee.value) {
    return
  }
  assignSaving.value = true
  bulkMessage.value = ''
  bulkFailed.value = false
  try {
    const { changed } = await api.assignIssues(selected.value, bulkAssignee.value)
    bulkMessage.value = t('issues.bulk.assignDone', changed)
    selected.value = []
    await load()
  } catch (failure) {
    bulkFailed.value = true
    bulkMessage.value = commonErrorMessage(failure, t, 'issues.bulk.assignFailed')
  } finally {
    assignSaving.value = false
  }
}

/** Opening the ticked issues in the project's issue tracker, when it has one. */
const trackerSummary = ref<IssueTrackerSummary | null>(null)
const trackerProject = ref<string | null>(null)
const trackerSaving = ref(false)
const trackerScreenshot = ref(false)
const maxTrackerBulk = 100

async function loadTracker(projectId: string | null) {
  if (projectId === trackerProject.value) {
    return
  }
  trackerProject.value = projectId
  trackerSummary.value = null
  if (projectId && hasRole('member')) {
    try {
      trackerSummary.value = await api.getIssueTrackerSummary(projectId)
    } catch {
      // Without it the form is not shown; the rest of the page works.
    }
  }
}

async function applyTracker() {
  const projectId = trackerProject.value
  if (trackerSaving.value || selected.value.length === 0 || !projectId) {
    return
  }
  bulkMessage.value = ''
  bulkFailed.value = false
  if (selected.value.length > maxTrackerBulk) {
    bulkFailed.value = true
    bulkMessage.value = t('trackers.bulk.tooMany', { max: maxTrackerBulk })
    return
  }
  trackerSaving.value = true
  try {
    const { queued, skipped } = await api.openManyInIssueTracker(
      projectId,
      selected.value,
      trackerScreenshot.value && !!trackerSummary.value?.supportsAttachments,
    )
    bulkMessage.value = t('trackers.bulk.done', { queued, skipped })
    selected.value = []
  } catch (failure) {
    bulkFailed.value = true
    bulkMessage.value = commonErrorMessage(failure, t, 'trackers.bulk.failed')
  } finally {
    trackerSaving.value = false
  }
}

const backLink = computed<RouteLocationRaw>(() =>
  'projectId' in scope.value
    ? { name: 'project', params: { id: scope.value.projectId } }
    : { name: 'scan', params: { id: scope.value.scanId } },
)

/** Issues ticked on the current page, for changing their status together. */
const selected = ref<number[]>([])
const bulkStatus = ref<IssueStatus | ''>('')
const bulkReview = ref<IssueReviewFilter | ''>('')
const bulkValue = computed(() => (reviewMode.value ? bulkReview.value : bulkStatus.value))
const bulkOptions = computed(() =>
  reviewMode.value
    ? reviewDecisions.map((value) => ({ value, label: t(`issues.review.decisions.${value}`) }))
    : issueStatuses.map((value) => ({ value, label: t(`issues.status.${value}`) })),
)
const bulkSaving = ref(false)
const bulkMessage = ref('')
const bulkFailed = ref(false)
const allSelected = computed(() => !!list.value && list.value.items.length > 0 && list.value.items.every((item) => selected.value.includes(item.id)))

/**
 * Every issue the filters match is chosen, on every page of the list, not only the ticked ones. Offered once the whole
 * page is ticked and the list has more pages; any change of the filters, the page or a tick ends it.
 */
const allMatching = ref(false)
const morePages = computed(() => !!list.value && list.value.total > list.value.items.length)
const selectedCount = computed(() => (allMatching.value && list.value ? list.value.total : selected.value.length))

function toggleAll(event: Event) {
  allMatching.value = false
  selected.value = (event.target as HTMLInputElement).checked && list.value ? list.value.items.map((item) => item.id) : []
}

function toggleOne(id: number, event: Event) {
  allMatching.value = false
  const checked = (event.target as HTMLInputElement).checked
  selected.value = checked ? [...selected.value, id] : selected.value.filter((other) => other !== id)
}

/** The button that switches between the two takes the place of the other, so focus moves to it. */
const matchingToggle = ref<{ $el: HTMLElement } | null>(null)

async function chooseAllMatching() {
  allMatching.value = true
  bulkMessage.value = ''
  await nextTick()
  matchingToggle.value?.$el.focus()
}

async function choosePageOnly() {
  allMatching.value = false
  await nextTick()
  matchingToggle.value?.$el.focus()
}

/** Changing every matching issue is confirmed first, with the number that will change. */
const confirmOpen = ref(false)
/** Set when the filters matched another number by the time the change was sent. */
const confirmChanged = ref(false)
const bulkLabel = computed(() => bulkOptions.value.find((option) => option.value === bulkValue.value)?.label ?? '')

function submitBulk() {
  if (bulkSaving.value || selectedCount.value === 0 || !bulkValue.value) {
    return
  }
  if (allMatching.value) {
    confirmChanged.value = false
    confirmOpen.value = true
    return
  }
  void applyBulk()
}

async function applyBulk() {
  if (bulkSaving.value || selectedCount.value === 0 || !bulkValue.value) {
    return
  }
  bulkSaving.value = true
  bulkMessage.value = ''
  bulkFailed.value = false
  try {
    let changed: number
    if (allMatching.value && list.value) {
      const change = reviewMode.value
        ? { review: bulkReview.value as IssueReviewFilter }
        : { status: bulkStatus.value as IssueStatus }
      changed = (await api.updateMatchingIssues(scope.value, apiQuery.value, change, list.value.total)).changed
      confirmOpen.value = false
      allMatching.value = false
    } else {
      changed = (reviewMode.value && bulkReview.value
        ? await api.reviewIssues(selected.value, bulkReview.value)
        : await api.updateIssues(selected.value, bulkStatus.value as IssueStatus)).changed
    }
    bulkMessage.value = t(tr('bulk.done'), changed)
    selected.value = []
    await load()
  } catch (failure) {
    if (failure instanceof ConflictError && confirmOpen.value) {
      // The list changed meanwhile: show the new number and ask again.
      confirmChanged.value = true
      await load()
      if (list.value && list.value.total > 0) {
        selected.value = list.value.items.map((item) => item.id)
        allMatching.value = true
      } else {
        confirmOpen.value = false
        allMatching.value = false
      }
    } else {
      confirmOpen.value = false
      bulkFailed.value = true
      bulkMessage.value = commonErrorMessage(failure, t, tr('bulk.failed'))
    }
  } finally {
    bulkSaving.value = false
  }
}

/** Every request is numbered so an older answer arriving late does not replace a newer one. */
let request = 0

async function load() {
  const current = ++request
  loading.value = true
  try {
    const projectId = 'projectId' in scope.value ? scope.value.projectId : null
    const scanId = 'scanId' in scope.value ? scope.value.scanId : null
    const [loaded, loadedProject, loadedScan] = await Promise.all([
      api.listIssues(scope.value, apiQuery.value, locale.value),
      projectId && project.value?.id !== projectId ? api.getProject(projectId) : Promise.resolve(project.value),
      scanId && scan.value?.id !== scanId ? api.getScan(scanId).then((detail) => detail.summary) : Promise.resolve(scan.value),
    ])
    if (current !== request) {
      return
    }
    list.value = loaded
    selected.value = selected.value.filter((id) => loaded.items.some((item) => item.id === id))
    if (selected.value.length < loaded.items.length || loaded.total <= loaded.items.length) {
      allMatching.value = false
    }
    project.value = projectId ? loadedProject : null
    scan.value = scanId ? loadedScan : null
    error.value = null
    void loadTracker(projectId ?? null)
  } catch (failure) {
    if (current !== request) {
      return
    }
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
      list.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  } finally {
    if (current === request) {
      loading.value = false
    }
  }
}

watch([() => route.fullPath, locale], ([path], [previousPath]) => {
  if (path !== previousPath) {
    allMatching.value = false
  }
  if (listRoutes.includes(String(route.name))) {
    void load()
  }
}, { immediate: true })

/** Moving between the issue list and the review list starts with a fresh selection. */
watch(reviewMode, () => {
  selected.value = []
  allMatching.value = false
  bulkMessage.value = ''
})

/** Changes the address bar; a filter change starts again at the first page. */
function update(change: Partial<IssueQuery>) {
  const next: IssueQuery = { ...query.value, ...change }
  if (!('page' in change)) {
    next.page = undefined
  }
  void router.push({ query: addressQuery(next) })
}

function setFilter(key: (typeof filterKeys)[number], event: Event) {
  const value = (event.target as HTMLSelectElement).value
  update({ [key]: value === '' || value === allStatuses ? undefined : value })
}

function applyUrl() {
  update({ url: urlInput.value.trim() || undefined })
}

function applyElement() {
  update({ element: elementInput.value.trim() || undefined })
}

function clearFilters() {
  urlInput.value = ''
  elementInput.value = ''
  void router.push({ query: addressQuery({ sort: query.value.sort, dir: query.value.dir, status: defaultStatus.value }) })
}

function sortBy(column: IssueSort) {
  const dir = sort.value === column ? (direction.value === 'asc' ? 'desc' : 'asc') : defaultDirection(column)
  update({ sort: column, dir })
}

function ariaSort(column: IssueSort): 'ascending' | 'descending' | undefined {
  return sort.value === column ? (direction.value === 'asc' ? 'ascending' : 'descending') : undefined
}

function pageLink(page: number): RouteLocationRaw {
  return { query: addressQuery({ ...query.value, page: page > 1 ? page : undefined }) }
}

const sortableColumns: { key: IssueSort; label: string; numeric?: boolean }[] = [
  { key: 'rule', label: 'issues.table.issue' },
  { key: 'priority', label: 'issues.table.priority', numeric: true },
  { key: 'impact', label: 'issues.table.impact' },
  { key: 'pages', label: 'issues.table.pages', numeric: true },
  { key: 'occurrences', label: 'issues.table.occurrences', numeric: true },
]

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2'
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="backLink"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ project ? t('projects.backTo', { name: project.name }) : t('issues.backToScan') }}
    </RouterLink>

    <div class="grid gap-1">
      <PageHeading>{{ t(tr('title')) }}</PageHeading>
      <p class="text-muted-foreground text-sm">
        {{ project ? t(tr('projectScope'), { name: project.name }) : 'scanId' in scope ? t(tr('scanScope')) : '' }}
      </p>
    </div>

    <p v-if="reviewMode" class="max-w-3xl" data-testid="review-intro">{{ t('issues.review.intro') }}</p>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('issues.notFound') : t('issues.loadFailed') }}</AlertDescription>
    </Alert>

    <template v-if="error !== 'notFound'">
      <section aria-labelledby="filters-heading" class="grid gap-3">
        <h2 id="filters-heading" class="text-lg font-semibold">{{ t('issues.filters.heading') }}</h2>
        <div class="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <div class="grid gap-2">
            <label for="filter-impact" class="text-sm font-medium">{{ t('issues.filters.impact') }}</label>
            <select id="filter-impact" :class="selectClass" :value="query.impact ?? ''" @change="setFilter('impact', $event)">
              <option value="">{{ t('issues.filters.allImpacts') }}</option>
              <option v-for="impact in impacts" :key="impact" :value="impact">{{ t(`results.impact.${impact}`) }}</option>
            </select>
          </div>
          <div class="grid gap-2">
            <label for="filter-criterion" class="text-sm font-medium">{{ t('issues.filters.criterion') }}</label>
            <select id="filter-criterion" :class="selectClass" :value="query.criterion ?? ''" @change="setFilter('criterion', $event)">
              <option value="">{{ t('issues.filters.allCriteria') }}</option>
              <option v-for="option in criterionOptions" :key="option.value" :value="option.value">{{ option.label }}</option>
            </select>
          </div>
          <div class="grid gap-2">
            <label for="filter-clause" class="text-sm font-medium">{{ t('issues.filters.clause') }}</label>
            <select id="filter-clause" :class="selectClass" :value="query.clause ?? ''" data-testid="filter-clause" @change="setFilter('clause', $event)">
              <option value="">{{ t('issues.filters.allClauses') }}</option>
              <option v-for="option in clauseOptions" :key="option.value" :value="option.value">{{ option.label }}</option>
            </select>
          </div>
          <div class="grid gap-2">
            <label for="filter-rgaa" class="text-sm font-medium">{{ t('rgaa.issues.filter') }}</label>
            <select id="filter-rgaa" :class="selectClass" :value="query.rgaa ?? ''" data-testid="filter-rgaa" @change="setFilter('rgaa', $event)">
              <option value="">{{ t('rgaa.issues.all') }}</option>
              <option v-for="option in rgaaOptions" :key="option.value" :value="option.value" :lang="fr">{{ option.label }}</option>
            </select>
          </div>
          <div class="grid gap-2">
            <label for="filter-level" class="text-sm font-medium">{{ t('issues.filters.level') }}</label>
            <select id="filter-level" :class="selectClass" :value="query.level ?? ''" @change="setFilter('level', $event)">
              <option value="">{{ t('issues.filters.allLevels') }}</option>
              <option v-for="level in levels" :key="level" :value="level">{{ t(`issues.filters.levelUpTo.${level}`) }}</option>
            </select>
          </div>
          <div class="grid gap-2">
            <label for="filter-viewport" class="text-sm font-medium">{{ t('issues.filters.viewport') }}</label>
            <select id="filter-viewport" :class="selectClass" :value="query.viewport ?? ''" @change="setFilter('viewport', $event)">
              <option value="">{{ t('issues.filters.allViewports') }}</option>
              <option v-for="viewport in viewports" :key="viewport" :value="viewport">{{ t(`projects.viewport.${viewport}`) }}</option>
            </select>
          </div>
          <div v-if="showModeFilter" class="grid gap-2">
            <label for="filter-mode" class="text-sm font-medium">{{ t('issues.filters.mode') }}</label>
            <select id="filter-mode" :class="selectClass" :value="query.mode ?? ''" @change="setFilter('mode', $event)">
              <option value="">{{ t('issues.filters.allModes') }}</option>
              <option v-for="mode in displayModes" :key="mode" :value="mode">{{ t(`projects.mode.${mode}`) }}</option>
            </select>
          </div>
          <div v-if="reviewMode" class="grid gap-2">
            <label for="filter-review" class="text-sm font-medium">{{ t('issues.review.decision') }}</label>
            <select id="filter-review" :class="selectClass" :value="query.review ?? ''" @change="setFilter('review', $event)">
              <option value="">{{ t('issues.review.allDecisions') }}</option>
              <option v-for="review in reviewFilters" :key="review" :value="review">{{ t(`issues.review.decisions.${review}`) }}</option>
            </select>
          </div>
          <div v-else class="grid gap-2">
            <label for="filter-status" class="text-sm font-medium">{{ t('issues.filters.status') }}</label>
            <select id="filter-status" :class="selectClass" :value="query.status ?? allStatuses" @change="setFilter('status', $event)">
              <option :value="allStatuses">{{ t('issues.filters.allStatuses') }}</option>
              <option v-for="status in issueStatuses" :key="status" :value="status">{{ t(`issues.status.${status}`) }}</option>
            </select>
          </div>
          <div class="grid gap-2">
            <label for="filter-assignee" class="text-sm font-medium">{{ t('issues.filters.assignee') }}</label>
            <select id="filter-assignee" :class="selectClass" :value="query.assignee ?? ''" @change="setFilter('assignee', $event)">
              <option value="">{{ t('issues.filters.anyone') }}</option>
              <option value="me">{{ t('issues.filters.me') }}</option>
              <option value="none">{{ t('issues.filters.nobody') }}</option>
              <option v-for="option in assigneeOptions" :key="option.value" :value="option.value">{{ option.label }}</option>
            </select>
          </div>
          <form class="grid gap-2" role="search" :aria-label="t('issues.filters.url')" @submit.prevent="applyUrl">
            <label for="filter-url" class="text-sm font-medium">{{ t('issues.filters.url') }}</label>
            <div class="flex gap-2">
              <Input id="filter-url" v-model="urlInput" type="search" class="h-9" maxlength="500" aria-describedby="filter-url-hint" />
              <Button type="submit" variant="outline">{{ t('issues.filters.apply') }}</Button>
            </div>
            <p id="filter-url-hint" class="text-muted-foreground text-xs">{{ t('issues.filters.urlHint') }}</p>
          </form>
          <div class="grid gap-2">
            <label for="filter-shared" class="text-sm font-medium">{{ t('issues.filters.shared') }}</label>
            <select id="filter-shared" :class="selectClass" :value="query.shared ?? ''" @change="setFilter('shared', $event)">
              <option value="">{{ t('issues.filters.allPages') }}</option>
              <option value="true">{{ t('issues.filters.sharedTrue') }}</option>
              <option value="false">{{ t('issues.filters.sharedFalse') }}</option>
            </select>
          </div>
          <div v-if="scanList" class="grid gap-2">
            <label for="filter-change" class="text-sm font-medium">{{ t('issues.filters.change') }}</label>
            <select
              id="filter-change"
              :class="selectClass"
              :value="query.change ?? ''"
              aria-describedby="filter-change-hint"
              @change="setFilter('change', $event)"
            >
              <option value="">{{ t('issues.filters.allChanges') }}</option>
              <option v-for="change in changeValues" :key="change" :value="change">{{ t(`issues.filters.changes.${change}`) }}</option>
            </select>
            <p id="filter-change-hint" class="text-muted-foreground text-xs">{{ t('issues.filters.changeHint') }}</p>
          </div>
          <form class="grid gap-2" role="search" :aria-label="t('issues.filters.element')" @submit.prevent="applyElement">
            <label for="filter-element" class="text-sm font-medium">{{ t('issues.filters.element') }}</label>
            <div class="flex gap-2">
              <Input id="filter-element" v-model="elementInput" type="search" class="h-9" maxlength="500" aria-describedby="filter-element-hint" />
              <Button type="submit" variant="outline">{{ t('issues.filters.apply') }}</Button>
            </div>
            <p id="filter-element-hint" class="text-muted-foreground text-xs">{{ t('issues.filters.elementHint') }}</p>
          </form>
        </div>
        <div v-if="filtered">
          <Button variant="outline" data-testid="clear-filters" @click="clearFilters">{{ t('issues.filters.clear') }}</Button>
        </div>
      </section>

      <div class="grid min-w-0 grid-cols-1 gap-3">
        <!-- Announced whenever the filters change the number of issues. -->
        <p role="status" class="font-medium" data-testid="issue-count">
          {{ list ? t(tr('count'), list.total) : loading ? t('common.loading') : '' }}
        </p>

        <p v-if="list && list.items.length === 0 && list.total === 0" class="text-muted-foreground">{{ t(tr('empty')) }}</p>

        <p v-if="list && list.total > 0" class="flex flex-wrap gap-x-4 gap-y-1" data-testid="issue-export">
          <a
            v-for="format in ['csv', 'json'] as const"
            :key="format"
            :href="api.issueExportUrl(scope, apiQuery, format, locale)"
            download
            class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
            :data-testid="`export-${format}`"
          >
            <DownloadIcon class="size-4" aria-hidden="true" />
            {{ t(`issues.export.${format}`) }}
            <span class="sr-only">{{ t(tr('export.context'), list.total) }}</span>
          </a>
        </p>

        <form
          v-if="list && list.items.length > 0 && hasRole('member')"
          class="flex flex-wrap items-end gap-3"
          :aria-label="t(tr('bulk.label'))"
          data-testid="bulk-form"
          @submit.prevent="submitBulk"
        >
          <div class="grid gap-2">
            <label for="bulk-status" class="text-sm font-medium">
              <template v-if="allMatching">{{ t(tr('bulk.forAllMatching'), selectedCount) }}</template>
              <template v-else>
                {{ reviewMode ? t('issues.review.bulk.decision', selected.length) : t('issues.bulk.status', selected.length) }}
              </template>
            </label>
            <select v-if="reviewMode" id="bulk-status" v-model="bulkReview" :class="selectClass">
              <option value="">{{ t('issues.review.bulk.choose') }}</option>
              <option v-for="option in bulkOptions" :key="option.value" :value="option.value">{{ option.label }}</option>
            </select>
            <select v-else id="bulk-status" v-model="bulkStatus" :class="selectClass">
              <option value="">{{ t('issues.bulk.choose') }}</option>
              <option v-for="option in bulkOptions" :key="option.value" :value="option.value">{{ option.label }}</option>
            </select>
          </div>
          <Button type="submit" variant="outline" :disabled="bulkSaving || selectedCount === 0 || !bulkValue">
            {{ t(tr('bulk.apply')) }}
          </Button>
        </form>
        <form
          v-if="list && list.items.length > 0 && hasRole('member') && !allMatching"
          class="flex flex-wrap items-end gap-3"
          :aria-label="t('issues.bulk.assignLabel')"
          data-testid="bulk-assign-form"
          @submit.prevent="applyAssign"
        >
          <div class="grid gap-2">
            <label for="bulk-assignee" class="text-sm font-medium">{{ t('issues.bulk.assign', selected.length) }}</label>
            <select id="bulk-assignee" v-model="bulkAssignee" :class="selectClass">
              <option value="">{{ t('issues.bulk.assignChoose') }}</option>
              <option value="none">{{ t('issues.assign.unassigned') }}</option>
              <option v-for="person in assignees" :key="person.id" :value="person.id">{{ person.email }}</option>
            </select>
          </div>
          <Button type="submit" variant="outline" :disabled="assignSaving || selected.length === 0 || !bulkAssignee">
            {{ t('issues.bulk.assignApply') }}
          </Button>
        </form>
        <form
          v-if="list && list.items.length > 0 && trackerSummary?.enabled && hasRole('member') && !allMatching"
          class="flex flex-wrap items-end gap-3"
          :aria-label="t('trackers.bulk.label')"
          data-testid="bulk-tracker-form"
          @submit.prevent="applyTracker"
        >
          <div v-if="trackerSummary.supportsAttachments" class="flex min-h-9 items-center gap-2">
            <input
              id="bulk-tracker-screenshot"
              v-model="trackerScreenshot"
              type="checkbox"
              class="accent-primary focus-visible:ring-ring size-4 rounded outline-hidden focus-visible:ring-2"
              aria-describedby="bulk-tracker-screenshot-hint"
            />
            <label for="bulk-tracker-screenshot" class="text-sm">{{ t('trackers.issue.screenshot') }}</label>
          </div>
          <p v-if="trackerSummary.supportsAttachments" id="bulk-tracker-screenshot-hint" class="text-muted-foreground basis-full text-xs">
            {{ t('trackers.issue.screenshotHint') }}
          </p>
          <Button type="submit" variant="outline" :disabled="trackerSaving || selected.length === 0" data-testid="bulk-tracker-open">
            {{ t('trackers.bulk.open', { count: selected.length, tracker: t(`trackers.kinds.${trackerSummary.kind}`) }) }}
          </Button>
        </form>
        <p v-if="list && allSelected && morePages" class="flex flex-wrap items-center gap-x-3 gap-y-1 text-sm" data-testid="select-matching">
          <span role="status">
            {{ allMatching ? t(tr('bulk.allMatchingSelected'), list.total) : t(tr('bulk.pageSelected'), list.items.length) }}
          </span>
          <Button
            v-if="allMatching"
            ref="matchingToggle"
            type="button"
            variant="link"
            class="h-auto min-h-6 p-0"
            data-testid="select-page-only"
            @click="choosePageOnly"
          >
            {{ t(tr('bulk.selectPageOnly')) }}
          </Button>
          <Button
            v-else
            ref="matchingToggle"
            type="button"
            variant="link"
            class="h-auto min-h-6 p-0"
            data-testid="select-all-matching"
            @click="chooseAllMatching"
          >
            {{ t(tr('bulk.selectAllMatching'), list.total) }}
          </Button>
        </p>
        <p role="status" :class="bulkFailed ? 'text-destructive text-sm' : 'text-sm'" data-testid="bulk-message">{{ bulkMessage }}</p>

        <div v-if="list && list.items.length > 0" class="rounded-xl border" :aria-busy="loading">
          <Table :label="reviewMode ? t('issues.review.tableLabel') : t('issues.table.label')" data-two-dimensional>
            <TableHeader>
              <TableRow>
                <TableHead scope="col" class="w-10">
                  <label class="inline-flex size-6 cursor-pointer items-center justify-center">
                    <input
                      type="checkbox"
                      class="accent-primary focus-visible:ring-ring size-4 outline-hidden focus-visible:ring-3"
                      :checked="allSelected"
                      :aria-label="t(tr('bulk.selectAll'))"
                      data-testid="select-all"
                      @change="toggleAll"
                    />
                  </label>
                </TableHead>
                <TableHead
                  v-for="column in sortableColumns"
                  :key="column.key"
                  scope="col"
                  :aria-sort="ariaSort(column.key)"
                  :class="column.numeric ? 'text-right' : undefined"
                >
                  <button
                    type="button"
                    class="focus-visible:ring-ring -mx-1 inline-flex min-h-6 items-center gap-1 rounded-sm px-1 font-medium outline-hidden focus-visible:ring-2"
                    :data-testid="`sort-${column.key}`"
                    @click="sortBy(column.key)"
                  >
                    {{ t(column.label) }}
                    <ArrowUpIcon v-if="ariaSort(column.key) === 'ascending'" class="size-3.5" aria-hidden="true" />
                    <ArrowDownIcon v-else-if="ariaSort(column.key) === 'descending'" class="size-3.5" aria-hidden="true" />
                    <ArrowUpDownIcon v-else class="text-muted-foreground size-3.5" aria-hidden="true" />
                  </button>
                </TableHead>
                <TableHead scope="col">{{ t('issues.table.criteria') }}</TableHead>
                <TableHead scope="col">{{ t('issues.table.viewports') }}</TableHead>
                <TableHead scope="col">{{ reviewMode ? t('issues.review.decision') : t('issues.table.status') }}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              <TableRow v-for="item in list.items" :key="item.id" data-testid="issue-row">
                <TableCell>
                  <label class="inline-flex size-6 cursor-pointer items-center justify-center">
                    <input
                      type="checkbox"
                      class="accent-primary focus-visible:ring-ring size-4 outline-hidden focus-visible:ring-3"
                      :checked="selected.includes(item.id)"
                      :aria-label="t('issues.bulk.select', { issue: issueText(item) })"
                      data-testid="select-issue"
                      @change="toggleOne(item.id, $event)"
                    />
                  </label>
                </TableCell>
                <TableCell class="min-w-56 whitespace-normal">
                  <RouterLink
                    :to="{ name: 'issue', params: { issueId: item.id }, query: item.scanId ? { scan: item.scanId } : {} }"
                    class="text-primary font-medium wrap-anywhere underline underline-offset-4"
                  >
                    <span v-if="item.source === 'manual'">{{ item.title }}</span>
                    <span v-else :lang="ruleHelp(item).lang">{{ ruleHelp(item).text }}</span>
                  </RouterLink>
                  <span v-if="item.source === 'manual'" class="mt-1 block text-xs" data-testid="issue-source-manual">
                    {{ item.aiReview ? t('issues.source.aiReview') : item.testSessionId ? t('issues.source.userTest') : t('issues.source.manual') }}
                  </span>
                  <code v-else class="text-muted-foreground mt-1 block text-xs">{{ item.ruleId }}</code>
                </TableCell>
                <TableCell class="text-right tabular-nums" data-testid="issue-row-priority">{{ item.priority?.value ?? '–' }}</TableCell>
                <TableCell>
                  <Badge :variant="item.impact === 'critical' || item.impact === 'serious' ? 'destructive' : 'secondary'">
                    {{ t(`results.impact.${item.impact}`) }}
                  </Badge>
                </TableCell>
                <TableCell class="text-right tabular-nums">{{ item.pageCount }}</TableCell>
                <TableCell class="text-right tabular-nums">{{ item.occurrenceCount }}</TableCell>
                <TableCell class="whitespace-normal">
                  <template v-if="item.criteria.length > 0">
                    <abbr
                      v-for="(criterion, index) in item.criteria"
                      :key="criterion.number"
                      :title="criterion.name"
                      :lang="isRgaaKey(criterion.number) ? fr : undefined"
                      class="no-underline"
                    >{{ criterionLabel(criterion) }}{{ index < item.criteria.length - 1 ? ', ' : '' }}</abbr>
                  </template>
                  <span v-else-if="item.bestPractice">{{ t('issues.table.bestPractice') }}</span>
                  <span v-if="rgaaExtra(item).length > 0" class="block text-xs" data-testid="issue-row-rgaa">
                    {{ rgaaExtra(item).map((number) => t('rgaa.issues.label', { number })).join(', ') }}
                  </span>
                </TableCell>
                <TableCell class="whitespace-normal">
                  {{ item.viewports.map((v) => t(`projects.viewport.${v}`)).join(', ') }}
                </TableCell>
                <TableCell class="whitespace-normal">
                  <Badge v-if="reviewMode" :variant="item.review ? 'outline' : 'secondary'" data-testid="review-decision">
                    {{ t(`issues.review.decisions.${item.review ?? 'pending'}`) }}
                  </Badge>
                  <IssueStatusBadge v-else :status="item.status" :reopened="item.reopenedAt !== null" />
                  <span v-if="item.assignee" class="mt-1 block text-xs wrap-anywhere" data-testid="issue-row-assignee">
                    {{ t('issues.assign.assignedTo', { name: item.assignee.email }) }}
                  </span>
                </TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </div>

        <Dialog v-model:open="confirmOpen">
          <DialogContent class="sm:max-w-md" role="alertdialog" data-testid="bulk-confirm">
            <DialogHeader>
              <DialogTitle>{{ t(tr('bulk.confirm.title'), list?.total ?? 0) }}</DialogTitle>
              <DialogDescription>
                {{ t(tr('bulk.confirm.body'), { count: list?.total ?? 0, value: bulkLabel }, list?.total ?? 0) }}
              </DialogDescription>
            </DialogHeader>
            <Alert v-if="confirmChanged" role="alert" data-testid="bulk-confirm-changed">
              <AlertDescription>{{ t(tr('bulk.confirm.changed'), list?.total ?? 0) }}</AlertDescription>
            </Alert>
            <DialogFooter>
              <Button type="button" variant="outline" data-testid="bulk-confirm-cancel" @click="confirmOpen = false">{{ t('common.cancel') }}</Button>
              <Button type="button" data-testid="bulk-confirm-apply" :disabled="bulkSaving" @click="applyBulk">
                {{ t(tr('bulk.confirm.apply'), list?.total ?? 0) }}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>

        <nav v-if="list && pageCount > 1" :aria-label="t('issues.pagination.label')" class="flex flex-wrap items-center gap-3">
          <Button v-if="list.page > 1" as-child variant="outline">
            <RouterLink :to="pageLink(list.page - 1)" data-testid="previous-page">
              <ChevronLeftIcon aria-hidden="true" />
              {{ t('issues.pagination.previous') }}
            </RouterLink>
          </Button>
          <span class="text-sm" data-testid="page-of">{{ t('issues.pagination.pageOf', { page: list.page, pages: pageCount }) }}</span>
          <Button v-if="list.page < pageCount" as-child variant="outline">
            <RouterLink :to="pageLink(list.page + 1)" data-testid="next-page">
              {{ t('issues.pagination.next') }}
              <ChevronRightIcon aria-hidden="true" />
            </RouterLink>
          </Button>
        </nav>
      </div>
    </template>
  </div>
</template>
