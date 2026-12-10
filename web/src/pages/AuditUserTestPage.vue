<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon, LockIcon, PlusIcon, Trash2Icon, UploadIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  assistiveTechnologyKinds,
  disabilityCategories,
  NotFoundError,
  testTaskOutcomes,
  UnauthorizedError,
  ValidationError,
  type Audit,
  type AssistiveTechnologyKind,
  type ChecklistItem,
  type DisabilityCategory,
  type Impact,
  type TestSession,
  type TestTaskOutcome,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import UserTestPrivacyNote from '@/components/audits/UserTestPrivacyNote.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { selectClass, today } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { frenchLang, isRgaaKey } from '@/lib/rgaa'
import { taskTemplates, testCombinations, type TaskTemplate } from '@/lib/userTests'
import { hasRole } from '@/session'

/**
 * One assistive technology or user test session: who tested with what, the tasks tried and how each went, evidence
 * files and issues recorded from observations. A disability category can only be chosen once consent is recorded.
 */
const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const isNew = computed(() => route.params.sessionId === 'new')
const sessionId = computed(() => (isNew.value ? null : Number(route.params.sessionId)))

const audit = ref<Audit | null>(null)
const session = ref<TestSession | null>(null)
const criteria = ref<ChecklistItem[]>([])
const error = ref<'notFound' | 'loadFailed' | null>(null)
const announcement = ref('')

useDocumentTitle(() =>
  audit.value ? `${isNew.value ? t('userTests.session.newTitle') : t('userTests.session.headingOf', { tester: session.value?.tester ?? '' })}: ${audit.value.name}` : undefined,
)

const locked = computed(() => !!audit.value?.lockedAt)
const canEdit = computed(() => !locked.value && hasRole('member'))
/** As from failed criteria, issues can still be recorded once the audit is locked. */
const canRecordIssues = computed(() => hasRole('member'))

// The session form

interface TaskForm {
  key: number
  id: number | null
  title: string
  outcome: '' | TestTaskOutcome
  observation: string
}

interface SessionForm {
  date: string
  tester: string
  participant: boolean
  consent: boolean
  disabilityCategory: '' | DisabilityCategory
  assistiveTechnology: AssistiveTechnologyKind
  assistiveTechnologyName: string
  assistiveTechnologyVersion: string
  browser: string
  operatingSystem: string
  device: string
  observations: string
}

let nextKey = 0
const form = ref<SessionForm>(emptyForm())
const tasks = ref<TaskForm[]>([])
type Field = 'date' | 'tester' | 'disabilityCategory' | 'assistiveTechnologyName' | 'assistiveTechnologyVersion' | 'browser' | 'operatingSystem' | 'device' | 'observations'
const fields: Field[] = ['date', 'tester', 'disabilityCategory', 'assistiveTechnologyName', 'assistiveTechnologyVersion', 'browser', 'operatingSystem', 'device', 'observations']
const errors = ref<Partial<Record<Field, string>>>({})
const taskErrors = ref<Record<number, string>>({})
const formError = ref('')
const saving = ref(false)
const combination = ref('')

function emptyForm(): SessionForm {
  return {
    date: today(),
    tester: '',
    participant: false,
    consent: false,
    disabilityCategory: '',
    assistiveTechnology: 'screenReader',
    assistiveTechnologyName: '',
    assistiveTechnologyVersion: '',
    browser: '',
    operatingSystem: '',
    device: '',
    observations: '',
  }
}

function fill(loaded: TestSession) {
  form.value = {
    date: loaded.date,
    tester: loaded.tester,
    participant: loaded.participant,
    consent: loaded.consent,
    disabilityCategory: loaded.disabilityCategory ?? '',
    assistiveTechnology: loaded.assistiveTechnology,
    assistiveTechnologyName: loaded.assistiveTechnologyName ?? '',
    assistiveTechnologyVersion: loaded.assistiveTechnologyVersion ?? '',
    browser: loaded.browser ?? '',
    operatingSystem: loaded.operatingSystem ?? '',
    device: loaded.device ?? '',
    observations: loaded.observations ?? '',
  }
  tasks.value = loaded.tasks.map((task) => ({
    key: nextKey++,
    id: task.id,
    title: task.title,
    outcome: task.outcome ?? '',
    observation: task.observation ?? '',
  }))
}

