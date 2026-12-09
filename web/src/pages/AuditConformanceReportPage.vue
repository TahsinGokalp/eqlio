<script setup lang="ts">
import { ArrowLeftIcon, DownloadIcon, Trash2Icon, WandSparklesIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  conformanceLevels,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  type ConformanceChapter,
  type ConformanceContent,
  type ConformanceLevel,
  type ConformanceReport,
  type ConformanceRow,
} from '@/api'
import AuditReports from '@/components/audits/AuditReports.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { locales } from '@/i18n'
import { formatAuditDate, selectClass } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

/**
 * An accessibility conformance report drafted from a completed audit: the product details, and for every criterion
 * of its edition a conformance level and remarks. The audit only suggests a level; a person chooses it. Criteria
 * marked not evaluated make the report say it is not complete. Files are built once the mandatory content is there.
 */
const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const reportId = computed(() => String(route.params.reportId))
const report = ref<ConformanceReport | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const canEdit = computed(() => hasRole('member'))

const editionName = computed(() => (report.value ? t(`conformance.edition.${report.value.edition}`) : ''))
useDocumentTitle(() => (report.value ? t('conformance.editor.documentTitle', { edition: editionName.value }) : undefined))

type TextField =
  | 'productName'
  | 'productVersion'
  | 'productDescription'
  | 'reportDate'
  | 'vendorName'
  | 'contactName'
  | 'contactEmail'
  | 'contactPhone'
  | 'contactUrl'
  | 'authorName'
  | 'authorCompany'
  | 'authorEmail'
  | 'notes'
  | 'evaluationMethods'
  | 'legalDisclaimer'
const textFields: TextField[] = [
  'productName',
  'productVersion',
  'productDescription',
  'reportDate',
  'vendorName',
  'contactName',
  'contactEmail',
  'contactPhone',
  'contactUrl',
  'authorName',
  'authorCompany',
  'authorEmail',
  'notes',
  'evaluationMethods',
  'legalDisclaimer',
]

interface RowForm {
  level: '' | ConformanceLevel
  remarks: string
}

interface ChapterForm {
  notApplicable: boolean
  notes: string
}

const fields = ref<Record<TextField, string>>(emptyFields())
const chapters = ref<Record<string, ChapterForm>>({})
const rows = ref<Record<string, RowForm>>({})
const errors = ref<Partial<Record<string, string>>>({})
const saveError = ref('')
const saving = ref(false)
const announcement = ref('')

function emptyFields(): Record<TextField, string> {
  return Object.fromEntries(textFields.map((field) => [field, ''])) as Record<TextField, string>
}

function key(chapter: string, number: string) {
  return `${chapter}|${number}`
}

/** A safe element id for a row; chapter ids and numbers hold letters, digits, dots, dashes and underscores only. */
function rowId(chapter: string, number: string) {
  return `row-${chapter}-${number}`.replace(/[^\w-]/g, '-')
}

function fill(loaded: ConformanceReport) {
  fields.value = Object.fromEntries(textFields.map((field) => [field, loaded.content[field] ?? ''])) as Record<TextField, string>
  chapters.value = Object.fromEntries(
    loaded.chapters.map((chapter) => [chapter.id, { notApplicable: chapter.notApplicable, notes: chapter.notes ?? '' }]),
  )
  rows.value = Object.fromEntries(
    loaded.chapters.flatMap((chapter) =>
      chapter.rows.map((row) => [key(chapter.id, row.number), { level: row.level ?? '', remarks: row.remarks ?? '' }]),
    ),
  )
}

async function load() {
  try {
    const loaded = await api.getConformanceReport(projectId.value, auditId.value, reportId.value)
    report.value = loaded
    fill(loaded)
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId, reportId], load, { immediate: true })

const summary = computed(() => report.value?.audit.summary)
const sections = computed(() =>
  (['wcag', 'section508', 'en301549'] as const)
    .map((standard) => ({ standard, chapters: report.value?.chapters.filter((chapter) => chapter.standard === standard) ?? [] }))
    .filter((section) => section.chapters.length > 0),
)

function rowsOf(chapter: ConformanceChapter) {
  return chapter.rows.map((row) => ({ row, form: rows.value[key(chapter.id, row.number)]! }))
}

