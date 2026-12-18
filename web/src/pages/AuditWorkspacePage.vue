<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon, LockIcon, PencilIcon, PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  auditOutcomes,
  ConflictError,
  findingRetests,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  type AuditEvidence,
  type AuditFinding,
  type AuditOutcome,
  type EvidenceKind,
  type FindingRetest,
  type StepResultValue,
  type Workspace,
  type WorkspaceCriterion,
} from '@/api'
import AuditOutcomeBadge from '@/components/audits/AuditOutcomeBadge.vue'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import FindingForm from '@/components/workspace/FindingForm.vue'
import WorkspaceStep from '@/components/workspace/WorkspaceStep.vue'
import { useAssignees } from '@/composables/useAssignees'
import { selectClass } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'
import { setShortcuts, shortcutsOn, typingIn } from '@/lib/workspace'
import { session } from '@/session'

/**
 * The audit workspace (docs/audit-workspace.md): the sample pages and criteria on the left, the test steps of the chosen
 * criterion on the chosen page in the middle, and what the scan found there with the evidence on the right.
 */
const { t, d, locale } = useLocaleFormats()
const route = useRoute()
const router = useRouter()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const workspace = ref<Workspace | null>(null)
const detail = ref<WorkspaceCriterion | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const announcement = ref('')
const shortcuts = ref(shortcutsOn())
const filter = ref<'all' | 'mine' | 'open' | 'failed'>('all')
const stepRefs = ref<InstanceType<typeof WorkspaceStep>[]>([])
const { assignees, load: loadAssignees } = useAssignees(projectId)

useDocumentTitle(() => (workspace.value ? t('workspace.documentTitle', { name: workspace.value.name }) : undefined))

const criterionNumber = computed(() => {
  const asked = typeof route.query.criterion === 'string' ? route.query.criterion : ''
  return workspace.value?.criteria.some((c) => c.number === asked) ? asked : (workspace.value?.criteria[0]?.number ?? '')
})
const pageUrl = computed(() => {
  const asked = typeof route.query.page === 'string' ? route.query.page : ''
  return workspace.value?.pages.some((p) => p.url === asked) ? asked : ''
})
const locked = computed(() => workspace.value?.locked ?? false)
const me = computed(() => session.user?.email ?? '')

const visibleCriteria = computed(() =>
  (workspace.value?.criteria ?? []).filter((item) => {
    switch (filter.value) {
      case 'mine':
        return item.assignee?.email === me.value || pageAssignedToMe.value
      case 'open':
        return item.outcome === 'notChecked'
      case 'failed':
        return item.outcome === 'fail'
      default:
        return true
    }
  }),
)
const pageAssignedToMe = computed(() => !!pageUrl.value && workspace.value?.pages.find((p) => p.url === pageUrl.value)?.assignee?.email === me.value)
const checkedCount = computed(() => workspace.value?.criteria.filter((c) => c.outcome !== 'notChecked').length ?? 0)

function answered(item: Workspace['criteria'][number]) {
  return item.stepProgress.find((p) => (p.pageUrl ?? '') === pageUrl.value)?.answered ?? 0
}

function pageLabel(url: string | null) {
  if (!url) return t('workspace.wholeCriterion')
  const page = workspace.value?.pages.find((p) => p.url === url)
  return page?.title?.trim() || url
}

function itemLabel(item: { number: string; name: string; clause?: string | null; step?: string | null }) {
  return `${item.step ?? item.clause ?? item.number} ${item.name}`
}

// Loading

let request = 0

async function loadWorkspace() {
  try {
    workspace.value = await api.getWorkspace(projectId.value, auditId.value, locale.value)
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) error.value = 'notFound'
    else if (!(failure instanceof UnauthorizedError)) error.value = 'loadFailed'
  }
}

async function loadDetail() {
  if (!criterionNumber.value) {
    detail.value = null
    return
  }
  const current = ++request
  try {
    const loaded = await api.getWorkspaceCriterion(projectId.value, auditId.value, criterionNumber.value, pageUrl.value || null, locale.value)
    if (current === request) show(loaded)
  } catch (failure) {
    if (current === request && !(failure instanceof UnauthorizedError)) error.value = 'loadFailed'
  }
}

function show(loaded: WorkspaceCriterion) {
  detail.value = loaded
  result.value = { outcome: loaded.result.outcome, note: loaded.result.note ?? '' }
  resultVersion.value = loaded.result.version
  resultConflict.value = null
  resultError.value = ''
}

watch([projectId, auditId, locale], async () => {
  await loadWorkspace()
  await loadDetail()
}, { immediate: true })
watch([criterionNumber, pageUrl], () => void loadDetail())
onMounted(() => void loadAssignees())

