<script setup lang="ts">
import { ArrowLeftIcon, ArrowRightIcon, ExternalLinkIcon, LockIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { toast } from 'vue-sonner'
import { api, UnauthorizedError, ValidationError, type ChecklistAnswer, type ReviewQuestion } from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import ChecklistStatusBadge from '@/components/review/ChecklistStatusBadge.vue'
import ReviewSource from '@/components/review/ReviewSource.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { useReview } from '@/composables/useReview'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'

/**
 * One criterion of the Turkish checklist: its questions, each answered yes, no or not applicable with an explanation
 * and evidence, next to what the scan found for the WCAG criterion it stands for. Question texts are Eqlio's Turkish
 * summaries; the rest of the page follows the interface language.
 */
const { t } = useI18n()
const route = useRoute()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const number = computed(() => Number(route.params.criterion))
const { review, error, locked } = useReview(projectId, auditId)

const criterion = computed(() => review.value?.criteria.find((item) => item.number === number.value) ?? null)
const missing = computed(() => !!review.value && !criterion.value)
useDocumentTitle(() =>
  criterion.value ? t('review.criterion.heading', { number: criterion.value.number, wcag: criterion.value.wcag, name: criterion.value.name }) : undefined,
)

interface Draft {
  answer: '' | ChecklistAnswer
  note: string
  evidence: string
}

const drafts = ref<Record<number, Draft>>({})
const errors = ref<Record<number, { note?: string; evidence?: string }>>({})
const saving = ref<number | null>(null)
const formError = ref<Record<number, string>>({})

function draftOf(question: ReviewQuestion): Draft {
  return { answer: question.answer ?? '', note: question.note ?? '', evidence: question.evidence ?? '' }
}

/** Fills the forms from what is stored, keeping the unsaved changes of other questions. */
function fill(keep: number | null) {
  const next: Record<number, Draft> = {}
  for (const question of criterion.value?.questions ?? []) {
    next[question.number] = keep !== null && question.number !== keep && drafts.value[question.number]
      ? drafts.value[question.number]!
      : draftOf(question)
  }
  drafts.value = next
}

watch(criterion, (current, previous) => {
  if (current?.number !== previous?.number) {
    errors.value = {}
    formError.value = {}
    fill(null)
  }
}, { immediate: true })

const answerOptions = computed(() => [
  { value: 'yes', label: t('review.answer.yes') },
  { value: 'no', label: t('review.answer.no') },
  { value: 'notApplicable', label: t('review.answer.notApplicable') },
  { value: '', label: t('review.answer.none') },
])

function answerModel(question: number) {
  return computed({
    get: () => drafts.value[question]?.answer ?? '',
    set: (value: string) => {
      const draft = drafts.value[question]
      if (draft) {
        draft.answer = value as Draft['answer']
      }
    },
  })
}

const models = computed(() => Object.fromEntries((criterion.value?.questions ?? []).map((q) => [q.number, answerModel(q.number)])))

function branchText(question: ReviewQuestion): string | null {
  const branch = question.branch
  if (!branch || !review.value) {
    return null
  }
  const total = review.value.summary.questions
  if (branch.on === 'no') {
    return branch.to > total ? t('review.answer.branchNoEnd') : t('review.answer.branchNo', { to: branch.to })
  }
  return t('review.answer.branchYes', { to: branch.to })
}

async function save(question: ReviewQuestion) {
  const draft = drafts.value[question.number]
  if (!draft) {
    return
  }
  const note = draft.note.trim()
  const evidence = draft.evidence.trim()
  const found: { note?: string; evidence?: string } = {}
  if ((draft.answer === 'notApplicable' && !note) || note.length > 4000) {
    found.note = t('review.answer.errors.note')
  }
  if (evidence.length > 4000) {
    found.evidence = t('review.answer.errors.evidence')
  }
  errors.value = { ...errors.value, [question.number]: found }
  formError.value = { ...formError.value, [question.number]: '' }
  if (found.note || found.evidence) {
    await nextTick()
    document.getElementById(`question-${question.number}-${found.note ? 'note' : 'evidence'}`)?.focus()
    return
  }

  saving.value = question.number
  try {
    review.value = await api.answerReviewQuestion(projectId.value, auditId.value, question.number, {
      answer: draft.answer === '' ? null : draft.answer,
      note,
      evidence,
    })
    fill(question.number)
    toast.success(t('review.answer.saved', { number: question.number }))
  } catch (failure) {
    if (failure instanceof ValidationError && failure.has('note')) {
      errors.value = { ...errors.value, [question.number]: { note: t('review.answer.errors.note') } }
      await nextTick()
      document.getElementById(`question-${question.number}-note`)?.focus()
    } else if (!(failure instanceof UnauthorizedError)) {
      formError.value = { ...formError.value, [question.number]: commonErrorMessage(failure, t, 'review.answer.saveFailed') }
    }
  } finally {
    saving.value = null
  }
}

function automated(): string {
  const current = criterion.value
  if (!current) {
    return ''
  }
  return current.automated === 'violations'
    ? t('review.automated.violations', current.violations)
    : t(`review.automated.${current.automated}`)
}

const previous = computed(() => (number.value > 1 ? number.value - 1 : null))
const next = computed(() => (review.value && number.value < review.value.criteria.length ? number.value + 1 : null))
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit-review', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('review.backToReview') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        <template v-if="criterion">
          {{ t('review.criteria.label', { number: criterion.number }) }}: {{ criterion.wcag }}
          <span lang="tr">{{ criterion.name }}</span>
        </template>
        <template v-else>{{ t('review.criterion.title') }}</template>
      </PageHeading>
      <p v-if="criterion" class="flex flex-wrap items-center gap-2 text-sm">
        <ChecklistStatusBadge :status="criterion.status" />
        <a
          v-if="criterion.understandingUrl"
          :href="criterion.understandingUrl"
          target="_blank"
          rel="noopener noreferrer"
          hreflang="en"
          class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
        >
          {{ t('review.criterion.understanding', { wcag: criterion.wcag }) }}
          <ExternalLinkIcon class="size-4" aria-hidden="true" />
        </a>
      </p>
    </div>

    <Alert v-if="error || missing" variant="destructive">
      <AlertDescription>{{ error === 'loadFailed' ? t('review.loadFailed') : t('review.notFound') }}</AlertDescription>
    </Alert>

    <p v-if="!review && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="review && criterion">
      <ReviewSource :source="review.source" />

      <p v-if="locked" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="review-locked">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>{{ t('review.locked') }}</span>
      </p>

      <section aria-labelledby="review-automated-heading" class="grid max-w-3xl gap-2" data-testid="review-automated">
        <h2 id="review-automated-heading" class="text-lg font-semibold">{{ t('review.criterion.automatedHeading') }}</h2>
        <p class="text-sm">{{ automated() }}</p>
        <p v-if="criterion.needsReview > 0" class="text-sm">{{ t('review.automated.needsReview', criterion.needsReview) }}</p>
        <p class="text-muted-foreground text-sm">{{ t('review.criterion.automatedNote') }}</p>
      </section>

      <section aria-labelledby="review-questions-heading" class="grid max-w-3xl gap-4">
        <h2 id="review-questions-heading" class="text-lg font-semibold">{{ t('review.criterion.questionsHeading') }}</h2>
        <p class="text-sm">{{ t('review.kindHint') }}</p>
        <article
          v-for="question in criterion.questions"
          :key="question.number"
          :aria-labelledby="`question-${question.number}-heading`"
          class="grid gap-3 rounded-xl border p-4"
          :data-testid="`question-${question.number}`"
          :data-result="question.result"
        >
          <h3 :id="`question-${question.number}-heading`" class="grid gap-1 text-base font-semibold">
            <span>{{ t('review.criterion.question', { number: question.number }) }} · {{ t(`review.kind.${question.kind}`) }}</span>
            <span lang="tr" class="font-normal">{{ question.text }}</span>
          </h3>
          <p class="flex flex-wrap items-center gap-2 text-sm">
            <Badge
              :variant="question.result === 'notMet' ? 'destructive' : question.result === 'unanswered' ? 'secondary' : 'outline'"
              data-testid="question-result"
            >
              {{ t(`review.result.${question.result}`) }}
            </Badge>
            <span v-if="branchText(question)" class="text-muted-foreground">{{ branchText(question) }}</span>
          </p>
          <p v-if="question.result === 'skipped'" class="text-sm" data-testid="question-skipped">{{ t('review.answer.skipped') }}</p>
          <p v-if="question.exception" class="text-sm">{{ t('review.answer.exception') }}</p>

          <form
            v-if="!locked && drafts[question.number] && models[question.number]"
            class="grid gap-4"
            novalidate
            :data-testid="`question-${question.number}-form`"
            @submit.prevent="save(question)"
          >
            <ChoiceGroup
              :id="`question-${question.number}-answer`"
              v-model="models[question.number]!.value"
              type="radio"
              :legend="t('review.answer.legend')"
              :options="answerOptions"
            />
            <FormField
              :id="`question-${question.number}-note`"
              v-slot="field"
              :label="t('review.answer.note')"
              :hint="t('review.answer.noteHint')"
              :error="errors[question.number]?.note"
            >
              <Textarea v-bind="field" v-model="drafts[question.number]!.note" maxlength="4000" class="font-sans" />
            </FormField>
            <FormField
              :id="`question-${question.number}-evidence`"
              v-slot="field"
              :label="t('review.answer.evidence')"
              :hint="t('review.answer.evidenceHint')"
              :error="errors[question.number]?.evidence"
            >
              <Textarea v-bind="field" v-model="drafts[question.number]!.evidence" maxlength="4000" />
            </FormField>
            <Alert v-if="formError[question.number]" variant="destructive" role="alert">
              <AlertDescription>{{ formError[question.number] }}</AlertDescription>
            </Alert>
            <Button type="submit" class="w-full sm:w-fit" :disabled="saving === question.number">
              {{ saving === question.number ? t('review.answer.saving') : t('review.answer.save') }}
              <span class="sr-only">({{ t('review.criterion.question', { number: question.number }) }})</span>
            </Button>
          </form>
          <dl v-else class="grid gap-1 text-sm">
            <dt class="font-medium">{{ t('review.answer.legend') }}</dt>
            <dd>{{ question.answer ? t(`review.answer.${question.answer}`) : t('review.answer.none') }}</dd>
            <template v-if="question.note">
              <dt class="font-medium">{{ t('review.answer.note') }}</dt>
              <dd class="wrap-anywhere whitespace-pre-line">{{ question.note }}</dd>
            </template>
            <template v-if="question.evidence">
              <dt class="font-medium">{{ t('review.answer.evidence') }}</dt>
              <dd class="wrap-anywhere whitespace-pre-line">{{ question.evidence }}</dd>
            </template>
          </dl>
        </article>
      </section>

      <nav :aria-label="t('review.criterion.nav')" class="flex flex-wrap gap-3">
        <Button v-if="previous" as-child variant="outline">
          <RouterLink :to="{ name: 'audit-review-criterion', params: { id: projectId, auditId, criterion: previous } }">
            <ArrowLeftIcon aria-hidden="true" />
            {{ t('review.criterion.previous') }}
          </RouterLink>
        </Button>
        <Button v-if="next" as-child variant="outline">
          <RouterLink :to="{ name: 'audit-review-criterion', params: { id: projectId, auditId, criterion: next } }">
            {{ t('review.criterion.next') }}
            <ArrowRightIcon aria-hidden="true" />
          </RouterLink>
        </Button>
      </nav>
    </template>
  </div>
</template>
