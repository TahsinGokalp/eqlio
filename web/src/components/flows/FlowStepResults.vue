<script setup lang="ts">
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, type FlowStepResult } from '@/api'
import { scanProblemText } from '@/lib/scanProblem'

/**
 * How each step of a run went, in order: the sign-in flow's steps first when the run had them. A failed step says
 * why and shows the page as it was then, with password fields and secrets covered.
 */
defineProps<{ scanId: string; steps: FlowStepResult[] }>()

const { t, te, n } = useLocaleFormats()

function stepLabel(step: FlowStepResult) {
  return step.flow === 'signIn' && step.action !== 'verify'
    ? t('flows.results.signInStep', { number: step.index + 1 })
    : t('flows.results.step', { number: step.index + 1 })
}

function statusClass(step: FlowStepResult) {
  return step.status === 'failed' ? 'text-destructive font-medium' : step.status === 'notRun' ? 'text-muted-foreground' : ''
}
</script>

<template>
  <ol class="grid gap-3" :aria-label="t('flows.results.label')" data-testid="flow-steps">
    <li
      v-for="step in steps"
      :key="step.position"
      class="grid min-w-0 gap-1 rounded-lg border p-3 text-sm"
      :data-step-status="step.status"
    >
      <p class="flex flex-wrap items-baseline gap-x-2">
        <span class="font-medium">{{ stepLabel(step) }}:</span>{{ ' ' }}
        <span>{{ te(`flows.action.${step.action}`) ? t(`flows.action.${step.action}`) : step.action }}</span>{{ ' ' }}
        <span v-if="step.description" class="font-mono break-all">{{ step.description }}</span>
      </p>
      <p :class="statusClass(step)">
        {{ t(`flows.results.status.${step.status}`) }}{{ ' ' }}
        <span v-if="step.status !== 'notRun'" class="text-muted-foreground font-normal tabular-nums">
          ({{ t('flows.results.seconds', { value: n(step.durationMs / 1000, { maximumFractionDigits: 1 }) }) }})
        </span>
      </p>
      <p v-if="step.problem" class="wrap-anywhere" data-testid="flow-step-problem">{{ scanProblemText(step.problem, null, t, te) }}</p>
      <p v-if="step.url && step.status === 'failed'" class="text-muted-foreground text-xs break-all">{{ step.url }}</p>
      <figure v-if="step.hasScreenshot" class="mt-2 grid gap-1">
        <img
          :src="api.flowStepScreenshotUrl(scanId, step.position)"
          :alt="t('flows.results.screenshotAlt', { number: step.index + 1 })"
          class="max-h-96 w-auto max-w-full rounded border object-contain object-left-top"
          data-testid="flow-step-screenshot"
        />
        <figcaption class="text-muted-foreground text-xs">{{ t('flows.results.screenshot') }}</figcaption>
      </figure>
    </li>
  </ol>
</template>
