<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, auditOutcomes, ConflictError, UnauthorizedError, type AuditOutcome, type StepResultValue } from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import Textarea from '@/components/form/Textarea.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { commonErrorMessage } from '@/lib/errors'
import { stepKey } from '@/lib/workspace'

/**
 * One test step of a criterion: what to do, what must hold, what to use, and its result and note. A result is saved at
 * once and a note shortly after typing stops. Every save carries the version it was made from; when someone else saved
 * in between, nothing is overwritten: both versions are shown and the person chooses.
 */
const props = defineProps<{
  projectId: string
  auditId: string
  criterion: string
  /** The criterion's WCAG number, whose step texts are used. */
  wcag: string
  step: { id: string; tools: string[]; result: StepResultValue }
  position: number
  pageUrl: string | null
  locked: boolean
}>()

const emit = defineEmits<{ saved: [result: StepResultValue]; announce: [message: string] }>()

const { t, d } = useLocaleFormats()
const outcome = ref<string>(props.step.result.outcome)
const note = ref(props.step.result.note ?? '')
const version = ref(props.step.result.version)
const stored = ref<StepResultValue>(props.step.result)
const state = ref<'idle' | 'saving' | 'saved' | 'error'>('idle')
const error = ref('')
const conflict = ref<StepResultValue | null>(null)
const options = auditOutcomes.map((value) => ({ value, label: t(`checklist.outcome.${value}`) }))
const id = `step-${props.step.id}`

let timer: ReturnType<typeof setTimeout> | undefined
let saving: Promise<void> | null = null
let again = false

watch(
  () => props.step.result,
  (result) => {
    // A reload shows the stored result unless this step has a change not yet saved.
    if (timer || saving || conflict.value) return
    outcome.value = result.outcome
    note.value = result.note ?? ''
    version.value = result.version
    stored.value = result
  },
)

watch(outcome, (value, before) => {
  if (value !== before && value !== stored.value.outcome) void save()
})

function noteChanged() {
  if (timer) clearTimeout(timer)
  timer = setTimeout(() => void save(), 800)
}

/** Saves now: when leaving the step or the criterion, and before a pending note would be lost. */
async function flush() {
  if (timer) {
    clearTimeout(timer)
    timer = undefined
    await save()
  } else if (saving) {
    await saving
  }
}

/** @param force saves even when nothing differs from the stored result, to put this version over another one. */
async function save(force = false) {
  timer = undefined
  if (props.locked || conflict.value) return
  if (!force && outcome.value === stored.value.outcome && note.value.trim() === (stored.value.note ?? '')) return
  if (note.value.trim().length > 4000) {
    state.value = 'error'
    error.value = t('checklist.criterion.errors.note')
    return
  }
  if (saving) {
    again = true
    return
  }
  state.value = 'saving'
  error.value = ''
  const sentOutcome = outcome.value
  saving = (async () => {
    try {
      const result = await api.setStepResult(props.projectId, props.auditId, props.criterion, props.step.id, {
        pageUrl: props.pageUrl,
        outcome: sentOutcome as AuditOutcome,
        note: note.value.trim(),
        version: version.value,
      })
      stored.value = result
      version.value = result.version
      state.value = 'saved'
      emit('saved', result)
    } catch (failure) {
      if (failure instanceof ConflictError && failure.code === 'conflict') {
        conflict.value = (failure.problem.current as StepResultValue | undefined) ?? null
        state.value = 'idle'
        emit('announce', t('workspace.conflict.announce', { step: props.position }))
      } else if (failure instanceof ConflictError) {
        state.value = 'error'
        error.value = t('checklist.criterion.lockedNow')
      } else if (!(failure instanceof UnauthorizedError)) {
        state.value = 'error'
        error.value = commonErrorMessage(failure, t, 'workspace.saveFailed')
      }
    } finally {
      saving = null
    }
  })()
  await saving
  if (again) {
    again = false
    await save()
  }
}

/** Keeps this person's version: saved over the other one, which they have now seen. */
async function keepMine() {
  if (!conflict.value) return
  version.value = conflict.value.version
  stored.value = conflict.value
  conflict.value = null
  await save(true)
}

