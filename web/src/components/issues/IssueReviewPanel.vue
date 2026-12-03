<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, type IssueReviewFilter, type IssueState } from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { commonErrorMessage } from '@/lib/errors'

/**
 * The decision on a result the rule engine could not decide on: a problem (it then counts as a failure), not a
 * problem, or later.
 */
const props = defineProps<{ issueId: number; state: IssueState }>()
const emit = defineEmits<{ updated: [state: IssueState] }>()

const { t } = useI18n()

const choices: IssueReviewFilter[] = ['problem', 'notProblem', 'later', 'pending']
const decision = ref<string>(props.state.review ?? 'pending')
const saving = ref(false)
const message = ref('')
const failure = ref('')

watch(
  () => props.state.review,
  (review) => (decision.value = review ?? 'pending'),
)

const options = computed(() => choices.map((value) => ({ value, label: t(`issues.review.decisions.${value}`) })))
const unchanged = computed(() => decision.value === (props.state.review ?? 'pending'))

async function save() {
  if (saving.value || unchanged.value) {
    return
  }
  saving.value = true
  message.value = ''
  failure.value = ''
  try {
    const state = await api.updateIssue(props.issueId, { review: decision.value as IssueReviewFilter })
    emit('updated', state)
    message.value = t('issues.review.form.saved')
  } catch (error) {
    failure.value = commonErrorMessage(error, t, 'issues.review.form.failed')
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <section class="grid gap-4" aria-labelledby="review-heading" data-testid="review-panel">
    <h2 id="review-heading" class="text-lg font-semibold">{{ t('issues.review.form.heading') }}</h2>
    <p class="max-w-3xl text-sm">{{ t('issues.review.form.intro') }}</p>
    <p class="flex flex-wrap items-center gap-2 text-sm">
      <span>{{ t('issues.review.form.current') }}</span>
      <Badge :variant="state.review ? 'outline' : 'secondary'" data-testid="review-current">
        {{ t(`issues.review.decisions.${state.review ?? 'pending'}`) }}
      </Badge>
    </p>
    <form class="grid max-w-2xl gap-4" novalidate @submit.prevent="save">
      <ChoiceGroup
        id="issue-review"
        v-model="decision"
        type="radio"
        :legend="t('issues.review.form.legend')"
        :hint="t('issues.review.form.hint')"
        :options="options"
      />
      <div class="flex flex-wrap items-center gap-3">
        <Button type="submit" :disabled="saving || unchanged">{{ t('issues.review.form.save') }}</Button>
        <p role="status" class="text-sm">{{ message }}</p>
      </div>
      <Alert v-if="failure" variant="destructive" role="alert">
        <AlertDescription>{{ failure }}</AlertDescription>
      </Alert>
    </form>
  </section>
</template>
