<script setup lang="ts">
import { ArrowLeftIcon, CopyIcon, DownloadIcon, SparklesIcon } from '@lucide/vue'
import { computed, reactive, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { RouterLink, useRoute } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  ApiError,
  ConflictError,
  type AltTextImage,
  type AltTextList,
  type AltTextReview,
  type AltTextSuggestion,
} from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { refreshAiStatus } from '@/composables/useAiStatus'
import { usePolling } from '@/composables/usePolling'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

const { t, n, locale } = useLocaleFormats()
const route = useRoute()

const scanId = computed(() => String(route.params.id))

useDocumentTitle(() => t('altText.title'))

const data = ref<AltTextList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const filter = ref<'all' | 'none' | 'draft' | 'approved' | 'rejected' | 'failed'>('all')
const status = ref('')

/** The alternative as the person is editing it, per suggestion. */
const drafts = reactive<Record<string, string>>({})
const busy = reactive<Record<string, boolean>>({})
const imageFailed = reactive<Record<string, boolean>>({})

const canAct = computed(() => hasRole('member'))
const images = computed(() => data.value?.images ?? [])
const working = computed(() => images.value.filter((i) => isWorking(i.suggestion)).length)
const withoutSuggestion = computed(() => images.value.filter((i) => !i.suggestion))

const shown = computed(() =>
  images.value.filter((image) => {
    const s = image.suggestion
    switch (filter.value) {
      case 'none':
        return !s
      case 'draft':
        return s?.status === 'ready' && s.review === 'draft'
      case 'approved':
        return s?.status === 'ready' && s.review === 'approved'
      case 'rejected':
        return s?.status === 'ready' && s.review === 'rejected'
      case 'failed':
        return s?.status === 'failed'
      default:
        return true
    }
  }),
)

const approvedCount = computed(() => images.value.filter((i) => i.suggestion?.review === 'approved').length)

function isWorking(suggestion: AltTextSuggestion | null): boolean {
  return suggestion?.status === 'queued' || suggestion?.status === 'suggesting'
}

function key(image: AltTextImage): string {
  return `${image.pageId}:${image.selector}`
}

