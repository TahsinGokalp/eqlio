<script setup lang="ts">
import { ArrowLeftIcon, AccessibilityIcon, LayoutPanelLeftIcon, RefreshCwIcon, ClipboardCheckIcon, ClipboardListIcon, ExternalLinkIcon, FileBadgeIcon, ListChecksIcon, LockIcon, PlusIcon, TableIcon, Trash2Icon, UsersIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  auditPlatforms,
  auditStatuses,
  NotFoundError,
  samplePageTypes,
  UnauthorizedError,
  ValidationError,
  wcagLevels,
  wcagVersions,
  type Audit,
  type AuditPlatform,
  type AuditStatus,
  type SamplePage,
  type SamplePageType,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { formatAuditDate, selectClass } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'

/** An audit: its details, the sample of pages it checks, and the changes made to the sample once frozen. */
const { t, d, locale } = useLocaleFormats()
const route = useRoute()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const audit = ref<Audit | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
useDocumentTitle(() => audit.value?.name)

// Details

interface DetailsForm {
  name: string
  date: string
  wcagVersion: string
  wcagLevel: string
  auditor: string
  status: AuditStatus
  platform: AuditPlatform
  institution: string
  requireSecondReview: boolean
}

const details = ref<DetailsForm>({
  name: '',
  date: '',
  wcagVersion: '2.2',
  wcagLevel: 'AA',
  auditor: '',
  status: 'draft',
  platform: 'web',
  institution: '',
  requireSecondReview: false,
})
const detailErrors = ref<Partial<Record<'name' | 'date' | 'auditor' | 'institution', string>>>({})
const detailFields = ['name', 'date', 'auditor', 'institution'] as const
const turkey = computed(() => audit.value?.standard === 'turkeyLevelA')
/**
 * EN 301 549 fixes the WCAG version and level by its version, like the Turkish checklist fixes them; the test steps for
 * BITV 2.0 follow a version of EN 301 549 too.
 */
const en301549 = computed(() => audit.value?.standard === 'en301549' || audit.value?.standard === 'bitv')
/** The RGAA is audited against WCAG 2.1, Levels A and AA. */
const rgaa = computed(() => audit.value?.standard === 'rgaa')
const fixedLevel = computed(() => turkey.value || en301549.value || rgaa.value)
const platform = computed({
  get: () => details.value.platform as string,
  set: (value: string) => {
    details.value.platform = value as AuditPlatform
  },
})
const platformOptions = computed(() => auditPlatforms.map((value) => ({ value, label: t(`review.form.${value}`) })))
const detailError = ref('')
const savingDetails = ref(false)

const status = computed({
  get: () => details.value.status as string,
  set: (value: string) => {
    details.value.status = value as AuditStatus
  },
})
// Completed is final and locks the audit; it is set from the checklist, with a confirmation.
const statusOptions = computed(() =>
  auditStatuses.filter((value) => value !== 'completed').map((value) => ({ value, label: t(`audits.status.${value}`) })),
)
const locked = computed(() => !!audit.value?.lockedAt)

// Sample

interface SampleMeta {
  scanId: string | null
  seed: number | null
  randomCount: number | null
}

const pages = ref<SamplePage[]>([])
const meta = ref<SampleMeta>({ scanId: null, seed: null, randomCount: null })
const missing = ref<SamplePageType[]>([])
const suggestForm = ref({ randomCount: '5', seed: '' })
const suggestErrors = ref<Partial<Record<'randomCount' | 'seed', string>>>({})
const suggesting = ref(false)
const announcement = ref('')
const sampleError = ref('')
const savingSample = ref(false)
const freezing = ref(false)

const addForm = ref<{ url: string; pageType: SamplePageType; note: string }>({ url: '', pageType: 'other', note: '' })
const addError = ref('')

const dirty = computed(() => {
  const saved = audit.value?.sample
  if (!saved) {
    return false
  }
  return (
    JSON.stringify(pages.value) !== JSON.stringify(saved.pages) ||
    meta.value.scanId !== saved.scanId ||
    meta.value.seed !== saved.seed ||
    meta.value.randomCount !== saved.randomCount
  )
})

function show(loaded: Audit) {
  audit.value = loaded
  details.value = {
    name: loaded.name,
    date: loaded.date,
    wcagVersion: loaded.wcagVersion,
    wcagLevel: loaded.wcagLevel,
    auditor: loaded.auditor ?? '',
    status: loaded.status,
    platform: loaded.platform ?? 'web',
    institution: loaded.institution ?? '',
    requireSecondReview: loaded.requireSecondReview ?? false,
  }
  showSample(loaded)
}

function showSample(loaded: Audit) {
  audit.value = loaded
  pages.value = loaded.sample.pages.map((page) => ({ ...page }))
  meta.value = { scanId: loaded.sample.scanId, seed: loaded.sample.seed, randomCount: loaded.sample.randomCount }
  if (loaded.sample.seed !== null) {
    suggestForm.value.seed = String(loaded.sample.seed)
  }
  if (loaded.sample.randomCount !== null) {
    suggestForm.value.randomCount = String(loaded.sample.randomCount)
  }
}

async function load() {
  try {
    show(await api.getAudit(projectId.value, auditId.value))
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
      audit.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId], load, { immediate: true })

// Retest round

const router = useRouter()
const startingRetest = ref(false)
const retestError = ref('')

async function startRetest() {
  retestError.value = ''
  startingRetest.value = true
  try {
    const round = await api.startRetest(projectId.value, auditId.value)
    toast.success(t('workspace.retest.started', { name: round.name }))
    await router.push({ name: 'audit', params: { id: projectId.value, auditId: round.id } })
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) retestError.value = commonErrorMessage(failure, t, 'workspace.retest.startFailed')
  } finally {
    startingRetest.value = false
  }
}