/** Criteria of applicable chapters without a level, as the form stands now. */
function undecidedIn(chapter: ConformanceChapter) {
  return chapters.value[chapter.id]?.notApplicable ? 0 : chapter.rows.filter((row) => !rows.value[key(chapter.id, row.number)]?.level).length
}

const undecided = computed(() => report.value?.chapters.reduce((sum, chapter) => sum + undecidedIn(chapter), 0) ?? 0)
const notEvaluated = computed(
  () =>
    report.value?.chapters.reduce(
      (sum, chapter) =>
        chapters.value[chapter.id]?.notApplicable
          ? sum
          : sum + chapter.rows.filter((row) => rows.value[key(chapter.id, row.number)]?.level === 'notEvaluated').length,
      0,
    ) ?? 0,
)

/** How many levels and chapters the audit's suggestions would fill in, without changing anything already chosen. */
const suggestionCount = computed(() => {
  if (!report.value) {
    return 0
  }
  let count = 0
  for (const chapter of report.value.chapters) {
    if (chapter.usuallyNotApplicable && !chapters.value[chapter.id]?.notApplicable && chapterUntouched(chapter)) {
      count++
      continue
    }
    if (chapters.value[chapter.id]?.notApplicable) {
      continue
    }
    count += chapter.rows.filter((row) => row.suggested && !rows.value[key(chapter.id, row.number)]?.level).length
  }
  return count
})

function chapterUntouched(chapter: ConformanceChapter) {
  return chapter.rows.every((row) => {
    const form = rows.value[key(chapter.id, row.number)]
    return !form?.level && !form?.remarks.trim()
  })
}

function useSuggestions() {
  if (!report.value) {
    return
  }
  let levels = 0
  let left = 0
  for (const chapter of report.value.chapters) {
    const form = chapters.value[chapter.id]!
    if (chapter.usuallyNotApplicable && !form.notApplicable && chapterUntouched(chapter)) {
      form.notApplicable = true
      left++
      continue
    }
    if (form.notApplicable) {
      continue
    }
    for (const row of chapter.rows) {
      const rowForm = rows.value[key(chapter.id, row.number)]!
      if (row.suggested && !rowForm.level) {
        rowForm.level = row.suggested
        levels++
      }
    }
  }
  announcement.value = t('conformance.editor.suggestions.applied', { levels, chapters: left })
  toast.success(announcement.value)
}

function useSuggestion(chapter: ConformanceChapter, row: ConformanceRow) {
  const form = rows.value[key(chapter.id, row.number)]!
  form.level = row.suggested ?? ''
  announcement.value = t('conformance.editor.row.suggestionUsed', { number: row.number, level: t(`conformance.level.${row.suggested}`) })
}

function auditFacts(row: ConformanceRow) {
  if (!row.auditStatus) {
    return t('conformance.editor.row.notInAudit')
  }
  const status = t(`conformance.editor.row.status.${row.auditStatus}`)
  return row.auditStatus === 'failed' && row.pagesFailed > 0
    ? t('conformance.editor.row.failedPages', { status, failed: row.pagesFailed, checked: row.pagesChecked })
    : status
}

function content(): ConformanceContent {
  const value = (field: TextField) => fields.value[field].trim() || null
  return {
    ...(Object.fromEntries(textFields.map((field) => [field, value(field)])) as Record<TextField, string | null>),
    chapters: Object.entries(chapters.value)
      .filter(([, chapter]) => chapter.notApplicable || chapter.notes.trim())
      .map(([chapter, form]) => ({ chapter, notApplicable: form.notApplicable, notes: form.notes.trim() || null })),
    entries: (report.value?.chapters ?? []).flatMap((chapter) =>
      chapter.rows
        .map((row) => ({ row, form: rows.value[key(chapter.id, row.number)]! }))
        .filter(({ form }) => form.level || form.remarks.trim())
        .map(({ row, form }) => ({ chapter: chapter.id, number: row.number, level: form.level || null, remarks: form.remarks.trim() || null })),
    ),
  } as ConformanceContent
}

const fieldOrder: string[] = ['productName', 'productVersion', 'reportDate', 'productDescription', 'vendorName', 'contactName', 'contactEmail', 'contactPhone', 'contactUrl', 'authorName', 'authorCompany', 'authorEmail', 'evaluationMethods', 'notes', 'legalDisclaimer']

