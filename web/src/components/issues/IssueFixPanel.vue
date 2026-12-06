<script setup lang="ts">
import { CircleCheckIcon, CircleXIcon, CopyIcon, TriangleAlertIcon, WrenchIcon } from '@lucide/vue'
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, ConflictError, ProviderError, type FixProgress, type FixSuggestion } from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { commonErrorMessage } from '@/lib/errors'
import { htmlDiff } from '@/lib/lineDiff'

/**
 * Suggests a fix for the issue's element with the model of the `fix` task. The server checks the fix with the same
 * rule on the element alone before it arrives, and the result says plainly how far that check goes. The fix is only
 * shown and can be copied; nothing is applied to the site.
 */
const props = defineProps<{ issueId: number; scanId: string }>()

const { t, d, locale } = useLocaleFormats()

const busy = ref(false)
const progress = ref<FixProgress | null>(null)
const fix = ref<FixSuggestion | null>(null)
const announcement = ref('')
const failure = ref<'notConfigured' | 'failed' | 'other' | null>(null)
const failureText = ref('')

let controller: AbortController | null = null

const diff = computed(() => (fix.value ? htmlDiff(fix.value.original, fix.value.fixed) : []))
const changed = computed(() => diff.value.filter((line) => line.kind !== 'same').length)

/** Why a fix is not verified, for each outcome of the check other than passing. */
const reasonKey = computed(() => {
  if (!fix.value || fix.value.verification !== 'notVerified') {
    return null
  }
  return `issues.fix.reasons.${fix.value.check}`
})

function reset() {
  controller?.abort()
  controller = null
  busy.value = false
  progress.value = null
  fix.value = null
  announcement.value = ''
  failure.value = null
}

// A new issue, scan or interface language needs a new suggestion.
watch([() => props.issueId, () => props.scanId, locale], reset)
onBeforeUnmount(() => controller?.abort())

function describe(step: FixProgress): string {
  if (step.stage === 'checking') {
    return t('issues.fix.checking')
  }
  return step.attempt > 1 ? t('issues.fix.writingAgain') : t('issues.fix.writing')
}

async function suggest() {
  if (busy.value) {
    return
  }

  const regenerate = fix.value !== null
  controller?.abort()
  const current = new AbortController()
  controller = current
  busy.value = true
  fix.value = null
  failure.value = null
  progress.value = { stage: 'writing', attempt: 1 }
  announcement.value = t('issues.fix.writing')

  try {
    const answer = await api.suggestFix(
      props.issueId,
      { language: locale.value, scanId: props.scanId, regenerate },
      (step) => {
        if (controller === current) {
          progress.value = step
          announcement.value = describe(step)
        }
      },
      current.signal,
    )
    if (controller !== current) {
      return
    }
    fix.value = answer
    announcement.value = t('issues.fix.ready', { result: t(`issues.fix.verification.${answer.verification}`) })
  } catch (error) {
    if (controller !== current) {
      return
    }
    announcement.value = ''
    if (error instanceof ConflictError) {
      failure.value = 'notConfigured'
    } else if (error instanceof ProviderError || error instanceof TypeError) {
      failure.value = 'failed'
    } else {
      failure.value = 'other'
      failureText.value = commonErrorMessage(error, t)
    }
  } finally {
    if (controller === current) {
      busy.value = false
      progress.value = null
      controller = null
    }
  }
}

async function copy() {
  if (!fix.value) {
    return
  }
  try {
    await navigator.clipboard.writeText(fix.value.fixed)
    announcement.value = t('issues.fix.copied')
  } catch {
    announcement.value = t('issues.fix.copyFailed')
  }
}
</script>

