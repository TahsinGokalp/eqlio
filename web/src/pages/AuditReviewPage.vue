<script setup lang="ts">
import { ArrowLeftIcon, LockIcon, UsersIcon } from '@lucide/vue'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import type { ChecklistCriterionStatus, ReviewCriterion } from '@/api'
import AuditReports from '@/components/audits/AuditReports.vue'
import PageHeading from '@/components/PageHeading.vue'
import ChecklistStatusBadge from '@/components/review/ChecklistStatusBadge.vue'
import ReviewSource from '@/components/review/ReviewSource.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { useReview } from '@/composables/useReview'
import { formatAuditDate } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'

/**
 * An audit against the Turkish Level A checklist: where the list comes from, the status of its 31 criteria, what the
 * directive asks for and is missing, and the review report in Turkish.
 */
const { t, locale } = useI18n()
const route = useRoute()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const { review, error } = useReview(projectId, auditId)
useDocumentTitle(() => (review.value ? t('review.documentTitle', { name: review.value.auditName }) : undefined))

const statuses: ChecklistCriterionStatus[] = ['met', 'notMet', 'notApplicable', 'open']

function openQuestions(criterion: ReviewCriterion): number {
  return criterion.questions.filter((question) => question.result === 'unanswered').length
}

function automated(criterion: ReviewCriterion): string {
  return criterion.automated === 'violations'
    ? t('review.automated.violations', criterion.violations)
    : t(`review.automated.${criterion.automated}`)
}

const warnings = computed(() => {
  const checks = review.value?.checks
  if (!checks) {
    return []
  }
  return [
    ...checks.commissionWarnings.map((warning) => t(`review.team.warnings.${warning}`)),
    ...checks.missingStages.map((stage) => t('review.team.warnings.missingStage', { stage: t(`review.team.stageTitle.${stage}`) })),
    ...(checks.missingGroups.length > 0
      ? [
          t('review.team.warnings.missingGroups', {
            groups: checks.missingGroups.map((group) => t(`review.team.groupName.${group}`)).join(', '),
          }),
        ]
      : []),
  ]
})
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('review.backToAudit') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        {{ t('review.title') }}<template v-if="review">: {{ review.auditName }}</template>
      </PageHeading>
      <p v-if="review" class="text-muted-foreground text-sm break-all">
        {{ review.institution ?? review.projectName }} · {{ t(`review.form.${review.platform}`) }} ·
        {{ formatAuditDate(review.date, locale) }}
      </p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('review.notFound') : t('review.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!review && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="review">
      <ReviewSource :source="review.source" />

      <p v-if="review.lockedAt" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="review-locked">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>{{ t('review.locked') }}</span>
      </p>

      <section aria-labelledby="review-summary-heading" class="grid max-w-3xl gap-3" data-testid="review-summary">
        <h2 id="review-summary-heading" class="text-lg font-semibold">{{ t('review.summary.heading') }}</h2>
        <dl class="grid grid-cols-[max-content_auto] gap-x-6 gap-y-1 text-sm" :aria-label="t('review.summary.counts')">
          <template v-for="status in statuses" :key="status">
            <dt>{{ t(`review.status.${status}`) }}</dt>
            <dd :data-testid="`review-count-${status}`">{{ review.summary[status] }}</dd>
          </template>
          <dt class="font-semibold">{{ t('review.summary.total') }}</dt>
          <dd class="font-semibold">{{ review.summary.criteria }}</dd>
        </dl>
        <p class="text-sm" data-testid="review-questions">
          {{
            t('review.summary.questions', {
              total: review.summary.questions,
              notMet: review.summary.questionsNotMet,
              unanswered: review.summary.unanswered,
            })
          }}
        </p>
      </section>

      <section aria-labelledby="review-team-heading" class="grid max-w-3xl gap-3" data-testid="review-team">
        <h2 id="review-team-heading" class="text-lg font-semibold">{{ t('review.team.title') }}</h2>
        <p class="text-sm">{{ t('review.team.intro') }}</p>
        <div v-if="warnings.length > 0" class="grid gap-1 text-sm" data-testid="review-warnings">
          <p class="font-medium">{{ t('review.team.warnings.heading') }}</p>
          <ul class="grid list-disc gap-1 pl-5">
            <li v-for="warning in warnings" :key="warning">{{ warning }}</li>
          </ul>
        </div>
        <Button as-child variant="outline" class="w-full sm:w-fit">
          <RouterLink :to="{ name: 'audit-review-team', params: { id: projectId, auditId } }">
            <UsersIcon aria-hidden="true" />
            {{ t('review.team.open') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="review-criteria-heading" class="grid max-w-3xl gap-3">
        <h2 id="review-criteria-heading" class="text-lg font-semibold">{{ t('review.criteria.heading') }}</h2>
        <p class="text-sm">{{ t('review.kindHint') }}</p>
        <ol class="grid gap-2" :aria-label="t('review.criteria.caption')" data-testid="review-criteria">
          <li v-for="criterion in review.criteria" :key="criterion.number" class="grid gap-1 rounded-md border p-3 text-sm">
            <RouterLink
              :to="{ name: 'audit-review-criterion', params: { id: projectId, auditId, criterion: criterion.number } }"
              class="text-primary w-fit font-medium underline underline-offset-4"
            >
              <span>{{ t('review.criteria.label', { number: criterion.number }) }}:</span>
              {{ criterion.wcag }} <span lang="tr">{{ criterion.name }}</span>
            </RouterLink>
            <p class="flex flex-wrap items-center gap-x-3 gap-y-1">
              <ChecklistStatusBadge :status="criterion.status" />
              <span>{{ t('review.criteria.open') }}: {{ openQuestions(criterion) }}</span>
              <span class="text-muted-foreground">{{ automated(criterion) }}</span>
            </p>
          </li>
        </ol>
      </section>

      <AuditReports :project-id="projectId" :audit-id="auditId" kind="review" />
    </template>
  </div>
</template>
