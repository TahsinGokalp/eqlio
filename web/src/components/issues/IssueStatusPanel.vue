<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, ValidationError, type IssueState, type IssueStatus, type IssueStatusChange } from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import IssueStatusBadge from '@/components/issues/IssueStatusBadge.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { issueStatuses } from '@/lib/issueQuery'
import { commonErrorMessage } from '@/lib/errors'

/** An issue's status and note, a form to change them, and the history of changes. */
const props = defineProps<{ issueId: number; state: IssueState }>()
const emit = defineEmits<{ updated: [state: IssueState] }>()

const { t, d } = useI18n()

const status = ref<string>(props.state.status)
const note = ref(props.state.note ?? '')
const saving = ref(false)
const message = ref('')
const errors = ref<Record<string, string>>({})
const failure = ref('')

watch(
  () => props.state,
  (state) => {
    status.value = state.status
    note.value = state.note ?? ''
  },
)

const options = computed(() => issueStatuses.map((value) => ({ value, label: t(`issues.status.${value}`) })))
const unchanged = computed(() => status.value === props.state.status && note.value.trim() === (props.state.note ?? ''))

async function save() {
  if (saving.value) {
    return
  }
  saving.value = true
  message.value = ''
  failure.value = ''
  errors.value = {}
  try {
    const state = await api.updateIssue(props.issueId, {
      status: status.value as IssueStatus,
      note: note.value.trim(),
    })
    emit('updated', state)
    message.value = t('issues.statusForm.saved')
  } catch (error) {
    if (error instanceof ValidationError) {
      errors.value = {
        status: error.fields.status ? t('issues.statusForm.statusInvalid') : '',
        note: error.fields.note ? t('issues.statusForm.noteTooLong') : '',
      }
    } else {
      failure.value = commonErrorMessage(error, t, 'issues.statusForm.failed')
    }
  } finally {
    saving.value = false
  }
}

function dateTime(value: string): string {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

function who(change: IssueStatusChange): string {
  if (change.cause !== 'manual') {
    return t('issues.history.byScan')
  }
  return change.changedBy ?? t('issues.history.deletedUser')
}

function what(change: IssueStatusChange): string {
  if (change.cause === 'foundAgain') {
    return t('issues.history.foundAgain')
  }
  if (change.cause === 'notFound') {
    return t('issues.history.notFound')
  }
  if (change.reviewChanged && change.fromStatus === change.toStatus && !change.noteChanged) {
    return change.review
      ? t('issues.review.history.changed', { decision: t(`issues.review.decisions.${change.review}`) })
      : t('issues.review.history.removed')
  }
  if (change.fromStatus !== change.toStatus) {
    return t('issues.history.changed', {
      from: t(`issues.status.${change.fromStatus}`),
      to: t(`issues.status.${change.toStatus}`),
    })
  }
  return change.note ? t('issues.history.noteChanged') : t('issues.history.noteRemoved')
}
</script>

<template>
  <section class="grid gap-4" aria-labelledby="status-heading">
    <h2 id="status-heading" class="text-lg font-semibold">{{ t('issues.statusForm.heading') }}</h2>
    <p class="flex flex-wrap items-center gap-2 text-sm">
      <span>{{ t('issues.statusForm.current') }}</span>
      <IssueStatusBadge :status="state.status" :reopened="state.reopenedAt !== null" />
    </p>
    <Alert v-if="state.reopenedAt && state.status === 'open'" data-testid="reopened">
      <AlertDescription>{{ t('issues.statusForm.reopened', { date: dateTime(state.reopenedAt) }) }}</AlertDescription>
    </Alert>
    <p v-if="state.note" class="text-sm whitespace-pre-wrap wrap-anywhere" data-testid="issue-note">
      <span class="font-medium">{{ t('issues.statusForm.noteLabel') }}:</span> {{ state.note }}
    </p>

    <form class="grid max-w-2xl gap-4" novalidate @submit.prevent="save">
      <ChoiceGroup
        id="issue-status"
        v-model="status"
        type="radio"
        :legend="t('issues.statusForm.status')"
        :hint="t('issues.statusForm.statusHint')"
        :options="options"
        :error="errors.status || undefined"
      />
      <FormField
        id="issue-note"
        v-slot="field"
        :label="t('issues.statusForm.note')"
        :hint="t('issues.statusForm.noteHint', { max: 2000 })"
        :error="errors.note || undefined"
      >
        <Textarea v-bind="field" v-model="note" maxlength="2000" class="font-sans" />
      </FormField>
      <div class="flex flex-wrap items-center gap-3">
        <Button type="submit" :disabled="saving || unchanged">{{ t('issues.statusForm.save') }}</Button>
        <p role="status" class="text-sm">{{ message }}</p>
      </div>
      <Alert v-if="failure" variant="destructive" role="alert">
        <AlertDescription>{{ failure }}</AlertDescription>
      </Alert>
    </form>

    <h3 class="font-medium">{{ t('issues.history.heading') }}</h3>
    <p v-if="state.history.length === 0" class="text-muted-foreground text-sm">{{ t('issues.history.empty') }}</p>
    <ol v-else class="grid gap-2 text-sm" data-testid="issue-history">
      <li v-for="(change, index) in state.history" :key="index" class="grid gap-0.5 border-l-2 pl-3">
        <span>{{ what(change) }}</span>
        <span class="text-muted-foreground text-xs">
          <time :datetime="change.changedAt">{{ dateTime(change.changedAt) }}</time> ·
          <RouterLink
            v-if="change.cause !== 'manual' && change.scanId"
            :to="{ name: 'scan', params: { id: change.scanId } }"
            class="text-primary underline underline-offset-4"
          >{{ who(change) }}</RouterLink>
          <template v-else>{{ who(change) }}</template>
        </span>
        <span v-if="change.noteChanged && change.note" class="text-xs whitespace-pre-wrap wrap-anywhere">
          {{ t('issues.history.note', { note: change.note }) }}
        </span>
      </li>
    </ol>
  </section>
</template>