function imageName(image: AltTextImage): string {
  const file = image.source && !image.source.startsWith('data:') ? image.source.split(/[?#]/)[0]!.split('/').pop() : ''
  return file ? decodeURIComponent(file) : image.selector
}

function languageName(code: string): string {
  try {
    return new Intl.DisplayNames([locale.value], { type: 'language' }).of(code) ?? code
  } catch {
    return code
  }
}

let loadRequest = 0
let lastWorking = 0

async function load(): Promise<void> {
  const current = ++loadRequest
  try {
    const loaded = await api.getAltText(scanId.value)
    if (current !== loadRequest) return
    data.value = loaded
    error.value = null
    for (const image of loaded.images) {
      const s = image.suggestion
      if (s && s.status === 'ready' && drafts[s.id] === undefined) {
        drafts[s.id] = s.approvedAlt ?? s.suggestedAlt ?? ''
      }
    }
    const now = loaded.images.filter((i) => isWorking(i.suggestion)).length
    if (now > 0) {
      status.value = t('altText.working', now)
    } else if (lastWorking > 0) {
      status.value = t('altText.done')
    }
    lastWorking = now
  } catch (caught) {
    if (current === loadRequest) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

const { refreshNow } = usePolling(async () => {
  await load()
  return working.value > 0 ? 3000 : 60000
})

watch(scanId, () => {
  data.value = null
  void refreshNow()
})

// Asking for suggestions: a dialog shows where the images go, how many requests it makes and, for a site behind a
// sign-in, asks for the separate confirmation before anything is sent.
const askOpen = ref(false)
const asking = ref<AltTextImage[]>([])
const askAll = ref(false)
const confirmSignedIn = ref(false)
const askError = ref('')
const sending = ref(false)

const estimate = computed(() => asking.value.length * (data.value?.estimatedInputTokensPerImage ?? 0))

function ask(targets: AltTextImage[], all = false) {
  asking.value = targets
  askAll.value = all
  confirmSignedIn.value = false
  askError.value = ''
  askOpen.value = true
}

async function send() {
  if (data.value?.signInRequired && !confirmSignedIn.value) {
    askError.value = t('altText.ask.confirmRequired')
    return
  }

  sending.value = true
  askError.value = ''
  try {
    const result = await api.requestAltText(scanId.value, {
      ...(askAll.value
        ? { all: true }
        : { items: asking.value.map((image) => ({ pageId: image.pageId, selector: image.selector })) }),
      lang: locale.value,
      confirmSignedIn: confirmSignedIn.value,
    })
    askOpen.value = false
    status.value = t('altText.queued', result.queued)
    lastWorking = result.queued
    await refreshNow()
  } catch (failure) {
    if (failure instanceof ConflictError && failure.code === 'notConfigured') {
      await refreshAiStatus()
      askError.value = t('altText.ask.notConfigured')
    } else if (failure instanceof ConflictError && failure.code === 'signInConfirmationRequired') {
      askError.value = t('altText.ask.confirmRequired')
    } else {
      askError.value = commonErrorMessage(failure, t, 'altText.ask.failed')
    }
  } finally {
    sending.value = false
  }
}

async function review(suggestion: AltTextSuggestion, decision: AltTextReview) {
  busy[suggestion.id] = true
  try {
    const updated = await api.reviewAltText(
      suggestion.id,
      decision,
      decision === 'approved' ? (drafts[suggestion.id] ?? suggestion.suggestedAlt ?? '') : undefined,
    )
    const image = images.value.find((i) => i.suggestion?.id === suggestion.id)
    if (image) image.suggestion = updated
    if (decision === 'approved') drafts[suggestion.id] = updated.approvedAlt ?? ''
    status.value = t(`altText.reviewed.${decision}`)
  } catch (failure) {
    toast.error(commonErrorMessage(failure, t, 'altText.review.failed'))
  } finally {
    busy[suggestion.id] = false
  }
}

async function copy(text: string) {
  try {
    await navigator.clipboard.writeText(text)
    toast.success(t('altText.copied'))
  } catch {
    toast.error(t('altText.copyFailed'))
  }
}

function errorText(code: string | null): string {
  const known = ['notFound', 'hidden', 'tooSmall', 'pageFailed', 'signInFailed', 'notConfigured', 'requestFailed', 'unreadable']
  return t(`altText.errors.${code && known.includes(code) ? code : 'other'}`)
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'scan', params: { id: scanId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('altText.back') }}
    </RouterLink>

    <PageHeading>{{ t('altText.title') }}</PageHeading>

    <p class="text-muted-foreground max-w-3xl">{{ t('altText.intro') }}</p>

    <div role="status" class="sr-only" data-testid="alt-status">{{ status }}</div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('altText.notFound') : t('altText.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!data && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="data">
      <Alert v-if="!data.enabled">
        <AlertDescription>{{ t('altText.disabled') }}</AlertDescription>
      </Alert>

      <template v-else>
        <Alert>
          <AlertTitle>{{ t('altText.draftTitle') }}</AlertTitle>
          <AlertDescription>
            {{ t('altText.privacy', { provider: data.provider, model: data.model }) }}
          </AlertDescription>
        </Alert>
        <Alert v-if="data.signInRequired" data-testid="alt-sign-in">
          <AlertTitle>{{ t('altText.signInTitle') }}</AlertTitle>
          <AlertDescription>{{ t('altText.signIn') }}</AlertDescription>
        </Alert>

        <div class="flex flex-wrap items-end gap-3">
          <Button
            v-if="canAct && withoutSuggestion.length > 0"
            type="button"
            class="h-auto min-h-9 max-w-full py-1.5 text-left whitespace-normal"
            data-testid="alt-suggest-all"
            @click="ask(withoutSuggestion, true)"
          >
            <SparklesIcon aria-hidden="true" />
            {{ t('altText.suggestAll', withoutSuggestion.length) }}
          </Button>
          <Button v-if="approvedCount > 0" as-child variant="outline" class="h-auto min-h-9 max-w-full py-1.5 text-left whitespace-normal">
            <a :href="api.altTextExportUrl(scanId, locale)" data-testid="alt-export" download>
              <DownloadIcon aria-hidden="true" />
              {{ t('altText.export', approvedCount) }}
            </a>
          </Button>
          <div class="grid gap-1">
            <label for="alt-filter" class="text-sm font-medium">{{ t('altText.filter.label') }}</label>
            <select
              id="alt-filter"
              v-model="filter"
              class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
            >
              <option v-for="value in ['all', 'none', 'draft', 'approved', 'rejected', 'failed']" :key="value" :value="value">
                {{ t(`altText.filter.${value}`) }}
              </option>
            </select>
          </div>
        </div>
      </template>

      <p v-if="images.length === 0" data-testid="alt-empty">{{ t('altText.empty') }}</p>
      <p v-else class="text-sm">{{ t('altText.count', { shown: shown.length, total: images.length }) }}</p>

      <ul class="grid gap-4" data-testid="alt-list">
        <li v-for="(image, index) in shown" :key="key(image)" class="bg-card grid gap-3 rounded-lg border p-4" data-testid="alt-item">
          <h2 class="text-base font-semibold wrap-anywhere">
            {{ t('altText.item.heading', { number: index + 1, name: imageName(image) }) }}
          </h2>
          <dl class="grid gap-x-6 gap-y-1 text-sm sm:grid-cols-[max-content_1fr]">
            <dt class="text-muted-foreground">{{ t('altText.item.page') }}</dt>
            <dd class="break-all">{{ image.pageUrl }}</dd>
            <dt class="text-muted-foreground">{{ t('altText.item.selector') }}</dt>
            <dd><code class="break-all">{{ image.selector }}</code></dd>
            <dt class="text-muted-foreground">{{ t('altText.item.current') }}</dt>
            <dd class="wrap-anywhere">{{ image.currentAlt === null ? t('altText.item.none') : image.currentAlt === '' ? t('altText.item.empty') : image.currentAlt }}</dd>
            <dt class="text-muted-foreground">{{ t('altText.item.reason') }}</dt>
            <dd>{{ t(`altText.reason.${image.reason}`) }}</dd>
            <template v-if="image.inLink">
              <dt class="text-muted-foreground">{{ t('altText.item.inLink') }}</dt>
              <dd class="wrap-anywhere">{{ image.linkText || t('altText.item.noLinkText') }}</dd>
            </template>
          </dl>

          <template v-if="!image.suggestion">
            <div v-if="data.enabled && canAct">
              <Button type="button" variant="outline" :data-testid="`alt-suggest-${index}`" @click="ask([image])">
                <SparklesIcon aria-hidden="true" />
                {{ t('altText.item.suggest') }}<span class="sr-only">: {{ imageName(image) }}</span>
              </Button>
            </div>
          </template>

          <p v-else-if="isWorking(image.suggestion)" class="text-muted-foreground text-sm" data-testid="alt-working">
            {{ t(`altText.state.${image.suggestion.status}`) }}
          </p>

          <div v-else-if="image.suggestion.status === 'failed'" class="grid gap-2">
            <p class="text-destructive text-sm" data-testid="alt-failed">{{ errorText(image.suggestion.error) }}</p>
            <div v-if="data.enabled && canAct">
              <Button type="button" variant="outline" @click="ask([image])">
                {{ t('altText.item.retry') }}<span class="sr-only">: {{ imageName(image) }}</span>
              </Button>
            </div>
          </div>

          <section
            v-else
            class="grid gap-3 border-t pt-3"
            :aria-label="t('altText.item.suggestionFor', { name: imageName(image) })"
            data-testid="alt-suggestion"
          >
            <div class="flex flex-wrap items-center gap-2">
              <Badge :variant="image.suggestion.review === 'approved' ? 'default' : image.suggestion.review === 'rejected' ? 'destructive' : 'secondary'">
                {{ t(`altText.review.${image.suggestion.review}`) }}
              </Badge>
              <Badge v-if="image.suggestion.role" variant="outline">{{ t(`altText.role.${image.suggestion.role}`) }}</Badge>
              <span class="text-muted-foreground text-sm">
                {{ t('altText.item.language', { language: languageName(image.suggestion.language) }) }}
              </span>
            </div>

            <div class="grid gap-3 sm:grid-cols-[minmax(0,12rem)_1fr]">
              <img
                v-if="image.suggestion.hasImage && !imageFailed[image.suggestion.id]"
                :src="api.altTextImageUrl(image.suggestion.id)"
                :alt="t('altText.item.imageAlt', { name: imageName(image) })"
                class="max-h-48 w-auto max-w-full border object-contain"
                @error="imageFailed[image.suggestion.id] = true"
              />
              <div class="grid content-start gap-3">
                <p v-if="image.suggestion.role === 'decorative'" class="text-sm">{{ t('altText.item.decorative') }}</p>
                <FormField
                  v-if="image.suggestion.review !== 'rejected'"
                  v-slot="field"
                  :label="t('altText.item.alt')"
                  :hint="t('altText.item.altHint')"
                >
                  <Textarea
                    v-bind="field"
                    v-model="drafts[image.suggestion.id]"
                    :lang="image.suggestion.language"
                    :readonly="!canAct || image.suggestion.review === 'approved'"
                    :data-testid="`alt-input-${index}`"
                    maxlength="1000"
                    rows="2"
                    class="min-h-16 font-sans"
                  />
                </FormField>
                <p v-else class="text-sm wrap-anywhere">
                  <span class="text-muted-foreground">{{ t('altText.item.suggested') }}</span>
                  <span :lang="image.suggestion.language">{{ image.suggestion.suggestedAlt || t('altText.item.empty') }}</span>
                </p>
                <div v-if="image.suggestion.longDescription" class="grid gap-1 text-sm">
                  <p class="font-medium">{{ t('altText.item.longDescription') }}</p>
                  <p class="wrap-anywhere" :lang="image.suggestion.language">{{ image.suggestion.longDescription }}</p>
                </div>
                <p v-if="image.suggestion.note" class="text-muted-foreground text-sm wrap-anywhere">
                  {{ t('altText.item.note', { note: image.suggestion.note }) }}
                </p>
                <p class="text-muted-foreground text-xs">{{ t('altText.item.writtenBy', { model: image.suggestion.model ?? '–' }) }}</p>
              </div>
            </div>

            <div v-if="canAct" class="flex flex-wrap gap-2">
              <template v-if="image.suggestion.review === 'draft'">
                <Button
                  type="button"
                  :disabled="busy[image.suggestion.id]"
                  :data-testid="`alt-approve-${index}`"
                  @click="review(image.suggestion, 'approved')"
                >
                  {{ t('altText.item.approve') }}<span class="sr-only">: {{ imageName(image) }}</span>
                </Button>
                <Button
                  type="button"
                  variant="outline"
                  :disabled="busy[image.suggestion.id]"
                  :data-testid="`alt-reject-${index}`"
                  @click="review(image.suggestion, 'rejected')"
                >
                  {{ t('altText.item.reject') }}<span class="sr-only">: {{ imageName(image) }}</span>
                </Button>
              </template>
              <Button
                v-else
                type="button"
                variant="outline"
                :disabled="busy[image.suggestion.id]"
                :data-testid="`alt-undo-${index}`"
                @click="review(image.suggestion, 'draft')"
              >
                {{ t('altText.item.undo') }}<span class="sr-only">: {{ imageName(image) }}</span>
              </Button>
              <Button
                v-if="image.suggestion.review === 'approved'"
                type="button"
                variant="outline"
                :data-testid="`alt-copy-${index}`"
                @click="copy(image.suggestion.approvedAlt ?? '')"
              >
                <CopyIcon aria-hidden="true" />
                {{ t('altText.item.copy') }}<span class="sr-only">: {{ imageName(image) }}</span>
              </Button>
              <Button v-if="data.enabled" type="button" variant="ghost" @click="ask([image])">
                {{ t('altText.item.again') }}<span class="sr-only">: {{ imageName(image) }}</span>
              </Button>
            </div>
          </section>
        </li>
      </ul>
    </template>

    <Dialog v-model:open="askOpen">
      <DialogContent class="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{{ t('altText.ask.title', asking.length) }}</DialogTitle>
          <DialogDescription>
            {{ t('altText.ask.body', { provider: data?.provider, model: data?.model }) }}
          </DialogDescription>
        </DialogHeader>
        <dl class="grid gap-x-6 gap-y-1 text-sm sm:grid-cols-[max-content_1fr]" data-testid="alt-estimate">
          <dt class="text-muted-foreground">{{ t('altText.ask.requests') }}</dt>
          <dd>{{ n(asking.length) }}</dd>
          <dt class="text-muted-foreground">{{ t('altText.ask.tokens') }}</dt>
          <dd>{{ t('altText.ask.tokensValue', { tokens: n(estimate) }) }}</dd>
        </dl>
        <p class="text-muted-foreground text-sm">{{ t('altText.ask.costHint') }}</p>
        <div v-if="data?.signInRequired" class="flex items-start gap-2">
          <input
            id="alt-confirm-sign-in"
            v-model="confirmSignedIn"
            type="checkbox"
            class="accent-primary mt-0.5 size-4"
            data-testid="alt-confirm-sign-in"
          />
          <label for="alt-confirm-sign-in" class="text-sm">{{ t('altText.ask.confirmSignIn', { provider: data?.provider }) }}</label>
        </div>
        <Alert v-if="askError" variant="destructive" role="alert" data-testid="alt-ask-error">
          <AlertDescription>{{ askError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="askOpen = false">{{ t('common.cancel') }}</Button>
          <Button type="button" :disabled="sending" data-testid="alt-ask-confirm" @click="send">
            {{ sending ? t('altText.ask.sending') : t('altText.ask.confirm') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </div>
</template>
