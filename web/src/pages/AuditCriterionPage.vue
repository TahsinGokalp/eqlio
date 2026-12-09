<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon, LockIcon, PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  auditOutcomes,
  ConflictError,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  type AuditEvidence,
  type AuditOutcome,
  type CriterionResult,
  type EvidenceKind,
  type Impact,
} from '@/api'
import AuditItemTitle from '@/components/audits/AuditItemTitle.vue'
import AuditOutcomeBadge from '@/components/audits/AuditOutcomeBadge.vue'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { selectClass } from '@/lib/audits'
import { isManualClause, itemTitle } from '@/lib/en301549'
import { findRgaa, frenchLang, rgaa, rgaaTextParts, rgaaTopic } from '@/lib/rgaa'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'

/** One criterion of an audit: how to check it, what the scan found, the results, evidence, issues and history. */
const { t, te, d, locale } = useLocaleFormats()
const route = useRoute()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const number = computed(() => String(route.params.criterion))
const criterion = ref<CriterionResult | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const announcement = ref('')
useDocumentTitle(() => (criterion.value ? itemTitle(criterion.value) : undefined))

const guideKey = computed(() => `auditGuide.c${number.value.replaceAll('.', '_')}`)
/** For an audit under the RGAA, the criterion's tests and the WCAG criteria it maps to, in French as published. */
const rgaaCriterion = computed(() => (criterion.value ? findRgaa(criterion.value.number) : undefined))
const rgaaTopicOf = computed(() => (criterion.value ? rgaaTopic(criterion.value.number) : undefined))
const fr = computed(() => frenchLang(locale.value))
const impacts: Impact[] = ['critical', 'serious', 'moderate', 'minor']
const locked = computed(() => criterion.value?.locked ?? false)

// The result of the whole criterion

const own = ref({ outcome: 'notChecked' as string, note: '' })
const ownError = ref('')
const ownNoteError = ref('')
const savingOwn = ref(false)
const outcomeOptions = computed(() => auditOutcomes.map((value) => ({ value, label: t(`checklist.outcome.${value}`) })))

// Page results, by address

const pageForms = ref<Record<string, { outcome: AuditOutcome; note: string; error: string; saving: boolean }>>({})

// Evidence

const evidenceForm = ref<{ kind: EvidenceKind; pageUrl: string; value: string; note: string }>({ kind: 'screenshot', pageUrl: '', value: '', note: '' })
const evidenceFile = ref<File | null>(null)
const evidenceErrors = ref<Partial<Record<'file' | 'value' | 'note', string>>>({})
const evidenceError = ref('')
const addingEvidence = ref(false)
const fileInput = ref<HTMLInputElement | null>(null)
const kindOptions = computed(() => (['screenshot', 'url', 'selector'] as const).map((value) => ({ value, label: t(`checklist.evidence.kind.${value}`) })))
const evidenceKind = computed({
  get: () => evidenceForm.value.kind as string,
  set: (value: string) => {
    evidenceForm.value.kind = value as EvidenceKind
    evidenceErrors.value = {}
  },
})

// Issues

const issueForm = ref<{ title: string; pageUrl: string; selector: string; impact: Impact; note: string }>({
  title: '',
  pageUrl: '',
  selector: '',
  impact: 'serious',
  note: '',
})
const issueErrors = ref<Partial<Record<'title' | 'selector' | 'note', string>>>({})
const issueError = ref('')
const creatingIssue = ref(false)
/** Pages an issue can name: those the criterion failed on, or every page when it failed as a whole. */
const issuePages = computed(() =>
  (criterion.value?.pages ?? []).filter((page) => criterion.value?.own.outcome === 'fail' || page.result.outcome === 'fail'),
)

function show(loaded: CriterionResult) {
  criterion.value = loaded
  own.value = { outcome: loaded.own.outcome, note: loaded.own.note ?? '' }
  pageForms.value = Object.fromEntries(
    loaded.pages.map((page) => [page.url, { outcome: page.result.outcome, note: page.result.note ?? '', error: '', saving: false }]),
  )
  if (issueForm.value.pageUrl && !issuePages.value.some((page) => page.url === issueForm.value.pageUrl)) {
    issueForm.value.pageUrl = ''
  }
}

let request = 0

