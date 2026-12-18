<script setup lang="ts">
import { ArrowLeftIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  auditPlatforms,
  auditStandards,
  defaultEn301549Version,
  en301549Versions,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  wcagLevels,
  wcagVersions,
  type AuditPlatform,
  type AuditStandard,
  type AuditSummary,
  type AuditTemplate,
  type ProjectDetail,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { formatAuditDate, selectClass, today } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { rgaa as rgaaData } from '@/lib/rgaa'
import { hasRole } from '@/session'

/** A project's manual audits, and a form to start one. */
const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()

const id = computed(() => String(route.params.id))
const project = ref<ProjectDetail | null>(null)
const audits = ref<AuditSummary[] | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
useDocumentTitle(() => project.value?.name)

const form = ref({
  name: '',
  date: today(),
  wcagVersion: '2.2',
  wcagLevel: 'AA',
  auditor: '',
  standard: 'wcag' as AuditStandard,
  enVersion: defaultEn301549Version as string,
  platform: 'web' as AuditPlatform,
  institution: '',
  requireSecondReview: false,
})
const errors = ref<Partial<Record<'name' | 'date' | 'auditor' | 'institution', string>>>({})
const turkey = computed(() => form.value.standard === 'turkeyLevelA')
/** EN 301 549 and BITV 2.0 both follow a version of EN 301 549, which fixes the WCAG version and level. */
const en301549 = computed(() => form.value.standard === 'en301549' || form.value.standard === 'bitv')
/** The RGAA fixes WCAG 2.1, Levels A and AA, and has one version. */
const rgaa = computed(() => form.value.standard === 'rgaa')
const enVersion = computed({
  get: () => form.value.enVersion,
  set: (value: string) => {
    form.value.enVersion = value
  },
})
const enVersionOptions = computed(() =>
  en301549Versions.map((v) => ({
    value: v.version,
    label: `${t('en301549.form.version', { version: v.version, wcag: v.wcagVersion })} – ${t(v.cited ? 'en301549.form.cited' : 'en301549.form.notCited')}`,
  })),
)
const standard = computed({
  get: () => form.value.standard as string,
  set: (value: string) => {
    form.value.standard = value as AuditStandard
  },
})
const platform = computed({
  get: () => form.value.platform as string,
  set: (value: string) => {
    form.value.platform = value as AuditPlatform
  },
})
const standardOptions = computed(() => auditStandards.map((value) => ({ value, label: t(`review.form.${value}`) })))
const platformOptions = computed(() => auditPlatforms.map((value) => ({ value, label: t(`review.form.${value}`) })))
const fields = ['name', 'date', 'auditor', 'institution'] as const
const formError = ref('')
const creating = ref(false)

// Templates

const templates = ref<AuditTemplate[]>([])
const templateId = ref('')
const templateName = ref('')
const templateError = ref('')
const savingTemplate = ref(false)

async function loadTemplates() {
  try {
    templates.value = await api.listAuditTemplates()
  } catch {
    templates.value = []
  }
}

/** Fills the form with a template's standard and settings; the template's sample settings come with it on start. */
function applyTemplate(value: string) {
  templateId.value = value
  const template = templates.value.find((item) => item.id === value)
  if (!template) return
  form.value.standard = template.standard
  form.value.platform = template.platform
  form.value.requireSecondReview = template.requireSecondReview
  if (template.checklistVersion && en301549Versions.some((v) => v.version === template.checklistVersion)) {
    form.value.enVersion = template.checklistVersion
  }
  if (template.standard === 'wcag') {
    form.value.wcagVersion = template.wcagVersion
    form.value.wcagLevel = template.wcagLevel
  }
}

const templateModel = computed({ get: () => templateId.value, set: applyTemplate })

async function saveTemplate() {
  templateError.value = ''
  const name = templateName.value.trim()
  if (!name || name.length > 200) {
    templateError.value = t('workspace.templates.errors.name')
    await nextTick()
    document.getElementById('audit-template-name')?.focus()
    return
  }
  savingTemplate.value = true
  try {
    const fixed = en301549Versions.find((v) => v.version === form.value.enVersion) ?? en301549Versions[0]
    const saved = await api.createAuditTemplate({
      name,
      standard: form.value.standard,
      wcagVersion: form.value.standard === 'wcag' ? form.value.wcagVersion : undefined,
      wcagLevel: form.value.standard === 'wcag' ? form.value.wcagLevel : undefined,
      checklistVersion: en301549.value ? fixed.version : undefined,
      platform: form.value.platform,
      requireSecondReview: form.value.requireSecondReview,
    })
    templateName.value = ''
    await loadTemplates()
    templateId.value = saved.id
    toast.success(t('workspace.templates.saved', { name: saved.name }))
  } catch (failure) {
    if (failure instanceof ValidationError) templateError.value = t('workspace.templates.errors.taken')
    else if (!(failure instanceof UnauthorizedError)) templateError.value = commonErrorMessage(failure, t, 'workspace.saveFailed')
  } finally {
    savingTemplate.value = false
  }
}

async function removeTemplate(template: AuditTemplate) {
  if (!window.confirm(t('workspace.templates.confirmRemove', { name: template.name }))) return
  try {
    await api.deleteAuditTemplate(template.id)
    if (templateId.value === template.id) templateId.value = ''
    await loadTemplates()
    toast.success(t('workspace.templates.removed', { name: template.name }))
    await nextTick()
    document.getElementById('audit-templates-heading')?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) toast.error(commonErrorMessage(failure, t, 'workspace.saveFailed'))
  }
}

