<script setup lang="ts">
import { SparklesIcon } from '@lucide/vue'
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, ConflictError, ProviderError, type Explanation } from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { commonErrorMessage } from '@/lib/errors'

/**
 * Explains an issue in plain language with the model of the `explain` task. The answer appears as the model writes
 * it, but only the start and the end are announced to screen readers, so they are not interrupted by every word.
 */
const props = defineProps<{ issueId: number; scanId: string }>()

const { t, d, locale } = useLocaleFormats()

const busy = ref(false)
const text = ref('')
const result = ref<Explanation | null>(null)
const announcement = ref('')
const failure = ref<'notConfigured' | 'failed' | 'other' | null>(null)
const failureText = ref('')

let controller: AbortController | null = null

/** The answer as plain text: models sometimes add Markdown marks although they are asked not to. */
const shown = computed(() =>
  text.value
    .replace(/\*\*|__/g, '')
    .replace(/^#{1,6}\s+/gm, '')
    .trim(),
)

function reset() {
  controller?.abort()
  controller = null
  busy.value = false
  text.value = ''
  result.value = null
  announcement.value = ''
  failure.value = null
}

// A new issue, scan or interface language needs a new explanation.
watch([() => props.issueId, () => props.scanId, locale], reset)
onBeforeUnmount(() => controller?.abort())

async function explain() {
  if (busy.value) {
    return
  }

  const regenerate = result.value !== null
  controller?.abort()
  const current = new AbortController()
  controller = current
  busy.value = true
  text.value = ''
  result.value = null
  failure.value = null
  announcement.value = t('issues.explain.writing')

  try {
    const answer = await api.explainIssue(
      props.issueId,
      { language: locale.value, scanId: props.scanId, regenerate },
      (piece) => {
        if (controller === current) {
          text.value += piece
        }
      },
      current.signal,
    )
    if (controller !== current) {
      return
    }
    text.value = answer.text
    result.value = answer
    announcement.value = t('issues.explain.ready')
  } catch (error) {
    if (controller !== current) {
      return
    }
    text.value = ''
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
      controller = null
    }
  }
}
</script>

<template>
  <section class="grid gap-3" aria-labelledby="explain-heading" data-testid="explain-panel">
    <h2 id="explain-heading" class="text-lg font-semibold">{{ t('issues.explain.heading') }}</h2>
    <p class="max-w-3xl text-sm">{{ t('issues.explain.intro') }}</p>

    <div class="flex flex-wrap items-center gap-3">
      <Button
        type="button"
        :variant="result ? 'outline' : 'default'"
        :aria-disabled="busy ? 'true' : undefined"
        :aria-describedby="result ? 'explain-again-hint' : undefined"
        data-testid="explain"
        @click="explain"
      >
        <SparklesIcon aria-hidden="true" />
        {{ result ? t('issues.explain.again') : t('issues.explain.explain') }}
      </Button>
      <span v-if="result" id="explain-again-hint" class="sr-only">{{ t('issues.explain.againHint') }}</span>
      <p role="status" class="text-sm" data-testid="explain-status">{{ announcement }}</p>
    </div>

    <div
      v-if="shown"
      class="bg-card text-card-foreground grid max-w-3xl gap-3 rounded-xl border p-4"
      role="group"
      :aria-label="t('issues.explain.label')"
      :aria-busy="busy ? 'true' : 'false'"
    >
      <p class="text-sm leading-relaxed whitespace-pre-line wrap-anywhere" data-testid="explanation-text">{{ shown }}</p>
      <p class="text-muted-foreground border-t pt-3 text-xs" data-testid="explanation-notice">
        {{ result ? t('issues.explain.notice', { model: result.model }) : t('issues.explain.noticeWriting') }}
        <template v-if="result?.cached">
          {{ t('issues.explain.saved', { date: d(new Date(result.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }) }}
        </template>
      </p>
    </div>

    <Alert v-if="failure" variant="destructive" role="alert" data-testid="explain-error">
      <AlertDescription>
        <template v-if="failure === 'other'">{{ failureText }}</template>
        <template v-else>
          {{ t(`issues.explain.${failure}`) }}
          <RouterLink :to="{ name: 'ai-settings' }" class="underline underline-offset-4">
            {{ t('issues.explain.settingsLink') }}
          </RouterLink>
        </template>
      </AlertDescription>
    </Alert>
  </section>
</template>