async function load() {
  const current = ++request
  try {
    const loaded = await api.getAuditCriterion(projectId.value, auditId.value, number.value, locale.value)
    if (current === request) {
      show(loaded)
      error.value = null
    }
  } catch (failure) {
    if (current !== request) {
      return
    }
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
      criterion.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId, number, locale], load, { immediate: true })

/** Failures that mean the audit was locked in the meantime: shown in words, and the page reloaded. */
function failureMessage(failure: unknown, fallback: string) {
  if (failure instanceof ConflictError) {
    void load()
    return t('checklist.criterion.lockedNow')
  }
  return commonErrorMessage(failure, t, fallback)
}

async function saveOwn() {
  ownError.value = ''
  ownNoteError.value = ''
  if (own.value.note.trim().length > 4000) {
    ownNoteError.value = t('checklist.criterion.errors.note')
    await nextTick()
    document.getElementById('own-note')?.focus()
    return
  }
  savingOwn.value = true
  try {
    show(
      await api.setAuditResult(
        projectId.value,
        auditId.value,
        number.value,
        { pageUrl: null, outcome: own.value.outcome as AuditOutcome, note: own.value.note.trim() },
        locale.value,
      ),
    )
    toast.success(t('checklist.criterion.saved'))
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      ownError.value = failureMessage(failure, 'checklist.criterion.saveFailed')
    }
  } finally {
    savingOwn.value = false
  }
}

async function savePage(url: string) {
  const form = pageForms.value[url]
  if (!form) {
    return
  }
  form.error = ''
  if (form.note.trim().length > 4000) {
    form.error = t('checklist.criterion.errors.note')
    return
  }
  form.saving = true
  try {
    show(await api.setAuditResult(projectId.value, auditId.value, number.value, { pageUrl: url, outcome: form.outcome, note: form.note.trim() }, locale.value))
    announcement.value = t('checklist.criterion.pageSaved', { page: pageLabel(url) })
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      form.error = failureMessage(failure, 'checklist.criterion.saveFailed')
    }
  } finally {
    const after = pageForms.value[url]
    if (after) {
      after.saving = false
    }
  }
}

function chooseFile(event: Event) {
  evidenceFile.value = (event.target as HTMLInputElement).files?.[0] ?? null
}

async function addEvidence() {
  evidenceErrors.value = {}
  evidenceError.value = ''
  const form = evidenceForm.value
  if (form.kind === 'screenshot') {
    if (!evidenceFile.value) {
      evidenceErrors.value.file = t('checklist.evidence.errors.file')
    } else if (!['image/png', 'image/jpeg', 'image/webp'].includes(evidenceFile.value.type)) {
      evidenceErrors.value.file = t('checklist.evidence.errors.type')
    } else if (evidenceFile.value.size > 10 * 1024 * 1024) {
      evidenceErrors.value.file = t('checklist.evidence.errors.size')
    }
  } else if (form.kind === 'url') {
    if (!/^https?:\/\/\S+$/i.test(form.value.trim())) {
      evidenceErrors.value.value = t('checklist.evidence.errors.url')
    }
  } else if (!form.value.trim() || form.value.trim().length > 2000) {
    evidenceErrors.value.value = t('checklist.evidence.errors.selector')
  }
  if (form.note.trim().length > 1000) {
    evidenceErrors.value.note = t('checklist.evidence.errors.note')
  }
  if (await focusFirst(evidenceErrors.value, ['file', 'value', 'note'], 'evidence')) {
    return
  }

  addingEvidence.value = true
  try {
    show(
      await api.addEvidence(
        projectId.value,
        auditId.value,
        number.value,
        {
          kind: form.kind,
          value: form.kind === 'screenshot' ? undefined : form.value.trim(),
          file: form.kind === 'screenshot' ? (evidenceFile.value ?? undefined) : undefined,
          pageUrl: form.pageUrl || null,
          note: form.note.trim(),
        },
        locale.value,
      ),
    )
    evidenceForm.value = { kind: form.kind, pageUrl: form.pageUrl, value: '', note: '' }
    evidenceFile.value = null
    if (fileInput.value) {
      fileInput.value.value = ''
    }
    toast.success(t('checklist.evidence.added'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      if (failure.has('file')) evidenceErrors.value.file = t('checklist.evidence.errors.type')
      if (failure.has('value')) evidenceErrors.value.value = t(form.kind === 'url' ? 'checklist.evidence.errors.url' : 'checklist.evidence.errors.selector')
      if (failure.has('kind')) evidenceError.value = t('checklist.evidence.errors.tooMany')
    }
    if (!(await focusFirst(evidenceErrors.value, ['file', 'value', 'note'], 'evidence')) && !evidenceError.value && !(failure instanceof UnauthorizedError)) {
      evidenceError.value = failureMessage(failure, 'checklist.evidence.addFailed')
    }
  } finally {
    addingEvidence.value = false
  }
}

async function removeEvidence(item: AuditEvidence) {
  evidenceError.value = ''
  try {
    await api.deleteEvidence(projectId.value, auditId.value, item.id)
    announcement.value = t('checklist.evidence.removed', { evidence: item.value })
    await load()
    await nextTick()
    document.getElementById('evidence-heading')?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      evidenceError.value = failureMessage(failure, 'checklist.evidence.removeFailed')
    }
  }
}