async function load() {
  try {
    const [loaded, list] = await Promise.all([api.getProject(id.value), api.listAudits(id.value)])
    project.value = loaded
    audits.value = list
    form.value.wcagVersion = loaded.settings.wcagVersion
    form.value.wcagLevel = loaded.settings.wcagLevel
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch(id, load, { immediate: true })
void loadTemplates()

async function create() {
  formError.value = ''
  errors.value = {}
  const name = form.value.name.trim()
  if (!name || name.length > 200) {
    errors.value.name = t('audits.form.errors.name')
  }
  if (!form.value.date) {
    errors.value.date = t('audits.form.errors.date')
  }
  if (form.value.auditor.trim().length > 200) {
    errors.value.auditor = t('audits.form.errors.auditor')
  }
  if (turkey.value && form.value.institution.trim().length > 300) {
    errors.value.institution = t('review.form.errors.institution')
  }
  if (await focusFirstError()) {
    return
  }

  creating.value = true
  try {
    const { standard: chosen, platform: audited, institution, enVersion: version, requireSecondReview, ...base } = form.value
    const rest = { ...base, requireSecondReview: chosen === 'turkeyLevelA' ? false : requireSecondReview, templateId: templateId.value || undefined }
    const fixed = en301549Versions.find((v) => v.version === version) ?? en301549Versions[0]
    const audit = await api.createAudit(
      id.value,
      chosen === 'turkeyLevelA'
        ? { ...rest, name, auditor: rest.auditor.trim(), wcagVersion: '2.2', wcagLevel: 'A', standard: chosen, platform: audited, institution: institution.trim() }
        : chosen === 'en301549' || chosen === 'bitv'
          ? { ...rest, name, auditor: rest.auditor.trim(), wcagVersion: fixed.wcagVersion, wcagLevel: 'AA', standard: chosen, checklistVersion: fixed.version }
          : chosen === 'rgaa'
            ? { ...rest, name, auditor: rest.auditor.trim(), wcagVersion: rgaaData.wcagVersion, wcagLevel: 'AA', standard: chosen }
            : { ...rest, name, auditor: rest.auditor.trim() },
    )
    toast.success(t('audits.form.created'))
    await router.push({ name: 'audit', params: { id: id.value, auditId: audit.id } })
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of fields) {
        if (failure.has(field)) {
          errors.value[field] = field === 'institution' ? t('review.form.errors.institution') : t(`audits.form.errors.${field}`)
        }
      }
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'audits.form.createFailed')
    }
  } finally {
    creating.value = false
  }
}

async function focusFirstError() {
  const field = fields.find((name) => errors.value[name])
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(`audit-new-${field}`)?.focus()
  return true
}

