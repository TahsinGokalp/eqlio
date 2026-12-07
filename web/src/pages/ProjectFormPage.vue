<script setup lang="ts">
import { ArrowLeftIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import { api, ConflictError, NotFoundError, UnauthorizedError, ValidationError, type Team } from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import ReportLogoForm from '@/components/ReportLogoForm.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { FieldGroup } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { locales } from '@/i18n'
import { commonErrorMessage } from '@/lib/errors'
import { useDocumentTitle } from '@/lib/documentTitle'
import { hasInstallationRole } from '@/session'
import {
  extraModes,
  projectFields,
  projectLimits,
  serverErrors,
  toForm,
  toInput,
  validateProject,
  type ProjectErrors,
  type ProjectField,
} from '@/lib/projects'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()

const editing = computed(() => route.name === 'project-edit')
const projectId = computed(() => (editing.value ? String(route.params.id) : null))

const form = ref(toForm())
const errors = ref<ProjectErrors>({})
const formError = ref('')
const saving = ref(false)
const loadState = ref<'loading' | 'ready' | 'notFound' | 'loadFailed'>(editing.value ? 'loading' : 'ready')
const projectName = ref('')
/** The project's team: a team's id, or `none` for a general project. Only owners and administrators choose it. */
const team = ref('none')
const teams = ref<Team[]>([])
const choosesTeam = computed(() => hasInstallationRole('admin') && teams.value.length > 0)
useDocumentTitle(() => (editing.value ? projectName.value : ''))

const languageOptions = locales.map((locale) => ({ value: locale.code, label: locale.name, lang: locale.code }))
const viewportOptions = computed(() => [
  { value: 'desktop', label: t('projects.viewport.desktop') },
  { value: 'mobile', label: t('projects.viewport.mobile') },
])
const discoveryOptions = computed(() => [
  { value: 'sitemap', label: t('projects.form.discoverySitemap') },
  { value: 'links', label: t('projects.form.discoveryLinks') },
])
const robotsOptions = computed(() => [{ value: 'respect', label: t('projects.form.robotsRespect') }])
const screenshotOptions = computed(() => [{ value: 'fullPage', label: t('projects.form.screenshotsFullPage') }])
const keyboardOptions = computed(() => [{ value: 'keyboard', label: t('projects.form.keyboardChecks') }])
const layoutOptions = computed(() => [{ value: 'layout', label: t('projects.form.layoutChecks') }])
const modeOptions = computed(() => extraModes.map((mode) => ({ value: mode, label: t(`projects.form.modeOption.${mode}`) })))
const linkOptions = computed(() => [
  { value: 'check', label: t('projects.form.linksCheck') },
  { value: 'external', label: t('projects.form.linksExternal') },
])
const versionOptions = [
  { value: '2.2', label: 'WCAG 2.2' },
  { value: '2.1', label: 'WCAG 2.1' },
]
const levelOptions = [
  { value: 'A', label: 'A' },
  { value: 'AA', label: 'AA' },
]

/** Message for a field, or undefined. */
function error(field: ProjectField): string | undefined {
  const key = errors.value[field]
  return key ? t(`projects.errors.${key}`, { max: limitFor(field) }) : undefined
}

function limitFor(field: ProjectField): number {
  switch (field) {
    case 'name':
      return projectLimits.nameMaxLength
    case 'maxPages':
      return projectLimits.maxPages
    case 'maxDepth':
      return projectLimits.maxDepth
    case 'requestDelayMs':
      return projectLimits.requestDelayMs
    case 'concurrency':
      return projectLimits.concurrency
    default:
      return projectLimits.patterns
  }
}

async function loadTeams() {
  if (!hasInstallationRole('admin')) {
    return
  }

  try {
    teams.value = await api.listTeams()
  } catch {
    // Without the list the project keeps its team; the field is left out.
    teams.value = []
  }
}

async function load() {
  void loadTeams()
  if (!projectId.value) {
    form.value = toForm()
    team.value = 'none'
    loadState.value = 'ready'
    return
  }

  loadState.value = 'loading'
  try {
    const project = await api.getProject(projectId.value)
    form.value = toForm(project)
    team.value = project.team?.id ?? 'none'
    projectName.value = project.name
    loadState.value = 'ready'
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      loadState.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

watch(() => route.fullPath, load, { immediate: true })

async function focusFirstError() {
  await nextTick()
  const first = projectFields.find((field) => errors.value[field])
  if (first) {
    document.getElementById(`project-${first}`)?.focus()
  }
}

async function submit() {
  formError.value = ''
  errors.value = validateProject(form.value)
  if (Object.keys(errors.value).length > 0) {
    await focusFirstError()
    return
  }

  saving.value = true
  try {
    const input = { ...toInput(form.value), team: choosesTeam.value ? team.value : undefined }
    const saved = projectId.value ? await api.updateProject(projectId.value, input) : await api.createProject(input)
    toast.success(t(projectId.value ? 'projects.form.saved' : 'projects.form.created'))
    await router.push({ name: 'project', params: { id: saved.id } })
  } catch (failure) {
    if (failure instanceof ValidationError) {
      errors.value = serverErrors(failure.fields)
      await focusFirstError()
    } else if (failure instanceof ConflictError) {
      // Another project already has this name.
      errors.value = { name: 'nameTaken' }
      await focusFirstError()
    } else if (failure instanceof NotFoundError) {
      loadState.value = 'notFound'
    } else {
      formError.value = commonErrorMessage(failure, t, 'projects.form.failed')
    }
  } finally {
    saving.value = false
  }
}

const backLink = computed(() =>
  projectId.value ? { name: 'project', params: { id: projectId.value } } : { name: 'projects' },
)
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="backLink"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ projectId && projectName ? t('projects.backTo', { name: projectName }) : t('projects.back') }}
    </RouterLink>

    <PageHeading>{{ editing ? t('projects.form.editTitle') : t('projects.form.createTitle') }}</PageHeading>

    <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <Alert v-else-if="loadState === 'notFound' || loadState === 'loadFailed'" variant="destructive">
      <AlertDescription>
        {{ loadState === 'notFound' ? t('projects.detail.notFound') : t('projects.detail.loadFailed') }}
      </AlertDescription>
    </Alert>

    <form v-else class="grid gap-6" novalidate @submit.prevent="submit">
      <Alert v-if="formError" variant="destructive" role="alert" data-testid="form-error">
        <AlertDescription>{{ formError }}</AlertDescription>
      </Alert>

      <section aria-labelledby="project-site-heading">
        <Card>
          <CardHeader>
            <CardTitle id="project-site-heading" as="h2" class="text-lg font-semibold">{{ t('projects.form.site') }}</CardTitle>
          </CardHeader>
          <CardContent>
            <FieldGroup>
              <FormField id="project-name" v-slot="field" :label="t('projects.form.name')" :error="error('name')">
                <Input v-bind="field" v-model="form.name" autocomplete="off" required class="h-9" />
              </FormField>
              <FormField
                id="project-baseUrl"
                v-slot="field"
                :label="t('projects.form.baseUrl')"
                :hint="t('projects.form.baseUrlHint')"
                :error="error('baseUrl')"
              >
                <Input v-bind="field" v-model="form.baseUrl" type="url" inputmode="url" autocomplete="url" required class="h-9" />
              </FormField>
              <ChoiceGroup
                id="project-defaultLanguage"
                v-model="form.defaultLanguage"
                type="radio"
                :legend="t('projects.form.language')"
                :hint="t('projects.form.languageHint')"
                :options="languageOptions"
                :error="error('defaultLanguage')"
              />
              <FormField v-if="choosesTeam" id="project-team" v-slot="field" :label="t('projects.form.team')" :hint="t('projects.form.teamHint')">
                <select
                  v-bind="field"
                  v-model="team"
                  class="border-input bg-background focus-visible:ring-ring h-9 w-full max-w-md rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2"
                  data-testid="project-team"
                >
                  <option value="none">{{ t('projects.form.teamNone') }}</option>
                  <option v-for="option in teams" :key="option.id" :value="option.id">{{ option.name }}</option>
                </select>
              </FormField>
            </FieldGroup>
          </CardContent>
        </Card>
      </section>

      <section aria-labelledby="project-settings-heading">
        <Card>
          <CardHeader>
            <CardTitle id="project-settings-heading" as="h2" class="text-lg font-semibold">
              {{ t('projects.form.settings') }}
            </CardTitle>
          </CardHeader>
          <CardContent>
            <FieldGroup>
              <ChoiceGroup
                id="project-discovery"
                v-model="form.discovery"
                type="checkbox"
                :legend="t('projects.form.discovery')"
                :hint="t('projects.form.discoveryHint')"
                :options="discoveryOptions"
                :error="error('discovery')"
              />
              <div class="grid gap-6 sm:grid-cols-2">
                <FormField
                  id="project-maxPages"
                  v-slot="field"
                  :label="t('projects.form.maxPages')"
                  :hint="t('projects.form.maxPagesHint', { max: projectLimits.maxPages })"
                  :error="error('maxPages')"
                >
                  <Input v-bind="field" v-model="form.maxPages" type="number" inputmode="numeric" min="1" :max="projectLimits.maxPages" required class="h-9" />
                </FormField>
                <FormField
                  id="project-maxDepth"
                  v-slot="field"
                  :label="t('projects.form.maxDepth')"
                  :hint="t('projects.form.maxDepthHint', { max: projectLimits.maxDepth })"
                  :error="error('maxDepth')"
                >
                  <Input v-bind="field" v-model="form.maxDepth" type="number" inputmode="numeric" min="1" :max="projectLimits.maxDepth" required class="h-9" />
                </FormField>
                <FormField
                  id="project-concurrency"
                  v-slot="field"
                  :label="t('projects.form.concurrency')"
                  :hint="t('projects.form.concurrencyHint', { max: projectLimits.concurrency })"
                  :error="error('concurrency')"
                >
                  <Input v-bind="field" v-model="form.concurrency" type="number" inputmode="numeric" min="1" :max="projectLimits.concurrency" required class="h-9" />
                </FormField>
                <FormField
                  id="project-requestDelayMs"
                  v-slot="field"
                  :label="t('projects.form.requestDelay')"
                  :hint="t('projects.form.requestDelayHint', { max: projectLimits.requestDelayMs })"
                  :error="error('requestDelayMs')"
                >
                  <Input v-bind="field" v-model="form.requestDelayMs" type="number" inputmode="numeric" min="0" :max="projectLimits.requestDelayMs" step="100" required class="h-9" />
                </FormField>
              </div>
              <ChoiceGroup
                id="project-robots"
                v-model="form.robots"
                type="checkbox"
                legend="robots.txt"
                :hint="t('projects.form.robotsHint')"
                :options="robotsOptions"
                :error="error('robots')"
              />
              <ChoiceGroup
                id="project-viewports"
                v-model="form.viewports"
                type="checkbox"
                :legend="t('projects.form.viewports')"
                :hint="t('projects.form.viewportsHint')"
                :options="viewportOptions"
                :error="error('viewports')"
              />
              <ChoiceGroup
                id="project-screenshots"
                v-model="form.screenshots"
                type="checkbox"
                :legend="t('projects.form.screenshots')"
                :hint="t('projects.form.screenshotsHint')"
                :options="screenshotOptions"
              />
              <ChoiceGroup
                id="project-keyboard"
                v-model="form.keyboard"
                type="checkbox"
                :legend="t('projects.form.keyboard')"
                :hint="t('projects.form.keyboardHint')"
                :options="keyboardOptions"
              />
              <ChoiceGroup
                id="project-layout"
                v-model="form.layout"
                type="checkbox"
                :legend="t('projects.form.layout')"
                :hint="t('projects.form.layoutHint')"
                :options="layoutOptions"
              />
              <ChoiceGroup
                id="project-modes"
                v-model="form.modes"
                type="checkbox"
                :legend="t('projects.form.modes')"
                :hint="t('projects.form.modesHint')"
                :options="modeOptions"
              />
              <ChoiceGroup
                id="project-links"
                v-model="form.links"
                type="checkbox"
                :legend="t('projects.form.links')"
                :hint="t('projects.form.linksHint')"
                :options="linkOptions"
              />
              <ChoiceGroup
                id="project-wcagVersion"
                v-model="form.wcagVersion"
                type="radio"
                :legend="t('projects.form.wcagVersion')"
                :options="versionOptions"
                :error="error('wcagVersion')"
              />
              <ChoiceGroup
                id="project-wcagLevel"
                v-model="form.wcagLevel"
                type="radio"
                :legend="t('projects.form.wcagLevel')"
                :hint="t('projects.form.wcagLevelHint')"
                :options="levelOptions"
                :error="error('wcagLevel')"
              />
              <FormField
                id="project-includePatterns"
                v-slot="field"
                :label="t('projects.form.include')"
                :hint="t('projects.form.includeHint')"
                :error="error('includePatterns')"
              >
                <Textarea v-bind="field" v-model="form.includePatterns" rows="3" spellcheck="false" autocapitalize="off" />
              </FormField>
              <FormField
                id="project-excludePatterns"
                v-slot="field"
                :label="t('projects.form.exclude')"
                :hint="t('projects.form.excludeHint')"
                :error="error('excludePatterns')"
              >
                <Textarea v-bind="field" v-model="form.excludePatterns" rows="3" spellcheck="false" autocapitalize="off" />
              </FormField>
              <FormField
                id="project-importantPatterns"
                v-slot="field"
                :label="t('projects.form.important')"
                :hint="t('projects.form.importantHint')"
                :error="error('importantPatterns')"
              >
                <Textarea v-bind="field" v-model="form.importantPatterns" rows="3" spellcheck="false" autocapitalize="off" />
              </FormField>
            </FieldGroup>
          </CardContent>
        </Card>
      </section>

      <div class="flex flex-wrap gap-3">
        <Button type="submit" size="lg" :disabled="saving">
          {{ saving ? t('projects.form.saving') : editing ? t('projects.form.save') : t('projects.form.create') }}
        </Button>
        <Button as-child variant="outline" size="lg">
          <RouterLink :to="backLink">{{ t('common.cancel') }}</RouterLink>
        </Button>
      </div>
    </form>

    <section v-if="editing && projectId && loadState === 'ready'" aria-labelledby="project-report-logo-heading">
      <Card>
        <CardHeader>
          <CardTitle id="project-report-logo-heading" as="h2" class="text-lg font-semibold">
            {{ t('projects.form.reportLogo.heading') }}
          </CardTitle>
          <CardDescription class="max-w-prose">{{ t('projects.form.reportLogo.hint') }}</CardDescription>
        </CardHeader>
        <CardContent>
          <ReportLogoForm
            id-prefix="project-report-logo"
            :load="() => api.getProjectReportLogo(projectId!)"
            :save="(file, altText) => api.saveProjectReportLogo(projectId!, file, altText)"
            :remove="() => api.deleteProjectReportLogo(projectId!)"
          />
        </CardContent>
      </Card>
    </section>
  </div>
</template>