async function saveDetails() {
  detailError.value = ''
  detailErrors.value = {}
  const name = details.value.name.trim()
  if (!name || name.length > 200) {
    detailErrors.value.name = t('audits.form.errors.name')
  }
  if (!details.value.date) {
    detailErrors.value.date = t('audits.form.errors.date')
  }
  if (details.value.auditor.trim().length > 200) {
    detailErrors.value.auditor = t('audits.form.errors.auditor')
  }
  if (details.value.institution.trim().length > 300) {
    detailErrors.value.institution = t('review.form.errors.institution')
  }
  if (await focusFirst(detailErrors.value, [...detailFields], 'audit')) {
    return
  }

  savingDetails.value = true
  try {
    const { platform: audited, institution, ...rest } = details.value
    const saved = await api.updateAudit(
      projectId.value,
      auditId.value,
      turkey.value
        ? { ...rest, name, auditor: rest.auditor.trim(), platform: audited, institution: institution.trim() }
        : { ...rest, name, auditor: rest.auditor.trim() },
    )
    // The sample list may have unsaved changes; keep them, take only what the details changed.
    const keep = dirty.value ? { pages: pages.value, meta: meta.value } : null
    show(saved)
    if (keep) {
      pages.value = keep.pages
      meta.value = keep.meta
    }
    toast.success(t('audits.form.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of detailFields) {
        if (failure.has(field)) {
          detailErrors.value[field] = field === 'institution' ? t('review.form.errors.institution') : t(`audits.form.errors.${field}`)
        }
      }
    }
    if (!(await focusFirst(detailErrors.value, [...detailFields], 'audit')) && !(failure instanceof UnauthorizedError)) {
      detailError.value = commonErrorMessage(failure, t, 'audits.form.saveFailed')
    }
  } finally {
    savingDetails.value = false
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

async function suggest() {
  suggestErrors.value = {}
  sampleError.value = ''
  const count = suggestForm.value.randomCount.trim()
  if (!/^\d+$/.test(count) || Number(count) > 50) {
    suggestErrors.value.randomCount = t('audits.sample.errors.randomCount')
  }
  const seed = suggestForm.value.seed.trim()
  if (seed && (!/^\d+$/.test(seed) || Number(seed) < 1 || Number(seed) > 2147483647)) {
    suggestErrors.value.seed = t('audits.sample.errors.seed')
  }
  if (await focusFirst(suggestErrors.value, ['randomCount', 'seed'], 'sample')) {
    return
  }

  suggesting.value = true
  announcement.value = ''
  try {
    // A stored seed is drawn again on the scan it was drawn on, so the same pages come back.
    const sameDraw = seed !== '' && Number(seed) === audit.value?.sample.seed
    const suggestion = await api.suggestSample(projectId.value, auditId.value, {
      scanId: sameDraw ? audit.value?.sample.scanId : null,
      seed: seed ? Number(seed) : null,
      randomCount: Number(count),
    })
    if (!suggestion.scanId) {
      announcement.value = t('audits.sample.noScan')
      missing.value = []
      return
    }
    pages.value = suggestion.pages
    meta.value = { scanId: suggestion.scanId, seed: suggestion.seed, randomCount: suggestion.randomCount }
    missing.value = suggestion.missing
    suggestForm.value.seed = String(suggestion.seed)
    announcement.value = t('audits.sample.suggested', {
      count: suggestion.pages.length,
      date: suggestion.scanFinishedAt ? d(new Date(suggestion.scanFinishedAt), { dateStyle: 'medium', timeStyle: 'short' }) : '',
    })
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      sampleError.value = commonErrorMessage(failure, t, 'audits.sample.suggestFailed')
    }
  } finally {
    suggesting.value = false
  }
}

function label(page: SamplePage) {
  return page.title?.trim() || page.url
}

async function remove(index: number) {
  const [gone] = pages.value.splice(index, 1)
  if (gone) {
    announcement.value = t('audits.sample.removed', { page: label(gone) })
  }
  await nextTick()
  const next = document.querySelectorAll<HTMLElement>('[data-testid="sample-remove"]')[Math.min(index, pages.value.length - 1)]
  ;(next ?? document.getElementById('sample-list-heading'))?.focus()
}

async function addPage() {
  addError.value = ''
  let url: URL | null = null
  try {
    url = new URL(addForm.value.url.trim())
  } catch {
    url = null
  }
  if (!url || (url.protocol !== 'http:' && url.protocol !== 'https:')) {
    addError.value = t('audits.sample.errors.url')
  } else if (pages.value.some((page) => page.url === url!.href)) {
    addError.value = t('audits.sample.errors.duplicate')
  }
  if (addError.value || !url) {
    await nextTick()
    document.getElementById('sample-add-url')?.focus()
    return
  }

  const note = addForm.value.note.trim()
  pages.value.push({ url: url.href, title: null, pageType: addForm.value.pageType, reason: 'manual', note: note || null })
  announcement.value = t('audits.sample.added', { page: url.href })
  addForm.value = { url: '', pageType: 'other', note: '' }
}

async function saveSample() {
  sampleError.value = ''
  savingSample.value = true
  try {
    const saved = await api.saveSample(projectId.value, auditId.value, {
      pages: pages.value.map((page) => ({ ...page, note: page.note?.trim() || null })),
      ...meta.value,
    })
    showSample(saved)
    toast.success(t('audits.sample.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      sampleError.value = t('audits.sample.errors.pages')
    } else if (!(failure instanceof UnauthorizedError)) {
      sampleError.value = commonErrorMessage(failure, t, 'audits.sample.saveFailed')
    }
  } finally {
    savingSample.value = false
  }
}

async function freeze() {
  sampleError.value = ''
  freezing.value = true
  try {
    const frozen = await api.freezeSample(projectId.value, auditId.value)
    if (audit.value) {
      audit.value = { ...audit.value, sample: { ...audit.value.sample, frozenAt: frozen.sample.frozenAt, frozenBy: frozen.sample.frozenBy } }
    }
    toast.success(t('audits.sample.frozenDone'))
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      sampleError.value = commonErrorMessage(failure, t, 'audits.sample.freezeFailed')
    }
  } finally {
    freezing.value = false
  }
}

function dateTime(value: string) {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

const missingText = computed(() => missing.value.map((type) => t(`audits.sample.type.${type}`)).join(', '))
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'project-audits', params: { id: projectId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('audits.backToList') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        <span class="sr-only">{{ t('audits.detailTitle') }}: </span>{{ audit?.name ?? t('audits.detailTitle') }}
      </PageHeading>
      <p v-if="audit" class="text-muted-foreground text-sm" data-testid="audit-summary">
        {{ formatAuditDate(audit.date, locale) }} · WCAG {{ audit.wcagVersion }} {{ audit.wcagLevel }} ·
        {{ t(`audits.status.${audit.status}`) }}
        <template v-if="turkey">· {{ t('review.standardName.turkeyLevelA', { version: audit.checklistVersion ?? '' }) }}</template>
        <template v-if="audit.standard === 'en301549'">· {{ t('en301549.standardName', { version: audit.checklistVersion ?? '' }) }}</template>
        <template v-if="audit.standard === 'bitv'">· {{ t('bitv.standardName', { version: audit.checklistVersion ?? '' }) }}</template>
        <template v-if="rgaa">· {{ t('rgaa.standardName', { version: audit.checklistVersion ?? '' }) }}</template>
      </p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('audits.notFound') : t('audits.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!audit && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="audit">
      <section v-if="turkey" aria-labelledby="audit-review-heading" class="grid max-w-3xl gap-3" data-testid="audit-review-link">
        <h2 id="audit-review-heading" class="text-lg font-semibold">{{ t('review.title') }}</h2>
        <p class="text-sm">{{ t('review.auditIntro') }}</p>
        <div class="flex flex-wrap gap-3">
          <Button as-child class="w-full sm:w-fit">
            <RouterLink :to="{ name: 'audit-review', params: { id: projectId, auditId } }">
              <ClipboardListIcon aria-hidden="true" />
              {{ t('review.open') }}
            </RouterLink>
          </Button>
          <Button as-child variant="outline" class="w-full sm:w-fit">
            <RouterLink :to="{ name: 'audit-review-team', params: { id: projectId, auditId } }">
              <UsersIcon aria-hidden="true" />
              {{ t('review.team.open') }}
            </RouterLink>
          </Button>
        </div>
      </section>

      <section v-if="!turkey" aria-labelledby="audit-workspace-heading" class="grid max-w-3xl gap-3" data-testid="audit-workspace-link">
        <h2 id="audit-workspace-heading" class="text-lg font-semibold">{{ t('workspace.linkHeading') }}</h2>
        <p class="text-sm">{{ t('workspace.linkIntro') }}</p>
        <p v-if="(audit.round ?? 1) > 1" class="text-sm" data-testid="audit-round">
          {{ t('workspace.round', { round: audit.round }) }} ·
          <RouterLink
            v-if="audit.previousAuditId"
            :to="{ name: 'audit', params: { id: projectId, auditId: audit.previousAuditId } }"
            class="text-primary underline underline-offset-4"
          >
            {{ t('workspace.retest.previous') }}
          </RouterLink>
        </p>
        <div class="flex flex-wrap gap-3">
          <Button as-child class="w-full sm:w-fit">
            <RouterLink :to="{ name: 'audit-workspace', params: { id: projectId, auditId } }">
              <LayoutPanelLeftIcon aria-hidden="true" />
              {{ t('workspace.open') }}
            </RouterLink>
          </Button>
          <Button v-if="audit.nextAuditId" as-child variant="outline" class="w-full sm:w-fit">
            <RouterLink :to="{ name: 'audit', params: { id: projectId, auditId: audit.nextAuditId } }" data-testid="audit-next-round">
              {{ t('workspace.retest.next') }}
            </RouterLink>
          </Button>
          <Button
            v-else-if="locked"
            type="button"
            variant="outline"
            class="w-full sm:w-fit"
            :disabled="startingRetest"
            data-testid="audit-start-retest"
            @click="startRetest"
          >
            <RefreshCwIcon aria-hidden="true" />
            {{ startingRetest ? t('workspace.retest.starting') : t('workspace.retest.start') }}
          </Button>
        </div>
        <p v-if="locked && !audit.nextAuditId" class="text-muted-foreground text-sm">{{ t('workspace.retest.hint') }}</p>
        <Alert v-if="retestError" variant="destructive" role="alert">
          <AlertDescription>{{ retestError }}</AlertDescription>
        </Alert>
      </section>

      <section aria-labelledby="audit-checklist-heading" class="grid max-w-3xl gap-3" data-testid="audit-checklist-link">
        <h2 id="audit-checklist-heading" class="text-lg font-semibold">{{ t('checklist.title') }}</h2>
        <p class="text-sm">{{ t('checklist.auditIntro') }}</p>
        <p v-if="audit.lockedAt" class="flex items-start gap-2 text-sm" data-testid="audit-locked">
          <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          <span>
            {{
              audit.lockedBy
                ? t('checklist.lock.locked', { date: dateTime(audit.lockedAt), user: audit.lockedBy })
                : t('checklist.lock.lockedNoUser', { date: dateTime(audit.lockedAt) })
            }}
          </span>
        </p>
        <Button as-child class="w-full sm:w-fit">
          <RouterLink :to="{ name: 'audit-checklist', params: { id: projectId, auditId } }">
            <ClipboardCheckIcon aria-hidden="true" />
            {{ t('checklist.open') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="audit-guided-link-heading" class="grid max-w-3xl gap-3" data-testid="audit-guided-link">
        <h2 id="audit-guided-link-heading" class="text-lg font-semibold">{{ t('guided.title') }}</h2>
        <p class="text-sm">{{ t('guided.openHint') }}</p>
        <Button as-child variant="outline" class="w-full sm:w-fit">
          <RouterLink :to="{ name: 'audit-guided', params: { id: projectId, auditId } }">
            <ListChecksIcon aria-hidden="true" />
            {{ t('guided.open') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="audit-results-link-heading" class="grid max-w-3xl gap-3" data-testid="audit-results-link">
        <h2 id="audit-results-link-heading" class="text-lg font-semibold">{{ t('auditResults.title') }}</h2>
        <p class="text-sm">{{ t('auditResults.auditIntro') }}</p>
        <Button as-child variant="outline" class="w-full sm:w-fit">
          <RouterLink :to="{ name: 'audit-results', params: { id: projectId, auditId } }">
            <TableIcon aria-hidden="true" />
            {{ t('auditResults.open') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="audit-user-tests-link-heading" class="grid max-w-3xl gap-3" data-testid="audit-user-tests-link">
        <h2 id="audit-user-tests-link-heading" class="text-lg font-semibold">{{ t('userTests.title') }}</h2>
        <p class="text-sm">{{ t('userTests.auditIntro') }}</p>
        <Button as-child variant="outline" class="w-full sm:w-fit">
          <RouterLink :to="{ name: 'audit-user-tests', params: { id: projectId, auditId } }">
            <AccessibilityIcon aria-hidden="true" />
            {{ t('userTests.open') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="audit-statements-link-heading" class="grid max-w-3xl gap-3" data-testid="audit-statements-link">
        <h2 id="audit-statements-link-heading" class="text-lg font-semibold">{{ t('statements.title') }}</h2>
        <p class="text-sm">{{ locked ? t('statements.auditIntro') : t('statements.auditIntroUnlocked') }}</p>
        <Button as-child variant="outline" class="w-full sm:w-fit">
          <RouterLink :to="{ name: 'audit-statements', params: { id: projectId, auditId } }">
            <FileBadgeIcon aria-hidden="true" />
            {{ t('statements.open') }}
          </RouterLink>
        </Button>
      </section>

      <section
        v-if="audit.standard === 'wcag' || audit.standard === 'en301549'"
        aria-labelledby="audit-conformance-link-heading"
        class="grid max-w-3xl gap-3"
        data-testid="audit-conformance-link"
      >
        <h2 id="audit-conformance-link-heading" class="text-lg font-semibold">{{ t('conformance.title') }}</h2>
        <p class="text-sm">{{ locked ? t('conformance.auditIntro') : t('conformance.auditIntroUnlocked') }}</p>
        <Button as-child variant="outline" class="w-full sm:w-fit">
          <RouterLink :to="{ name: 'audit-conformance-reports', params: { id: projectId, auditId } }">
            <TableIcon aria-hidden="true" />
            {{ t('conformance.open') }}
          </RouterLink>
        </Button>
      </section>

      <section v-if="!locked" aria-labelledby="audit-details-heading">
        <Card>
          <CardHeader>
            <CardTitle id="audit-details-heading" as="h2" class="text-lg font-semibold">{{ t('audits.form.detailsHeading') }}</CardTitle>
          </CardHeader>
          <CardContent>
            <form class="grid max-w-3xl gap-5" novalidate data-testid="audit-details-form" @submit.prevent="saveDetails">
              <FormField id="audit-name" v-slot="field" :label="t('audits.form.name')" :error="detailErrors.name">
                <Input v-bind="field" v-model="details.name" autocomplete="off" maxlength="200" class="h-9" />
              </FormField>
              <div class="grid gap-5 sm:grid-cols-3">
                <FormField id="audit-date" v-slot="field" :label="t('audits.form.date')" :error="detailErrors.date">
                  <Input v-bind="field" v-model="details.date" type="date" class="h-9" />
                </FormField>
                <p v-if="turkey" class="text-sm sm:col-span-2 sm:self-end">{{ t('review.form.fixedLevel') }}</p>
                <p v-if="en301549" class="text-sm sm:col-span-2 sm:self-end" data-testid="audit-en-fixed-level">
                  {{ t('en301549.fixedLevel', { version: audit?.checklistVersion ?? '', wcag: audit?.wcagVersion ?? '' }) }}
                </p>
                <p v-if="rgaa" class="text-sm sm:col-span-2 sm:self-end" data-testid="audit-rgaa-fixed-level">
                  {{ t('rgaa.form.fixedLevel', { version: audit?.checklistVersion ?? '' }) }}
                </p>
                <FormField v-if="!fixedLevel" id="audit-version" v-slot="field" :label="t('audits.form.wcagVersion')">
                  <select v-bind="field" v-model="details.wcagVersion" :class="selectClass">
                    <option v-for="version in wcagVersions" :key="version" :value="version">WCAG {{ version }}</option>
                  </select>
                </FormField>
                <FormField v-if="!fixedLevel" id="audit-level" v-slot="field" :label="t('audits.form.wcagLevel')">
                  <select v-bind="field" v-model="details.wcagLevel" :class="selectClass">
                    <option v-for="level in wcagLevels" :key="level" :value="level">{{ level }}</option>
                  </select>
                </FormField>
              </div>
              <FormField
                id="audit-auditor"
                v-slot="field"
                :label="t('audits.form.auditor')"
                :hint="t('audits.form.auditorHint')"
                :error="detailErrors.auditor"
              >
                <Input v-bind="field" v-model="details.auditor" autocomplete="name" maxlength="200" class="h-9" />
              </FormField>
              <template v-if="turkey">
                <ChoiceGroup id="audit-platform" v-model="platform" type="radio" :legend="t('review.form.platform')" :options="platformOptions" />
                <FormField
                  id="audit-institution"
                  v-slot="field"
                  :label="t('review.form.institution')"
                  :hint="t('review.form.institutionHint')"
                  :error="detailErrors.institution"
                >
                  <Input v-bind="field" v-model="details.institution" autocomplete="organization" maxlength="300" class="h-9" />
                </FormField>
              </template>
              <label v-if="!turkey" class="flex min-h-6 items-start gap-2 text-sm">
                <input v-model="details.requireSecondReview" type="checkbox" class="mt-0.5 size-4" data-testid="audit-second-review" />
                <span class="grid gap-0.5">
                  <span class="font-medium">{{ t('workspace.secondReview.label') }}</span>
                  <span class="text-muted-foreground">{{ t('workspace.secondReview.hint') }}</span>
                </span>
              </label>
              <ChoiceGroup
                id="audit-status"
                v-model="status"
                type="radio"
                :legend="t('audits.form.statusLegend')"
                :hint="t('audits.form.statusHint')"
                :options="statusOptions"
              />
              <Alert v-if="detailError" variant="destructive" role="alert">
                <AlertDescription>{{ detailError }}</AlertDescription>
              </Alert>
              <Button type="submit" class="w-full sm:w-fit" :disabled="savingDetails" data-testid="audit-save">
                {{ savingDetails ? t('audits.form.saving') : t('audits.form.save') }}
              </Button>
            </form>
          </CardContent>
        </Card>
      </section>

      <section aria-labelledby="sample-heading">
        <Card>
          <CardHeader>
            <CardTitle id="sample-heading" as="h2" class="text-lg font-semibold">{{ t('audits.sample.heading') }}</CardTitle>
            <CardDescription class="max-w-3xl">{{ t('audits.sample.intro') }}</CardDescription>
          </CardHeader>
          <CardContent class="grid gap-6">
            <div class="grid gap-3" data-testid="sample-frozen-state">
              <p v-if="audit.sample.frozenAt" class="flex max-w-3xl items-start gap-2 text-sm">
                <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
                <span>
                  {{
                    audit.sample.frozenBy
                      ? t('audits.sample.frozen', { date: dateTime(audit.sample.frozenAt), user: audit.sample.frozenBy })
                      : t('audits.sample.frozenNoUser', { date: dateTime(audit.sample.frozenAt) })
                  }}
                </span>
              </p>
              <template v-else-if="!locked">
                <p class="max-w-3xl text-sm">{{ t('audits.sample.notFrozen') }}</p>
                <Button variant="outline" class="w-full sm:w-fit" :disabled="freezing" data-testid="sample-freeze" @click="freeze">
                  <LockIcon aria-hidden="true" />
                  {{ t('audits.sample.freeze') }}
                </Button>
              </template>
            </div>

            <form v-if="!locked" class="grid max-w-3xl gap-4" novalidate aria-labelledby="sample-suggest-heading" data-testid="sample-suggest-form" @submit.prevent="suggest">
              <h3 id="sample-suggest-heading" class="font-medium">{{ t('audits.sample.suggestHeading') }}</h3>
              <p class="text-muted-foreground text-sm">{{ t('audits.sample.suggestHint') }}</p>
              <div class="grid gap-5 sm:grid-cols-2">
                <FormField
                  id="sample-randomCount"
                  v-slot="field"
                  :label="t('audits.sample.randomCount')"
                  :hint="t('audits.sample.randomCountHint')"
                  :error="suggestErrors.randomCount"
                >
                  <Input v-bind="field" v-model="suggestForm.randomCount" inputmode="numeric" autocomplete="off" class="h-9 w-28" />
                </FormField>
                <FormField
                  id="sample-seed"
                  v-slot="field"
                  :label="t('audits.sample.seed')"
                  :hint="t('audits.sample.seedHint')"
                  :error="suggestErrors.seed"
                >
                  <Input v-bind="field" v-model="suggestForm.seed" inputmode="numeric" autocomplete="off" class="h-9 w-40" />
                </FormField>
              </div>
              <Button type="submit" variant="outline" class="w-full sm:w-fit" :disabled="suggesting" data-testid="sample-suggest">
                {{ suggesting ? t('audits.sample.suggesting') : t('audits.sample.suggest') }}
              </Button>
            </form>

            <p role="status" class="text-sm empty:hidden" data-testid="sample-announcement">{{ announcement }}</p>
            <p v-if="missing.length > 0" class="max-w-3xl text-sm" data-testid="sample-missing">
              {{ t('audits.sample.missing', { types: missingText }) }}
            </p>
            <p v-if="meta.scanId && meta.seed !== null" class="text-muted-foreground text-sm" data-testid="sample-source">
              {{ t('audits.sample.fromScan', { seed: meta.seed }) }}
              <RouterLink :to="{ name: 'scan', params: { id: meta.scanId } }" class="text-primary underline underline-offset-4">
                {{ t('audits.sample.openScan') }}
              </RouterLink>
            </p>

            <div class="grid gap-3">
              <h3 id="sample-list-heading" class="font-medium" tabindex="-1">{{ t('audits.sample.listLabel') }}</h3>
              <p v-if="pages.length === 0" class="text-muted-foreground text-sm" data-testid="sample-empty">{{ t('audits.sample.emptyList') }}</p>
              <ol v-else class="grid gap-3" aria-labelledby="sample-list-heading" data-testid="sample-list">
                <li
                  v-for="(page, index) in pages"
                  :key="page.url"
                  class="border-border grid gap-3 rounded-md border p-3 md:grid-cols-[minmax(0,2fr)_minmax(0,1fr)_minmax(0,1.5fr)_auto] md:items-end"
                  data-testid="sample-page"
                >
                  <div class="grid min-w-0 gap-1">
                    <span class="font-medium break-words">{{ index + 1 }}.{{ page.title?.trim() ? ` ${page.title.trim()}` : '' }}</span>
                    <a
                      :href="page.url"
                      target="_blank"
                      rel="noopener noreferrer"
                      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm break-all underline underline-offset-4"
                    >
                      {{ page.url }}
                      <span class="sr-only">{{ t('results.newTab') }}</span>
                      <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
                    </a>
                    <span class="text-muted-foreground text-sm">
                      {{ t('audits.sample.reasonLabel') }}: {{ t(`audits.sample.reason.${page.reason}`) }}
                    </span>
                  </div>
                  <p v-if="locked" class="text-sm md:col-span-3">
                    {{ t('audits.sample.typeLabel') }}: {{ t(`audits.sample.type.${page.pageType}`) }}<template v-if="page.note"> · {{ page.note }}</template>
                  </p>
                  <div v-if="!locked" class="grid gap-1">
                    <label :for="`sample-type-${index}`" class="text-sm font-medium">
                      {{ t('audits.sample.typeLabel') }}<span class="sr-only">: {{ label(page) }}</span>
                    </label>
                    <select :id="`sample-type-${index}`" v-model="page.pageType" :class="selectClass" data-testid="sample-type">
                      <option v-for="type in samplePageTypes" :key="type" :value="type">{{ t(`audits.sample.type.${type}`) }}</option>
                    </select>
                  </div>
                  <div v-if="!locked" class="grid gap-1">
                    <label :for="`sample-note-${index}`" class="text-sm font-medium">
                      {{ t('audits.sample.noteLabel') }}<span class="sr-only">: {{ label(page) }}</span>
                    </label>
                    <Input
                      :id="`sample-note-${index}`"
                      :model-value="page.note ?? ''"
                      maxlength="500"
                      autocomplete="off"
                      class="h-9"
                      @update:model-value="(value) => (page.note = String(value) || null)"
                    />
                  </div>
                  <Button
                    v-if="!locked"
                    variant="outline"
                    class="w-full md:w-fit"
                    data-testid="sample-remove"
                    @click="remove(index)"
                  >
                    <Trash2Icon aria-hidden="true" />
                    {{ t('audits.sample.remove') }}<span class="sr-only">: {{ label(page) }}</span>
                  </Button>
                </li>
              </ol>
            </div>

            <form v-if="!locked" class="grid max-w-3xl gap-4" novalidate aria-labelledby="sample-add-heading" data-testid="sample-add-form" @submit.prevent="addPage">
              <h3 id="sample-add-heading" class="font-medium">{{ t('audits.sample.addHeading') }}</h3>
              <FormField id="sample-add-url" v-slot="field" :label="t('audits.sample.url')" :hint="t('audits.sample.urlHint')" :error="addError">
                <Input v-bind="field" v-model="addForm.url" type="url" inputmode="url" autocomplete="off" class="h-9" />
              </FormField>
              <div class="grid gap-5 sm:grid-cols-2">
                <FormField id="sample-add-type" v-slot="field" :label="t('audits.sample.typeLabel')">
                  <select v-bind="field" v-model="addForm.pageType" :class="selectClass">
                    <option v-for="type in samplePageTypes" :key="type" :value="type">{{ t(`audits.sample.type.${type}`) }}</option>
                  </select>
                </FormField>
                <FormField id="sample-add-note" v-slot="field" :label="t('audits.sample.noteLabel')">
                  <Input v-bind="field" v-model="addForm.note" maxlength="500" autocomplete="off" class="h-9" />
                </FormField>
              </div>
              <Button type="submit" variant="outline" class="w-full sm:w-fit" data-testid="sample-add">
                <PlusIcon aria-hidden="true" />
                {{ t('audits.sample.add') }}
              </Button>
            </form>

            <div v-if="!locked" class="grid gap-3">
              <p v-if="dirty" class="text-sm font-medium" data-testid="sample-unsaved">{{ t('audits.sample.unsaved') }}</p>
              <Alert v-if="sampleError" variant="destructive" role="alert">
                <AlertDescription>{{ sampleError }}</AlertDescription>
              </Alert>
              <Button class="w-full sm:w-fit" :disabled="savingSample" data-testid="sample-save" @click="saveSample">
                {{ savingSample ? t('audits.sample.saving') : t('audits.sample.save') }}
              </Button>
            </div>
          </CardContent>
        </Card>
      </section>

      <section v-if="audit.sample.frozenAt" aria-labelledby="sample-changes-heading" class="grid gap-3" data-testid="sample-changes">
        <h2 id="sample-changes-heading" class="text-lg font-semibold">{{ t('audits.changes.heading') }}</h2>
        <p v-if="audit.sample.changes.length === 0" class="text-muted-foreground text-sm">{{ t('audits.changes.empty') }}</p>
        <ul v-else class="grid gap-2">
          <li v-for="(change, index) in audit.sample.changes" :key="index" class="grid gap-0.5 text-sm" data-testid="sample-change">
            <span class="break-all">
              {{
                t('audits.changes.line', {
                  kind: t(`audits.changes.${change.kind}`),
                  url: change.url,
                  type: t(`audits.sample.type.${change.pageType}`),
                })
              }}
            </span>
            <span class="text-muted-foreground">
              {{ t('audits.changes.by', { date: dateTime(change.changedAt), user: change.user ?? t('audits.changes.unknownUser') }) }}
            </span>
          </li>
        </ul>
      </section>
    </template>
  </div>
</template>
