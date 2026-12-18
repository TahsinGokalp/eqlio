<script setup lang="ts">
import { ArrowLeftIcon, FilePlusIcon, LockIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute, useRouter } from 'vue-router'
import {
  api,
  ConflictError,
  conformanceEditions,
  conformanceLanguages,
  NotFoundError,
  UnauthorizedError,
  type Audit,
  type ConformanceEdition,
  type ConformanceReportSummary,
  type ProjectLanguage,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { locales } from '@/i18n'
import { selectClass } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

/**
 * The accessibility conformance reports of an audit, and a new one drafted from it once the audit is completed and
 * locked: the WCAG, Section 508, EU or international edition, in English, Turkish or German.
 */
const { t, d } = useLocaleFormats()
const route = useRoute()
const router = useRouter()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const audit = ref<Audit | null>(null)
const reports = ref<ConformanceReportSummary[]>([])
const error = ref<'notFound' | 'loadFailed' | null>(null)
const locked = computed(() => !!audit.value?.lockedAt)
const supported = computed(() => audit.value?.standard === 'wcag' || audit.value?.standard === 'en301549')
useDocumentTitle(() => (audit.value ? t('conformance.documentTitle', { name: audit.value.name }) : undefined))

async function load() {
  try {
    const [loaded, list] = await Promise.all([
      api.getAudit(projectId.value, auditId.value),
      api.listConformanceReports(projectId.value, auditId.value),
    ])
    audit.value = loaded
    reports.value = list
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId], load, { immediate: true })

const edition = ref<ConformanceEdition>('wcag')
const language = ref<ProjectLanguage>('en')
const creating = ref(false)
const createError = ref('')

const editionModel = computed({
  get: () => edition.value as string,
  set: (value: string) => {
    edition.value = value as ConformanceEdition
  },
})
const editionOptions = computed(() => conformanceEditions.map((value) => ({ value, label: t(`conformance.edition.${value}`) })))
const languages = computed(() => locales.filter((locale) => conformanceLanguages.includes(locale.code)))

async function create() {
  createError.value = ''
  creating.value = true
  try {
    const report = await api.createConformanceReport(projectId.value, auditId.value, { edition: edition.value, language: language.value })
    await router.push({ name: 'audit-conformance-report', params: { id: projectId.value, auditId: auditId.value, reportId: report.id } })
  } catch (failure) {
    if (failure instanceof ConflictError && failure.code === 'notCompleted') {
      createError.value = t('conformance.notCompleted')
    } else if (failure instanceof ConflictError && failure.code === 'unsupportedStandard') {
      createError.value = t('conformance.unsupported')
    } else if (!(failure instanceof UnauthorizedError)) {
      createError.value = commonErrorMessage(failure, t, 'conformance.createFailed')
    }
  } finally {
    creating.value = false
  }
}

function languageName(code: string) {
  return locales.find((locale) => locale.code === code)?.name ?? code
}

function state(report: ConformanceReportSummary) {
  if (report.missing > 0) {
    return report.undecided > 0
      ? t('conformance.undecidedCount', { count: report.undecided }, report.undecided)
      : t('conformance.missingCount', { count: report.missing }, report.missing)
  }
  return report.notEvaluated > 0
    ? t('conformance.incompleteCount', { count: report.notEvaluated }, report.notEvaluated)
    : t('conformance.ready')
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('conformance.backToAudit') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        {{ t('conformance.title') }}<template v-if="audit">: {{ audit.name }}</template>
      </PageHeading>
      <p class="max-w-3xl text-sm">{{ t('conformance.intro') }}</p>
    </div>

    <p class="max-w-3xl rounded-md border-2 p-3 text-sm font-medium" data-testid="conformance-responsibility">
      {{ t('conformance.responsibility') }}
    </p>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('conformance.notFound') : t('conformance.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!audit && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="audit">
      <section aria-labelledby="conformance-list-heading" class="grid max-w-3xl gap-3" data-testid="conformance-list">
        <h2 id="conformance-list-heading" class="text-lg font-semibold">{{ t('conformance.listHeading') }}</h2>
        <p v-if="reports.length === 0" class="text-muted-foreground text-sm">{{ t('conformance.empty') }}</p>
        <ul v-else class="grid gap-2">
          <li v-for="report in reports" :key="report.id" class="grid gap-1 rounded-md border p-3 text-sm">
            <RouterLink
              :to="{ name: 'audit-conformance-report', params: { id: projectId, auditId, reportId: report.id } }"
              class="text-primary w-fit font-medium underline underline-offset-4 wrap-anywhere"
            >
              {{ report.productName || t('conformance.noProduct') }} · {{ t(`conformance.edition.${report.edition}`) }} ·
              <span :lang="report.language">{{ languageName(report.language) }}</span>
            </RouterLink>
            <p>{{ state(report) }}</p>
            <p class="text-muted-foreground">{{ t('conformance.updated', { date: d(new Date(report.updatedAt), { dateStyle: 'medium', timeStyle: 'short' }) }) }}</p>
          </li>
        </ul>
      </section>

      <p v-if="!supported" class="max-w-3xl text-sm" data-testid="conformance-unsupported">{{ t('conformance.unsupported') }}</p>
      <p v-else-if="!locked" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="conformance-not-completed">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>
          {{ t('conformance.notCompleted') }}
          <RouterLink :to="{ name: 'audit-checklist', params: { id: projectId, auditId } }" class="text-primary underline underline-offset-4">
            {{ t('conformance.openChecklist') }}
          </RouterLink>
        </span>
      </p>

      <Card v-else-if="hasRole('member')" class="max-w-3xl">
        <CardHeader>
          <CardTitle as="h2" class="text-lg font-semibold">{{ t('conformance.newHeading') }}</CardTitle>
        </CardHeader>
        <CardContent>
          <form class="grid gap-4" novalidate data-testid="conformance-create" @submit.prevent="create">
            <ChoiceGroup id="conformance-edition" v-model="editionModel" type="radio" :legend="t('conformance.editionLegend')" :options="editionOptions" />
            <p class="text-sm" data-testid="conformance-edition-hint">{{ t(`conformance.editionHint.${edition}`) }}</p>
            <FormField id="conformance-language" v-slot="field" :label="t('conformance.language')" :hint="t('conformance.languageHint')">
              <select v-bind="field" v-model="language" :class="selectClass" data-testid="conformance-language">
                <option v-for="locale in languages" :key="locale.code" :value="locale.code" :lang="locale.code">{{ locale.name }}</option>
              </select>
            </FormField>
            <Alert v-if="createError" variant="destructive" role="alert">
              <AlertDescription>{{ createError }}</AlertDescription>
            </Alert>
            <Button type="submit" class="w-full sm:w-fit" :disabled="creating" data-testid="conformance-create-submit">
              <FilePlusIcon aria-hidden="true" />
              {{ creating ? t('conformance.creating') : t('conformance.create') }}
            </Button>
          </form>
        </CardContent>
      </Card>
    </template>
  </div>
</template>