/** Moves to another criterion or page, after saving what is typed. */
async function go(query: { criterion?: string; page?: string }) {
  await Promise.all(stepRefs.value.map((step) => step?.flush()))
  await router.replace({ query: { ...route.query, ...query } })
}

async function choose(number: string) {
  await go({ criterion: number })
  await nextTick()
  document.getElementById('workspace-criterion-heading')?.focus()
}

const pageModel = computed({
  get: () => pageUrl.value,
  set: (value: string) => void go({ page: value || undefined }),
})

function stepSaved(_: StepResultValue) {
  void loadWorkspace()
  void refreshSuggested()
}

async function refreshSuggested() {
  // The suggestion and who checked come from the stored steps; reload them without touching what is being typed.
  if (!criterionNumber.value) return
  const loaded = await api.getWorkspaceCriterion(projectId.value, auditId.value, criterionNumber.value, pageUrl.value || null, locale.value)
  if (detail.value && loaded.number === detail.value.number && loaded.pageUrl === detail.value.pageUrl) {
    detail.value = { ...loaded, steps: detail.value.steps }
  }
}

// The result for the page, or for the whole criterion

const result = ref({ outcome: 'notChecked' as string, note: '' })
const resultVersion = ref(0)
const resultConflict = ref<StepResultValue | null>(null)
const resultError = ref('')
const savingResult = ref(false)
const outcomeOptions = computed(() => auditOutcomes.map((value) => ({ value, label: t(`checklist.outcome.${value}`) })))

async function saveResult(version = resultVersion.value) {
  if (!detail.value) return
  resultError.value = ''
  if (result.value.note.trim().length > 4000) {
    resultError.value = t('checklist.criterion.errors.note')
    return
  }
  savingResult.value = true
  try {
    await api.setAuditResult(
      projectId.value,
      auditId.value,
      detail.value.number,
      { pageUrl: pageUrl.value || null, outcome: result.value.outcome as AuditOutcome, note: result.value.note.trim(), version },
      locale.value,
    )
    resultConflict.value = null
    announcement.value = t('workspace.result.saved')
    await Promise.all([loadWorkspace(), refreshDetailKeepingSteps()])
  } catch (failure) {
    if (failure instanceof ConflictError && failure.code === 'conflict') {
      resultConflict.value = (failure.problem.current as StepResultValue | undefined) ?? null
    } else if (failure instanceof ConflictError) {
      resultError.value = t('checklist.criterion.lockedNow')
    } else if (!(failure instanceof UnauthorizedError)) {
      resultError.value = commonErrorMessage(failure, t, 'workspace.saveFailed')
    }
  } finally {
    savingResult.value = false
  }
}

async function refreshDetailKeepingSteps() {
  if (!criterionNumber.value) return
  const loaded = await api.getWorkspaceCriterion(projectId.value, auditId.value, criterionNumber.value, pageUrl.value || null, locale.value)
  const steps = detail.value?.steps
  show(steps ? { ...loaded, steps } : loaded)
}

function useSuggested() {
  if (detail.value && detail.value.suggested !== 'notChecked') result.value.outcome = detail.value.suggested
}

function resultKeepMine() {
  if (resultConflict.value) void saveResult(resultConflict.value.version)
}

function resultUseTheirs() {
  if (!resultConflict.value) return
  result.value = { outcome: resultConflict.value.outcome, note: resultConflict.value.note ?? '' }
  resultVersion.value = resultConflict.value.version
  resultConflict.value = null
}

// Assignments and the second person's confirmation

async function assign(target: { criterion?: string; pageUrl?: string }, userId: string) {
  try {
    await api.assignInAudit(projectId.value, auditId.value, { ...target, userId: userId || null })
    announcement.value = t('workspace.assign.saved')
    await loadWorkspace()
    if (target.criterion) await refreshDetailKeepingSteps()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) toast.error(commonErrorMessage(failure, t, 'workspace.saveFailed'))
  }
}

const criterionAssignee = computed({
  get: () => detail.value?.assignee?.id ?? '',
  set: (value: string) => void assign({ criterion: criterionNumber.value }, value),
})
const pageAssignee = computed({
  get: () => workspace.value?.pages.find((p) => p.url === pageUrl.value)?.assignee?.id ?? '',
  set: (value: string) => void assign({ pageUrl: pageUrl.value }, value),
})

async function review(confirm: boolean) {
  if (!detail.value) return
  try {
    if (confirm) await api.reviewCriterion(projectId.value, auditId.value, detail.value.number)
    else await api.withdrawReview(projectId.value, auditId.value, detail.value.number)
    announcement.value = t(confirm ? 'workspace.review.confirmed' : 'workspace.review.withdrawn')
    await Promise.all([loadWorkspace(), refreshDetailKeepingSteps()])
  } catch (failure) {
    if (failure instanceof ValidationError) toast.error(t('workspace.review.notAllowed'))
    else if (!(failure instanceof UnauthorizedError)) toast.error(commonErrorMessage(failure, t, 'workspace.saveFailed'))
  }
}