async function createIssue() {
  issueErrors.value = {}
  issueError.value = ''
  const form = issueForm.value
  if (!form.title.trim() || form.title.trim().length > 300) {
    issueErrors.value.title = t('checklist.issues.errors.title')
  }
  if (form.selector.trim().length > 2000) {
    issueErrors.value.selector = t('checklist.issues.errors.selector')
  }
  if (form.note.trim().length > 2000) {
    issueErrors.value.note = t('checklist.issues.errors.note')
  }
  if (await focusFirst(issueErrors.value, ['title', 'selector', 'note'], 'issue')) {
    return
  }
  creatingIssue.value = true
  try {
    const created = await api.createManualIssue(projectId.value, auditId.value, number.value, {
      title: form.title.trim(),
      pageUrl: form.pageUrl || null,
      selector: form.selector.trim(),
      impact: form.impact,
      note: form.note.trim(),
    })
    issueForm.value = { title: '', pageUrl: form.pageUrl, selector: '', impact: form.impact, note: '' }
    await load()
    toast.success(t('checklist.issues.created', { title: created.title }))
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      issueError.value = failure instanceof ValidationError && failure.has('outcome')
        ? t('checklist.issues.errors.notFailed')
        : commonErrorMessage(failure, t, 'checklist.issues.createFailed')
    }
  } finally {
    creatingIssue.value = false
  }
}

async function focusFirst(errors: Record<string, string | undefined>, order: string[], prefix: string) {
  const field = order.find((name) => errors[name])
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(`${prefix}-${field}`)?.focus()
  return true
}

function pageLabel(url: string | null) {
  if (!url) {
    return t('checklist.criterion.wholeCriterion')
  }
  const page = criterion.value?.pages.find((p) => p.url === url)
  return page?.title?.trim() || url
}

