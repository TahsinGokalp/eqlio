<script setup lang="ts">
import { ArrowLeftIcon, PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  complianceStatuses,
  ConflictError,
  evaluationMethods,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  type ComplianceStatus,
  type EvaluationMethod,
  type Statement,
  type StatementContent,
} from '@/api'
import AuditReports from '@/components/audits/AuditReports.vue'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { locales } from '@/i18n'
import { formatAuditDate } from '@/lib/audits'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'

/**
 * An accessibility statement drafted from a completed audit: the content its template asks for, the status the audit
 * points to, an explicit confirmation before full compliance is declared while the audit has not shown it, and its
 * files once the mandatory content is there. The organisation is responsible for what it says.
 */
const { t, locale } = useI18n()
const { n } = useLocaleFormats()
const route = useRoute()
const router = useRouter()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const statementId = computed(() => String(route.params.statementId))
const statement = ref<Statement | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)

const template = computed(() => statement.value?.template ?? 'eu')
const bfsg = computed(() => template.value === 'germany' && form.value.basis === 'bfsg')
const uk = computed(() => template.value === 'unitedKingdom')
/** France's statement, drafted from an audit under the RGAA: its plans, technologies and test environment, and fixed recourse. */
const france = computed(() => template.value === 'france')
const kindName = computed(() =>
  statement.value
    ? statement.value.content.basis
      ? t(`statements.basis.${statement.value.content.basis}`)
      : statement.value.template === 'france'
        ? t('rgaa.statement.template')
        : t(`statements.template.${statement.value.template}`)
    : '',
)
/** For France, the audit's RGAA rates. */
const rgaaRates = computed(() => (france.value ? (statement.value?.audit.rgaa ?? null) : null))

/** A rate of the RGAA, given from 0 to 100, as a percentage with up to two decimals. */
function percent(value: number): string {
  return n(value / 100, { style: 'percent', maximumFractionDigits: 2 })
}
useDocumentTitle(() => (statement.value ? t('statements.editor.documentTitle', { kind: kindName.value }) : undefined))

/** Text fields of the content, edited as strings; empty means not given. */
type TextField =
  | 'siteName'
  | 'organisation'
  | 'scope'
  | 'legislation'
  | 'standard'
  | 'disproportionateBurden'
  | 'outOfScope'
  | 'alternatives'
  | 'preparedOn'
  | 'methodNote'
  | 'lastReviewedOn'
  | 'feedbackUrl'
  | 'contactEmail'
  | 'contactPhone'
  | 'contactDetails'
  | 'enforcementBody'
  | 'enforcementUrl'
  | 'enforcementContact'
  | 'serviceDescription'
  | 'serviceDelivery'
  | 'improvements'
  | 'reportUrl'
  | 'multiYearPlanUrl'
  | 'actionPlanUrl'
  | 'technologies'
  | 'testEnvironment'
  | 'tools'
const textFields: TextField[] = [
  'siteName',
  'organisation',
  'scope',
  'legislation',
  'standard',
  'disproportionateBurden',
  'outOfScope',
  'alternatives',
  'preparedOn',
  'methodNote',
  'lastReviewedOn',
  'feedbackUrl',
  'contactEmail',
  'contactPhone',
  'contactDetails',
  'enforcementBody',
  'enforcementUrl',
  'enforcementContact',
  'serviceDescription',
  'serviceDelivery',
  'improvements',
  'reportUrl',
  'multiYearPlanUrl',
  'actionPlanUrl',
  'technologies',
  'testEnvironment',
  'tools',
]
/** Address fields, checked as http or https addresses. */
const urlFields = ['feedbackUrl', 'enforcementUrl', 'reportUrl', 'multiYearPlanUrl', 'actionPlanUrl'] as const
/** The fields of the statement that only France's template has; its missing-field names come with the RGAA's messages. */
const frenchFields = ['multiYearPlanUrl', 'technologies', 'testEnvironment']

interface ItemForm {
  key: number
  criterion: string
  text: string
}

