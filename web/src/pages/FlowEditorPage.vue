<script setup lang="ts">
import { ArrowDownIcon, ArrowLeftIcon, ArrowUpIcon, PlayIcon, PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  type FlowAction,
  type FlowKind,
  type FlowStep,
  type ProjectDetail,
  type UserFlow,
  type UserFlowInput,
} from '@/api'
import FlowStepResults from '@/components/flows/FlowStepResults.vue'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { selectClass } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

/**
 * Adds or edits a user flow: its kind, its steps (each a fixed action on an element found by role, label or CSS
 * selector) and its secrets, whose values are never shown again. A saved flow can be tried as a scan of its own.
 */
const { t, d } = useLocaleFormats()
const route = useRoute()
const router = useRouter()

const actions: FlowAction[] = ['goto', 'click', 'fill', 'select', 'wait', 'scan']
const maxSteps = 50
const maxSecrets = 10
const pollMs = 2000

type By = 'role' | 'label' | 'css'

interface StepRow {
  key: number
  action: FlowAction
  url: string
  by: By
  role: string
  name: string
  label: string
  css: string
  valueKind: 'text' | 'secret'
  text: string
  secret: string
  option: string
  waitKind: 'element' | 'time'
  milliseconds: string
  state: string
}

interface SecretRow {
  key: number
  name: string
  value: string
  /** The value is stored on the server; an empty field keeps it. */
  stored: boolean
}

const projectId = computed(() => String(route.params.id))
const flowId = computed(() => (route.name === 'flow' ? String(route.params.flowId) : null))

const project = ref<ProjectDetail | null>(null)
const flow = ref<UserFlow | null>(null)
const loadState = ref<'loading' | 'ready' | 'notFound' | 'loadFailed'>('loading')
useDocumentTitle(() => flow.value?.name)

const name = ref('')
const kind = ref<FlowKind>('journey')
const steps = ref<StepRow[]>([])
const secrets = ref<SecretRow[]>([])
const errors = ref<Record<string, string>>({})
const formError = ref('')
const saving = ref(false)
const announcement = ref('')
const savedInput = ref('')

const deleteOpen = ref(false)
const deleteError = ref('')
const runError = ref('')
const running = ref(false)
let poll: ReturnType<typeof setTimeout> | undefined

let nextKey = 0

const canKeep = computed(() => !!flow.value && flow.value.secretsOriginMatches && !flow.value.secretsUnreadable)
const secretNames = computed(() => secrets.value.map((secret) => secret.name.trim()).filter((value) => value !== ''))
const dirty = computed(() => JSON.stringify(input()) !== savedInput.value)
const lastRun = computed(() => flow.value?.lastRun ?? null)
const runActive = computed(() => running.value || (!!lastRun.value && ['pending', 'running'].includes(lastRun.value.status)))

function blankStep(action: FlowAction): StepRow {
  return {
    key: nextKey++,
    action,
    url: '',
    by: 'role',
    role: '',
    name: '',
    label: '',
    css: '',
    valueKind: 'text',
    text: '',
    secret: '',
    option: '',
    waitKind: 'element',
    milliseconds: '1000',
    state: '',
  }
}

function fromStep(step: FlowStep): StepRow {
  const row = blankStep(step.action)
  row.url = step.url ?? ''
  const target = step.target
  row.by = target?.label ? 'label' : target?.css ? 'css' : 'role'
  row.role = target?.role ?? ''
  row.name = target?.name ?? ''
  row.label = target?.label ?? ''
  row.css = target?.css ?? ''
  row.valueKind = step.secret ? 'secret' : 'text'
  row.text = step.text ?? ''
  row.secret = step.secret ?? ''
  row.option = step.option ?? ''
  row.waitKind = step.action === 'wait' && !target ? 'time' : 'element'
  row.milliseconds = step.milliseconds ? String(step.milliseconds) : '1000'
  row.state = step.state ?? ''
  return row
}