async function load() {
  try {
    const [loadedAudit, loadedSession, checklist] = await Promise.all([
      api.getAudit(projectId.value, auditId.value),
      sessionId.value === null ? Promise.resolve(null) : api.getUserTest(projectId.value, auditId.value, sessionId.value),
      api.getChecklist(projectId.value, auditId.value, locale.value),
    ])
    audit.value = loadedAudit
    criteria.value = checklist.criteria
    session.value = loadedSession
    if (loadedSession) {
      fill(loadedSession)
    } else {
      form.value = emptyForm()
      tasks.value = []
    }
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId, () => route.params.sessionId], load, { immediate: true })

const kind = computed({
  get: () => (form.value.participant ? 'participant' : 'expert'),
  set: (value: string) => {
    form.value.participant = value === 'participant'
    if (!form.value.participant) {
      form.value.consent = false
      form.value.disabilityCategory = ''
    }
  },
})
const kindOptions = computed(() => [
  { value: 'expert', label: t('userTests.kind.expert') },
  { value: 'participant', label: t('userTests.kind.participant') },
])

// Withdrawing consent removes the category at once: it is never sent without consent.
watch(
  () => form.value.consent,
  (consent) => {
    if (!consent) {
      form.value.disabilityCategory = ''
    }
  },
)

function combinationLabel(key: string) {
  const found = testCombinations.find((item) => item.key === key)!
  const product = found.name || t('userTests.combination.keyboardOnly')
  return `${product} + ${found.browser} (${found.operatingSystem})`
}

function applyCombination() {
  const found = testCombinations.find((item) => item.key === combination.value)
  if (!found) {
    return
  }
  form.value.assistiveTechnology = found.assistiveTechnology
  form.value.assistiveTechnologyName = found.name
  form.value.browser = found.browser
  form.value.operatingSystem = found.operatingSystem
  form.value.device = t(`userTests.combination.${found.device}`)
}

async function addTask(title = '') {
  if (tasks.value.length >= 30) {
    formError.value = t('userTests.errors.tooManyTasks')
    return
  }
  tasks.value.push({ key: nextKey++, id: null, title, outcome: '', observation: '' })
  if (!title) {
    await nextTick()
    document.getElementById(`task-${tasks.value.length - 1}-title`)?.focus()
  }
}

function addTemplate(template: TaskTemplate) {
  const title = t(`userTests.templates.${template}`)
  void addTask(title)
  announcement.value = t('userTests.templates.added', { task: title })
}

function addAllTemplates() {
  const missing = taskTemplates.filter((template) => !tasks.value.some((task) => task.title === t(`userTests.templates.${template}`)))
  for (const template of missing) {
    void addTask(t(`userTests.templates.${template}`))
  }
  announcement.value = missing.map((template) => t('userTests.templates.added', { task: t(`userTests.templates.${template}`) })).join(' ')
}

async function removeTask(index: number) {
  tasks.value.splice(index, 1)
  taskErrors.value = {}
  announcement.value = t('userTests.tasks.removed', { number: index + 1 })
  await nextTick()
  document.getElementById('tasks-heading')?.focus()
}

function validate(): boolean {
  const found: Partial<Record<Field, string>> = {}
  const value = form.value
  if (!value.date) {
    found.date = t('userTests.errors.date')
  }
  const tester = value.tester.trim()
  if (!tester || tester.length > 100) {
    found.tester = t('userTests.errors.tester')
  }
  if (value.disabilityCategory && !(value.participant && value.consent)) {
    found.disabilityCategory = t('userTests.errors.category')
  }
  for (const field of ['assistiveTechnologyName', 'assistiveTechnologyVersion', 'browser', 'operatingSystem', 'device'] as const) {
    if (value[field].trim().length > 200) {
      found[field] = t('userTests.errors.length')
    }
  }
  if (value.observations.trim().length > 4000) {
    found.observations = t('userTests.errors.observations')
  }
  const foundTasks: Record<number, string> = {}
  tasks.value.forEach((task, index) => {
    const title = task.title.trim()
    if (!title || title.length > 200) {
      foundTasks[index] = t('userTests.errors.taskTitle')
    }
  })
  errors.value = found
  taskErrors.value = foundTasks
  return Object.keys(found).length === 0 && Object.keys(foundTasks).length === 0
}

