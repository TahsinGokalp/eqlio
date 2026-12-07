<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, ValidationError, type IssueState } from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { useAssignees } from '@/composables/useAssignees'
import { commonErrorMessage } from '@/lib/errors'

/** The person an issue is assigned to, and a form to change it. */
const props = defineProps<{ issueId: number; state: IssueState; projectId?: string }>()
const emit = defineEmits<{ updated: [state: IssueState] }>()

const { t } = useI18n()
const { assignees, failed: loadFailed, load } = useAssignees(() => props.projectId)
onMounted(load)

const none = 'none'
const chosen = ref(props.state.assignee?.id ?? none)
watch(() => props.state.assignee, (assignee) => (chosen.value = assignee?.id ?? none))

/** The current assignee stays in the list even when they can no longer be chosen, so the field shows the truth. */
const options = computed(() => {
  const people = assignees.value.map((person) => ({ value: person.id, label: person.email }))
  const current = props.state.assignee
  return current && !people.some((person) => person.value === current.id)
    ? [{ value: current.id, label: current.email }, ...people]
    : people
})
const unchanged = computed(() => chosen.value === (props.state.assignee?.id ?? none))

const saving = ref(false)
const message = ref('')
const error = ref('')
const failure = ref('')

async function save() {
  if (saving.value || unchanged.value) {
    return
  }
  saving.value = true
  message.value = ''
  error.value = ''
  failure.value = ''
  try {
    const state = await api.updateIssue(props.issueId, { assignee: chosen.value })
    emit('updated', state)
    message.value = t('issues.assign.saved')
  } catch (problem) {
    if (problem instanceof ValidationError && problem.has('assignee')) {
      error.value = t('issues.assign.invalid')
      void load()
    } else {
      failure.value = commonErrorMessage(problem, t, 'issues.assign.failed')
    }
  } finally {
    saving.value = false
  }
}

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full max-w-sm rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'
</script>

<template>
  <section class="grid gap-3" aria-labelledby="assignee-heading" data-testid="assignee-panel">
    <h2 id="assignee-heading" class="text-lg font-semibold">{{ t('issues.assign.heading') }}</h2>
    <form class="grid max-w-2xl gap-3" novalidate @submit.prevent="save">
      <div class="grid gap-2">
        <label for="issue-assignee" class="text-sm font-medium">{{ t('issues.assign.label') }}</label>
        <select
          id="issue-assignee"
          v-model="chosen"
          :class="selectClass"
          :aria-invalid="error ? 'true' : undefined"
          :aria-describedby="error ? 'issue-assignee-hint issue-assignee-error' : 'issue-assignee-hint'"
          data-testid="assignee-select"
        >
          <option :value="none">{{ t('issues.assign.unassigned') }}</option>
          <option v-for="option in options" :key="option.value" :value="option.value">{{ option.label }}</option>
        </select>
        <p id="issue-assignee-hint" class="text-muted-foreground text-xs">{{ t('issues.assign.hint') }}</p>
        <p v-if="error" id="issue-assignee-error" class="text-destructive text-sm">{{ error }}</p>
      </div>
      <div class="flex flex-wrap items-center gap-3">
        <Button type="submit" variant="outline" :disabled="saving || unchanged" data-testid="assignee-save">{{ t('issues.assign.save') }}</Button>
        <p role="status" class="text-sm">{{ message }}</p>
      </div>
      <Alert v-if="loadFailed" variant="destructive">
        <AlertDescription>{{ t('issues.assign.loadFailed') }}</AlertDescription>
      </Alert>
      <Alert v-if="failure" variant="destructive" role="alert">
        <AlertDescription>{{ failure }}</AlertDescription>
      </Alert>
    </form>
  </section>
</template>