function toStep(row: StepRow): FlowStep {
  const target =
    row.by === 'role' ? { role: row.role.trim(), name: row.name.trim() || null } : row.by === 'label' ? { label: row.label } : { css: row.css }
  switch (row.action) {
    case 'goto':
      return { action: 'goto', url: row.url.trim() }
    case 'click':
      return { action: 'click', target }
    case 'fill':
      return row.valueKind === 'secret' ? { action: 'fill', target, secret: row.secret } : { action: 'fill', target, text: row.text }
    case 'select':
      return { action: 'select', target, option: row.option }
    case 'wait':
      return row.waitKind === 'time' ? { action: 'wait', milliseconds: Number(row.milliseconds) || 0 } : { action: 'wait', target }
    case 'scan':
      return { action: 'scan', state: row.state.trim() }
  }
}

function input(): UserFlowInput {
  return {
    name: name.value.trim(),
    kind: kind.value,
    steps: steps.value.map(toStep),
    secrets: secrets.value.map((secret) => ({
      name: secret.name.trim(),
      value: secret.value === '' && secret.stored ? null : secret.value,
    })),
  }
}

function reset(saved: UserFlow | null) {
  flow.value = saved
  name.value = saved?.name ?? ''
  kind.value = saved?.kind ?? 'journey'
  steps.value = saved ? saved.steps.map(fromStep) : [blankStep('goto'), blankStep('scan')]
  const keep = !!saved && saved.secretsOriginMatches && !saved.secretsUnreadable
  secrets.value = (saved?.secretNames ?? []).map((secretName) => ({ key: nextKey++, name: secretName, value: '', stored: keep }))
  errors.value = {}
  formError.value = ''
  savedInput.value = saved ? JSON.stringify(input()) : ''
}