// Findings

const adding = ref(false)
const editing = ref<number | null>(null)

async function findingSaved(finding: AuditFinding) {
  adding.value = false
  editing.value = null
  announcement.value = t('workspace.finding.saved', { title: finding.title })
  await Promise.all([loadWorkspace(), refreshDetailKeepingSteps()])
}

async function removeFinding(finding: AuditFinding) {
  if (!window.confirm(t('workspace.finding.confirmRemove', { title: finding.title }))) return
  try {
    await api.deleteFinding(projectId.value, auditId.value, finding.id)
    announcement.value = t('workspace.finding.removed', { title: finding.title })
    await Promise.all([loadWorkspace(), refreshDetailKeepingSteps()])
    await nextTick()
    document.getElementById('findings-heading')?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) toast.error(commonErrorMessage(failure, t, 'workspace.saveFailed'))
  }
}

async function setRetest(finding: AuditFinding, retest: FindingRetest) {
  try {
    await api.retestFinding(projectId.value, auditId.value, finding.id, retest, finding.version)
    announcement.value = t('workspace.retest.saved', { title: finding.title, state: t(`workspace.retest.${retest}`) })
    await refreshDetailKeepingSteps()
  } catch (failure) {
    if (failure instanceof ConflictError && failure.code === 'conflict') {
      toast.error(t('workspace.retest.conflict'))
      await refreshDetailKeepingSteps()
    } else if (!(failure instanceof UnauthorizedError)) {
      toast.error(commonErrorMessage(failure, t, 'workspace.saveFailed'))
    }
  }
}

// Evidence

const evidence = ref<{ kind: EvidenceKind; value: string; note: string; step: string }>({ kind: 'selector', value: '', note: '', step: '' })
const evidenceFile = ref<File | null>(null)
const evidenceError = ref('')
const addingEvidence = ref(false)
const kindOptions = computed(() => (['screenshot', 'url', 'selector'] as const).map((value) => ({ value, label: t(`checklist.evidence.kind.${value}`) })))
const evidenceKind = computed({
  get: () => evidence.value.kind as string,
  set: (value: string) => {
    evidence.value.kind = value as EvidenceKind
    evidenceError.value = ''
  },
})

async function addEvidence() {
  if (!detail.value) return
  evidenceError.value = ''
  if (evidence.value.kind === 'screenshot' ? !evidenceFile.value : !evidence.value.value.trim()) {
    evidenceError.value = t('workspace.evidence.missing')
    return
  }
  addingEvidence.value = true
  try {
    await api.addEvidence(
      projectId.value,
      auditId.value,
      detail.value.number,
      {
        kind: evidence.value.kind,
        value: evidence.value.value.trim(),
        file: evidenceFile.value ?? undefined,
        pageUrl: pageUrl.value || null,
        step: evidence.value.step || null,
        note: evidence.value.note.trim(),
      },
      locale.value,
    )
    evidence.value = { ...evidence.value, value: '', note: '' }
    evidenceFile.value = null
    announcement.value = t('workspace.evidence.added')
    await refreshDetailKeepingSteps()
  } catch (failure) {
    if (failure instanceof ValidationError) evidenceError.value = t('workspace.evidence.invalid')
    else if (!(failure instanceof UnauthorizedError)) evidenceError.value = commonErrorMessage(failure, t, 'workspace.saveFailed')
  } finally {
    addingEvidence.value = false
  }
}

async function removeEvidence(item: AuditEvidence) {
  try {
    await api.deleteEvidence(projectId.value, auditId.value, item.id)
    announcement.value = t('workspace.evidence.removed')
    await refreshDetailKeepingSteps()
    await nextTick()
    document.getElementById('evidence-heading')?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) toast.error(commonErrorMessage(failure, t, 'workspace.saveFailed'))
  }
}

function stepNumber(step: string | null | undefined) {
  const index = detail.value?.steps.findIndex((s) => s.id === step) ?? -1
  return index >= 0 ? t('workspace.step.heading', { number: index + 1 }) : t('workspace.evidence.ofResult')
}

// Keyboard shortcuts: single keys, off until turned on, and never while typing (WCAG 2.1.4).

function toggleShortcuts(event: Event) {
  shortcuts.value = (event.target as HTMLInputElement).checked
  setShortcuts(shortcuts.value)
}