async function focusError() {
  await nextTick()
  const field = fields.find((name) => errors.value[name])
  if (field) {
    document.getElementById(`session-${field}`)?.focus()
    return true
  }
  const task = Object.keys(taskErrors.value).map(Number)[0]
  if (task !== undefined) {
    document.getElementById(`task-${task}-title`)?.focus()
    return true
  }
  return false
}

async function save() {
  formError.value = ''
  if (!validate()) {
    await focusError()
    return
  }

  const value = form.value
  const input = {
    date: value.date,
    tester: value.tester.trim(),
    participant: value.participant,
    consent: value.participant && value.consent,
    disabilityCategory: value.participant && value.consent && value.disabilityCategory ? value.disabilityCategory : null,
    assistiveTechnology: value.assistiveTechnology,
    assistiveTechnologyName: value.assistiveTechnologyName.trim(),
    assistiveTechnologyVersion: value.assistiveTechnologyVersion.trim(),
    browser: value.browser.trim(),
    operatingSystem: value.operatingSystem.trim(),
    device: value.device.trim(),
    observations: value.observations.trim(),
    tasks: tasks.value.map((task) => ({
      id: task.id,
      title: task.title.trim(),
      outcome: task.outcome || null,
      observation: task.observation.trim(),
    })),
  }

  saving.value = true
  try {
    if (sessionId.value === null) {
      const created = await api.createUserTest(projectId.value, auditId.value, input)
      toast.success(t('userTests.session.created'))
      await router.replace({ name: 'audit-user-test', params: { id: projectId.value, auditId: auditId.value, sessionId: created.id } })
    } else {
      session.value = await api.updateUserTest(projectId.value, auditId.value, sessionId.value, input)
      fill(session.value)
      announcement.value = t('userTests.session.saved')
      toast.success(t('userTests.session.saved'))
    }
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of fields) {
        if (failure.has(field)) {
          errors.value[field] = t(
            field === 'date' ? 'userTests.errors.date'
              : field === 'tester' ? 'userTests.errors.tester'
                : field === 'disabilityCategory' ? 'userTests.errors.category'
                  : field === 'observations' ? 'userTests.errors.observations'
                    : 'userTests.errors.length',
          )
        }
      }
      tasks.value.forEach((_, index) => {
        if (failure.has(`tasks[${index}].title`)) {
          taskErrors.value[index] = t('userTests.errors.taskTitle')
        }
      })
    }
    if (!(await focusError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'userTests.session.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

// Deleting

const deleteOpen = ref(false)
const deleting = ref(false)
const deleteError = ref('')

async function confirmDelete() {
  if (sessionId.value === null) {
    return
  }
  deleting.value = true
  deleteError.value = ''
  try {
    await api.deleteUserTest(projectId.value, auditId.value, sessionId.value)
    deleteOpen.value = false
    toast.success(t('userTests.session.deleted'))
    await router.push({ name: 'audit-user-tests', params: { id: projectId.value, auditId: auditId.value } })
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      deleteError.value = commonErrorMessage(failure, t, 'userTests.session.deleteFailed')
    }
  } finally {
    deleting.value = false
  }
}

// Files

const fileInput = ref<HTMLInputElement | null>(null)
const fileError = ref('')
const uploading = ref(false)

async function upload() {
  fileError.value = ''
  const file = fileInput.value?.files?.[0]
  if (!file || file.size > 10 * 1024 * 1024 || !['image/png', 'image/jpeg', 'image/webp'].includes(file.type)) {
    fileError.value = t('userTests.errors.file')
    fileInput.value?.focus()
    return
  }
  if (sessionId.value === null) {
    return
  }
  uploading.value = true
  try {
    session.value = await api.addUserTestFile(projectId.value, auditId.value, sessionId.value, file)
    if (fileInput.value) {
      fileInput.value.value = ''
    }
    announcement.value = t('userTests.files.uploaded')
  } catch (failure) {
    if (failure instanceof ValidationError) {
      fileError.value = t('userTests.errors.file')
      fileInput.value?.focus()
    } else if (!(failure instanceof UnauthorizedError)) {
      fileError.value = commonErrorMessage(failure, t, 'userTests.files.uploadFailed')
    }
  } finally {
    uploading.value = false
  }
}

async function deleteFile(fileId: number) {
  if (sessionId.value === null) {
    return
  }
  try {
    session.value = await api.deleteUserTestFile(projectId.value, auditId.value, sessionId.value, fileId)
    announcement.value = t('userTests.files.deleted')
    await nextTick()
    document.getElementById('files-heading')?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      toast.error(commonErrorMessage(failure, t))
    }
  }
}