onMounted(async () => {
  try {
    project.value = await api.getProject(projectId.value)
    reset(flowId.value ? await api.getFlow(projectId.value, flowId.value) : null)
    loadState.value = 'ready'
    if (flowId.value && runActive.value) {
      schedulePoll()
    }
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      loadState.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
})

onBeforeUnmount(() => clearTimeout(poll))

function actionLabel(action: string) {
  return t(`flows.action.${action}`)
}

function stepLegend(row: StepRow, index: number) {
  return t('flows.steps.item', { number: index + 1, action: actionLabel(row.action) })
}

function id(row: StepRow, field: string) {
  return `step-${row.key}-${field}`
}

function stepError(index: number, ...fields: string[]) {
  for (const field of fields) {
    const message = errors.value[`steps[${index}].${field}`]
    if (message) {
      return message
    }
  }
  return undefined
}

async function addStep() {
  const row = blankStep(steps.value.length === 0 ? 'goto' : 'click')
  steps.value.push(row)
  await nextTick()
  document.getElementById(id(row, 'action'))?.focus()
}

async function moveStep(index: number, offset: -1 | 1) {
  const target = index + offset
  if (target < 0 || target >= steps.value.length) {
    return
  }
  const [row] = steps.value.splice(index, 1)
  steps.value.splice(target, 0, row!)
  errors.value = {}
  announcement.value = t('flows.steps.moved', { number: target + 1 })
  await nextTick()
  // Focus stays on the same button of the moved step, or on the other one at the end of the list.
  const button = document.getElementById(id(row!, offset < 0 ? 'up' : 'down')) as HTMLButtonElement | null
  ;(button && !button.disabled ? button : document.getElementById(id(row!, offset < 0 ? 'down' : 'up')))?.focus()
}

async function removeStep(index: number) {
  steps.value.splice(index, 1)
  errors.value = {}
  announcement.value = t('flows.steps.removed')
  await nextTick()
  const next = steps.value[index] ?? steps.value[index - 1]
  document.getElementById(next ? id(next, 'action') : 'flow-add-step')?.focus()
}

async function addSecret() {
  const row: SecretRow = { key: nextKey++, name: '', value: '', stored: false }
  secrets.value.push(row)
  await nextTick()
  document.getElementById(`secret-${row.key}-name`)?.focus()
}

async function removeSecret(index: number) {
  secrets.value.splice(index, 1)
  errors.value = {}
  await nextTick()
  document.getElementById('flow-add-secret')?.focus()
}

/** A server error in the interface language, by the field it is about. */
function message(field: string, body: UserFlowInput): string {
  if (field === 'name') return t('flows.errors.name')
  if (field === 'kind') return t(kind.value === 'signIn' ? 'flows.errors.signInTaken' : 'flows.errors.kind')
  if (field === 'steps') return t(body.steps.length > maxSteps ? 'flows.errors.stepsMax' : 'flows.errors.steps')
  if (field === 'secrets') return t('flows.errors.secretsMax')
  if (field === 'flows') return t('flows.errors.flowsMax')
  const secret = /^secrets\[\d+\]\.(name|value)$/.exec(field)
  if (secret) return t(secret[1] === 'name' ? 'flows.errors.secretName' : 'flows.errors.secretValue')
  const step = /^steps\[\d+\]\.(.+)$/.exec(field)
  const part = step?.[1] ?? ''
  if (part === 'target.role') return t('flows.errors.role')
  if (part.startsWith('target.')) return t('flows.errors.targetValue')
  const known = ['action', 'target', 'url', 'text', 'secret', 'option', 'milliseconds', 'state']
  return known.includes(part) ? t(`flows.errors.${part}`) : t('flows.saveFailed')
}

/** The control a field's error belongs to. */
function controlFor(field: string): string {
  const step = /^steps\[(\d+)\]\.(.+)$/.exec(field)
  if (step) {
    const row = steps.value[Number(step[1])]
    if (!row) return 'flow-add-step'
    const part = step[2]!
    if (part === 'target') return id(row, 'by')
    if (part.startsWith('target.')) return id(row, part.slice('target.'.length))
    if (part === 'text' && row.valueKind === 'secret') return id(row, 'value-kind')
    if (part === 'milliseconds' && row.waitKind === 'element') return id(row, 'wait-kind')
    return id(row, part)
  }
  const secret = /^secrets\[(\d+)\]\.(name|value)$/.exec(field)
  if (secret) {
    const row = secrets.value[Number(secret[1])]
    return row ? `secret-${row.key}-${secret[2]}` : 'flow-add-secret'
  }
  return { name: 'flow-name', kind: 'flow-kind', steps: 'flow-add-step', secrets: 'flow-add-secret' }[field] ?? 'flow-name'
}

async function focusFirstError() {
  const first = Object.keys(errors.value)[0]
  if (!first) return false
  await nextTick()
  document.getElementById(controlFor(first))?.focus()
  return true
}

async function save() {
  formError.value = ''
  const body = input()
  if (body.name === '') {
    errors.value = { name: t('flows.errors.name') }
    await focusFirstError()
    return
  }
  saving.value = true
  try {
    const saved = flowId.value
      ? await api.updateFlow(projectId.value, flowId.value, body)
      : await api.createFlow(projectId.value, body)
    toast.success(t('flows.saved'))
    if (!flowId.value) {
      await router.replace({ name: 'flow', params: { id: projectId.value, flowId: saved.id } })
    }
    reset(saved)
  } catch (failure) {
    if (failure instanceof ValidationError) {
      errors.value = Object.fromEntries(Object.keys(failure.fields).map((field) => [field, message(field, body)]))
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'flows.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

async function confirmDelete() {
  if (!flowId.value) return
  deleteError.value = ''
  try {
    await api.deleteFlow(projectId.value, flowId.value)
  } catch (failure) {
    if (!(failure instanceof NotFoundError)) {
      deleteError.value = commonErrorMessage(failure, t, 'flows.deleteFailed')
      return
    }
  }
  deleteOpen.value = false
  toast.success(t('flows.deleted'))
  await router.push({ name: 'project', params: { id: projectId.value } })
}

function schedulePoll() {
  clearTimeout(poll)
  poll = setTimeout(refreshRun, pollMs)
}

async function refreshRun() {
  if (!flowId.value) return
  try {
    const fresh = await api.getFlow(projectId.value, flowId.value)
    if (flow.value) {
      flow.value.lastRun = fresh.lastRun
    }
  } catch {
    // Tried again on the next tick.
  }
  // The run started is the flow's latest scan as soon as the server answered, so its status alone decides.
  const run = flow.value?.lastRun
  if (run && ['pending', 'running'].includes(run.status)) {
    schedulePoll()
  } else {
    running.value = false
    await nextTick()
    document.getElementById('flow-run-heading')?.focus()
  }
}

async function run() {
  runError.value = ''
  if (!flowId.value) return
  if (dirty.value) {
    runError.value = t('flows.run.saveFirst')
    return
  }
  running.value = true
  try {
    await api.runFlow(projectId.value, flowId.value)
    await refreshRun()
  } catch (failure) {
    running.value = false
    if (!(failure instanceof UnauthorizedError)) {
      runError.value = commonErrorMessage(failure, t, 'flows.run.failed')
    }
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'project', params: { id: projectId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ project ? t('flows.editor.back', { name: project.name }) : t('projects.back') }}
    </RouterLink>

    <PageHeading>{{ flowId ? t('flows.editor.editTitle') : t('flows.editor.createTitle') }}</PageHeading>

    <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <Alert v-else-if="loadState === 'notFound' || loadState === 'loadFailed'" variant="destructive">
      <AlertDescription>{{ loadState === 'notFound' ? t('flows.editor.notFound') : t('flows.editor.loadFailed') }}</AlertDescription>
    </Alert>

    <template v-else>
      <Alert data-testid="flow-side-effects">
        <AlertDescription>{{ t('flows.sideEffects') }}</AlertDescription>
      </Alert>

      <form class="grid max-w-3xl gap-6" novalidate data-testid="flow-form" @submit.prevent="save">
        <FormField id="flow-name" v-slot="field" :label="t('flows.editor.name')" :error="errors.name">
          <Input v-bind="field" v-model="name" maxlength="100" autocomplete="off" class="h-9" />
        </FormField>

        <ChoiceGroup
          id="flow-kind"
          v-model="kind"
          type="radio"
          :legend="t('flows.editor.kindLegend')"
          :hint="t(`flows.editor.kindHint.${kind}`)"
          :options="[
            { value: 'journey', label: t('flows.kind.journey') },
            { value: 'signIn', label: t('flows.kind.signIn') },
          ]"
          :error="errors.kind"
        />

        <fieldset class="grid min-w-0 gap-3" data-testid="flow-steps-editor">
          <legend class="mb-1 text-base font-semibold">{{ t('flows.steps.heading') }}</legend>
          <p class="text-muted-foreground text-sm">{{ t('flows.steps.hint') }}</p>
          <ol class="grid gap-3">
            <li v-for="(row, index) in steps" :key="row.key" data-testid="flow-step">
              <fieldset class="grid min-w-0 gap-4 rounded-lg border p-3">
                <legend class="px-1 text-sm font-medium">{{ stepLegend(row, index) }}</legend>

                <div class="grid gap-2">
                  <label :for="id(row, 'action')" class="text-sm font-medium">{{ t('flows.steps.action') }}</label>
                  <select
                    :id="id(row, 'action')"
                    v-model="row.action"
                    :class="selectClass"
                    :aria-invalid="stepError(index, 'action') ? 'true' : undefined"
                    :aria-describedby="stepError(index, 'action') ? `${id(row, 'action')}-error` : undefined"
                  >
                    <option v-for="action in actions" :key="action" :value="action">{{ actionLabel(action) }}</option>
                  </select>
                  <p v-if="stepError(index, 'action')" :id="`${id(row, 'action')}-error`" class="text-destructive text-sm">
                    {{ stepError(index, 'action') }}
                  </p>
                </div>

                <FormField
                  v-if="row.action === 'goto'"
                  :id="id(row, 'url')"
                  v-slot="field"
                  :label="t('flows.steps.url')"
                  :hint="t('flows.steps.urlHint')"
                  :error="stepError(index, 'url')"
                >
                  <Input v-bind="field" v-model="row.url" inputmode="url" autocomplete="off" spellcheck="false" class="h-9 font-mono" />
                </FormField>

                <ChoiceGroup
                  v-if="row.action === 'wait'"
                  :id="id(row, 'wait-kind')"
                  v-model="row.waitKind"
                  type="radio"
                  :legend="t('flows.steps.waitLegend')"
                  :options="[
                    { value: 'element', label: t('flows.steps.wait.element') },
                    { value: 'time', label: t('flows.steps.wait.time') },
                  ]"
                  :error="row.waitKind === 'element' ? stepError(index, 'milliseconds') : undefined"
                />

                <template v-if="['click', 'fill', 'select'].includes(row.action) || (row.action === 'wait' && row.waitKind === 'element')">
                  <ChoiceGroup
                    :id="id(row, 'by')"
                    v-model="row.by"
                    type="radio"
                    :legend="t('flows.steps.targetLegend')"
                    :options="[
                      { value: 'role', label: t('flows.steps.target.role') },
                      { value: 'label', label: t('flows.steps.target.label') },
                      { value: 'css', label: t('flows.steps.target.css') },
                    ]"
                    :error="stepError(index, 'target')"
                  />
                  <div v-if="row.by === 'role'" class="grid gap-4 sm:grid-cols-2">
                    <FormField :id="id(row, 'role')" v-slot="field" :label="t('flows.steps.role')" :hint="t('flows.steps.roleHint')" :error="stepError(index, 'target.role')">
                      <Input v-bind="field" v-model="row.role" autocomplete="off" spellcheck="false" maxlength="40" class="h-9 font-mono" />
                    </FormField>
                    <FormField :id="id(row, 'name')" v-slot="field" :label="t('flows.steps.name')" :hint="t('flows.steps.nameHint')" :error="stepError(index, 'target.name')">
                      <Input v-bind="field" v-model="row.name" autocomplete="off" maxlength="300" class="h-9" />
                    </FormField>
                  </div>
                  <FormField v-else-if="row.by === 'label'" :id="id(row, 'label')" v-slot="field" :label="t('flows.steps.label')" :error="stepError(index, 'target.label')">
                    <Input v-bind="field" v-model="row.label" autocomplete="off" maxlength="300" class="h-9" />
                  </FormField>
                  <FormField v-else :id="id(row, 'css')" v-slot="field" :label="t('flows.steps.css')" :error="stepError(index, 'target.css')">
                    <Input v-bind="field" v-model="row.css" autocomplete="off" spellcheck="false" maxlength="300" class="h-9 font-mono" />
                  </FormField>
                </template>

                <template v-if="row.action === 'fill'">
                  <ChoiceGroup
                    :id="id(row, 'value-kind')"
                    v-model="row.valueKind"
                    type="radio"
                    :legend="t('flows.steps.valueLegend')"
                    :options="[
                      { value: 'text', label: t('flows.steps.value.text') },
                      { value: 'secret', label: t('flows.steps.value.secret') },
                    ]"
                  />
                  <FormField
                    v-if="row.valueKind === 'text'"
                    :id="id(row, 'text')"
                    v-slot="field"
                    :label="t('flows.steps.text')"
                    :hint="t('flows.steps.textHint')"
                    :error="stepError(index, 'text')"
                  >
                    <Input v-bind="field" v-model="row.text" autocomplete="off" maxlength="1000" class="h-9" />
                  </FormField>
                  <div v-else class="grid gap-2">
                    <label :for="id(row, 'secret')" class="text-sm font-medium">{{ t('flows.steps.secret') }}</label>
                    <p v-if="secretNames.length === 0" :id="`${id(row, 'secret')}-hint`" class="text-muted-foreground text-sm">{{ t('flows.steps.secretNone') }}</p>
                    <select
                      :id="id(row, 'secret')"
                      v-model="row.secret"
                      :class="selectClass"
                      :aria-invalid="stepError(index, 'secret', 'text') ? 'true' : undefined"
                      :aria-describedby="
                        [secretNames.length === 0 ? `${id(row, 'secret')}-hint` : '', stepError(index, 'secret', 'text') ? `${id(row, 'secret')}-error` : '']
                          .filter(Boolean)
                          .join(' ') || undefined
                      "
                    >
                      <option value="" disabled>—</option>
                      <option v-for="secretName in secretNames" :key="secretName" :value="secretName">{{ secretName }}</option>
                    </select>
                    <p v-if="stepError(index, 'secret', 'text')" :id="`${id(row, 'secret')}-error`" class="text-destructive text-sm">
                      {{ stepError(index, 'secret', 'text') }}
                    </p>
                  </div>
                </template>

                <FormField
                  v-if="row.action === 'select'"
                  :id="id(row, 'option')"
                  v-slot="field"
                  :label="t('flows.steps.option')"
                  :hint="t('flows.steps.optionHint')"
                  :error="stepError(index, 'option')"
                >
                  <Input v-bind="field" v-model="row.option" autocomplete="off" maxlength="300" class="h-9" />
                </FormField>

                <FormField
                  v-if="row.action === 'wait' && row.waitKind === 'time'"
                  :id="id(row, 'milliseconds')"
                  v-slot="field"
                  :label="t('flows.steps.milliseconds')"
                  :hint="t('flows.steps.millisecondsHint')"
                  :error="stepError(index, 'milliseconds')"
                >
                  <Input v-bind="field" v-model="row.milliseconds" type="number" min="1" max="30000" inputmode="numeric" class="h-9 sm:w-40" />
                </FormField>

                <FormField
                  v-if="row.action === 'scan'"
                  :id="id(row, 'state')"
                  v-slot="field"
                  :label="t('flows.steps.state')"
                  :hint="t('flows.steps.stateHint')"
                  :error="stepError(index, 'state')"
                >
                  <Input v-bind="field" v-model="row.state" autocomplete="off" maxlength="100" class="h-9" />
                </FormField>

                <div class="flex flex-wrap gap-2">
                  <Button :id="id(row, 'up')" type="button" variant="outline" size="sm" :disabled="index === 0" @click="moveStep(index, -1)">
                    <ArrowUpIcon aria-hidden="true" />
                    {{ t('flows.steps.up') }}<span class="sr-only">: {{ t('flows.steps.of', { number: index + 1 }) }}</span>
                  </Button>
                  <Button
                    :id="id(row, 'down')"
                    type="button"
                    variant="outline"
                    size="sm"
                    :disabled="index === steps.length - 1"
                    @click="moveStep(index, 1)"
                  >
                    <ArrowDownIcon aria-hidden="true" />
                    {{ t('flows.steps.down') }}<span class="sr-only">: {{ t('flows.steps.of', { number: index + 1 }) }}</span>
                  </Button>
                  <Button type="button" variant="outline" size="sm" @click="removeStep(index)">
                    <Trash2Icon aria-hidden="true" />
                    {{ t('flows.steps.remove') }}<span class="sr-only">: {{ t('flows.steps.of', { number: index + 1 }) }}</span>
                  </Button>
                </div>
              </fieldset>
            </li>
          </ol>
          <p v-if="errors.steps" class="text-destructive text-sm">{{ errors.steps }}</p>
          <Button
            v-if="steps.length < maxSteps"
            id="flow-add-step"
            type="button"
            variant="outline"
            size="sm"
            class="w-full sm:w-fit"
            data-testid="flow-add-step"
            @click="addStep"
          >
            <PlusIcon aria-hidden="true" />
            {{ t('flows.steps.add') }}
          </Button>
          <p class="sr-only" role="status" aria-live="polite">{{ announcement }}</p>
        </fieldset>

        <fieldset class="grid min-w-0 gap-3" data-testid="flow-secrets">
          <legend class="mb-1 text-base font-semibold">{{ t('flows.secrets.legend') }}</legend>
          <p class="text-muted-foreground text-sm">{{ t('flows.secrets.hint') }}</p>
          <Alert v-if="flow && flow.secretNames.length > 0 && flow.secretsUnreadable" variant="destructive">
            <AlertDescription>{{ t('flows.secrets.unreadable') }}</AlertDescription>
          </Alert>
          <Alert v-else-if="flow && flow.secretNames.length > 0 && !flow.secretsOriginMatches" variant="destructive">
            <AlertDescription>{{ t('flows.secrets.moved', { origin: flow.secretsOrigin }) }}</AlertDescription>
          </Alert>
          <div
            v-for="(secret, index) in secrets"
            :key="secret.key"
            class="grid min-w-0 gap-3 rounded-lg border p-3"
            role="group"
            :aria-label="t('flows.secrets.item', { number: index + 1 })"
          >
            <div class="grid gap-3 sm:grid-cols-2">
              <FormField
                :id="`secret-${secret.key}-name`"
                v-slot="field"
                :label="t('flows.secrets.name')"
                :hint="t('flows.secrets.nameHint')"
                :error="errors[`secrets[${index}].name`]"
              >
                <Input v-bind="field" v-model="secret.name" autocomplete="off" spellcheck="false" maxlength="50" class="h-9 font-mono" :readonly="secret.stored" />
              </FormField>
              <FormField
                :id="`secret-${secret.key}-value`"
                v-slot="field"
                :label="t('flows.secrets.value')"
                :hint="secret.stored && canKeep ? t('flows.secrets.keepHint') : undefined"
                :error="errors[`secrets[${index}].value`]"
              >
                <Input v-bind="field" v-model="secret.value" type="password" autocomplete="new-password" spellcheck="false" maxlength="1000" class="h-9" />
              </FormField>
            </div>
            <Button type="button" variant="outline" size="sm" class="w-full sm:w-fit" @click="removeSecret(index)">
              {{ t('flows.secrets.remove') }}<span class="sr-only">: {{ secret.name || t('flows.secrets.item', { number: index + 1 }) }}</span>
            </Button>
          </div>
          <p v-if="errors.secrets" class="text-destructive text-sm">{{ errors.secrets }}</p>
          <Button
            v-if="secrets.length < maxSecrets"
            id="flow-add-secret"
            type="button"
            variant="outline"
            size="sm"
            class="w-full sm:w-fit"
            data-testid="flow-add-secret"
            @click="addSecret"
          >
            <PlusIcon aria-hidden="true" />
            {{ t('flows.secrets.add') }}
          </Button>
        </fieldset>

        <Alert v-if="formError || errors.flows" variant="destructive" role="alert">
          <AlertDescription>{{ formError || errors.flows }}</AlertDescription>
        </Alert>
        <div v-if="hasRole('admin')" class="flex flex-wrap gap-3">
          <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="flow-save">
            {{ saving ? t('flows.saving') : t('flows.save') }}
          </Button>
          <Button v-if="flowId" type="button" variant="outline" class="w-full sm:w-fit" data-testid="flow-delete" @click="deleteOpen = true">
            <Trash2Icon aria-hidden="true" />
            {{ t('flows.delete') }}
          </Button>
        </div>
      </form>

      <section v-if="flowId && flow" aria-labelledby="flow-run-heading" class="max-w-3xl">
        <Card>
          <CardHeader>
            <CardTitle id="flow-run-heading" as="h2" tabindex="-1" class="text-lg font-semibold">{{ t('flows.results.heading') }}</CardTitle>
            <CardDescription>{{ t('flows.run.hint') }}</CardDescription>
          </CardHeader>
          <CardContent class="grid gap-4">
            <Alert v-if="runError" variant="destructive" role="alert">
              <AlertDescription>{{ runError }}</AlertDescription>
            </Alert>
            <Button v-if="hasRole('member')" type="button" class="w-full sm:w-fit" :disabled="runActive" data-testid="flow-run" @click="run">
              <PlayIcon aria-hidden="true" />
              {{ runActive ? t('flows.run.running') : t('flows.run.button') }}
            </Button>
            <div role="status" class="grid gap-3" data-testid="flow-last-run">
              <p v-if="!lastRun" class="text-muted-foreground text-sm">{{ t('flows.results.none') }}</p>
              <template v-else>
                <p class="flex flex-wrap items-center gap-2 text-sm">
                  <StatusBadge :status="lastRun.status" />
                  <span>{{ d(new Date(lastRun.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</span>
                  <RouterLink :to="{ name: 'scan', params: { id: lastRun.scanId } }" class="text-primary underline underline-offset-4">
                    {{ t('flows.results.openScan') }}
                  </RouterLink>
                </p>
                <p v-if="runActive" class="text-muted-foreground text-sm">{{ t('flows.results.inProgress') }}</p>
              </template>
            </div>
            <FlowStepResults v-if="lastRun && !runActive && lastRun.steps.length > 0" :scan-id="lastRun.scanId" :steps="lastRun.steps" />
          </CardContent>
        </Card>
      </section>
    </template>

    <Dialog v-model:open="deleteOpen">
      <DialogContent class="sm:max-w-md" role="alertdialog">
        <DialogHeader>
          <DialogTitle>{{ t('flows.deleteTitle') }}</DialogTitle>
          <DialogDescription>{{ t('flows.deleteBody') }}</DialogDescription>
        </DialogHeader>
        <Alert v-if="deleteError" variant="destructive" role="alert">
          <AlertDescription>{{ deleteError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('flows.cancel') }}</Button>
          <Button type="button" variant="destructive" data-testid="flow-delete-confirm" @click="confirmDelete">{{ t('flows.delete') }}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </div>
</template>