function onKey(event: KeyboardEvent) {
  if (!shortcuts.value || event.ctrlKey || event.metaKey || event.altKey || typingIn(event.target)) return
  const items = visibleCriteria.value
  const index = items.findIndex((c) => c.number === criterionNumber.value)
  const pages = ['', ...(workspace.value?.pages.map((p) => p.url) ?? [])]
  const pageIndex = pages.indexOf(pageUrl.value)
  let handled = true
  switch (event.key) {
    case 'j':
      if (index < items.length - 1) void choose(items[index + 1]!.number)
      break
    case 'k':
      if (index > 0) void choose(items[index - 1]!.number)
      break
    case 'n':
      if (pageIndex < pages.length - 1) void go({ page: pages[pageIndex + 1] || undefined })
      break
    case 'p':
      if (pageIndex > 0) void go({ page: pages[pageIndex - 1] || undefined })
      break
    default:
      handled = false
  }
  if (handled) event.preventDefault()
}

onMounted(() => window.addEventListener('keydown', onKey))
onBeforeUnmount(() => window.removeEventListener('keydown', onKey))

function dateTime(value: string) {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('workspace.backToAudit') }}
    </RouterLink>

    <div class="grid min-w-0 gap-2">
      <PageHeading>{{ workspace ? t('workspace.title', { name: workspace.name }) : t('workspace.titleLoading') }}</PageHeading>
      <p v-if="workspace" class="text-sm" data-testid="workspace-summary">
        {{ t('workspace.progress', { checked: checkedCount, total: workspace.criteria.length }) }}
        <template v-if="workspace.round > 1"> · {{ t('workspace.round', { round: workspace.round }) }}</template>
        <template v-if="workspace.requireSecondReview"> · {{ t('workspace.secondReviewOn') }}</template>
      </p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('workspace.notFound') : t('workspace.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!workspace && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <p role="status" class="sr-only" data-testid="workspace-announcement">{{ announcement }}</p>

    <template v-if="workspace">
      <p v-if="locked" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="workspace-locked">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>{{ t('workspace.locked') }}</span>
      </p>

      <details class="max-w-3xl rounded-md border p-3 text-sm" data-testid="workspace-shortcuts">
        <summary class="min-h-6 cursor-pointer font-medium">{{ t('workspace.shortcuts.heading') }}</summary>
        <div class="mt-2 grid gap-2">
          <label class="flex min-h-6 items-center gap-2">
            <input type="checkbox" class="size-4" :checked="shortcuts" data-testid="shortcuts-toggle" @change="toggleShortcuts" />
            {{ t('workspace.shortcuts.toggle') }}
          </label>
          <p class="text-muted-foreground">{{ t('workspace.shortcuts.hint') }}</p>
          <ul class="grid gap-1">
            <li><kbd class="bg-muted rounded px-1">j</kbd> / <kbd class="bg-muted rounded px-1">k</kbd> {{ t('workspace.shortcuts.criteria') }}</li>
            <li><kbd class="bg-muted rounded px-1">n</kbd> / <kbd class="bg-muted rounded px-1">p</kbd> {{ t('workspace.shortcuts.pages') }}</li>
          </ul>
        </div>
      </details>

      <div class="grid grid-cols-1 gap-6 xl:grid-cols-[17rem_minmax(0,1fr)_20rem]">
        <!-- Pages and criteria -->
        <aside aria-labelledby="navigator-heading" class="grid content-start gap-4" data-testid="workspace-navigator">
          <h2 id="navigator-heading" class="text-lg font-semibold">{{ t('workspace.navigator') }}</h2>
          <FormField id="workspace-page" v-slot="field" :label="t('workspace.page')">
            <select v-bind="field" v-model="pageModel" :class="selectClass" data-testid="workspace-page">
              <option value="">{{ t('workspace.wholeCriterion') }}</option>
              <option v-for="page in workspace.pages" :key="page.url" :value="page.url">
                {{ page.title?.trim() || page.url }}{{ page.assignee ? ` (${page.assignee.email})` : '' }}
              </option>
            </select>
          </FormField>
          <FormField v-if="pageUrl && !locked" id="workspace-page-assignee" v-slot="field" :label="t('workspace.assign.page')">
            <select v-bind="field" v-model="pageAssignee" :class="selectClass" data-testid="page-assignee">
              <option value="">{{ t('workspace.assign.nobody') }}</option>
              <option v-for="person in assignees" :key="person.id" :value="person.id">{{ person.email }}</option>
            </select>
          </FormField>
          <FormField id="workspace-filter" v-slot="field" :label="t('workspace.filter.label')">
            <select v-bind="field" v-model="filter" :class="selectClass" data-testid="workspace-filter">
              <option v-for="option in ['all', 'mine', 'open', 'failed']" :key="option" :value="option">{{ t(`workspace.filter.${option}`) }}</option>
            </select>
          </FormField>
          <nav :aria-label="t('workspace.criteria')">
            <p v-if="visibleCriteria.length === 0" class="text-muted-foreground text-sm">{{ t('workspace.filter.none') }}</p>
            <ul class="grid max-h-[36rem] gap-1 overflow-y-auto pr-1">
              <li v-for="item in visibleCriteria" :key="item.number">
                <RouterLink
                  :to="{ query: { ...route.query, criterion: item.number } }"
                  :aria-current="item.number === criterionNumber ? 'true' : undefined"
                  class="hover:bg-muted focus-visible:ring-ring grid min-h-6 gap-0.5 rounded-md px-2 py-1.5 text-sm outline-hidden focus-visible:ring-2"
                  :class="item.number === criterionNumber ? 'bg-muted font-medium' : ''"
                  data-testid="workspace-criterion-link"
                  @click.prevent="choose(item.number)"
                >
                  <span>{{ itemLabel(item) }}</span>
                  <span class="text-muted-foreground text-xs">
                    {{ t(`checklist.outcome.${item.outcome}`) }}
                    <template v-if="item.steps > 0"> · {{ t('workspace.stepsAnswered', { answered: answered(item), total: item.steps }) }}</template>
                    <template v-if="item.findings > 0"> · {{ t('workspace.findingCount', item.findings) }}</template>
                    <template v-if="item.assignee"> · {{ item.assignee.email }}</template>
                  </span>
                </RouterLink>
              </li>
            </ul>
          </nav>
        </aside>

        <!-- Steps, result, confirmation and findings -->
        <section v-if="detail" aria-labelledby="workspace-criterion-heading" class="grid min-w-0 content-start gap-6" data-testid="workspace-steps">
          <div class="grid gap-2">
            <h2 id="workspace-criterion-heading" class="text-xl font-semibold" tabindex="-1">{{ itemLabel(detail) }}</h2>
            <p class="flex flex-wrap items-center gap-2 text-sm">
              <span v-if="detail.level">{{ t('checklist.item.level', { level: detail.level }) }} ·</span>
              <span>{{ pageLabel(detail.pageUrl) }} ·</span>
              <span>{{ t('checklist.criterion.overall') }}:</span>
              <AuditOutcomeBadge :outcome="detail.outcome" />
            </p>
            <a
              v-if="detail.understandingUrl"
              :href="detail.understandingUrl"
              target="_blank"
              rel="noopener noreferrer"
              class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
              lang="en"
            >
              {{ t('checklist.criterion.understanding', { number: detail.wcag }) }}
              <span class="sr-only">{{ t('results.newTab') }}</span>
              <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
            </a>
            <FormField v-if="!locked" id="workspace-criterion-assignee" v-slot="field" :label="t('workspace.assign.criterion')">
              <select v-bind="field" v-model="criterionAssignee" :class="selectClass" class="sm:max-w-xs" data-testid="criterion-assignee">
                <option value="">{{ t('workspace.assign.nobody') }}</option>
                <option v-for="person in assignees" :key="person.id" :value="person.id">{{ person.email }}</option>
              </select>
            </FormField>
            <p v-else-if="detail.assignee" class="text-sm">{{ t('workspace.assign.criterion') }}: {{ detail.assignee.email }}</p>
            <p v-if="detail.checkedBy.length > 0" class="text-muted-foreground text-sm">{{ t('workspace.checkedBy', { people: detail.checkedBy.join(', ') }) }}</p>
          </div>

          <section aria-labelledby="steps-heading" class="grid gap-3">
            <h3 id="steps-heading" class="text-lg font-semibold">{{ t('workspace.stepsHeading') }}</h3>
            <p v-if="detail.steps.length === 0" class="text-sm">{{ t('workspace.noSteps') }}</p>
            <ol v-else class="grid gap-3">
              <WorkspaceStep
                v-for="(step, index) in detail.steps"
                :key="`${detail.number}|${detail.pageUrl}|${step.id}`"
                ref="stepRefs"
                :project-id="projectId"
                :audit-id="auditId"
                :criterion="detail.number"
                :wcag="detail.wcag"
                :step="step"
                :position="index + 1"
                :page-url="detail.pageUrl"
                :locked="locked"
                @saved="stepSaved"
                @announce="(message) => (announcement = message)"
              />
            </ol>
          </section>

          <section aria-labelledby="result-heading" class="grid gap-3" data-testid="workspace-result">
            <h3 id="result-heading" class="text-lg font-semibold">
              {{ detail.pageUrl ? t('workspace.result.pageHeading') : t('workspace.result.wholeHeading') }}
            </h3>
            <p v-if="detail.suggested !== 'notChecked'" class="text-sm" data-testid="workspace-suggested">
              {{ t('workspace.result.suggested', { outcome: t(`checklist.outcome.${detail.suggested}`) }) }}
            </p>
            <form v-if="!locked" class="grid gap-3" novalidate @submit.prevent="saveResult()">
              <ChoiceGroup id="workspace-result-outcome" v-model="result.outcome" type="radio" :legend="t('checklist.criterion.result')" :options="outcomeOptions" />
              <FormField id="workspace-result-note" v-slot="field" :label="t('checklist.criterion.note')">
                <Textarea v-bind="field" v-model="result.note" maxlength="4000" rows="2" class="font-sans" />
              </FormField>
              <Alert v-if="resultError" variant="destructive" role="alert"><AlertDescription>{{ resultError }}</AlertDescription></Alert>
              <Alert v-if="resultConflict" variant="destructive" role="alert" data-testid="result-conflict">
                <AlertDescription class="grid gap-2">
                  <p>{{ t('workspace.conflict.text', { user: resultConflict.updatedBy ?? t('checklist.unknownUser') }) }}</p>
                  <p>
                    <span class="font-medium">{{ t('workspace.conflict.theirs') }}:</span> {{ t(`checklist.outcome.${resultConflict.outcome}`)
                    }}<template v-if="resultConflict.note"> – {{ resultConflict.note }}</template>
                  </p>
                  <div class="flex flex-wrap gap-2">
                    <Button type="button" variant="outline" @click="resultKeepMine">{{ t('workspace.conflict.keepMine') }}</Button>
                    <Button type="button" variant="outline" @click="resultUseTheirs">{{ t('workspace.conflict.useTheirs') }}</Button>
                  </div>
                </AlertDescription>
              </Alert>
              <div class="flex flex-wrap gap-2">
                <Button
                  v-if="detail.suggested !== 'notChecked' && result.outcome !== detail.suggested"
                  type="button"
                  variant="outline"
                  class="w-full sm:w-fit"
                  data-testid="use-suggested"
                  @click="useSuggested"
                >
                  {{ t('workspace.result.useSuggested') }}
                </Button>
                <Button type="submit" class="w-full sm:w-fit" :disabled="savingResult" data-testid="result-save">
                  {{ savingResult ? t('workspace.saving') : t('checklist.criterion.save') }}
                </Button>
              </div>
            </form>
            <div v-else class="grid gap-1 text-sm">
              <p>{{ t('checklist.criterion.result') }}: {{ t(`checklist.outcome.${detail.result.outcome}`) }}</p>
              <p v-if="detail.result.note" class="whitespace-pre-wrap">{{ detail.result.note }}</p>
            </div>
          </section>

          <section v-if="detail.review.required || detail.review.reviewedBy" aria-labelledby="review-heading" class="grid gap-2" data-testid="workspace-review">
            <h3 id="review-heading" class="text-lg font-semibold">{{ t('workspace.review.heading') }}</h3>
            <p v-if="detail.review.reviewedBy && detail.review.reviewedAt" class="text-sm">
              {{ t('workspace.review.by', { user: detail.review.reviewedBy, date: dateTime(detail.review.reviewedAt) }) }}
            </p>
            <p v-else class="text-sm">{{ t(`workspace.review.reason.${detail.review.reason ?? 'open'}`) }}</p>
            <div v-if="!locked" class="flex flex-wrap gap-2">
              <Button v-if="detail.review.canReview" type="button" class="w-full sm:w-fit" data-testid="review-confirm" @click="review(true)">
                {{ t('workspace.review.confirm') }}
              </Button>
              <Button v-if="detail.review.reviewedBy" type="button" variant="outline" class="w-full sm:w-fit" @click="review(false)">
                {{ t('workspace.review.withdraw') }}
              </Button>
            </div>
          </section>

          <section aria-labelledby="findings-heading" class="grid gap-3" data-testid="workspace-findings">
            <h3 id="findings-heading" class="text-lg font-semibold" tabindex="-1">{{ t('workspace.finding.heading') }}</h3>
            <p v-if="detail.findings.length === 0" class="text-muted-foreground text-sm">{{ t('workspace.finding.empty') }}</p>
            <ul v-else class="grid gap-3">
              <li v-for="finding in detail.findings" :key="finding.id" class="grid gap-2 rounded-md border p-3 text-sm" data-testid="workspace-finding">
                <template v-if="editing === finding.id">
                  <FindingForm
                    :project-id="projectId"
                    :audit-id="auditId"
                    :criterion="detail.number"
                    :pages="workspace.pages"
                    :finding="finding"
                    :id-prefix="`finding-${finding.id}`"
                    @saved="findingSaved"
                    @cancel="editing = null"
                  />
                </template>
                <template v-else>
                  <p class="font-medium">{{ finding.title }}</p>
                  <dl class="grid gap-1">
                    <div><dt class="inline font-medium">{{ t('workspace.finding.severity') }}:</dt> <dd class="inline">{{ t(`results.impact.${finding.severity}`) }}</dd></div>
                    <div v-if="finding.affectedUsers.length > 0">
                      <dt class="inline font-medium">{{ t('workspace.finding.users') }}:</dt>
                      <dd class="inline">{{ finding.affectedUsers.map((u) => t(`workspace.users.${u}`)).join(', ') }}</dd>
                    </div>
                    <div>
                      <dt class="inline font-medium">{{ t('workspace.finding.pages') }}:</dt>
                      <dd class="inline break-all">{{ finding.pages.length === 0 ? t('workspace.finding.wholeSite') : finding.pages.map(pageLabel).join(', ') }}</dd>
                    </div>
                    <div v-if="finding.stepsToReproduce">
                      <dt class="font-medium">{{ t('workspace.finding.steps') }}</dt>
                      <dd class="whitespace-pre-wrap">{{ finding.stepsToReproduce }}</dd>
                    </div>
                    <div v-if="finding.recommendation">
                      <dt class="font-medium">{{ t('workspace.finding.recommendation') }}</dt>
                      <dd class="whitespace-pre-wrap">{{ finding.recommendation }}</dd>
                    </div>
                  </dl>
                  <div v-if="finding.retest" class="grid gap-1">
                    <label :for="`retest-${finding.id}`" class="font-medium">{{ t('workspace.retest.label', { title: finding.title }) }}</label>
                    <select
                      :id="`retest-${finding.id}`"
                      :value="finding.retest"
                      :disabled="locked"
                      :class="selectClass"
                      class="sm:max-w-xs"
                      data-testid="finding-retest"
                      @change="setRetest(finding, ($event.target as HTMLSelectElement).value as FindingRetest)"
                    >
                      <option v-for="state in findingRetests" :key="state" :value="state">{{ t(`workspace.retest.${state}`) }}</option>
                    </select>
                  </div>
                  <div v-if="!locked" class="flex flex-wrap gap-2">
                    <Button type="button" variant="outline" class="w-full sm:w-fit" @click="editing = finding.id">
                      <PencilIcon aria-hidden="true" />
                      {{ t('workspace.finding.edit') }}<span class="sr-only">: {{ finding.title }}</span>
                    </Button>
                    <Button type="button" variant="outline" class="w-full sm:w-fit" @click="removeFinding(finding)">
                      <Trash2Icon aria-hidden="true" />
                      {{ t('workspace.finding.remove') }}<span class="sr-only">: {{ finding.title }}</span>
                    </Button>
                  </div>
                </template>
              </li>
            </ul>
            <template v-if="!locked">
              <Button v-if="!adding" type="button" variant="outline" class="w-full sm:w-fit" data-testid="finding-new" @click="adding = true">
                <PlusIcon aria-hidden="true" />
                {{ t('workspace.finding.new') }}
              </Button>
              <div v-else class="grid gap-3 rounded-md border p-3">
                <h4 class="font-medium">{{ t('workspace.finding.new') }}</h4>
                <FindingForm
                  :project-id="projectId"
                  :audit-id="auditId"
                  :criterion="detail.number"
                  :pages="workspace.pages"
                  :page-url="detail.pageUrl"
                  id-prefix="finding-new"
                  @saved="findingSaved"
                />
                <Button type="button" variant="outline" class="w-full sm:w-fit" @click="adding = false">{{ t('common.cancel') }}</Button>
              </div>
            </template>
          </section>
        </section>

        <!-- What the scan found, and the evidence -->
        <aside v-if="detail" aria-labelledby="context-heading" class="grid min-w-0 content-start gap-6" data-testid="workspace-context">
          <h2 id="context-heading" class="sr-only">{{ t('workspace.context') }}</h2>
          <section aria-labelledby="automated-heading" class="grid gap-2" data-testid="workspace-automated">
            <h3 id="automated-heading" class="text-lg font-semibold">{{ t('workspace.automated.heading') }}</h3>
            <template v-if="detail.automated.scanId && detail.automated.scanCreatedAt">
              <p class="text-sm">
                {{ t('checklist.criterion.automatedScan', { date: dateTime(detail.automated.scanCreatedAt) }) }}
                {{ t('workspace.automated.counts', { failures: detail.automated.violations, review: detail.automated.needsReview }) }}
              </p>
              <ul v-if="detail.automated.issues.length > 0" class="grid gap-1 text-sm">
                <li v-for="issue in detail.automated.issues" :key="issue.id">
                  <RouterLink :to="{ name: 'issue', params: { issueId: issue.id } }" class="text-primary underline underline-offset-4" lang="en">
                    {{ issue.help }}
                  </RouterLink>
                  ({{ issue.violation ? t('checklist.criterion.failure') : t('checklist.criterion.toReview') }})
                </li>
              </ul>
              <p v-else class="text-muted-foreground text-sm">{{ t('workspace.automated.none') }}</p>
            </template>
            <p v-else class="text-sm">{{ t('checklist.noScan') }}</p>
          </section>

          <section aria-labelledby="evidence-heading" class="grid gap-3" data-testid="workspace-evidence">
            <h3 id="evidence-heading" class="text-lg font-semibold" tabindex="-1">{{ t('checklist.evidence.heading') }}</h3>
            <p v-if="detail.evidence.length === 0" class="text-muted-foreground text-sm">{{ t('checklist.evidence.empty') }}</p>
            <ul v-else class="grid gap-2">
              <li v-for="item in detail.evidence" :key="item.id" class="grid gap-1 rounded-md border p-2 text-sm" data-testid="workspace-evidence-item">
                <p class="font-medium">{{ t(`checklist.evidence.kind.${item.kind}`) }} · {{ stepNumber(item.step) }}</p>
                <a
                  v-if="item.kind === 'screenshot' || item.kind === 'url'"
                  :href="item.kind === 'url' ? item.value : api.evidenceFileUrl(projectId, auditId, item.id)"
                  target="_blank"
                  rel="noopener noreferrer"
                  class="text-primary inline-flex min-h-6 w-fit items-center gap-1 break-all underline underline-offset-4"
                >
                  {{ item.kind === 'url' ? item.value : t('checklist.evidence.open', { name: item.value }) }}
                  <span class="sr-only">{{ t('results.newTab') }}</span>
                  <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
                </a>
                <code v-else class="bg-muted w-fit rounded px-1.5 py-0.5 text-xs break-all">{{ item.value }}</code>
                <p v-if="item.note" class="whitespace-pre-wrap">{{ item.note }}</p>
                <Button v-if="!locked" type="button" variant="outline" class="w-full sm:w-fit" @click="removeEvidence(item)">
                  <Trash2Icon aria-hidden="true" />
                  {{ t('checklist.evidence.remove') }}<span class="sr-only">: {{ item.value }}</span>
                </Button>
              </li>
            </ul>
            <form v-if="!locked" class="grid gap-3" novalidate aria-labelledby="evidence-add-heading" @submit.prevent="addEvidence">
              <h4 id="evidence-add-heading" class="font-medium">{{ t('checklist.evidence.addHeading') }}</h4>
              <ChoiceGroup id="workspace-evidence-kind" v-model="evidenceKind" type="radio" :legend="t('checklist.evidence.kindLegend')" :options="kindOptions" />
              <FormField id="workspace-evidence-step" v-slot="field" :label="t('workspace.evidence.step')">
                <select v-bind="field" v-model="evidence.step" :class="selectClass">
                  <option value="">{{ t('workspace.evidence.ofResult') }}</option>
                  <option v-for="(step, index) in detail.steps" :key="step.id" :value="step.id">{{ t('workspace.step.heading', { number: index + 1 }) }}</option>
                </select>
              </FormField>
              <FormField v-if="evidence.kind === 'screenshot'" id="workspace-evidence-file" v-slot="field" :label="t('checklist.evidence.file')" :hint="t('checklist.evidence.fileHint')">
                <input
                  v-bind="field"
                  type="file"
                  accept="image/png,image/jpeg,image/webp"
                  class="border-input focus-visible:ring-ring file:bg-secondary file:text-secondary-foreground min-h-9 w-full rounded-md border px-2 py-1.5 text-sm outline-hidden file:mr-3 file:rounded file:border-0 file:px-2 file:py-1 focus-visible:ring-2"
                  @change="evidenceFile = ($event.target as HTMLInputElement).files?.[0] ?? null"
                />
              </FormField>
              <FormField
                v-else
                id="workspace-evidence-value"
                v-slot="field"
                :label="evidence.kind === 'url' ? t('checklist.evidence.url') : t('checklist.evidence.selector')"
              >
                <Input v-bind="field" v-model="evidence.value" :type="evidence.kind === 'url' ? 'url' : 'text'" autocomplete="off" maxlength="2000" class="h-9" />
              </FormField>
              <FormField id="workspace-evidence-note" v-slot="field" :label="t('checklist.evidence.note')">
                <Input v-bind="field" v-model="evidence.note" autocomplete="off" maxlength="1000" class="h-9" />
              </FormField>
              <Alert v-if="evidenceError" variant="destructive" role="alert"><AlertDescription>{{ evidenceError }}</AlertDescription></Alert>
              <Button type="submit" variant="outline" class="w-full sm:w-fit" :disabled="addingEvidence">
                <PlusIcon aria-hidden="true" />
                {{ addingEvidence ? t('checklist.evidence.adding') : t('checklist.evidence.add') }}
              </Button>
            </form>
          </section>
        </aside>
      </div>
    </template>
  </div>
</template>