<template>
  <section class="grid gap-3" aria-labelledby="fix-heading" data-testid="fix-panel">
    <h2 id="fix-heading" class="text-lg font-semibold">{{ t('issues.fix.heading') }}</h2>
    <p class="max-w-3xl text-sm">{{ t('issues.fix.intro') }}</p>

    <div class="flex flex-wrap items-center gap-3">
      <Button
        type="button"
        :variant="fix ? 'outline' : 'default'"
        :aria-disabled="busy ? 'true' : undefined"
        :aria-describedby="fix ? 'fix-again-hint' : undefined"
        data-testid="suggest-fix"
        @click="suggest"
      >
        <WrenchIcon aria-hidden="true" />
        {{ fix ? t('issues.fix.again') : t('issues.fix.suggest') }}
      </Button>
      <span v-if="fix" id="fix-again-hint" class="sr-only">{{ t('issues.fix.againHint') }}</span>
      <p role="status" class="text-sm" data-testid="fix-status">{{ announcement }}</p>
    </div>

    <div
      v-if="fix"
      class="bg-card text-card-foreground grid max-w-3xl min-w-0 gap-4 rounded-xl border p-4"
      role="group"
      :aria-label="t('issues.fix.label')"
      data-testid="fix-result"
    >
      <div class="grid gap-2">
        <p
          class="flex items-start gap-2 text-sm font-medium"
          :class="fix.verification === 'verified' ? 'text-success' : fix.verification === 'limited' ? '' : 'text-destructive'"
          data-testid="fix-verification"
        >
          <CircleCheckIcon v-if="fix.verification === 'verified'" class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          <TriangleAlertIcon v-else-if="fix.verification === 'limited'" class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          <CircleXIcon v-else class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          <span>{{ t(`issues.fix.verification.${fix.verification}`) }}</span>
        </p>
        <p class="text-sm" data-testid="fix-verification-detail">
          <template v-if="reasonKey">{{ t(reasonKey) }}</template>
          <template v-else>{{ t('issues.fix.passed', { rule: fix.ruleId }) }}</template>
        </p>
        <p v-if="fix.checkMessage && fix.verification === 'notVerified'" class="text-sm" data-testid="fix-check-message">
          {{ t('issues.fix.engineSaid') }} <span lang="en">{{ fix.checkMessage }}</span>
        </p>
        <p v-if="fix.contextDependent" class="text-sm" data-testid="fix-limit">{{ t('issues.fix.contextLimit') }}</p>
        <p v-if="fix.attempt > 1" class="text-muted-foreground text-sm">{{ t('issues.fix.secondAttempt') }}</p>
      </div>

      <div v-if="fix.draft" class="grid gap-1" data-testid="fix-draft">
        <Badge variant="outline" class="h-auto whitespace-normal">{{ t('issues.fix.draft') }}</Badge>
        <p class="text-sm">{{ t('issues.fix.draftHint') }}</p>
      </div>

      <div v-if="fix.rationale" class="grid gap-1">
        <h3 class="text-sm font-medium">{{ t('issues.fix.reason') }}</h3>
        <p class="text-sm leading-relaxed whitespace-pre-line wrap-anywhere" data-testid="fix-rationale">{{ fix.rationale }}</p>
      </div>

      <figure class="grid min-w-0 gap-2">
        <figcaption id="fix-diff-caption" class="text-sm font-medium">
          {{ t('issues.fix.diff') }}
          <span class="text-muted-foreground font-normal">{{ t('issues.fix.diffSummary', { count: changed }, changed) }}</span>
        </figcaption>
        <ol class="bg-muted/40 grid rounded-md border font-mono text-xs" aria-labelledby="fix-diff-caption" data-testid="fix-diff">
          <li
            v-for="(line, index) in diff"
            :key="index"
            class="grid grid-cols-[5.5rem_1fr] gap-2 border-l-4 px-2 py-0.5"
            :class="{
              'border-l-destructive bg-destructive/10': line.kind === 'removed',
              'border-l-success bg-success/10': line.kind === 'added',
              'border-l-transparent': line.kind === 'same',
            }"
            :data-kind="line.kind"
          >
            <span class="font-sans font-medium" :class="{ 'sr-only': line.kind === 'same' }">
              {{ t(`issues.fix.lines.${line.kind}`) }}<span class="sr-only">: </span>
            </span>
            <del v-if="line.kind === 'removed'" class="col-start-2 no-underline"><code class="break-all whitespace-pre-wrap">{{ line.text }}</code></del>
            <ins v-else-if="line.kind === 'added'" class="col-start-2 no-underline"><code class="break-all whitespace-pre-wrap">{{ line.text }}</code></ins>
            <code v-else class="col-start-2 break-all whitespace-pre-wrap">{{ line.text }}</code>
          </li>
        </ol>
      </figure>

      <div class="grid gap-2">
        <div class="flex flex-wrap items-center justify-between gap-2">
          <h3 id="fix-code-heading" class="text-sm font-medium">{{ t('issues.fix.fixedCode') }}</h3>
          <Button type="button" variant="outline" size="sm" data-testid="copy-fix" @click="copy">
            <CopyIcon aria-hidden="true" />
            {{ t('issues.fix.copy') }}
          </Button>
        </div>
        <pre
          class="bg-muted/40 rounded-md border p-2 text-xs break-all whitespace-pre-wrap"
          aria-labelledby="fix-code-heading"
          data-testid="fix-code"
        ><code>{{ fix.fixed }}</code></pre>
      </div>

      <p class="text-muted-foreground border-t pt-3 text-xs" data-testid="fix-notice">
        {{ t('issues.fix.notice', { model: fix.model }) }}
        <template v-if="fix.cached">
          {{ t('issues.fix.saved', { date: d(new Date(fix.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }) }}
        </template>
      </p>
    </div>

    <Alert v-if="failure" variant="destructive" role="alert" data-testid="fix-error">
      <AlertDescription>
        <template v-if="failure === 'other'">{{ failureText }}</template>
        <template v-else>
          {{ t(`issues.fix.${failure}`) }}
          <RouterLink :to="{ name: 'ai-settings' }" class="underline underline-offset-4">
            {{ t('issues.explain.settingsLink') }}
          </RouterLink>
        </template>
      </AlertDescription>
    </Alert>
  </section>
</template>
