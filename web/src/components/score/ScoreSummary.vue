<script setup lang="ts">
import { computed, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import type { Score } from '@/api'
import ScoreNote from '@/components/score/ScoreNote.vue'

/** A score with its issue counts by severity, the note on what it means and how it is computed. */
const props = defineProps<{
  score: Score
  heading: string
}>()

const { t } = useI18n()
const id = useId()

const severities = ['critical', 'serious', 'moderate', 'minor'] as const
const hasValue = computed(() => props.score.value !== null)
</script>

<template>
  <section :aria-labelledby="`${id}-heading`" class="grid gap-3 rounded-xl border p-4" data-testid="score">
    <h2 :id="`${id}-heading`" class="text-lg font-semibold">{{ heading }}</h2>
    <p v-if="hasValue" class="text-3xl font-semibold tabular-nums" :aria-describedby="`${id}-note`" data-testid="score-value">
      {{ t('score.value', { value: score.value }) }}
    </p>
    <p v-else>{{ t('score.none') }}</p>
    <ScoreNote :id="`${id}-note`" />
    <slot />
    <template v-if="hasValue">
      <h3 class="font-medium">{{ t('score.issuesHeading') }}</h3>
      <dl class="grid w-fit grid-cols-[auto_auto] gap-x-6 gap-y-1 text-sm" data-testid="score-counts">
        <template v-for="severity in severities" :key="severity">
          <dt>{{ t(`results.impact.${severity}`) }}</dt>
          <dd class="text-right tabular-nums">{{ score.issues[severity] }}</dd>
        </template>
      </dl>
      <p v-if="score.aaaIssues" class="text-sm" data-testid="score-aaa">{{ t('score.aaaIssues', { count: score.aaaIssues }) }}</p>
      <p class="text-muted-foreground max-w-3xl text-sm">{{ t('score.how', { version: score.version }) }}</p>
    </template>
  </section>
</template>
