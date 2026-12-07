<script setup lang="ts">
import { SparklesIcon } from '@lucide/vue'
import { computed, ref, useId, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, ConflictError, ProviderError, UnauthorizedError, type ProjectLanguage, type ScanAiSummaryState } from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

/**
 * The scan's AI summary in the interface language, for managers. Shown only when the summary task has a model or a
 * summary is stored. The API checks every number in the model's answer against the scan's results before storing it.
 */
const props = defineProps<{ scanId: string }>()
const emit = defineEmits<{ languages: [ProjectLanguage[]] }>()

const { t, d, locale } = useLocaleFormats()
const id = useId()

const state = ref<ScanAiSummaryState | null>(null)
const loadFailed = ref(false)
const writing = ref(false)
const error = ref('')
const announcement = ref('')

const visible = computed(() => state.value !== null && (state.value.enabled || state.value.summary !== null))
const canWrite = computed(() => state.value?.enabled === true && hasRole('member'))

const headingKeys = ['important', 'groups', 'fixes', 'changes'] as const

/** The summary's lines: the section headings the model was asked for become headings, the rest paragraphs. */
const blocks = computed(() => {
  const text = state.value?.summary?.text ?? ''
  const headings = new Map(headingKeys.map((key) => [t(`aiSummary.headings.${key}`).toLocaleLowerCase(), t(`aiSummary.headings.${key}`)]))
  return text
    .split('\n')
    .map((line) => line.trim())
    .filter((line) => line.length > 0)
    .map((line) => {
      const bare = line.replace(/^[#*\s]+|[*\s]+$/g, '').replace(/:$/, '').trim()
      const heading = headings.get(bare.toLocaleLowerCase())
      return heading ? { heading: true, text: heading } : { heading: false, text: line }
    })
})

async function load() {
  try {
    state.value = await api.getScanSummary(props.scanId, locale.value)
    loadFailed.value = false
    emit('languages', state.value.languages)
  } catch (failure) {
    state.value = null
    if (!(failure instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }
}

watch([() => props.scanId, locale], () => {
  error.value = ''
  void load()
}, { immediate: true })

async function write() {
  writing.value = true
  error.value = ''
  announcement.value = t('aiSummary.creating')
  try {
    const summary = await api.createScanSummary(props.scanId, locale.value)
    if (state.value) {
      state.value = {
        ...state.value,
        summary,
        languages: [...new Set([...state.value.languages, summary.language])].sort(),
      }
      emit('languages', state.value.languages)
    }
    announcement.value = t('aiSummary.done')
  } catch (failure) {
    if (failure instanceof ProviderError) {
      error.value = t(failure.code === 'unverified' ? 'aiSummary.unverified' : 'aiSummary.failed')
    } else if (failure instanceof ConflictError) {
      error.value = t(failure.problem.code === 'scanNotFinished' ? 'aiSummary.scanNotFinished' : 'aiSummary.notConfigured')
    } else {
      error.value = commonErrorMessage(failure, t, 'aiSummary.failed')
    }
    // The alert below announces the error itself.
    announcement.value = ''
  } finally {
    writing.value = false
  }
}
</script>

<template>
  <section
    v-if="visible && state"
    :aria-labelledby="`${id}-heading`"
    class="grid gap-3 rounded-xl border p-4"
    data-testid="ai-summary"
  >
    <div class="flex flex-wrap items-center gap-x-3 gap-y-1">
      <h2 :id="`${id}-heading`" class="text-lg font-semibold">{{ t('aiSummary.heading') }}</h2>
      <Badge variant="outline" data-testid="ai-summary-badge">
        <SparklesIcon aria-hidden="true" />
        {{ t('aiSummary.badge') }}
      </Badge>
    </div>
    <p class="max-w-3xl text-sm">{{ t('aiSummary.intro') }}</p>

    <template v-if="state.summary">
      <div class="grid max-w-3xl gap-2" data-testid="ai-summary-text">
        <template v-for="(block, index) in blocks" :key="index">
          <h3 v-if="block.heading" class="mt-2 font-semibold">{{ block.text }}</h3>
          <p v-else>{{ block.text }}</p>
        </template>
      </div>
      <p class="text-muted-foreground max-w-3xl text-sm" data-testid="ai-summary-note">
        {{ t('aiSummary.note', { model: state.summary.model, date: d(new Date(state.summary.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }) }}
      </p>
    </template>
    <p v-else class="text-muted-foreground text-sm">{{ t('aiSummary.empty') }}</p>

    <p v-if="canWrite">
      <Button type="button" variant="outline" :disabled="writing" data-testid="ai-summary-create" @click="write">
        <SparklesIcon aria-hidden="true" />
        {{ writing ? t('aiSummary.creating') : state.summary ? t('aiSummary.again') : t('aiSummary.create') }}
      </Button>
    </p>

    <Alert v-if="error" variant="destructive" data-testid="ai-summary-error">
      <AlertDescription>{{ error }}</AlertDescription>
    </Alert>
    <p class="sr-only" role="status">{{ announcement }}</p>
  </section>
  <p v-else-if="loadFailed" class="text-destructive text-sm">{{ t('aiSummary.loadFailed') }}</p>
</template>