function fileSize(bytes: number) {
  return bytes >= 1024 * 1024 ? t('reports.megabytes', { size: (bytes / 1024 / 1024).toFixed(1) }) : t('reports.kilobytes', { size: Math.max(1, Math.round(bytes / 1024)) })
}

// Issues

const impacts: Impact[] = ['critical', 'serious', 'moderate', 'minor']
const issueForm = ref({ taskId: '' as '' | number, criterion: '', title: '', pageUrl: '', selector: '', impact: 'serious' as Impact, note: '' })
type IssueField = 'criterion' | 'title' | 'pageUrl'
const issueErrors = ref<Partial<Record<IssueField, string>>>({})
const issueError = ref('')
const recording = ref(false)

function criterionLabel(item: ChecklistItem) {
  const number = item.step ?? item.clause ?? item.number
  return item.level ? `${number} ${item.name} (${item.level})` : `${number} ${item.name}`
}

/** Starts an issue from a task: its observation becomes the note. */
async function issueFromTask(index: number) {
  const task = session.value?.tasks[index]
  if (!task) {
    return
  }
  issueForm.value = { ...issueForm.value, taskId: task.id, note: task.observation ?? '' }
  await nextTick()
  document.getElementById('issue-criterion')?.focus()
}

async function recordIssue() {
  issueError.value = ''
  const value = issueForm.value
  const found: Partial<Record<IssueField, string>> = {}
  if (!value.criterion) {
    found.criterion = t('userTests.errors.criterion')
  }
  const title = value.title.trim()
  if (!title || title.length > 300) {
    found.title = t('userTests.errors.title')
  }
  const page = value.pageUrl.trim()
  if (page && !/^https?:\/\/\S+$/i.test(page)) {
    found.pageUrl = t('userTests.errors.page')
  }
  issueErrors.value = found
  const first = (['criterion', 'title', 'pageUrl'] as const).find((name) => found[name])
  if (first) {
    await nextTick()
    document.getElementById(`issue-${first}`)?.focus()
    return
  }
  if (sessionId.value === null) {
    return
  }

  recording.value = true
  try {
    session.value = await api.createUserTestIssue(projectId.value, auditId.value, sessionId.value, {
      taskId: value.taskId === '' ? null : value.taskId,
      criterion: value.criterion,
      title,
      pageUrl: page,
      selector: value.selector.trim(),
      impact: value.impact,
      note: value.note.trim(),
    })
    issueForm.value = { taskId: '', criterion: '', title: '', pageUrl: '', selector: '', impact: 'serious', note: '' }
    announcement.value = t('userTests.issues.recorded')
    toast.success(t('userTests.issues.recorded'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      if (failure.has('criterion')) issueErrors.value.criterion = t('userTests.errors.criterion')
      if (failure.has('title')) issueErrors.value.title = t('userTests.errors.title')
      if (failure.has('pageUrl')) issueErrors.value.pageUrl = t('userTests.errors.page')
    }
    const first = (['criterion', 'title', 'pageUrl'] as const).find((name) => issueErrors.value[name])
    if (first) {
      await nextTick()
      document.getElementById(`issue-${first}`)?.focus()
    } else if (!(failure instanceof UnauthorizedError)) {
      issueError.value = commonErrorMessage(failure, t, 'userTests.issues.recordFailed')
    }
  } finally {
    recording.value = false
  }
}

function taskTitle(taskId: number | null) {
  return session.value?.tasks.find((task) => task.id === taskId)?.title
}

function dateTime(value: string) {
  return new Date(value).toLocaleString(locale.value)
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit-user-tests', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('userTests.backToList') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        <template v-if="isNew">{{ t('userTests.session.newTitle') }}</template>
        <template v-else>{{ t('userTests.session.headingOf', { tester: session?.tester ?? '' }) }}</template>
      </PageHeading>
      <p v-if="audit" class="text-muted-foreground text-sm">{{ audit.name }}</p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('userTests.notFound') : t('userTests.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!audit && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <p class="sr-only" role="status">{{ announcement }}</p>

    <template v-if="audit && (isNew || session)">
      <UserTestPrivacyNote />

      <p v-if="locked" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="user-test-locked">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>{{ t('userTests.locked') }}</span>
      </p>

      <form class="grid max-w-3xl min-w-0 gap-6" novalidate data-testid="user-test-form" @submit.prevent="save">
        <fieldset :disabled="!canEdit" class="grid min-w-0 gap-4 rounded-xl border p-4">
          <legend class="px-1 text-lg font-semibold">{{ t('userTests.session.details') }}</legend>

          <div v-if="canEdit" class="grid gap-2">
            <FormField id="session-combination" v-slot="field" :label="t('userTests.combination.label')" :hint="t('userTests.combination.hint')">
              <select v-bind="field" v-model="combination" :class="selectClass" data-testid="user-test-combination" @change="applyCombination">
                <option value="">{{ t('userTests.combination.choose') }}</option>
                <option v-for="item in testCombinations" :key="item.key" :value="item.key">{{ combinationLabel(item.key) }}</option>
              </select>
            </FormField>
          </div>

          <div class="grid gap-4 sm:grid-cols-2">
            <FormField id="session-date" v-slot="field" :label="t('userTests.session.date')" :error="errors.date">
              <Input v-bind="field" v-model="form.date" type="date" class="h-9" />
            </FormField>
            <FormField id="session-tester" v-slot="field" :label="t('userTests.session.tester')" :hint="t('userTests.session.testerHint')" :error="errors.tester">
              <Input v-bind="field" v-model="form.tester" autocomplete="off" maxlength="100" class="h-9" />
            </FormField>
          </div>

          <ChoiceGroup id="session-kind" v-model="kind" type="radio" :legend="t('userTests.kind.legend')" :options="kindOptions" />

          <div v-if="form.participant" class="grid gap-3 rounded-md border p-3" data-testid="user-test-consent">
            <label for="session-consent" class="flex min-h-6 cursor-pointer items-start gap-2 text-sm">
              <input id="session-consent" v-model="form.consent" type="checkbox" class="accent-primary mt-0.5 size-4 shrink-0" aria-describedby="session-consent-hint" />
              <span>{{ t('userTests.session.consent') }}</span>
            </label>
            <p id="session-consent-hint" class="text-muted-foreground text-sm">{{ t('userTests.session.consentHint') }}</p>
            <FormField
              id="session-disabilityCategory"
              v-slot="field"
              :label="t('userTests.session.categoryField')"
              :hint="t('userTests.session.categoryHint')"
              :error="errors.disabilityCategory"
            >
              <select v-bind="field" v-model="form.disabilityCategory" :class="selectClass" :disabled="!form.consent" data-testid="user-test-category">
                <option value="">{{ t('userTests.session.categoryNone') }}</option>
                <option v-for="category in disabilityCategories" :key="category" :value="category">{{ t(`userTests.category.${category}`) }}</option>
              </select>
            </FormField>
          </div>

          <div class="grid gap-4 sm:grid-cols-3">
            <FormField id="session-assistiveTechnology" v-slot="field" :label="t('userTests.session.atKind')">
              <select v-bind="field" v-model="form.assistiveTechnology" :class="selectClass">
                <option v-for="value in assistiveTechnologyKinds" :key="value" :value="value">{{ t(`userTests.at.${value}`) }}</option>
              </select>
            </FormField>
            <FormField
              id="session-assistiveTechnologyName"
              v-slot="field"
              :label="t('userTests.session.atName')"
              :hint="t('userTests.session.atNameHint')"
              :error="errors.assistiveTechnologyName"
            >
              <Input v-bind="field" v-model="form.assistiveTechnologyName" autocomplete="off" maxlength="200" class="h-9" />
            </FormField>
            <FormField id="session-assistiveTechnologyVersion" v-slot="field" :label="t('userTests.session.atVersion')" :error="errors.assistiveTechnologyVersion">
              <Input v-bind="field" v-model="form.assistiveTechnologyVersion" autocomplete="off" maxlength="200" class="h-9" />
            </FormField>
          </div>
          <div class="grid gap-4 sm:grid-cols-3">
            <FormField id="session-browser" v-slot="field" :label="t('userTests.session.browser')" :error="errors.browser">
              <Input v-bind="field" v-model="form.browser" autocomplete="off" maxlength="200" class="h-9" />
            </FormField>
            <FormField id="session-operatingSystem" v-slot="field" :label="t('userTests.session.system')" :error="errors.operatingSystem">
              <Input v-bind="field" v-model="form.operatingSystem" autocomplete="off" maxlength="200" class="h-9" />
            </FormField>
            <FormField id="session-device" v-slot="field" :label="t('userTests.session.device')" :error="errors.device">
              <Input v-bind="field" v-model="form.device" autocomplete="off" maxlength="200" class="h-9" />
            </FormField>
          </div>
          <FormField
            id="session-observations"
            v-slot="field"
            :label="t('userTests.session.observations')"
            :hint="t('userTests.session.observationsHint')"
            :error="errors.observations"
          >
            <Textarea v-bind="field" v-model="form.observations" maxlength="4000" class="font-sans" />
          </FormField>
        </fieldset>

        <section aria-labelledby="tasks-heading" class="grid gap-3" data-testid="user-test-tasks">
          <h2 id="tasks-heading" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('userTests.tasks.heading') }}</h2>
          <p v-if="tasks.length === 0" class="text-muted-foreground text-sm">{{ t('userTests.tasks.empty') }}</p>
          <fieldset
            v-for="(task, index) in tasks"
            :key="task.key"
            :disabled="!canEdit"
            class="grid min-w-0 gap-3 rounded-xl border p-4"
            :data-testid="`user-test-task-${index}`"
          >
            <legend class="px-1 text-sm font-semibold">{{ t('userTests.tasks.task', { number: index + 1 }) }}</legend>
            <FormField :id="`task-${index}-title`" v-slot="field" :label="t('userTests.tasks.title')" :error="taskErrors[index]">
              <Input v-bind="field" v-model="task.title" autocomplete="off" maxlength="200" class="h-9" />
            </FormField>
            <FormField :id="`task-${index}-outcome`" v-slot="field" :label="t('userTests.tasks.outcome')">
              <select v-bind="field" v-model="task.outcome" :class="selectClass">
                <option value="">{{ t('userTests.outcome.none') }}</option>
                <option v-for="outcome in testTaskOutcomes" :key="outcome" :value="outcome">{{ t(`userTests.outcome.${outcome}`) }}</option>
              </select>
            </FormField>
            <FormField :id="`task-${index}-observation`" v-slot="field" :label="t('userTests.tasks.observation')">
              <Textarea v-bind="field" v-model="task.observation" maxlength="4000" class="font-sans" />
            </FormField>
            <p v-if="canEdit" class="flex flex-wrap gap-2">
              <Button type="button" variant="outline" size="sm" @click="removeTask(index)">
                <Trash2Icon aria-hidden="true" />
                {{ t('userTests.tasks.remove') }}
                <span class="sr-only">{{ t('userTests.tasks.removeLabel', { number: index + 1 }) }}</span>
              </Button>
            </p>
          </fieldset>
          <div v-if="canEdit" class="grid gap-2">
            <h3 class="text-base font-semibold">{{ t('userTests.templates.heading') }}</h3>
            <div class="flex flex-wrap gap-2">
              <Button type="button" variant="outline" size="sm" data-testid="user-test-templates" @click="addAllTemplates">
                <PlusIcon aria-hidden="true" />
                {{ t('userTests.templates.addAll') }}
              </Button>
              <Button
                v-for="template in taskTemplates"
                :key="template"
                type="button"
                variant="outline"
                size="sm"
                class="h-auto min-h-8 max-w-full text-left whitespace-normal"
                @click="addTemplate(template)"
              >
                {{ t('userTests.templates.add', { task: t(`userTests.templates.${template}`) }) }}
              </Button>
              <Button type="button" variant="outline" size="sm" data-testid="user-test-task-add" @click="addTask()">
                <PlusIcon aria-hidden="true" />
                {{ t('userTests.tasks.add') }}
              </Button>
            </div>
          </div>
        </section>

        <Alert v-if="formError" variant="destructive" role="alert">
          <AlertDescription>{{ formError }}</AlertDescription>
        </Alert>
        <div v-if="canEdit" class="flex flex-wrap gap-3">
          <Button type="submit" :disabled="saving" data-testid="user-test-save">
            {{ saving ? t('userTests.session.saving') : t('userTests.session.save') }}
          </Button>
          <Button v-if="!isNew" type="button" variant="outline" data-testid="user-test-delete" @click="deleteOpen = true">
            <Trash2Icon aria-hidden="true" />
            {{ t('userTests.session.delete') }}
          </Button>
        </div>
        <p v-if="session?.createdBy" class="text-muted-foreground text-sm">
          {{ t('userTests.session.recordedBy', { user: session.createdBy, date: dateTime(session.createdAt) }) }}
        </p>
      </form>

      <p v-if="isNew && canEdit" class="text-muted-foreground max-w-3xl text-sm">{{ t('userTests.files.saveFirst') }}</p>

      <template v-if="session">
        <section aria-labelledby="files-heading" class="grid max-w-3xl gap-3" data-testid="user-test-files">
          <h2 id="files-heading" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('userTests.files.heading') }}</h2>
          <p class="text-sm">{{ t('userTests.files.intro') }}</p>
          <p v-if="session.files.length === 0" class="text-muted-foreground text-sm">{{ t('userTests.files.empty') }}</p>
          <ul v-else class="grid gap-2 text-sm">
            <li v-for="file in session.files" :key="file.id" class="flex flex-wrap items-center gap-3 rounded-md border p-3">
              <a
                :href="api.userTestFileUrl(projectId, auditId, session.id, file.id)"
                target="_blank"
                rel="noopener"
                class="text-primary inline-flex min-h-6 items-center gap-1 break-all underline underline-offset-4"
              >
                {{ file.name }}
                <ExternalLinkIcon class="size-4 shrink-0" aria-hidden="true" />
              </a>
              <span class="text-muted-foreground">{{ fileSize(file.fileSize) }}</span>
              <Button v-if="canEdit" type="button" variant="outline" size="sm" @click="deleteFile(file.id)">
                <Trash2Icon aria-hidden="true" />
                {{ t('userTests.files.delete') }}
                <span class="sr-only">{{ t('userTests.files.deleteLabel', { name: file.name }) }}</span>
              </Button>
            </li>
          </ul>
          <form v-if="canEdit" class="flex flex-wrap items-end gap-3" novalidate data-testid="user-test-file-form" @submit.prevent="upload">
            <div class="grid gap-2">
              <label for="session-file" class="text-sm font-medium">{{ t('userTests.files.choose') }}</label>
              <input
                id="session-file"
                ref="fileInput"
                type="file"
                accept="image/png,image/jpeg,image/webp"
                class="text-sm"
                :aria-invalid="fileError ? 'true' : undefined"
                :aria-describedby="fileError ? 'session-file-error' : undefined"
              />
            </div>
            <Button type="submit" variant="outline" :disabled="uploading">
              <UploadIcon aria-hidden="true" />
              {{ uploading ? t('userTests.files.uploading') : t('userTests.files.upload') }}
            </Button>
            <p v-if="fileError" id="session-file-error" class="text-destructive w-full text-sm">{{ fileError }}</p>
          </form>
        </section>

        <section aria-labelledby="issues-heading" class="grid max-w-3xl gap-3" data-testid="user-test-issues">
          <h2 id="issues-heading" class="text-lg font-semibold">{{ t('userTests.issues.heading') }}</h2>
          <p class="text-sm">{{ t('userTests.issues.intro') }}</p>
          <p v-if="session.issues.length === 0" class="text-muted-foreground text-sm">{{ t('userTests.issues.empty') }}</p>
          <ul v-else class="grid gap-2 text-sm">
            <li v-for="issue in session.issues" :key="issue.id" class="grid gap-1 rounded-md border p-3" data-testid="user-test-issue">
              <RouterLink :to="{ name: 'issue', params: { issueId: issue.id } }" class="text-primary w-fit underline underline-offset-4">
                {{ issue.title }}
              </RouterLink>
              <span>{{ issue.criterion }} · {{ t(`results.impact.${issue.impact}`) }} · {{ t(`issues.status.${issue.status}`) }}</span>
              <span v-if="taskTitle(issue.taskId)">{{ t('userTests.issues.fromTask', { task: taskTitle(issue.taskId) }) }}</span>
            </li>
          </ul>

          <form v-if="canRecordIssues" class="grid gap-4 rounded-xl border p-4" novalidate data-testid="user-test-issue-form" @submit.prevent="recordIssue">
            <div class="grid gap-4 sm:grid-cols-2">
              <FormField id="issue-task" v-slot="field" :label="t('userTests.issues.task')">
                <select v-bind="field" v-model="issueForm.taskId" :class="selectClass">
                  <option value="">{{ t('userTests.issues.taskNone') }}</option>
                  <option v-for="(task, index) in session.tasks" :key="task.id" :value="task.id">{{ index + 1 }}. {{ task.title }}</option>
                </select>
              </FormField>
              <FormField id="issue-criterion" v-slot="field" :label="t('userTests.issues.criterion')" :error="issueErrors.criterion">
                <select v-bind="field" v-model="issueForm.criterion" :class="selectClass" data-testid="user-test-issue-criterion">
                  <option value="" disabled>{{ t('userTests.issues.criterionChoose') }}</option>
                  <option
                    v-for="item in criteria"
                    :key="item.number"
                    :value="item.number"
                    :lang="isRgaaKey(item.number) ? frenchLang(locale) : undefined"
                  >
                    {{ criterionLabel(item) }}
                  </option>
                </select>
              </FormField>
            </div>
            <FormField id="issue-title" v-slot="field" :label="t('userTests.issues.titleField')" :error="issueErrors.title">
              <Input v-bind="field" v-model="issueForm.title" autocomplete="off" maxlength="300" class="h-9" />
            </FormField>
            <div class="grid gap-4 sm:grid-cols-2">
              <FormField id="issue-pageUrl" v-slot="field" :label="t('userTests.issues.page')" :hint="t('userTests.issues.pageHint')" :error="issueErrors.pageUrl">
                <Input v-bind="field" v-model="issueForm.pageUrl" type="url" autocomplete="off" class="h-9" />
              </FormField>
              <FormField id="issue-impact" v-slot="field" :label="t('userTests.issues.impact')">
                <select v-bind="field" v-model="issueForm.impact" :class="selectClass">
                  <option v-for="impact in impacts" :key="impact" :value="impact">{{ t(`results.impact.${impact}`) }}</option>
                </select>
              </FormField>
            </div>
            <FormField id="issue-selector" v-slot="field" :label="t('userTests.issues.selector')" :hint="t('userTests.issues.selectorHint')">
              <Input v-bind="field" v-model="issueForm.selector" autocomplete="off" maxlength="2000" class="h-9 font-mono" />
            </FormField>
            <FormField id="issue-note" v-slot="field" :label="t('userTests.issues.note')">
              <Textarea v-bind="field" v-model="issueForm.note" maxlength="2000" class="font-sans" />
            </FormField>
            <Alert v-if="issueError" variant="destructive" role="alert">
              <AlertDescription>{{ issueError }}</AlertDescription>
            </Alert>
            <Button type="submit" class="w-full sm:w-fit" :disabled="recording" data-testid="user-test-issue-record">
              {{ recording ? t('userTests.issues.recording') : t('userTests.issues.record') }}
            </Button>
          </form>
          <ul v-if="canRecordIssues && session.tasks.some((task) => task.observation)" class="grid gap-1 text-sm">
            <li v-for="(task, index) in session.tasks" :key="task.id">
              <Button v-if="task.observation" type="button" variant="link" class="h-auto min-h-6 p-0 text-left whitespace-normal" @click="issueFromTask(index)">
                {{ t('userTests.issues.fromTask', { task: task.title }) }}: {{ t('userTests.issues.record') }}
              </Button>
            </li>
          </ul>
        </section>
      </template>

      <Dialog v-model:open="deleteOpen">
        <DialogContent class="sm:max-w-md" role="alertdialog" data-testid="user-test-delete-dialog">
          <DialogHeader>
            <DialogTitle>{{ t('userTests.session.deleteTitle') }}</DialogTitle>
            <DialogDescription>{{ t('userTests.session.deleteConfirm') }}</DialogDescription>
          </DialogHeader>
          <Alert v-if="deleteError" variant="destructive" role="alert">
            <AlertDescription>{{ deleteError }}</AlertDescription>
          </Alert>
          <DialogFooter>
            <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('common.cancel') }}</Button>
            <Button type="button" variant="destructive" :disabled="deleting" data-testid="user-test-delete-confirm" @click="confirmDelete">
              {{ deleting ? t('userTests.session.deleting') : t('userTests.session.delete') }}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </template>
  </div>
</template>