function summary(audit: AuditSummary) {
  const text = t('audits.summary', {
    date: formatAuditDate(audit.date, locale.value),
    version: audit.wcagVersion,
    level: audit.wcagLevel,
    status: t(`audits.status.${audit.status}`),
    pages: t('audits.pages', audit.pageCount),
  })
  return audit.standard === 'turkeyLevelA'
    ? `${text} · ${t('review.standardName.turkeyLevelA', { version: audit.checklistVersion ?? '' })}`
    : audit.standard === 'en301549'
      ? `${text} · ${t('en301549.standardName', { version: audit.checklistVersion ?? '' })}`
      : audit.standard === 'bitv'
        ? `${text} · ${t('bitv.standardName', { version: audit.checklistVersion ?? '' })}`
        : audit.standard === 'rgaa'
          ? `${text} · ${t('rgaa.standardName', { version: audit.checklistVersion ?? rgaaData.version })}`
          : text
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'project', params: { id } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('audits.backToProject') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>{{ t('audits.title') }}</PageHeading>
      <p v-if="project" class="text-muted-foreground text-sm break-all">{{ project.name }}</p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('projects.detail.notFound') : t('audits.listFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!project && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="project && audits">
      <p class="max-w-3xl text-sm">{{ t('audits.intro') }}</p>

      <section aria-labelledby="audit-list-heading" class="grid gap-3">
        <h2 id="audit-list-heading" class="text-lg font-semibold">{{ t('audits.listLabel') }}</h2>
        <p v-if="audits.length === 0" class="text-muted-foreground text-sm" data-testid="audits-empty">{{ t('audits.empty') }}</p>
        <ul v-else class="grid gap-2" data-testid="audit-list">
          <li v-for="audit in audits" :key="audit.id" class="border-border grid gap-1 rounded-md border p-3">
            <RouterLink
              :to="{ name: 'audit', params: { id, auditId: audit.id } }"
              class="text-primary w-fit font-medium break-all underline underline-offset-4"
            >
              {{ audit.name }}
            </RouterLink>
            <p class="text-muted-foreground text-sm">{{ summary(audit) }}</p>
            <p v-if="audit.auditor" class="text-muted-foreground text-sm break-all">{{ t('audits.form.auditor') }}: {{ audit.auditor }}</p>
          </li>
        </ul>
      </section>

      <section v-if="hasRole('member')" aria-labelledby="audit-new-heading">
        <Card>
          <CardHeader>
            <CardTitle id="audit-new-heading" as="h2" class="text-lg font-semibold">{{ t('audits.form.newHeading') }}</CardTitle>
          </CardHeader>
          <CardContent>
            <form class="grid max-w-3xl gap-5" novalidate data-testid="audit-new-form" @submit.prevent="create">
              <FormField v-if="templates.length > 0" id="audit-new-template" v-slot="field" :label="t('workspace.templates.choose')" :hint="t('workspace.templates.chooseHint')">
                <select v-bind="field" v-model="templateModel" :class="selectClass" data-testid="audit-new-template">
                  <option value="">{{ t('workspace.templates.none') }}</option>
                  <option v-for="template in templates" :key="template.id" :value="template.id">{{ template.name }}</option>
                </select>
              </FormField>
              <FormField id="audit-new-name" v-slot="field" :label="t('audits.form.name')" :error="errors.name">
                <Input v-bind="field" v-model="form.name" autocomplete="off" maxlength="200" class="h-9" />
              </FormField>
              <ChoiceGroup
                id="audit-new-standard"
                v-model="standard"
                type="radio"
                :legend="t('review.form.standard')"
                :hint="t('review.form.standardHint')"
                :options="standardOptions"
              />
              <ChoiceGroup
                v-if="en301549"
                id="audit-new-en-version"
                v-model="enVersion"
                type="radio"
                :legend="t('en301549.form.versionLegend')"
                :hint="t('en301549.form.versionHint')"
                :options="enVersionOptions"
              />
              <p v-if="form.standard === 'bitv'" class="max-w-prose text-sm" data-testid="audit-new-bitv-note">{{ t('bitv.form.note') }}</p>
              <p v-if="rgaa" class="max-w-prose text-sm" data-testid="audit-new-rgaa-note">{{ t('rgaa.form.note') }}</p>
              <div class="grid gap-5 sm:grid-cols-3">
                <FormField id="audit-new-date" v-slot="field" :label="t('audits.form.date')" :error="errors.date">
                  <Input v-bind="field" v-model="form.date" type="date" class="h-9" />
                </FormField>
                <p v-if="turkey" class="text-sm sm:col-span-2 sm:self-end" data-testid="audit-new-fixed-level">{{ t('review.form.fixedLevel') }}</p>
                <p v-if="en301549" class="text-sm sm:col-span-2 sm:self-end" data-testid="audit-new-en-fixed-level">
                  {{ t('en301549.form.fixedLevel') }}
                </p>
                <p v-if="rgaa" class="text-sm sm:col-span-2 sm:self-end" data-testid="audit-new-rgaa-fixed-level">
                  {{ t('rgaa.form.fixedLevel', { version: rgaaData.version }) }}
                </p>
                <FormField v-if="!turkey && !en301549 && !rgaa" id="audit-new-version" v-slot="field" :label="t('audits.form.wcagVersion')">
                  <select v-bind="field" v-model="form.wcagVersion" :class="selectClass">
                    <option v-for="version in wcagVersions" :key="version" :value="version">WCAG {{ version }}</option>
                  </select>
                </FormField>
                <FormField v-if="!turkey && !en301549 && !rgaa" id="audit-new-level" v-slot="field" :label="t('audits.form.wcagLevel')">
                  <select v-bind="field" v-model="form.wcagLevel" :class="selectClass">
                    <option v-for="level in wcagLevels" :key="level" :value="level">{{ level }}</option>
                  </select>
                </FormField>
              </div>
              <FormField
                id="audit-new-auditor"
                v-slot="field"
                :label="t('audits.form.auditor')"
                :hint="t('audits.form.auditorHint')"
                :error="errors.auditor"
              >
                <Input v-bind="field" v-model="form.auditor" autocomplete="name" maxlength="200" class="h-9" />
              </FormField>
              <template v-if="turkey">
                <ChoiceGroup id="audit-new-platform" v-model="platform" type="radio" :legend="t('review.form.platform')" :options="platformOptions" />
                <FormField
                  id="audit-new-institution"
                  v-slot="field"
                  :label="t('review.form.institution')"
                  :hint="t('review.form.institutionHint')"
                  :error="errors.institution"
                >
                  <Input v-bind="field" v-model="form.institution" autocomplete="organization" maxlength="300" class="h-9" />
                </FormField>
              </template>
              <label v-if="!turkey" class="flex min-h-6 items-start gap-2 text-sm">
                <input v-model="form.requireSecondReview" type="checkbox" class="mt-0.5 size-4" data-testid="audit-new-second-review" />
                <span class="grid gap-0.5">
                  <span class="font-medium">{{ t('workspace.secondReview.label') }}</span>
                  <span class="text-muted-foreground">{{ t('workspace.secondReview.hint') }}</span>
                </span>
              </label>
              <Alert v-if="formError" variant="destructive" role="alert">
                <AlertDescription>{{ formError }}</AlertDescription>
              </Alert>
              <Button type="submit" class="w-full sm:w-fit" :disabled="creating" data-testid="audit-create">
                {{ creating ? t('audits.form.creating') : t('audits.form.create') }}
              </Button>
            </form>
          </CardContent>
        </Card>
      </section>

      <section v-if="hasRole('member')" aria-labelledby="audit-templates-heading" class="grid max-w-3xl gap-3" data-testid="audit-templates">
        <h2 id="audit-templates-heading" class="text-lg font-semibold" tabindex="-1">{{ t('workspace.templates.heading') }}</h2>
        <p class="text-sm">{{ t('workspace.templates.intro') }}</p>
        <ul v-if="templates.length > 0" class="grid gap-2">
          <li v-for="template in templates" :key="template.id" class="flex flex-wrap items-center justify-between gap-2 rounded-md border p-3 text-sm">
            <span class="grid gap-0.5">
              <span class="font-medium break-all">{{ template.name }}</span>
              <span class="text-muted-foreground">
                {{ t(`review.form.${template.standard}`) }} · WCAG {{ template.wcagVersion }} {{ template.wcagLevel }}
                <template v-if="template.requireSecondReview"> · {{ t('workspace.secondReviewOn') }}</template>
              </span>
            </span>
            <Button type="button" variant="outline" class="w-full sm:w-fit" @click="removeTemplate(template)">
              <Trash2Icon aria-hidden="true" />
              {{ t('workspace.templates.remove') }}<span class="sr-only">: {{ template.name }}</span>
            </Button>
          </li>
        </ul>
        <p v-else class="text-muted-foreground text-sm">{{ t('workspace.templates.empty') }}</p>
        <form class="grid gap-3 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-end" novalidate data-testid="audit-template-form" @submit.prevent="saveTemplate">
          <FormField id="audit-template-name" v-slot="field" :label="t('workspace.templates.name')" :hint="t('workspace.templates.nameHint')" :error="templateError">
            <Input v-bind="field" v-model="templateName" autocomplete="off" maxlength="200" class="h-9" />
          </FormField>
          <Button type="submit" variant="outline" class="w-full sm:w-fit" :disabled="savingTemplate" data-testid="audit-template-save">
            {{ savingTemplate ? t('workspace.saving') : t('workspace.templates.save') }}
          </Button>
        </form>
      </section>
    </template>
  </div>
</template>
