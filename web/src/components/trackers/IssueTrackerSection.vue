<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import {
  api,
  issueTrackerKinds,
  issueTrackerOnFixed,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  type IssueTracker,
  type IssueTrackerInput,
  type IssueTrackerKind,
  type IssueTrackerOnFixed,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { useAssignees } from '@/composables/useAssignees'
import { commonErrorMessage } from '@/lib/errors'

/**
 * The project's connection to its issue tracker: where issues are opened, with which token (entered once, never shown
 * again), labels and assignees, and what happens in the tracker when an issue is fixed.
 */
const props = defineProps<{ projectId: string }>()

const { t } = useI18n()

const maxLabels = 10
const maxAutomatic = 50

const tracker = ref<IssueTracker | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')
const { assignees: people, failed: peopleFailed, load: loadPeople } = useAssignees(() => props.projectId)

onMounted(load)

async function load() {
  try {
    tracker.value = await api.getIssueTracker(props.projectId)
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

interface Form {
  kind: IssueTrackerKind
  baseUrl: string
  target: string
  userName: string
  token: string
  issueType: string
  labels: string
  severityLabels: string[]
  assignees: Record<string, string>
  onFixed: IssueTrackerOnFixed
  autoOpenCritical: string[]
  enabled: string[]
}
type Field = 'baseUrl' | 'target' | 'userName' | 'token' | 'issueType' | 'labels' | 'assignees'
const fields: Field[] = ['baseUrl', 'target', 'userName', 'token', 'issueType', 'labels', 'assignees']

const formOpen = ref(false)
const form = ref<Form>(emptyForm())
const errors = ref<Partial<Record<Field, string>>>({})
const formError = ref('')
const saving = ref(false)
const testing = ref(false)

function emptyForm(): Form {
  return {
    kind: 'gitHub',
    baseUrl: '',
    target: '',
    userName: '',
    token: '',
    issueType: '',
    labels: '',
    severityLabels: [],
    assignees: {},
    onFixed: 'close',
    autoOpenCritical: [],
    enabled: ['on'],
  }
}

const isJira = computed(() => form.value.kind === 'jiraCloud' || form.value.kind === 'jiraDataCenter')
const hasIssueType = computed(() => isJira.value || form.value.kind === 'azureDevOps')

async function openForm() {
  const current = tracker.value
  form.value = current
    ? {
        kind: current.kind,
        baseUrl: current.baseUrl ?? '',
        target: current.target,
        userName: current.userName ?? '',
        token: '',
        issueType: current.issueType ?? '',
        labels: current.labels.join(', '),
        severityLabels: current.severityLabels ? ['on'] : [],
        assignees: Object.fromEntries(current.assignees.map((a) => [a.userId, a.external])),
        onFixed: current.onFixed,
        autoOpenCritical: current.autoOpenCritical ? ['on'] : [],
        enabled: current.enabled ? ['on'] : [],
      }
    : emptyForm()
  errors.value = {}
  formError.value = ''
  formOpen.value = true
  void loadPeople()
  await nextTick()
  document.getElementById('tracker-kind')?.focus()
}

async function closeForm() {
  formOpen.value = false
  await nextTick()
  document.getElementById(tracker.value ? 'tracker-edit' : 'tracker-connect')?.focus()
}

function checkbox(key: 'severityLabels' | 'autoOpenCritical' | 'enabled') {
  return computed({
    get: () => form.value[key],
    set: (value: string | string[]) => {
      form.value[key] = Array.isArray(value) ? value : [value]
    },
  })
}
const severityLabels = checkbox('severityLabels')
const autoOpenCritical = checkbox('autoOpenCritical')
const enabled = checkbox('enabled')
const kind = computed({
  get: () => form.value.kind,
  set: (value: string | string[]) => {
    form.value.kind = value as IssueTrackerKind
    errors.value = {}
  },
})
const onFixed = computed({
  get: () => form.value.onFixed,
  set: (value: string | string[]) => {
    form.value.onFixed = value as IssueTrackerOnFixed
  },
})
const kindOptions = computed(() => issueTrackerKinds.map((value) => ({ value, label: t(`trackers.kinds.${value}`) })))
const onFixedOptions = computed(() => issueTrackerOnFixed.map((value) => ({ value, label: t(`trackers.settings.onFixed.${value}`) })))

const labelList = computed(() =>
  form.value.labels
    .split(',')
    .map((label) => label.trim())
    .filter(Boolean),
)

function input(): IssueTrackerInput {
  const value: IssueTrackerInput = {
    kind: form.value.kind,
    baseUrl: form.value.baseUrl.trim() || null,
    target: form.value.target.trim(),
    userName: form.value.kind === 'jiraCloud' ? form.value.userName.trim() || null : null,
    issueType: hasIssueType.value ? form.value.issueType.trim() || null : null,
    labels: labelList.value,
    severityLabels: form.value.severityLabels.length > 0,
    assignees: Object.entries(form.value.assignees)
      .map(([userId, external]) => ({ userId, external: external.trim() }))
      .filter((entry) => entry.external),
    onFixed: form.value.onFixed,
    autoOpenCritical: form.value.autoOpenCritical.length > 0,
    enabled: form.value.enabled.length > 0,
  }
  if (form.value.token) {
    value.token = form.value.token
  }
  return value
}

function validate() {
  const result: typeof errors.value = {}
  const baseUrl = form.value.baseUrl.trim()
  if (baseUrl && !/^https?:\/\/[^\s?#]+$/i.test(baseUrl)) {
    result.baseUrl = t('trackers.settings.errors.baseUrl')
  } else if (!baseUrl && isJira.value) {
    result.baseUrl = t('trackers.settings.errors.baseUrlRequired')
  }
  if (!form.value.target.trim()) {
    result.target = t('trackers.settings.errors.target')
  }
  if (form.value.kind === 'jiraCloud' && !form.value.userName.includes('@')) {
    result.userName = t('trackers.settings.errors.userName')
  }
  if (!tracker.value && !form.value.token) {
    result.token = t('trackers.settings.errors.token')
  } else if (form.value.token && form.value.token.trim() !== form.value.token) {
    result.token = t('trackers.settings.errors.tokenFormat')
  }
  if (labelList.value.length > maxLabels || labelList.value.some((label) => label.length > 50 || label.includes(';'))) {
    result.labels = t('trackers.settings.errors.labels', { max: maxLabels })
  }
  return result
}

/** Turns the server's reasons into translated messages; a refused address keeps the server's reason. */
function serverErrors(failure: ValidationError) {
  const result: typeof errors.value = {}
  const reason = (field: string) => failure.fields[field]?.[0] ?? ''
  if (failure.has('baseUrl')) {
    const text = reason('baseUrl')
    result.baseUrl = text.includes('is on the internal network')
      ? t('trackers.settings.errors.internal')
      : text.includes('could not be found')
        ? t('trackers.settings.errors.notFound')
        : text.startsWith('Use an https address')
          ? t('trackers.settings.errors.https')
          : text.startsWith('Enter the address of the Jira')
            ? t('trackers.settings.errors.baseUrlRequired')
            : text.startsWith('Enter a full')
              ? t('trackers.settings.errors.baseUrl')
              : t('trackers.settings.errors.refused', { reason: text })
  }
  if (failure.has('target')) {
    result.target = t('trackers.settings.errors.target')
  }
  if (failure.has('userName')) {
    result.userName = t('trackers.settings.errors.userName')
  }
  if (failure.has('token')) {
    const text = reason('token')
    result.token = text.startsWith('Enter the access token again')
      ? t('trackers.settings.errors.tokenAgain')
      : text.startsWith('Enter the access token')
        ? t('trackers.settings.errors.token')
        : t('trackers.settings.errors.tokenFormat')
  }
  if (failure.has('issueType')) {
    result.issueType = t('trackers.settings.errors.issueType')
  }
  if (failure.has('labels')) {
    result.labels = t('trackers.settings.errors.labels', { max: maxLabels })
  }
  if (failure.has('assignees')) {
    result.assignees = t('trackers.settings.errors.assignees')
  }
  return result
}

async function save() {
  formError.value = ''
  errors.value = validate()
  if (await focusFirstError()) {
    return
  }
  saving.value = true
  try {
    tracker.value = await api.saveIssueTracker(props.projectId, input())
    // The token is gone from the page as soon as it is saved.
    form.value.token = ''
    toast.success(t('trackers.settings.saved'))
    await closeForm()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      errors.value = serverErrors(failure)
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'trackers.settings.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

/** Tests what the form holds (or, with no form open, the stored connection) without saving it. */
async function test() {
  let body: IssueTrackerInput
  if (formOpen.value) {
    errors.value = validate()
    delete errors.value.token
    if (await focusFirstError()) {
      return
    }
    body = input()
  } else if (tracker.value) {
    const current = tracker.value
    body = {
      kind: current.kind,
      baseUrl: current.baseUrl,
      target: current.target,
      userName: current.userName,
      issueType: current.issueType,
      labels: current.labels,
      severityLabels: current.severityLabels,
      assignees: current.assignees,
      onFixed: current.onFixed,
      autoOpenCritical: current.autoOpenCritical,
      enabled: current.enabled,
    }
  } else {
    return
  }
  testing.value = true
  try {
    const result = await api.testIssueTracker(props.projectId, body)
    if (result.succeeded) {
      toast.success(t('trackers.settings.testSucceeded', { name: result.name ?? '' }))
    } else {
      toast.error(t('trackers.settings.testFailed', { error: result.error ?? '' }))
    }
  } catch (failure) {
    if (failure instanceof ValidationError && formOpen.value) {
      errors.value = serverErrors(failure)
      await focusFirstError()
    } else {
      toast.error(commonErrorMessage(failure, t, 'trackers.settings.testError'))
    }
  } finally {
    testing.value = false
  }
}

async function focusFirstError() {
  const field = fields.find((name) => errors.value[name])
  if (!field) {
    return false
  }
  await nextTick()
  const id = field === 'assignees' ? `tracker-assignee-${people.value[0]?.id ?? ''}` : `tracker-${field}`
  document.getElementById(id)?.focus()
  return true
}

const removeOpen = ref(false)
const removeError = ref('')
function askRemove() {
  removeError.value = ''
  removeOpen.value = true
}
async function confirmRemove() {
  try {
    await api.deleteIssueTracker(props.projectId)
  } catch (failure) {
    if (!(failure instanceof NotFoundError)) {
      removeError.value = commonErrorMessage(failure, t, 'trackers.settings.removeFailed')
      return
    }
  }
  tracker.value = null
  removeOpen.value = false
  formOpen.value = false
  toast.success(t('trackers.settings.removed'))
  await nextTick()
  document.getElementById('tracker-connect')?.focus()
}

const trackerName = computed(() => (tracker.value ? t(`trackers.kinds.${tracker.value.kind}`) : ''))
const shownAddress = computed(() => tracker.value?.baseUrl ?? '')
</script>

<template>
  <section aria-labelledby="tracker-heading" data-testid="tracker-section">
    <Card>
      <CardHeader>
        <CardTitle id="tracker-heading" as="h2" class="text-lg font-semibold">{{ t('trackers.settings.heading') }}</CardTitle>
        <CardDescription class="max-w-3xl">{{ t('trackers.settings.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-6">
        <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
        <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
          <AlertDescription>{{ t('trackers.settings.loadFailed') }}</AlertDescription>
        </Alert>
        <template v-else>
          <template v-if="tracker">
            <dl class="grid min-w-0 gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]" data-testid="tracker-summary">
              <dt class="text-muted-foreground">{{ t('trackers.settings.kind') }}</dt>
              <dd>{{ trackerName }}</dd>
              <template v-if="shownAddress">
                <dt class="text-muted-foreground">{{ t('trackers.settings.baseUrl') }}</dt>
                <dd class="break-all">{{ shownAddress }}</dd>
              </template>
              <dt class="text-muted-foreground">{{ t(`trackers.settings.target.${tracker.kind}`) }}</dt>
              <dd class="break-all">{{ tracker.target }}</dd>
              <dt class="text-muted-foreground">{{ t('trackers.settings.onFixed.legend') }}</dt>
              <dd>{{ t(`trackers.settings.onFixed.${tracker.onFixed}`) }}</dd>
              <dt class="text-muted-foreground">{{ t('trackers.settings.automatic') }}</dt>
              <dd>{{ tracker.autoOpenCritical ? t('trackers.settings.on') : t('trackers.settings.off') }}</dd>
              <dt class="text-muted-foreground">{{ t('trackers.settings.state') }}</dt>
              <dd>{{ tracker.enabled ? t('trackers.settings.on') : t('trackers.settings.off') }}</dd>
            </dl>
            <Alert v-if="tracker.tokenUnreadable" variant="destructive">
              <AlertDescription>{{ t('trackers.settings.tokenUnreadable') }}</AlertDescription>
            </Alert>
            <div v-if="!formOpen" class="flex flex-wrap gap-2">
              <Button id="tracker-edit" type="button" variant="outline" size="sm" data-testid="tracker-edit" @click="openForm">
                {{ t('trackers.settings.edit') }}
              </Button>
              <Button type="button" variant="outline" size="sm" :disabled="testing" data-testid="tracker-test" @click="test">
                {{ testing ? t('trackers.settings.testing') : t('trackers.settings.test') }}
              </Button>
              <Button type="button" variant="outline" size="sm" data-testid="tracker-remove" @click="askRemove">
                {{ t('trackers.settings.remove') }}
              </Button>
            </div>
          </template>
          <template v-else>
            <p class="text-muted-foreground text-sm" data-testid="tracker-none">{{ t('trackers.settings.none') }}</p>
            <Button v-if="!formOpen" id="tracker-connect" type="button" class="w-full sm:w-fit" data-testid="tracker-connect" @click="openForm">
              {{ t('trackers.settings.connect') }}
            </Button>
          </template>

          <form
            v-if="formOpen"
            class="grid max-w-3xl gap-5 rounded-lg border p-4"
            novalidate
            aria-labelledby="tracker-form-heading"
            data-testid="tracker-form"
            @submit.prevent="save"
          >
            <h3 id="tracker-form-heading" class="font-medium">
              {{ tracker ? t('trackers.settings.editHeading') : t('trackers.settings.addHeading') }}
            </h3>
            <ChoiceGroup id="tracker-kind" v-model="kind" type="radio" :legend="t('trackers.settings.kind')" :options="kindOptions" />

            <FormField
              id="tracker-baseUrl"
              v-slot="field"
              :label="t('trackers.settings.baseUrl')"
              :hint="`${t(`trackers.settings.baseUrlHint.${form.kind}`)} ${t('trackers.settings.internalHint')}`"
              :error="errors.baseUrl"
            >
              <Input v-bind="field" v-model="form.baseUrl" type="url" autocomplete="off" spellcheck="false" maxlength="512" />
            </FormField>

            <FormField
              id="tracker-target"
              v-slot="field"
              :label="t(`trackers.settings.target.${form.kind}`)"
              :hint="t(`trackers.settings.targetHint.${form.kind}`)"
              :error="errors.target"
            >
              <Input v-bind="field" v-model="form.target" autocomplete="off" spellcheck="false" maxlength="300" />
            </FormField>

            <FormField
              v-if="form.kind === 'jiraCloud'"
              id="tracker-userName"
              v-slot="field"
              :label="t('trackers.settings.userName')"
              :hint="t('trackers.settings.userNameHint')"
              :error="errors.userName"
            >
              <Input v-bind="field" v-model="form.userName" type="email" autocomplete="off" spellcheck="false" maxlength="256" />
            </FormField>

            <FormField
              id="tracker-token"
              v-slot="field"
              :label="t('trackers.settings.token')"
              :hint="`${t(`trackers.settings.tokenHint.${form.kind}`)} ${tracker ? t('trackers.settings.tokenKeep') : t('trackers.settings.tokenStored')}`"
              :error="errors.token"
            >
              <Input v-bind="field" v-model="form.token" type="password" autocomplete="off" spellcheck="false" maxlength="1024" class="font-mono" />
            </FormField>

            <FormField
              v-if="hasIssueType"
              id="tracker-issueType"
              v-slot="field"
              :label="t(`trackers.settings.issueType.${form.kind}`)"
              :hint="t('trackers.settings.issueTypeHint')"
              :error="errors.issueType"
            >
              <Input v-bind="field" v-model="form.issueType" autocomplete="off" maxlength="100" />
            </FormField>

            <FormField
              id="tracker-labels"
              v-slot="field"
              :label="t('trackers.settings.labels')"
              :hint="t('trackers.settings.labelsHint', { max: maxLabels })"
              :error="errors.labels"
            >
              <Input v-bind="field" v-model="form.labels" autocomplete="off" spellcheck="false" />
            </FormField>
            <ChoiceGroup
              id="tracker-severityLabels"
              v-model="severityLabels"
              type="checkbox"
              :legend="t('trackers.settings.labels')"
              :options="[{ value: 'on', label: t('trackers.settings.severityLabels') }]"
            />

            <fieldset class="grid gap-3" aria-describedby="tracker-assignees-hint" data-testid="tracker-assignees">
              <legend class="text-sm font-medium">{{ t('trackers.settings.assignees') }}</legend>
              <p id="tracker-assignees-hint" class="text-muted-foreground text-sm">{{ t(`trackers.settings.assigneesHint.${form.kind}`) }}</p>
              <p v-if="errors.assignees" class="text-destructive text-sm" role="alert">{{ errors.assignees }}</p>
              <Alert v-if="peopleFailed" variant="destructive">
                <AlertDescription>{{ t('trackers.settings.assigneesLoadFailed') }}</AlertDescription>
              </Alert>
              <div v-for="person in people" :key="person.id" class="grid gap-1 sm:grid-cols-[minmax(0,16rem)_minmax(0,1fr)] sm:items-center sm:gap-3">
                <label :for="`tracker-assignee-${person.id}`" class="text-sm break-all">
                  {{ t('trackers.settings.assigneeFor', { email: person.email }) }}
                </label>
                <Input
                  :id="`tracker-assignee-${person.id}`"
                  v-model="form.assignees[person.id]"
                  autocomplete="off"
                  spellcheck="false"
                  maxlength="256"
                  :aria-invalid="errors.assignees ? 'true' : undefined"
                />
              </div>
            </fieldset>

            <ChoiceGroup
              id="tracker-onFixed"
              v-model="onFixed"
              type="radio"
              :legend="t('trackers.settings.onFixed.legend')"
              :hint="t('trackers.settings.onFixed.hint')"
              :options="onFixedOptions"
            />
            <ChoiceGroup
              id="tracker-autoOpenCritical"
              v-model="autoOpenCritical"
              type="checkbox"
              :legend="t('trackers.settings.automatic')"
              :hint="t('trackers.settings.autoOpenCriticalHint', { max: maxAutomatic })"
              :options="[{ value: 'on', label: t('trackers.settings.autoOpenCritical') }]"
            />
            <ChoiceGroup
              id="tracker-enabled"
              v-model="enabled"
              type="checkbox"
              :legend="t('trackers.settings.state')"
              :options="[{ value: 'on', label: t('trackers.settings.enabled') }]"
            />

            <Alert v-if="formError" variant="destructive" role="alert">
              <AlertDescription>{{ formError }}</AlertDescription>
            </Alert>
            <div class="flex flex-wrap gap-3">
              <Button type="submit" :disabled="saving" data-testid="tracker-save">
                {{ saving ? t('alerts.saving') : t('trackers.settings.save') }}
              </Button>
              <Button type="button" variant="outline" :disabled="testing" data-testid="tracker-form-test" @click="test">
                {{ testing ? t('trackers.settings.testing') : t('trackers.settings.test') }}
              </Button>
              <Button type="button" variant="outline" @click="closeForm">{{ t('trackers.settings.cancel') }}</Button>
            </div>
          </form>
          <p class="text-muted-foreground text-sm">{{ t('trackers.settings.docsNote') }}</p>
        </template>
      </CardContent>
    </Card>

    <Dialog v-model:open="removeOpen">
      <DialogContent class="sm:max-w-md" role="alertdialog">
        <DialogHeader>
          <DialogTitle>{{ t('trackers.settings.removeTitle') }}</DialogTitle>
          <DialogDescription>{{ t('trackers.settings.removeBody', { tracker: trackerName }) }}</DialogDescription>
        </DialogHeader>
        <Alert v-if="removeError" variant="destructive" role="alert">
          <AlertDescription>{{ removeError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="removeOpen = false">{{ t('trackers.settings.cancel') }}</Button>
          <Button type="button" variant="destructive" data-testid="tracker-remove-confirm" @click="confirmRemove">
            {{ t('trackers.settings.remove') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </section>
</template>