interface Form extends Record<TextField, string> {
  basis: StatementContent['basis']
  status: '' | ComplianceStatus
  method: EvaluationMethod
  northernIreland: boolean
  items: ItemForm[]
}

let nextKey = 0
const form = ref<Form>(emptyForm())
const errors = ref<Partial<Record<string, string>>>({})
const saveError = ref('')
const saving = ref(false)
const confirmFull = ref(false)
const announcement = ref('')

function emptyForm(): Form {
  return {
    ...(Object.fromEntries(textFields.map((field) => [field, ''])) as Record<TextField, string>),
    basis: null,
    status: '',
    method: 'selfAssessment',
    northernIreland: false,
    items: [],
  }
}

function fill(loaded: Statement) {
  const content = loaded.content
  form.value = {
    ...(Object.fromEntries(textFields.map((field) => [field, content[field] ?? ''])) as Record<TextField, string>),
    basis: content.basis,
    status: content.status ?? '',
    method: content.method,
    northernIreland: content.northernIreland,
    items: content.nonCompliances.map((item) => ({ key: nextKey++, criterion: item.criterion ?? '', text: item.text })),
  }
  confirmFull.value = false
}

async function load() {
  try {
    const loaded = await api.getStatement(projectId.value, auditId.value, statementId.value)
    statement.value = loaded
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

watch([projectId, auditId, statementId], load, { immediate: true })

const statusModel = computed({
  get: () => form.value.status as string,
  set: (value: string) => {
    form.value.status = value as ComplianceStatus
  },
})
const methodModel = computed({
  get: () => form.value.method as string,
  set: (value: string) => {
    form.value.method = value as EvaluationMethod
  },
})
const statusOptions = computed(() => complianceStatuses.map((value) => ({ value, label: t(`statements.status.${value}`) })))
const methodOptions = computed(() => evaluationMethods.map((value) => ({ value, label: t(`statements.method.${value}`) })))

/** Full compliance chosen while the audit has criteria failed or not evaluated, and not yet confirmed. */
const needsConfirmation = computed(
  () => form.value.status === 'full' && !!statement.value?.fullNeedsConfirmation && !statement.value.fullConfirmedAt,
)

const summary = computed(() => statement.value?.audit.summary)

const enforcementLabels = computed(() =>
  bfsg.value ? 'market' : template.value === 'germany' ? 'conciliation' : 'enforcement',
)

async function addItem() {
  form.value.items.push({ key: nextKey++, criterion: '', text: '' })
  await nextTick()
  document.getElementById(`item-${form.value.items.length - 1}-text`)?.focus()
}

async function removeItem(index: number) {
  form.value.items.splice(index, 1)
  announcement.value = t('statements.editor.items.removed', { number: index + 1 })
  await nextTick()
  document.getElementById('items-heading')?.focus()
}

function content(): StatementContent {
  const value = (field: TextField) => form.value[field].trim() || null
  return {
    ...(Object.fromEntries(textFields.map((field) => [field, value(field)])) as Record<TextField, string | null>),
    basis: form.value.basis,
    status: bfsg.value ? null : form.value.status || null,
    method: form.value.method,
    northernIreland: form.value.northernIreland,
    nonCompliances: form.value.items.map((item) => ({ criterion: item.criterion.trim() || null, text: item.text.trim() })),
  } as StatementContent
}

/** The order fields are checked and focused in. */
const fieldOrder = [
  'organisation',
  'siteName',
  'scope',
  'legislation',
  'standard',
  'serviceDescription',
  'serviceDelivery',
  'multiYearPlanUrl',
  'actionPlanUrl',
  'status',
  'confirmFull',
  'nonCompliances',
  'disproportionateBurden',
  'outOfScope',
  'alternatives',
  'preparedOn',
  'method',
  'methodNote',
  'lastReviewedOn',
  'reportUrl',
  'technologies',
  'testEnvironment',
  'tools',
  'feedbackUrl',
  'contactEmail',
  'contactPhone',
  'contactDetails',
  'enforcementBody',
  'enforcementUrl',
  'enforcementContact',
  'improvements',
]

async function focusFirstError() {
  const field = fieldOrder.find((name) => errors.value[name])
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(field === 'nonCompliances' ? 'items-heading' : `statement-${field}`)?.focus()
  return true
}

function check(): Record<string, string> {
  const found: Record<string, string> = {}
  const url = /^https?:\/\/\S+$/i
  for (const field of urlFields) {
    const value = form.value[field].trim()
    if (value && !url.test(value)) {
      found[field] = t('statements.editor.errors.url')
    }
  }
  const email = form.value.contactEmail.trim()
  if (email && !/^[^\s@]+@[^\s@]+$/.test(email)) {
    found.contactEmail = t('statements.editor.errors.email')
  }
  if (form.value.items.some((item) => !item.text.trim())) {
    found.nonCompliances = t('statements.editor.errors.itemText')
  }
  if (needsConfirmation.value && !confirmFull.value) {
    found.confirmFull = t('statements.editor.errors.confirmFull')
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
    const saved = await api.updateStatement(projectId.value, auditId.value, statementId.value, content(), confirmFull.value)
    statement.value = saved
    fill(saved)
    announcement.value = t('statements.editor.saved')
    toast.success(t('statements.editor.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      errors.value = Object.fromEntries(
        Object.keys(failure.fields).map((field) => [
          field,
          t(`statements.editor.errors.${(urlFields as readonly string[]).includes(field) ? 'url' : field === 'contactEmail' ? 'email' : field === 'nonCompliances' ? 'items' : 'length'}`),
        ]),
      )
    } else if (failure instanceof ConflictError && failure.code === 'confirmationRequired') {
      errors.value = { confirmFull: t('statements.editor.errors.confirmFull') }
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      saveError.value = commonErrorMessage(failure, t, 'statements.editor.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

const missing = computed(() => statement.value?.missing ?? [])

function missingLabel(field: string) {
  return frenchFields.includes(field) ? t(`rgaa.statement.missing.${field}`) : t(`statements.editor.missing.fields.${field}`)
}

function missingTarget(field: string) {
  return field === 'nonAccessibleContent' ? '#items-heading' : field === 'feedback' ? '#statement-feedbackUrl' : `#statement-${field}`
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
    await api.deleteStatement(projectId.value, auditId.value, statementId.value)
    deleteOpen.value = false
    toast.success(t('statements.editor.delete.done'))
    await router.push({ name: 'audit-statements', params: { id: projectId.value, auditId: auditId.value } })
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      deleteOpen.value = false
      await router.push({ name: 'audit-statements', params: { id: projectId.value, auditId: auditId.value } })
    } else if (!(failure instanceof UnauthorizedError)) {
      deleteError.value = commonErrorMessage(failure, t, 'statements.editor.delete.failed')
    }
  } finally {
    deleting.value = false
  }
}

function languageName(code: string) {
  return locales.find((item) => item.code === code)?.name ?? code
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit-statements', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('statements.editor.back') }}
    </RouterLink>

    <div class="grid min-w-0 grid-cols-1 gap-1 wrap-anywhere">
      <PageHeading>{{ t('statements.editor.title') }}<template v-if="statement">: {{ kindName }}</template></PageHeading>
      <p v-if="statement" class="text-sm">
        <span :lang="statement.language">{{ languageName(statement.language) }}</span>
        · {{ statement.audit.auditName }} ({{ formatAuditDate(statement.audit.date, locale) }})
      </p>
    </div>

    <p class="max-w-3xl rounded-md border-2 p-3 text-sm font-medium" data-testid="statement-responsibility">
      {{ t('statements.responsibility') }}
    </p>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('statements.editor.notFound') : t('statements.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!statement && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <p class="sr-only" role="status">{{ announcement }}</p>

    <template v-if="statement && summary">
      <section aria-labelledby="from-audit-heading" class="grid max-w-3xl gap-2 text-sm" data-testid="statement-audit">
        <h2 id="from-audit-heading" class="text-lg font-semibold">{{ t('statements.editor.fromAudit.heading') }}</h2>
        <p>
          {{
            t('statements.editor.fromAudit.counts', {
              total: summary.total,
              passed: summary.passed,
              failed: summary.failed,
              notApplicable: summary.notApplicable,
              notEvaluated: summary.notEvaluated,
            })
          }}
        </p>
        <template v-if="france && rgaaRates">
          <p v-if="rgaaRates.complete" data-testid="statement-rgaa-rates">
            {{
              [
                rgaaRates.percentage !== null ? t('rgaa.results.percentage', { value: percent(rgaaRates.percentage) }) : t('rgaa.results.noneApplicable'),
                rgaaRates.average !== null ? t('rgaa.results.average', { value: percent(rgaaRates.average) }) : '',
              ]
                .filter(Boolean)
                .join(' · ')
            }}
          </p>
          <p v-else data-testid="statement-rgaa-rates">{{ t('rgaa.results.notAvailable', { count: rgaaRates.openCells }, rgaaRates.openCells) }}</p>
          <p>{{ t('rgaa.statement.suggestedRule') }}</p>
        </template>
        <p v-if="!bfsg" data-testid="statement-suggestion">
          {{ statement.suggested ? t('statements.editor.fromAudit.suggested', { status: t(`statements.status.${statement.suggested}`) }) : t('statements.editor.fromAudit.noSuggestion') }}
          <template v-if="statement.suggested === 'full'"> {{ t('statements.editor.fromAudit.fullChosenByPerson') }}</template>
        </p>
        <p>{{ t('statements.editor.fromAudit.items', { count: statement.failed.length }, statement.failed.length) }}</p>
      </section>

      <section
        v-if="missing.length > 0"
        aria-labelledby="missing-heading"
        class="grid max-w-3xl gap-1 rounded-md border p-3 text-sm"
        data-testid="statement-missing"
      >
        <h2 id="missing-heading" tabindex="-1" class="text-base font-semibold outline-hidden">{{ t('statements.editor.missing.heading') }}</h2>
        <p>{{ t('statements.editor.missing.intro') }}</p>
        <ul class="grid list-disc gap-1 pl-5">
          <li v-for="field in missing" :key="field">
            <a :href="missingTarget(field)" class="text-primary underline underline-offset-4">{{ missingLabel(field) }}</a>
          </li>
        </ul>
      </section>

      <form class="grid max-w-3xl gap-8" novalidate data-testid="statement-form" @submit.prevent="save">
        <fieldset class="grid gap-4">
          <legend class="mb-2 text-lg font-semibold">{{ t('statements.editor.sections.organisation') }}</legend>
          <FormField id="statement-organisation" v-slot="field" :label="t('statements.editor.fields.organisation')" :error="errors.organisation">
            <Input v-bind="field" v-model="form.organisation" autocomplete="organization" maxlength="300" class="h-9" />
          </FormField>
          <FormField v-if="uk || france" id="statement-siteName" v-slot="field" :label="t('statements.editor.fields.siteName')" :error="errors.siteName">
            <Input v-bind="field" v-model="form.siteName" autocomplete="off" maxlength="300" class="h-9" />
          </FormField>
          <FormField
            id="statement-scope"
            v-slot="field"
            :label="t('statements.editor.fields.scope')"
            :hint="t('statements.editor.hints.scope')"
            :error="errors.scope"
          >
            <Textarea v-bind="field" v-model="form.scope" maxlength="4000" class="font-sans" />
          </FormField>
          <FormField
            v-if="!uk && !bfsg"
            id="statement-legislation"
            v-slot="field"
            :label="t('statements.editor.fields.legislation')"
            :hint="t('statements.editor.hints.legislation')"
            :error="errors.legislation"
          >
            <Input v-bind="field" v-model="form.legislation" autocomplete="off" maxlength="300" class="h-9" />
          </FormField>
          <FormField
            v-if="!uk"
            id="statement-standard"
            v-slot="field"
            :label="t('statements.editor.fields.standard')"
            :hint="t('statements.editor.hints.standard')"
            :error="errors.standard"
          >
            <Input v-bind="field" v-model="form.standard" autocomplete="off" maxlength="300" class="h-9" />
          </FormField>
          <template v-if="bfsg">
            <FormField id="statement-serviceDescription" v-slot="field" :label="t('statements.editor.fields.serviceDescription')" :error="errors.serviceDescription">
              <Textarea v-bind="field" v-model="form.serviceDescription" maxlength="4000" class="font-sans" />
            </FormField>
            <FormField id="statement-serviceDelivery" v-slot="field" :label="t('statements.editor.fields.serviceDelivery')" :error="errors.serviceDelivery">
              <Textarea v-bind="field" v-model="form.serviceDelivery" maxlength="4000" class="font-sans" />
            </FormField>
          </template>
        </fieldset>

        <fieldset v-if="france" class="grid gap-4" data-testid="statement-plans">
          <legend class="mb-2 text-lg font-semibold">{{ t('rgaa.statement.sections.plans') }}</legend>
          <p class="text-sm">{{ t('rgaa.statement.hints.plans') }}</p>
          <FormField id="statement-multiYearPlanUrl" v-slot="field" :label="t('rgaa.statement.fields.multiYearPlanUrl')" :error="errors.multiYearPlanUrl">
            <Input v-bind="field" v-model="form.multiYearPlanUrl" type="url" autocomplete="url" maxlength="2000" class="h-9" />
          </FormField>
          <FormField id="statement-actionPlanUrl" v-slot="field" :label="t('rgaa.statement.fields.actionPlanUrl')" :error="errors.actionPlanUrl">
            <Input v-bind="field" v-model="form.actionPlanUrl" type="url" autocomplete="url" maxlength="2000" class="h-9" />
          </FormField>
        </fieldset>

        <fieldset v-if="!bfsg" class="grid gap-3" data-testid="statement-status">
          <legend class="mb-2 text-lg font-semibold">{{ t('statements.editor.sections.status') }}</legend>
          <ChoiceGroup
            id="statement-status"
            v-model="statusModel"
            type="radio"
            :legend="t('statements.editor.fields.status')"
            :hint="t('statements.editor.hints.status')"
            :options="statusOptions"
            :error="errors.status"
          />
          <div v-if="needsConfirmation" class="grid gap-2 rounded-md border-2 p-3 text-sm" data-testid="statement-confirm-full">
            <p class="font-semibold">
              {{
                rgaaRates
                  ? t('statements.editor.confirm.warning', { failed: rgaaRates.nonConforming, notEvaluated: rgaaRates.notTested })
                  : t('statements.editor.confirm.warning', { failed: summary.failed, notEvaluated: summary.notEvaluated })
              }}
            </p>
            <p>{{ t('statements.editor.confirm.explain') }}</p>
            <label for="statement-confirmFull" class="flex min-h-6 cursor-pointer items-start gap-2">
              <input
                id="statement-confirmFull"
                v-model="confirmFull"
                type="checkbox"
                class="accent-primary mt-0.5 size-4 shrink-0"
                :aria-invalid="errors.confirmFull ? 'true' : undefined"
                :aria-describedby="errors.confirmFull ? 'statement-confirmFull-error' : undefined"
              />
              <span>{{ t('statements.editor.confirm.label') }}</span>
            </label>
            <p v-if="errors.confirmFull" id="statement-confirmFull-error" class="text-destructive font-medium">{{ errors.confirmFull }}</p>
          </div>
          <p v-else-if="form.status === 'full' && statement.fullConfirmedAt" class="text-sm" data-testid="statement-full-confirmed">
            {{ t('statements.editor.confirm.done') }}
          </p>
        </fieldset>

        <fieldset class="grid gap-4">
          <legend class="mb-2 text-lg font-semibold">{{ t(bfsg ? 'statements.editor.sections.barriers' : 'statements.editor.sections.nonAccessible') }}</legend>
          <h3 id="items-heading" tabindex="-1" class="text-base font-semibold outline-hidden">{{ t('statements.editor.items.heading') }}</h3>
          <p class="text-sm">{{ t('statements.editor.items.intro') }}</p>
          <p v-if="errors.nonCompliances" class="text-destructive text-sm" role="alert">{{ errors.nonCompliances }}</p>
          <p v-if="form.items.length === 0" class="text-muted-foreground text-sm">{{ t('statements.editor.items.empty') }}</p>
          <fieldset v-for="(item, index) in form.items" :key="item.key" class="grid gap-3 rounded-xl border p-4" :data-testid="`item-${index}`">
            <legend class="px-1 text-sm font-semibold">{{ t('statements.editor.items.item', { number: index + 1 }) }}</legend>
            <FormField :id="`item-${index}-text`" v-slot="field" :label="t('statements.editor.items.text')" :hint="t('statements.editor.items.textHint')">
              <Textarea v-bind="field" v-model="item.text" maxlength="1000" class="font-sans" />
            </FormField>
            <FormField :id="`item-${index}-criterion`" v-slot="field" :label="t('statements.editor.items.criterion')" :hint="t('statements.editor.items.criterionHint')">
              <Input v-bind="field" v-model="item.criterion" autocomplete="off" maxlength="16" class="h-9 sm:max-w-40" />
            </FormField>
            <Button type="button" variant="outline" size="sm" class="w-fit" @click="removeItem(index)">
              <Trash2Icon aria-hidden="true" />
              {{ t('statements.editor.items.remove') }}
              <span class="sr-only">{{ t('statements.editor.items.removeLabel', { number: index + 1 }) }}</span>
            </Button>
          </fieldset>
          <Button type="button" variant="outline" class="w-fit" data-testid="item-add" @click="addItem">
            <PlusIcon aria-hidden="true" />
            {{ t('statements.editor.items.add') }}
          </Button>
          <template v-if="!bfsg">
            <FormField id="statement-disproportionateBurden" v-slot="field" :label="t('statements.editor.fields.disproportionateBurden')" :hint="t('statements.editor.hints.disproportionateBurden')" :error="errors.disproportionateBurden">
              <Textarea v-bind="field" v-model="form.disproportionateBurden" maxlength="4000" class="font-sans" />
            </FormField>
            <FormField id="statement-outOfScope" v-slot="field" :label="t('statements.editor.fields.outOfScope')" :error="errors.outOfScope">
              <Textarea v-bind="field" v-model="form.outOfScope" maxlength="4000" class="font-sans" />
            </FormField>
          </template>
          <FormField id="statement-alternatives" v-slot="field" :label="t('statements.editor.fields.alternatives')" :error="errors.alternatives">
            <Textarea v-bind="field" v-model="form.alternatives" maxlength="4000" class="font-sans" />
          </FormField>
        </fieldset>

        <fieldset class="grid gap-4">
          <legend class="mb-2 text-lg font-semibold">{{ t('statements.editor.sections.preparation') }}</legend>
          <p class="text-sm">{{ t('statements.editor.hints.preparation', { pages: statement.audit.samplePages, date: formatAuditDate(statement.audit.date, locale) }) }}</p>
          <div class="grid gap-4 sm:grid-cols-2">
            <FormField id="statement-preparedOn" v-slot="field" :label="t('statements.editor.fields.preparedOn')" :error="errors.preparedOn">
              <Input v-bind="field" v-model="form.preparedOn" type="date" class="h-9" />
            </FormField>
            <FormField id="statement-lastReviewedOn" v-slot="field" :label="t('statements.editor.fields.lastReviewedOn')" :error="errors.lastReviewedOn">
              <Input v-bind="field" v-model="form.lastReviewedOn" type="date" class="h-9" />
            </FormField>
          </div>
          <ChoiceGroup id="statement-method" v-model="methodModel" type="radio" :legend="t('statements.editor.fields.method')" :options="methodOptions" />
          <FormField id="statement-methodNote" v-slot="field" :label="t('statements.editor.fields.methodNote')" :error="errors.methodNote">
            <Textarea v-bind="field" v-model="form.methodNote" maxlength="4000" class="font-sans" />
          </FormField>
          <FormField id="statement-reportUrl" v-slot="field" :label="t('statements.editor.fields.reportUrl')" :error="errors.reportUrl">
            <Input v-bind="field" v-model="form.reportUrl" type="url" autocomplete="url" maxlength="2000" class="h-9" />
          </FormField>
          <template v-if="france">
            <FormField
              id="statement-technologies"
              v-slot="field"
              :label="t('rgaa.statement.fields.technologies')"
              :hint="t('rgaa.statement.hints.technologies')"
              :error="errors.technologies"
            >
              <Textarea v-bind="field" v-model="form.technologies" maxlength="4000" class="font-sans" />
            </FormField>
            <FormField
              id="statement-testEnvironment"
              v-slot="field"
              :label="t('rgaa.statement.fields.testEnvironment')"
              :hint="t('rgaa.statement.hints.testEnvironment')"
              :error="errors.testEnvironment"
            >
              <Textarea v-bind="field" v-model="form.testEnvironment" maxlength="4000" class="font-sans" />
            </FormField>
            <FormField id="statement-tools" v-slot="field" :label="t('rgaa.statement.fields.tools')" :hint="t('rgaa.statement.hints.tools')" :error="errors.tools">
              <Textarea v-bind="field" v-model="form.tools" maxlength="4000" class="font-sans" />
            </FormField>
            <p class="text-sm" data-testid="statement-pages">
              {{ t('rgaa.statement.hints.pages', { count: statement.audit.pageUrls?.length ?? statement.audit.samplePages }) }}
            </p>
          </template>
        </fieldset>

        <fieldset class="grid gap-4">
          <legend class="mb-2 text-lg font-semibold">{{ t('statements.editor.sections.feedback') }}</legend>
          <p class="text-sm">{{ t(bfsg ? 'statements.editor.hints.feedbackOptional' : 'statements.editor.hints.feedback') }}</p>
          <FormField id="statement-feedbackUrl" v-slot="field" :label="t('statements.editor.fields.feedbackUrl')" :error="errors.feedbackUrl">
            <Input v-bind="field" v-model="form.feedbackUrl" type="url" autocomplete="url" maxlength="2000" class="h-9" />
          </FormField>
          <div class="grid gap-4 sm:grid-cols-2">
            <FormField id="statement-contactEmail" v-slot="field" :label="t('statements.editor.fields.contactEmail')" :error="errors.contactEmail">
              <Input v-bind="field" v-model="form.contactEmail" type="email" autocomplete="email" maxlength="300" class="h-9" />
            </FormField>
            <FormField id="statement-contactPhone" v-slot="field" :label="t('statements.editor.fields.contactPhone')" :error="errors.contactPhone">
              <Input v-bind="field" v-model="form.contactPhone" type="tel" autocomplete="tel" maxlength="300" class="h-9" />
            </FormField>
          </div>
          <FormField id="statement-contactDetails" v-slot="field" :label="t('statements.editor.fields.contactDetails')" :error="errors.contactDetails">
            <Textarea v-bind="field" v-model="form.contactDetails" maxlength="4000" class="font-sans" />
          </FormField>
        </fieldset>

        <fieldset v-if="france" class="grid gap-4" data-testid="statement-recourse">
          <legend class="mb-2 text-lg font-semibold">{{ t('rgaa.statement.sections.recourse') }}</legend>
          <p class="text-sm">{{ t('rgaa.statement.hints.recourse') }}</p>
        </fieldset>

        <fieldset v-else class="grid gap-4">
          <legend class="mb-2 text-lg font-semibold">{{ t(`statements.editor.sections.${enforcementLabels}`) }}</legend>
          <template v-if="uk">
            <p class="text-sm">{{ t('statements.editor.hints.ukEnforcement') }}</p>
            <label for="statement-northernIreland" class="flex min-h-6 cursor-pointer items-start gap-2 text-sm">
              <input id="statement-northernIreland" v-model="form.northernIreland" type="checkbox" class="accent-primary mt-0.5 size-4 shrink-0" />
              <span>{{ t('statements.editor.fields.northernIreland') }}</span>
            </label>
          </template>
          <template v-else>
            <p class="text-sm">{{ t(`statements.editor.hints.${enforcementLabels}`) }}</p>
            <FormField id="statement-enforcementBody" v-slot="field" :label="t('statements.editor.fields.enforcementBody')" :error="errors.enforcementBody">
              <Input v-bind="field" v-model="form.enforcementBody" autocomplete="off" maxlength="300" class="h-9" />
            </FormField>
            <FormField id="statement-enforcementUrl" v-slot="field" :label="t('statements.editor.fields.enforcementUrl')" :error="errors.enforcementUrl">
              <Input v-bind="field" v-model="form.enforcementUrl" type="url" autocomplete="url" maxlength="2000" class="h-9" />
            </FormField>
            <FormField id="statement-enforcementContact" v-slot="field" :label="t('statements.editor.fields.enforcementContact')" :error="errors.enforcementContact">
              <Textarea v-bind="field" v-model="form.enforcementContact" maxlength="4000" class="font-sans" />
            </FormField>
          </template>
        </fieldset>

        <fieldset class="grid gap-4">
          <legend class="mb-2 text-lg font-semibold">{{ t('statements.editor.sections.optional') }}</legend>
          <FormField id="statement-improvements" v-slot="field" :label="t('statements.editor.fields.improvements')" :error="errors.improvements">
            <Textarea v-bind="field" v-model="form.improvements" maxlength="4000" class="font-sans" />
          </FormField>
        </fieldset>

        <Alert v-if="saveError" variant="destructive" role="alert">
          <AlertDescription>{{ saveError }}</AlertDescription>
        </Alert>
        <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="statement-save">
          {{ saving ? t('statements.editor.saving') : t('statements.editor.save') }}
        </Button>
      </form>

      <div class="max-w-3xl">
        <AuditReports
          :project-id="projectId"
          :audit-id="auditId"
          kind="statement"
          :statement-id="statementId"
          :statement-language="statement.language"
          @incomplete="showMissing"
        />
      </div>

      <section aria-labelledby="statement-delete-heading" class="grid max-w-3xl gap-2">
        <h2 id="statement-delete-heading" class="text-lg font-semibold">{{ t('statements.editor.delete.heading') }}</h2>
        <p class="text-sm">{{ t('statements.editor.delete.intro') }}</p>
        <Button type="button" variant="outline" class="w-fit" data-testid="statement-delete" @click="deleteOpen = true">
          <Trash2Icon aria-hidden="true" />
          {{ t('statements.editor.delete.button') }}
        </Button>
      </section>

      <Dialog v-model:open="deleteOpen">
        <DialogContent class="sm:max-w-md" role="alertdialog" data-testid="statement-delete-dialog">
          <DialogHeader>
            <DialogTitle>{{ t('statements.editor.delete.title') }}</DialogTitle>
            <DialogDescription>{{ t('statements.editor.delete.body') }}</DialogDescription>
          </DialogHeader>
          <Alert v-if="deleteError" variant="destructive" role="alert">
            <AlertDescription>{{ deleteError }}</AlertDescription>
          </Alert>
          <DialogFooter>
            <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('common.cancel') }}</Button>
            <Button type="button" variant="destructive" :disabled="deleting" data-testid="statement-delete-confirm" @click="remove">
              {{ deleting ? t('statements.editor.delete.deleting') : t('statements.editor.delete.confirm') }}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </template>
  </div>
</template>