/** Takes the other person's version and drops the change made here. */
function useTheirs() {
  if (!conflict.value) return
  const theirs = conflict.value
  conflict.value = null
  stored.value = theirs
  version.value = theirs.version
  outcome.value = theirs.outcome
  note.value = theirs.note ?? ''
  state.value = 'idle'
  emit('saved', theirs)
}

function dateTime(value: string) {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

defineExpose({ flush })

onBeforeUnmount(() => {
  if (timer) {
    clearTimeout(timer)
    void save()
  }
})
</script>

<template>
  <li class="bg-card text-card-foreground grid gap-3 rounded-xl border p-4" data-testid="workspace-step" :data-step="step.id">
    <h3 :id="`${id}-heading`" class="font-medium">{{ t('workspace.step.heading', { number: position }) }}</h3>
    <dl class="grid gap-2 text-sm">
      <div class="grid gap-0.5">
        <dt class="font-medium">{{ t('workspace.step.do') }}</dt>
        <dd>{{ t(stepKey(wcag, step.id, 'do')) }}</dd>
      </div>
      <div class="grid gap-0.5">
        <dt class="font-medium">{{ t('workspace.step.expect') }}</dt>
        <dd>{{ t(stepKey(wcag, step.id, 'expect')) }}</dd>
      </div>
      <div class="grid gap-0.5">
        <dt class="font-medium">{{ t('workspace.step.tools') }}</dt>
        <dd>{{ step.tools.map((tool) => t(`workspace.tool.${tool}`)).join(', ') }}</dd>
      </div>
    </dl>

    <template v-if="!locked">
      <ChoiceGroup
        :id="`${id}-outcome`"
        v-model="outcome"
        type="radio"
        :legend="t('workspace.step.result', { number: position })"
        :options="options"
        :error="conflict ? undefined : error"
      />
      <div class="grid gap-1">
        <label :for="`${id}-note`" class="text-sm font-medium">{{ t('workspace.step.note', { number: position }) }}</label>
        <Textarea
          :id="`${id}-note`"
          v-model="note"
          maxlength="4000"
          rows="2"
          class="font-sans"
          data-testid="step-note"
          @input="noteChanged"
          @blur="flush"
        />
      </div>
      <p class="text-muted-foreground min-h-5 text-xs" data-testid="step-state">
        <template v-if="state === 'saving'">{{ t('workspace.saving') }}</template>
        <template v-else-if="stored.updatedAt">
          {{ t('checklist.item.updated', { date: dateTime(stored.updatedAt), user: stored.updatedBy ?? t('checklist.unknownUser') }) }}
        </template>
      </p>
      <Alert v-if="conflict" variant="destructive" role="alert" data-testid="step-conflict">
        <AlertDescription class="grid gap-2">
          <p>{{ t('workspace.conflict.text', { user: conflict.updatedBy ?? t('checklist.unknownUser') }) }}</p>
          <p>
            <span class="font-medium">{{ t('workspace.conflict.theirs') }}:</span>
            {{ t(`checklist.outcome.${conflict.outcome}`) }}<template v-if="conflict.note"> – {{ conflict.note }}</template>
          </p>
          <p>
            <span class="font-medium">{{ t('workspace.conflict.mine') }}:</span>
            {{ t(`checklist.outcome.${outcome}`) }}<template v-if="note.trim()"> – {{ note.trim() }}</template>
          </p>
          <div class="flex flex-wrap gap-2">
            <Button type="button" variant="outline" data-testid="conflict-mine" @click="keepMine">{{ t('workspace.conflict.keepMine') }}</Button>
            <Button type="button" variant="outline" data-testid="conflict-theirs" @click="useTheirs">{{ t('workspace.conflict.useTheirs') }}</Button>
          </div>
        </AlertDescription>
      </Alert>
    </template>
    <div v-else class="grid gap-1 text-sm">
      <p>{{ t('checklist.criterion.result') }}: {{ t(`checklist.outcome.${stored.outcome}`) }}</p>
      <p v-if="stored.note" class="whitespace-pre-wrap">{{ stored.note }}</p>
    </div>
  </li>
</template>