async function focusFirstError() {
  const field = fieldOrder.find((name) => errors.value[name]) ?? (errors.value.entries ? 'entries' : undefined)
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(field === 'entries' ? 'chapters-heading' : `conformance-${field}`)?.focus()
  return true
}

function check(): Record<string, string> {
  const found: Record<string, string> = {}
  const url = fields.value.contactUrl.trim()
  if (url && !/^https?:\/\/\S+$/i.test(url)) {
    found.contactUrl = t('conformance.editor.errors.url')
  }
  for (const field of ['contactEmail', 'authorEmail'] as const) {
    const email = fields.value[field].trim()
    if (email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      found[field] = t('conformance.editor.errors.email')
    }
  }
  return found
}

async function save() {
  saveError.value = ''
  errors.value = check()
  if (await focusFirstError()) {
    return
  }

  saving.value = true
  try {
    const saved = await api.updateConformanceReport(projectId.value, auditId.value, reportId.value, content())
    report.value = saved
    fill(saved)
    announcement.value = t('conformance.editor.saved')
    toast.success(t('conformance.editor.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      const found: Record<string, string> = {}
      for (const field of Object.keys(failure.fields)) {
        if (field.startsWith('entries') || field.startsWith('chapters')) {
          found.entries = t('conformance.editor.errors.entries')
        } else {
          found[field] = t(`conformance.editor.errors.${field.endsWith('Email') ? 'email' : field === 'contactUrl' ? 'url' : 'length'}`)
        }
      }
      errors.value = found
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      saveError.value = commonErrorMessage(failure, t, 'conformance.editor.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

const missing = computed(() => report.value?.missing ?? [])

function missingTarget(field: string) {
  if (field !== 'levels' || !report.value) {
    return `#conformance-${field}`
  }
  for (const chapter of report.value.chapters) {
    if (chapter.notApplicable) {
      continue
    }
    const row = chapter.rows.find((item) => !item.level)
    if (row) {
      return `#${rowId(chapter.id, row.number)}-level`
    }
  }
  return '#chapters-heading'
}

async function showMissing() {
  await nextTick()
  document.getElementById('missing-heading')?.focus()
}

// Delete

const deleteOpen = ref(false)
const deleting = ref(false)
const deleteError = ref('')

async function remove() {
  deleteError.value = ''
  deleting.value = true
  try {
    await api.deleteConformanceReport(projectId.value, auditId.value, reportId.value)
    deleteOpen.value = false
    toast.success(t('conformance.editor.delete.done'))
    await router.push({ name: 'audit-conformance-reports', params: { id: projectId.value, auditId: auditId.value } })
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      deleteOpen.value = false
      await router.push({ name: 'audit-conformance-reports', params: { id: projectId.value, auditId: auditId.value } })
    } else if (!(failure instanceof UnauthorizedError)) {
      deleteError.value = commonErrorMessage(failure, t, 'conformance.editor.delete.failed')
    }
  } finally {
    deleting.value = false
  }
}

function languageName(code: string) {
  return locales.find((item) => item.code === code)?.name ?? code
}

const levelOptions = computed(() => conformanceLevels.map((value) => ({ value, label: t(`conformance.level.${value}`) })))
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit-conformance-reports', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('conformance.editor.back') }}
    </RouterLink>

    <div class="grid min-w-0 grid-cols-1 gap-1 wrap-anywhere">
      <PageHeading>{{ t('conformance.editor.title') }}<template v-if="report">: {{ editionName }}</template></PageHeading>
      <p v-if="report" class="text-sm">
        <span :lang="report.language">{{ languageName(report.language) }}</span>
        · {{ report.audit.auditName }} ({{ formatAuditDate(report.audit.date, locale) }})
      </p>
    </div>

    <p class="max-w-3xl rounded-md border-2 p-3 text-sm font-medium" data-testid="conformance-responsibility">
      {{ t('conformance.responsibility') }}
    </p>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('conformance.editor.notFound') : t('conformance.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!report && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <p class="sr-only" role="status">{{ announcement }}</p>

    <template v-if="report && summary">
      <section aria-labelledby="from-audit-heading" class="grid max-w-3xl gap-2 text-sm" data-testid="conformance-audit">
        <h2 id="from-audit-heading" class="text-lg font-semibold">{{ t('conformance.editor.fromAudit.heading') }}</h2>
        <p>
          {{
            t('conformance.editor.fromAudit.counts', {
              total: summary.total,
              passed: summary.passed,
              failed: summary.failed,
              notApplicable: summary.notApplicable,
              notEvaluated: summary.notEvaluated,
            })
          }}
        </p>
        <p>{{ t('conformance.editor.fromAudit.suggestions') }}</p>
        <div v-if="canEdit" class="flex flex-wrap items-center gap-3">
          <Button type="button" variant="outline" class="w-fit" :disabled="suggestionCount === 0" data-testid="conformance-use-suggestions" @click="useSuggestions">
            <WandSparklesIcon aria-hidden="true" />
            {{ t('conformance.editor.suggestions.button') }}
          </Button>
          <span>{{ t('conformance.editor.suggestions.count', { count: suggestionCount }, suggestionCount) }}</span>
        </div>
      </section>

      <p v-if="notEvaluated > 0" class="max-w-3xl rounded-md border-2 p-3 text-sm font-semibold" data-testid="conformance-incomplete">
        {{ t('conformance.editor.incomplete', { count: notEvaluated }, notEvaluated) }}
      </p>

      <section
        v-if="missing.length > 0"
        aria-labelledby="missing-heading"
        class="grid max-w-3xl gap-1 rounded-md border p-3 text-sm"
        data-testid="conformance-missing"
      >
        <h2 id="missing-heading" tabindex="-1" class="text-base font-semibold outline-hidden">{{ t('conformance.editor.missing.heading') }}</h2>
        <p>{{ t('conformance.editor.missing.intro') }}</p>
        <ul class="grid list-disc gap-1 pl-5">
          <li v-for="field in missing" :key="field">
            <a :href="missingTarget(field)" class="text-primary underline underline-offset-4">
              {{ field === 'levels' ? t('conformance.editor.missing.levels', { count: report.undecided }, report.undecided) : t(`conformance.editor.fields.${field}`) }}
            </a>
          </li>
        </ul>
      </section>

      <form class="grid gap-8" novalidate data-testid="conformance-form" @submit.prevent="save">
        <fieldset class="grid max-w-3xl gap-4" :disabled="!canEdit">
          <legend class="mb-2 text-lg font-semibold">{{ t('conformance.editor.sections.product') }}</legend>
          <div class="grid gap-4 sm:grid-cols-2">
            <FormField id="conformance-productName" v-slot="field" :label="t('conformance.editor.fields.productName')" :error="errors.productName">
              <Input v-bind="field" v-model="fields.productName" autocomplete="off" maxlength="300" class="h-9" />
            </FormField>
            <FormField id="conformance-productVersion" v-slot="field" :label="t('conformance.editor.fields.productVersion')" :error="errors.productVersion">
              <Input v-bind="field" v-model="fields.productVersion" autocomplete="off" maxlength="300" class="h-9" />
            </FormField>
          </div>
          <FormField id="conformance-productDescription" v-slot="field" :label="t('conformance.editor.fields.productDescription')" :error="errors.productDescription">
            <Textarea v-bind="field" v-model="fields.productDescription" maxlength="4000" class="font-sans" />
          </FormField>
          <FormField id="conformance-reportDate" v-slot="field" :label="t('conformance.editor.fields.reportDate')" :error="errors.reportDate">
            <Input v-bind="field" v-model="fields.reportDate" type="date" class="h-9 sm:max-w-60" />
          </FormField>
        </fieldset>

        <fieldset class="grid max-w-3xl gap-4" :disabled="!canEdit">
          <legend class="mb-2 text-lg font-semibold">{{ t('conformance.editor.sections.contact') }}</legend>
          <FormField
            id="conformance-vendorName"
            v-slot="field"
            :label="t('conformance.editor.fields.vendorName')"
            :hint="t('conformance.editor.hints.vendorName')"
            :error="errors.vendorName"
          >
            <Input v-bind="field" v-model="fields.vendorName" autocomplete="organization" maxlength="300" class="h-9" />
          </FormField>
          <div class="grid gap-4 sm:grid-cols-2">
            <FormField id="conformance-contactName" v-slot="field" :label="t('conformance.editor.fields.contactName')" :error="errors.contactName">
              <Input v-bind="field" v-model="fields.contactName" autocomplete="name" maxlength="300" class="h-9" />
            </FormField>
            <FormField id="conformance-contactEmail" v-slot="field" :label="t('conformance.editor.fields.contactEmail')" :error="errors.contactEmail">
              <Input v-bind="field" v-model="fields.contactEmail" type="email" autocomplete="email" maxlength="300" class="h-9" />
            </FormField>
            <FormField id="conformance-contactPhone" v-slot="field" :label="t('conformance.editor.fields.contactPhone')" :error="errors.contactPhone">
              <Input v-bind="field" v-model="fields.contactPhone" type="tel" autocomplete="tel" maxlength="300" class="h-9" />
            </FormField>
            <FormField id="conformance-contactUrl" v-slot="field" :label="t('conformance.editor.fields.contactUrl')" :error="errors.contactUrl">
              <Input v-bind="field" v-model="fields.contactUrl" type="url" autocomplete="url" maxlength="2000" class="h-9" />
            </FormField>
          </div>
          <p class="text-sm">{{ t('conformance.editor.hints.author') }}</p>
          <div class="grid gap-4 sm:grid-cols-3">
            <FormField id="conformance-authorName" v-slot="field" :label="t('conformance.editor.fields.authorName')" :error="errors.authorName">
              <Input v-bind="field" v-model="fields.authorName" autocomplete="off" maxlength="300" class="h-9" />
            </FormField>
            <FormField id="conformance-authorCompany" v-slot="field" :label="t('conformance.editor.fields.authorCompany')" :error="errors.authorCompany">
              <Input v-bind="field" v-model="fields.authorCompany" autocomplete="off" maxlength="300" class="h-9" />
            </FormField>
            <FormField id="conformance-authorEmail" v-slot="field" :label="t('conformance.editor.fields.authorEmail')" :error="errors.authorEmail">
              <Input v-bind="field" v-model="fields.authorEmail" type="email" autocomplete="off" maxlength="300" class="h-9" />
            </FormField>
          </div>
        </fieldset>

        <fieldset class="grid max-w-3xl gap-4" :disabled="!canEdit">
          <legend class="mb-2 text-lg font-semibold">{{ t('conformance.editor.sections.evaluation') }}</legend>
          <FormField
            id="conformance-evaluationMethods"
            v-slot="field"
            :label="t('conformance.editor.fields.evaluationMethods')"
            :hint="t('conformance.editor.hints.evaluationMethods')"
            :error="errors.evaluationMethods"
          >
            <Textarea v-bind="field" v-model="fields.evaluationMethods" maxlength="4000" class="font-sans" />
          </FormField>
          <FormField id="conformance-notes" v-slot="field" :label="t('conformance.editor.fields.notes')" :error="errors.notes">
            <Textarea v-bind="field" v-model="fields.notes" maxlength="4000" class="font-sans" />
          </FormField>
          <FormField id="conformance-legalDisclaimer" v-slot="field" :label="t('conformance.editor.fields.legalDisclaimer')" :error="errors.legalDisclaimer">
            <Textarea v-bind="field" v-model="fields.legalDisclaimer" maxlength="4000" class="font-sans" />
          </FormField>
        </fieldset>

        <section aria-labelledby="chapters-heading" class="grid gap-4" data-testid="conformance-chapters">
          <h2 id="chapters-heading" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('conformance.editor.chapters.heading') }}</h2>
          <p class="max-w-3xl text-sm">{{ t('conformance.editor.chapters.intro') }}</p>
          <p v-if="errors.entries" class="text-destructive text-sm" role="alert">{{ errors.entries }}</p>
          <nav :aria-label="t('conformance.editor.chapters.navLabel')" class="max-w-3xl text-sm">
            <ul class="grid list-disc gap-1 pl-5">
              <li v-for="chapter in report.chapters" :key="chapter.id">
                <a :href="`#chapter-${chapter.id}`" class="text-primary underline underline-offset-4">{{ t(`conformance.chapter.${chapter.id}`) }}</a>
                <template v-if="chapters[chapter.id]?.notApplicable"> · {{ t('conformance.editor.chapters.leftOut') }}</template>
                <template v-else-if="undecidedIn(chapter) > 0">
                  · {{ t('conformance.editor.chapters.undecided', { count: undecidedIn(chapter) }, undecidedIn(chapter)) }}
                </template>
              </li>
            </ul>
          </nav>

          <template v-for="section in sections" :key="section.standard">
            <h3 class="mt-4 text-lg font-semibold">{{ t(`conformance.standard.${section.standard}`, { version: report.audit.wcagVersion }) }}</h3>
            <section
              v-for="chapter in section.chapters"
              :key="chapter.id"
              :aria-labelledby="`chapter-${chapter.id}`"
              class="grid max-w-4xl gap-3 rounded-xl border p-4"
              :data-testid="`chapter-${chapter.id}`"
            >
              <h4 :id="`chapter-${chapter.id}`" tabindex="-1" class="text-base font-semibold outline-hidden">{{ t(`conformance.chapter.${chapter.id}`) }}</h4>
              <p v-if="chapter.seeWcag" class="text-sm">{{ t('conformance.editor.chapters.seeWcag') }}</p>
              <template v-if="chapter.standard !== 'wcag'">
                <label :for="`chapter-${chapter.id}-na`" class="flex min-h-6 cursor-pointer items-start gap-2 text-sm">
                  <input
                    :id="`chapter-${chapter.id}-na`"
                    v-model="chapters[chapter.id]!.notApplicable"
                    type="checkbox"
                    class="accent-primary mt-0.5 size-4 shrink-0"
                    :disabled="!canEdit"
                  />
                  <span>{{ t('conformance.editor.chapters.notApplicable') }}</span>
                </label>
                <p v-if="chapter.usuallyNotApplicable" class="text-muted-foreground text-sm">{{ t('conformance.editor.chapters.usuallyNotApplicable') }}</p>
                <FormField
                  :id="`chapter-${chapter.id}-notes`"
                  v-slot="field"
                  :label="t('conformance.editor.chapters.notes', { chapter: t(`conformance.chapter.${chapter.id}`) })"
                >
                  <Textarea v-bind="field" v-model="chapters[chapter.id]!.notes" maxlength="4000" class="font-sans" :disabled="!canEdit" />
                </FormField>
              </template>

              <ul v-if="!chapters[chapter.id]?.notApplicable && chapter.rows.length > 0" class="grid gap-4">
                <li
                  v-for="{ row, form } in rowsOf(chapter)"
                  :key="row.number"
                  class="grid gap-2 border-t pt-3 text-sm first:border-t-0 first:pt-0"
                  :data-testid="rowId(chapter.id, row.number)"
                >
                  <p class="font-medium wrap-anywhere">
                    {{ row.number }} <span :lang="row.nameLanguage ?? undefined">{{ row.name }}</span>
                    <template v-if="row.wcagLevel"> ({{ row.wcagLevel }})</template>
                  </p>
                  <p v-if="chapter.standard === 'wcag' || row.auditStatus" class="text-muted-foreground">
                    {{ t('conformance.editor.row.audit', { facts: auditFacts(row) }) }}
                    <template v-if="row.suggested"> {{ t('conformance.editor.row.suggested', { level: t(`conformance.level.${row.suggested}`) }) }}</template>
                  </p>
                  <p v-if="row.auditNote" class="text-muted-foreground wrap-anywhere">{{ t('conformance.editor.row.note', { note: row.auditNote }) }}</p>
                  <div class="grid gap-3 sm:grid-cols-[minmax(0,15rem)_1fr]">
                    <div class="grid content-start gap-2">
                      <FormField :id="`${rowId(chapter.id, row.number)}-level`" v-slot="field" :label="t('conformance.editor.row.level', { number: row.number })">
                        <select v-bind="field" v-model="form.level" :class="selectClass" :disabled="!canEdit">
                          <option value="">{{ t('conformance.editor.row.choose') }}</option>
                          <option v-for="option in levelOptions" :key="option.value" :value="option.value">{{ option.label }}</option>
                        </select>
                      </FormField>
                      <Button
                        v-if="canEdit && row.suggested && form.level !== row.suggested"
                        type="button"
                        variant="outline"
                        size="sm"
                        class="w-fit"
                        @click="useSuggestion(chapter, row)"
                      >
                        {{ t('conformance.editor.row.useSuggestion') }}
                        <span class="sr-only">{{ t('conformance.editor.row.useSuggestionLabel', { number: row.number }) }}</span>
                      </Button>
                    </div>
                    <FormField :id="`${rowId(chapter.id, row.number)}-remarks`" v-slot="field" :label="t('conformance.editor.row.remarks', { number: row.number })">
                      <Textarea v-bind="field" v-model="form.remarks" maxlength="2000" rows="2" class="font-sans" :disabled="!canEdit" />
                    </FormField>
                  </div>
                </li>
              </ul>
            </section>
          </template>
        </section>

        <div v-if="canEdit" class="grid max-w-3xl gap-3">
          <p class="text-sm">{{ t('conformance.editor.unsaved', { count: undecided }, undecided) }}</p>
          <Alert v-if="saveError" variant="destructive" role="alert">
            <AlertDescription>{{ saveError }}</AlertDescription>
          </Alert>
          <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="conformance-save">
            {{ saving ? t('conformance.editor.saving') : t('conformance.editor.save') }}
          </Button>
        </div>
      </form>

      <section aria-labelledby="conformance-downloads-heading" class="grid max-w-3xl gap-2 rounded-xl border p-4" data-testid="conformance-downloads">
        <h2 id="conformance-downloads-heading" class="text-lg font-semibold">{{ t('conformance.downloads.heading') }}</h2>
        <p class="text-sm">{{ t('conformance.downloads.intro') }}</p>
        <p v-if="missing.length > 0" class="text-sm">{{ t('conformance.downloads.notYet') }}</p>
        <ul v-else class="flex flex-wrap gap-3">
          <li>
            <Button as-child variant="outline">
              <a :href="api.conformanceReportFileUrl(projectId, auditId, reportId, 'document')" download data-testid="conformance-download-document">
                <DownloadIcon aria-hidden="true" />
                {{ t('conformance.downloads.document') }}
              </a>
            </Button>
          </li>
          <li>
            <Button as-child variant="outline">
              <a :href="api.conformanceReportFileUrl(projectId, auditId, reportId, 'openacr')" download data-testid="conformance-download-openacr">
                <DownloadIcon aria-hidden="true" />
                {{ t('conformance.downloads.openacr') }}
              </a>
            </Button>
          </li>
        </ul>
      </section>

      <div class="max-w-3xl">
        <AuditReports
          :project-id="projectId"
          :audit-id="auditId"
          kind="conformance"
          :statement-id="reportId"
          :statement-language="report.language"
          @incomplete="showMissing"
        />
      </div>

      <section v-if="canEdit" aria-labelledby="conformance-delete-heading" class="grid max-w-3xl gap-2">
        <h2 id="conformance-delete-heading" class="text-lg font-semibold">{{ t('conformance.editor.delete.heading') }}</h2>
        <p class="text-sm">{{ t('conformance.editor.delete.intro') }}</p>
        <Button type="button" variant="outline" class="w-fit" data-testid="conformance-delete" @click="deleteOpen = true">
          <Trash2Icon aria-hidden="true" />
          {{ t('conformance.editor.delete.button') }}
        </Button>
      </section>

      <Dialog v-model:open="deleteOpen">
        <DialogContent class="sm:max-w-md" role="alertdialog" data-testid="conformance-delete-dialog">
          <DialogHeader>
            <DialogTitle>{{ t('conformance.editor.delete.title') }}</DialogTitle>
            <DialogDescription>{{ t('conformance.editor.delete.body') }}</DialogDescription>
          </DialogHeader>
          <Alert v-if="deleteError" variant="destructive" role="alert">
            <AlertDescription>{{ deleteError }}</AlertDescription>
          </Alert>
          <DialogFooter>
            <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('common.cancel') }}</Button>
            <Button type="button" variant="destructive" :disabled="deleting" data-testid="conformance-delete-confirm" @click="remove">
              {{ deleting ? t('conformance.editor.delete.deleting') : t('conformance.editor.delete.confirm') }}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </template>
  </div>
</template>