function dateTime(value: string) {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

function counts(automated: { violations: number; needsReview: number }) {
  return t('checklist.item.findings', {
    failures: t('checklist.item.failures', automated.violations),
    review: t('checklist.item.toReview', automated.needsReview),
  })
}

function setBy(result: { updatedBy: string | null; updatedAt: string | null }) {
  return result.updatedAt ? t('checklist.item.updated', { date: dateTime(result.updatedAt), user: result.updatedBy ?? t('checklist.unknownUser') }) : ''
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit-checklist', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('checklist.backToChecklist') }}
    </RouterLink>

    <div class="grid min-w-0 gap-2">
      <PageHeading>
        <AuditItemTitle v-if="criterion" :item="criterion" />
        <template v-else>{{ t('checklist.criterion.title') }}</template>
      </PageHeading>
      <div v-if="criterion" class="flex flex-wrap items-center gap-2 text-sm" data-testid="criterion-summary">
        <span>
          {{
            rgaaCriterion
              ? t('rgaa.wcag', { criteria: rgaaCriterion.wcag.join(', ') })
              : isManualClause(criterion)
                ? t('en301549.manualClause')
                : t('checklist.item.level', { level: criterion.level })
          }}
          ·
          {{ t(`checklist.automation.${criterion.automation}`) }}
        </span>
        <span>{{ t('checklist.criterion.overall') }}:</span>
        <AuditOutcomeBadge :outcome="criterion.outcome" />
      </div>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('checklist.criterion.notFound') : t('checklist.criterion.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!criterion && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <p role="status" class="sr-only" data-testid="criterion-announcement">{{ announcement }}</p>

    <template v-if="criterion">
      <p v-if="locked" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="criterion-locked">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>{{ t('checklist.criterion.locked') }}</span>
      </p>

      <section
        v-if="rgaaCriterion"
        aria-labelledby="rgaa-tests-heading"
        class="grid max-w-3xl gap-3"
        data-testid="criterion-rgaa"
      >
        <h2 id="rgaa-tests-heading" class="text-lg font-semibold">{{ t('rgaa.criterion.testsHeading') }}</h2>
        <p v-if="rgaaTopicOf" class="text-sm" data-testid="criterion-rgaa-topic">
          {{ t('rgaa.criterion.topic', { number: rgaaTopicOf.number }) }}: <span :lang="fr">{{ rgaaTopicOf.title }}</span>
        </p>
        <p class="text-sm">{{ t('rgaa.criterion.testsIntro') }}</p>
        <ul class="grid gap-3 text-sm" data-testid="criterion-rgaa-tests">
          <li v-for="test in rgaaCriterion.tests" :key="test.number" class="grid gap-1 rounded-md border p-3">
            <span class="font-semibold">{{ t('rgaa.criterion.test', { number: test.number }) }}</span>
            <span :lang="fr">
              <template v-for="(part, index) in rgaaTextParts(test.text)" :key="index">
                <code v-if="part.code" class="bg-muted rounded px-1 text-xs">{{ part.text }}</code>
                <template v-else>{{ part.text }}</template>
              </template>
            </span>
            <ul v-if="test.conditions?.length" class="grid list-disc gap-1 pl-5" :lang="fr">
              <li v-for="(condition, index) in test.conditions" :key="index">
                <template v-for="(part, partIndex) in rgaaTextParts(condition)" :key="partIndex">
                  <code v-if="part.code" class="bg-muted rounded px-1 text-xs">{{ part.text }}</code>
                  <template v-else>{{ part.text }}</template>
                </template>
              </li>
            </ul>
          </li>
        </ul>
        <h3 class="font-semibold">{{ t('rgaa.criterion.wcagHeading') }}</h3>
        <p class="text-sm">{{ t('rgaa.criterion.wcagIntro') }}</p>
        <ul class="flex flex-wrap gap-x-4 gap-y-1 text-sm" data-testid="criterion-rgaa-wcag">
          <li v-for="wcag in rgaaCriterion.wcag" :key="wcag">WCAG {{ wcag }}</li>
        </ul>
        <p class="text-muted-foreground text-xs">
          {{ t('rgaa.criterion.source') }}
          <a :href="rgaa.source" :lang="fr" class="text-primary underline underline-offset-4">{{ rgaa.attribution }}</a>
          ·
          {{ t('rgaa.criterion.licence') }}
          <a :href="rgaa.licenceUrl" :lang="fr" class="text-primary underline underline-offset-4">{{ rgaa.licence }}</a>
        </p>
      </section>

      <section v-else aria-labelledby="guide-heading" class="grid max-w-3xl gap-2">
        <h2 id="guide-heading" class="text-lg font-semibold">{{ t('checklist.criterion.guideHeading') }}</h2>
        <p data-testid="criterion-guide">
          {{ te(guideKey) ? t(guideKey) : isManualClause(criterion) ? t('en301549.manualGuide') : t('checklist.criterion.noGuide') }}
        </p>
        <a
          v-if="criterion.understandingUrl"
          :href="criterion.understandingUrl"
          target="_blank"
          rel="noopener noreferrer"
          class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
          lang="en"
        >
          {{ t('checklist.criterion.understanding', { number: criterion.number }) }}
          <span class="sr-only">{{ t('results.newTab') }}</span>
          <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
        </a>
      </section>

      <section aria-labelledby="automated-heading" class="grid max-w-3xl gap-2" data-testid="criterion-automated">
        <h2 id="automated-heading" class="text-lg font-semibold">{{ t('checklist.criterion.automatedHeading') }}</h2>
        <template v-if="criterion.automated.scanId && criterion.automated.scanCreatedAt">
          <p class="text-sm">
            {{ t('checklist.criterion.automatedScan', { date: dateTime(criterion.automated.scanCreatedAt) }) }}
            {{ counts(criterion.automated) }}
          </p>
          <Alert v-if="criterion.suggested" data-testid="criterion-suggested">
            <AlertDescription>{{ t('checklist.criterion.suggestedFail') }}</AlertDescription>
          </Alert>
          <ul v-if="criterion.automated.issues.length > 0" class="grid gap-1 text-sm">
            <li v-for="issue in criterion.automated.issues" :key="issue.id">
              <RouterLink :to="{ name: 'issue', params: { issueId: issue.id } }" class="text-primary underline underline-offset-4" lang="en">
                {{ issue.help }}
              </RouterLink>
              ({{ issue.violation ? t('checklist.criterion.failure') : t('checklist.criterion.toReview') }},
              {{ t('checklist.criterion.onPages', issue.pageCount) }})
            </li>
          </ul>
          <p v-if="criterion.automation === 'manual'" class="text-muted-foreground text-sm">{{ t('checklist.criterion.manualOnly') }}</p>
        </template>
        <p v-else class="text-sm">{{ t('checklist.noScan') }}</p>
      </section>

      <section aria-labelledby="own-heading" class="grid max-w-3xl gap-3" data-testid="criterion-own">
        <h2 id="own-heading" class="text-lg font-semibold">{{ t('checklist.criterion.ownHeading') }}</h2>
        <p class="text-muted-foreground text-sm">{{ t('checklist.criterion.ownHint') }}</p>
        <form v-if="!locked" class="grid gap-4" novalidate data-testid="own-form" @submit.prevent="saveOwn">
          <ChoiceGroup id="own-outcome" v-model="own.outcome" type="radio" :legend="t('checklist.criterion.result')" :options="outcomeOptions" />
          <FormField id="own-note" v-slot="field" :label="t('checklist.criterion.note')" :error="ownNoteError">
            <Textarea v-bind="field" v-model="own.note" maxlength="4000" class="font-sans" />
          </FormField>
          <Alert v-if="ownError" variant="destructive" role="alert">
            <AlertDescription>{{ ownError }}</AlertDescription>
          </Alert>
          <Button type="submit" class="w-full sm:w-fit" :disabled="savingOwn" data-testid="own-save">
            {{ savingOwn ? t('checklist.criterion.saving') : t('checklist.criterion.save') }}
          </Button>
        </form>
        <div v-else class="grid gap-1 text-sm">
          <p>{{ t('checklist.criterion.result') }}: {{ t(`checklist.outcome.${criterion.own.outcome}`) }}</p>
          <p v-if="criterion.own.note" class="whitespace-pre-wrap">{{ criterion.own.note }}</p>
        </div>
        <p v-if="criterion.own.updatedAt" class="text-muted-foreground text-xs">{{ setBy(criterion.own) }}</p>
      </section>

      <section aria-labelledby="pages-heading" class="grid gap-3" data-testid="criterion-pages">
        <h2 id="pages-heading" class="text-lg font-semibold">{{ t('checklist.criterion.pagesHeading') }}</h2>
        <p class="text-muted-foreground max-w-3xl text-sm">{{ t('checklist.criterion.pagesHint') }}</p>
        <p v-if="criterion.pages.length === 0" class="text-sm">
          {{ t('checklist.criterion.noPages') }}
          <RouterLink :to="{ name: 'audit', params: { id: projectId, auditId } }" class="text-primary underline underline-offset-4">
            {{ t('checklist.criterion.toSample') }}
          </RouterLink>
        </p>
        <ul v-else class="grid gap-3">
          <li
            v-for="(page, index) in criterion.pages"
            :key="page.url"
            class="bg-card text-card-foreground grid gap-3 rounded-xl border p-4"
            data-testid="criterion-page"
          >
            <h3 class="grid gap-1">
              <span class="font-medium wrap-anywhere">{{ page.title?.trim() || page.url }}</span>
              <a
                :href="page.url"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-xs break-all underline underline-offset-4"
              >
                {{ page.url }}
                <span class="sr-only">{{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
              </a>
            </h3>
            <p class="text-sm">{{ counts(page.automated) }}</p>
            <form
              v-if="!locked && pageForms[page.url]"
              class="grid gap-3 md:grid-cols-[minmax(0,12rem)_minmax(0,1fr)_auto] md:items-end"
              novalidate
              :aria-label="t('checklist.criterion.pageForm', { page: page.title?.trim() || page.url })"
              data-testid="page-form"
              @submit.prevent="savePage(page.url)"
            >
              <div class="grid gap-1">
                <label :for="`page-outcome-${index}`" class="text-sm font-medium">
                  {{ t('checklist.criterion.result') }}<span class="sr-only">: {{ page.title?.trim() || page.url }}</span>
                </label>
                <select :id="`page-outcome-${index}`" v-model="pageForms[page.url]!.outcome" :class="selectClass" data-testid="page-outcome">
                  <option v-for="outcome in auditOutcomes" :key="outcome" :value="outcome">{{ t(`checklist.outcome.${outcome}`) }}</option>
                </select>
              </div>
              <div class="grid gap-1">
                <label :for="`page-note-${index}`" class="text-sm font-medium">
                  {{ t('checklist.criterion.note') }}<span class="sr-only">: {{ page.title?.trim() || page.url }}</span>
                </label>
                <Input
                  :id="`page-note-${index}`"
                  v-model="pageForms[page.url]!.note"
                  maxlength="4000"
                  autocomplete="off"
                  class="h-9"
                  :aria-describedby="pageForms[page.url]!.error ? `page-error-${index}` : undefined"
                  :aria-invalid="pageForms[page.url]!.error ? 'true' : undefined"
                />
              </div>
              <Button type="submit" variant="outline" class="w-full md:w-fit" :disabled="pageForms[page.url]!.saving" data-testid="page-save">
                {{ t('checklist.criterion.save') }}<span class="sr-only">: {{ page.title?.trim() || page.url }}</span>
              </Button>
              <p v-if="pageForms[page.url]!.error" :id="`page-error-${index}`" class="text-destructive text-sm md:col-span-3" role="alert">
                {{ pageForms[page.url]!.error }}
              </p>
            </form>
            <div v-else class="grid gap-1 text-sm">
              <p>{{ t('checklist.criterion.result') }}: {{ t(`checklist.outcome.${page.result.outcome}`) }}</p>
              <p v-if="page.result.note" class="whitespace-pre-wrap">{{ page.result.note }}</p>
            </div>
            <p v-if="page.result.updatedAt" class="text-muted-foreground text-xs">{{ setBy(page.result) }}</p>
          </li>
        </ul>
      </section>

      <section aria-labelledby="evidence-heading" class="grid max-w-3xl gap-3" data-testid="criterion-evidence">
        <h2 id="evidence-heading" class="text-lg font-semibold" tabindex="-1">{{ t('checklist.evidence.heading') }}</h2>
        <p v-if="criterion.evidence.length === 0" class="text-muted-foreground text-sm">{{ t('checklist.evidence.empty') }}</p>
        <ul v-else class="grid gap-3">
          <li v-for="item in criterion.evidence" :key="item.id" class="grid gap-2 rounded-md border p-3 text-sm" data-testid="evidence-item">
            <p class="font-medium">{{ t(`checklist.evidence.kind.${item.kind}`) }} · {{ pageLabel(item.pageUrl) }}</p>
            <a
              v-if="item.kind === 'url'"
              :href="item.value"
              target="_blank"
              rel="noopener noreferrer"
              class="text-primary inline-flex min-h-6 w-fit items-center gap-1 break-all underline underline-offset-4"
            >
              {{ item.value }}
              <span class="sr-only">{{ t('results.newTab') }}</span>
              <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
            </a>
            <code v-else-if="item.kind === 'selector'" class="bg-muted w-fit rounded px-1.5 py-0.5 text-xs break-all">{{ item.value }}</code>
            <template v-else>
              <img
                :src="api.evidenceFileUrl(projectId, auditId, item.id)"
                :alt="item.note ? t('checklist.evidence.imageAltNote', { name: item.value, note: item.note }) : t('checklist.evidence.imageAlt', { name: item.value })"
                loading="lazy"
                decoding="async"
                class="h-auto max-h-80 max-w-full justify-self-start rounded-md border object-contain"
                data-testid="evidence-image"
              />
              <a
                :href="api.evidenceFileUrl(projectId, auditId, item.id)"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 w-fit items-center gap-1 break-all underline underline-offset-4"
              >
                {{ t('checklist.evidence.open', { name: item.value }) }}
                <span class="sr-only">{{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
              </a>
            </template>
            <p v-if="item.note" class="whitespace-pre-wrap">{{ item.note }}</p>
            <p class="text-muted-foreground text-xs">
              {{ t('checklist.item.updated', { date: dateTime(item.createdAt), user: item.createdBy ?? t('checklist.unknownUser') }) }}
            </p>
            <Button v-if="!locked" variant="outline" class="w-full sm:w-fit" data-testid="evidence-remove" @click="removeEvidence(item)">
              <Trash2Icon aria-hidden="true" />
              {{ t('checklist.evidence.remove') }}<span class="sr-only">: {{ item.value }}</span>
            </Button>
          </li>
        </ul>

        <form v-if="!locked" class="grid gap-4" novalidate aria-labelledby="evidence-add-heading" data-testid="evidence-form" @submit.prevent="addEvidence">
          <h3 id="evidence-add-heading" class="font-medium">{{ t('checklist.evidence.addHeading') }}</h3>
          <ChoiceGroup id="evidence-kind" v-model="evidenceKind" type="radio" :legend="t('checklist.evidence.kindLegend')" :options="kindOptions" />
          <FormField id="evidence-page" v-slot="field" :label="t('checklist.evidence.page')">
            <select v-bind="field" v-model="evidenceForm.pageUrl" :class="selectClass">
              <option value="">{{ t('checklist.criterion.wholeCriterion') }}</option>
              <option v-for="page in criterion.pages" :key="page.url" :value="page.url">{{ page.title?.trim() || page.url }}</option>
            </select>
          </FormField>
          <FormField
            v-if="evidenceForm.kind === 'screenshot'"
            id="evidence-file"
            v-slot="field"
            :label="t('checklist.evidence.file')"
            :hint="t('checklist.evidence.fileHint')"
            :error="evidenceErrors.file"
          >
            <input
              v-bind="field"
              ref="fileInput"
              type="file"
              accept="image/png,image/jpeg,image/webp"
              class="border-input focus-visible:ring-ring file:bg-secondary file:text-secondary-foreground min-h-9 w-full rounded-md border px-2 py-1.5 text-sm outline-hidden file:mr-3 file:rounded file:border-0 file:px-2 file:py-1 focus-visible:ring-2"
              data-testid="evidence-file"
              @change="chooseFile"
            />
          </FormField>
          <FormField
            v-else
            id="evidence-value"
            v-slot="field"
            :label="evidenceForm.kind === 'url' ? t('checklist.evidence.url') : t('checklist.evidence.selector')"
            :hint="evidenceForm.kind === 'url' ? t('checklist.evidence.urlHint') : t('checklist.evidence.selectorHint')"
            :error="evidenceErrors.value"
          >
            <Input
              v-bind="field"
              v-model="evidenceForm.value"
              :type="evidenceForm.kind === 'url' ? 'url' : 'text'"
              autocomplete="off"
              maxlength="2000"
              class="h-9"
              data-testid="evidence-value"
            />
          </FormField>
          <FormField id="evidence-note" v-slot="field" :label="t('checklist.evidence.note')" :error="evidenceErrors.note">
            <Input v-bind="field" v-model="evidenceForm.note" autocomplete="off" maxlength="1000" class="h-9" />
          </FormField>
          <Alert v-if="evidenceError" variant="destructive" role="alert">
            <AlertDescription>{{ evidenceError }}</AlertDescription>
          </Alert>
          <Button type="submit" variant="outline" class="w-full sm:w-fit" :disabled="addingEvidence" data-testid="evidence-add">
            <PlusIcon aria-hidden="true" />
            {{ addingEvidence ? t('checklist.evidence.adding') : t('checklist.evidence.add') }}
          </Button>
        </form>
      </section>

      <section aria-labelledby="issues-heading" class="grid max-w-3xl gap-3" data-testid="criterion-issues">
        <h2 id="issues-heading" class="text-lg font-semibold">{{ t('checklist.issues.heading') }}</h2>
        <ul v-if="criterion.issues.length > 0" class="grid gap-1 text-sm">
          <li v-for="issue in criterion.issues" :key="issue.id" data-testid="manual-issue">
            <RouterLink :to="{ name: 'issue', params: { issueId: issue.id } }" class="text-primary underline underline-offset-4">{{ issue.title }}</RouterLink>
            ({{ t(`issues.status.${issue.status}`) }})
          </li>
        </ul>
        <p v-else class="text-muted-foreground text-sm">{{ t('checklist.issues.empty') }}</p>
        <p v-if="criterion.outcome !== 'fail'" class="text-sm">{{ t('checklist.issues.onlyFailed') }}</p>
        <form v-else class="grid gap-4" novalidate aria-labelledby="issue-add-heading" data-testid="issue-form" @submit.prevent="createIssue">
          <h3 id="issue-add-heading" class="font-medium">{{ t('checklist.issues.addHeading') }}</h3>
          <p class="text-muted-foreground text-sm">{{ t('checklist.issues.addHint') }}</p>
          <FormField id="issue-title" v-slot="field" :label="t('checklist.issues.title')" :error="issueErrors.title">
            <Input v-bind="field" v-model="issueForm.title" autocomplete="off" maxlength="300" class="h-9" />
          </FormField>
          <div class="grid gap-4 sm:grid-cols-2">
            <FormField id="issue-page" v-slot="field" :label="t('checklist.issues.page')">
              <select v-bind="field" v-model="issueForm.pageUrl" :class="selectClass">
                <option value="">{{ t('checklist.issues.noPage') }}</option>
                <option v-for="page in issuePages" :key="page.url" :value="page.url">{{ page.title?.trim() || page.url }}</option>
              </select>
            </FormField>
            <FormField id="issue-impact" v-slot="field" :label="t('checklist.issues.impact')">
              <select v-bind="field" v-model="issueForm.impact" :class="selectClass">
                <option v-for="impact in impacts" :key="impact" :value="impact">{{ t(`results.impact.${impact}`) }}</option>
              </select>
            </FormField>
          </div>
          <FormField id="issue-selector" v-slot="field" :label="t('checklist.issues.selector')" :hint="t('checklist.issues.selectorHint')" :error="issueErrors.selector">
            <Input v-bind="field" v-model="issueForm.selector" autocomplete="off" maxlength="2000" class="h-9" />
          </FormField>
          <FormField id="issue-note" v-slot="field" :label="t('checklist.issues.note')" :error="issueErrors.note">
            <Textarea v-bind="field" v-model="issueForm.note" maxlength="2000" class="font-sans" />
          </FormField>
          <Alert v-if="issueError" variant="destructive" role="alert">
            <AlertDescription>{{ issueError }}</AlertDescription>
          </Alert>
          <Button type="submit" variant="outline" class="w-full sm:w-fit" :disabled="creatingIssue" data-testid="issue-create">
            <PlusIcon aria-hidden="true" />
            {{ creatingIssue ? t('checklist.issues.creating') : t('checklist.issues.create') }}
          </Button>
        </form>
      </section>

      <section aria-labelledby="history-heading" class="grid max-w-3xl gap-3" data-testid="criterion-history">
        <h2 id="history-heading" class="text-lg font-semibold">{{ t('checklist.history.heading') }}</h2>
        <p v-if="criterion.history.length === 0" class="text-muted-foreground text-sm">{{ t('checklist.history.empty') }}</p>
        <ul v-else class="grid gap-2">
          <li v-for="(change, index) in criterion.history" :key="index" class="grid gap-0.5 text-sm" data-testid="history-item">
            <span class="break-all">
              {{
                t(change.noteChanged ? 'checklist.history.lineNote' : 'checklist.history.line', {
                  page: pageLabel(change.pageUrl),
                  outcome: t(`checklist.outcome.${change.outcome}`),
                })
              }}
            </span>
            <span class="text-muted-foreground">
              {{ t('checklist.item.updated', { date: dateTime(change.changedAt), user: change.user ?? t('checklist.unknownUser') }) }}
            </span>
          </li>
        </ul>
      </section>
    </template>
  </div>
</template>
