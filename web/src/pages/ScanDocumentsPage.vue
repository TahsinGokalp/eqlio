<script setup lang="ts">
import { ArrowLeftIcon, DownloadIcon, ExternalLinkIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { formatLocale, useLocaleFormats } from '@/lib/localeFormats'
import { RouterLink, useRoute } from 'vue-router'
import { api, ApiError, documentTypes, type DocumentType, type ScanDocument, type ScanDocumentList } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { usePolling } from '@/composables/usePolling'
import { useDocumentTitle } from '@/lib/documentTitle'

const { t, n, locale } = useLocaleFormats()
const route = useRoute()

const scanId = computed(() => String(route.params.id))

useDocumentTitle(() => t('documents.title'))

const data = ref<ScanDocumentList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const type = ref<DocumentType | ''>('')

const total = computed(() => (data.value ? documentTypes.reduce((sum, key) => sum + (data.value?.counts[key] ?? 0), 0) : 0))

let loadRequest = 0

async function load(): Promise<void> {
  const current = ++loadRequest
  try {
    const loaded = await api.getScanDocuments(scanId.value, type.value || undefined)
    if (current !== loadRequest) return
    data.value = loaded
    error.value = null
  } catch (caught) {
    if (current === loadRequest) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

const { refreshNow } = usePolling(async () => {
  await load()
  return data.value?.pending ? 5000 : 60000
})

watch([scanId, type], () => {
  void refreshNow()
})

function fileName(document: ScanDocument): string {
  try {
    const name = new URL(document.url).pathname.split('/').pop()
    return name ? decodeURIComponent(name) : document.url
  } catch {
    return document.url
  }
}

function size(bytes: number | null): string {
  if (bytes === null) return t('documents.unknown')
  const units = [
    ['gigabyte', 1024 ** 3],
    ['megabyte', 1024 ** 2],
    ['kilobyte', 1024],
  ] as const
  for (const [unit, factor] of units) {
    if (bytes >= factor) {
      return new Intl.NumberFormat(formatLocale(locale.value), { style: 'unit', unit, maximumFractionDigits: 1 }).format(bytes / factor)
    }
  }
  return t('documents.bytes', { count: n(bytes) }, bytes)
}

function answer(value: boolean | null): string {
  return value === null ? t('documents.unknown') : value ? t('documents.yes') : t('documents.no')
}

function languageName(code: string): string {
  try {
    return new Intl.DisplayNames([locale.value], { type: 'language' }).of(code) ?? code
  } catch {
    return code
  }
}

function language(document: ScanDocument): string {
  if (document.language) return `${languageName(document.language)} (${document.language})`
  return answer(document.hasLanguage)
}

function statusText(document: ScanDocument): string {
  if (document.status === 'pending' || document.status === 'checked' || !document.problem) {
    return t(`documents.status.${document.status}`)
  }
  return t(`documents.problem.${document.problem}`, { status: document.httpStatus ?? '' })
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'scan', params: { id: scanId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('documents.back') }}
    </RouterLink>

    <PageHeading>{{ t('documents.title') }}</PageHeading>

    <p class="text-muted-foreground max-w-3xl">{{ t('documents.intro') }}</p>

    <Alert data-testid="documents-notice">
      <AlertTitle>{{ t('documents.noticeTitle') }}</AlertTitle>
      <AlertDescription>{{ t('documents.notice') }}</AlertDescription>
    </Alert>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('documents.notFound') : t('documents.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!data && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="data">
      <p v-if="data.pending" role="status" data-testid="documents-pending">{{ t('documents.pending') }}</p>

      <div v-if="total > 0" class="flex flex-wrap items-end gap-3">
        <div class="grid gap-1">
          <label for="documents-type" class="text-sm font-medium">{{ t('documents.filter') }}</label>
          <select
            id="documents-type"
            v-model="type"
            class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
            data-testid="documents-type"
          >
            <option value="">{{ t('documents.allTypes', { count: n(total) }) }}</option>
            <option v-for="key in documentTypes" :key="key" :value="key">
              {{ t('documents.typeCount', { type: t(`documents.type.${key}`), count: n(data.counts[key]) }) }}
            </option>
          </select>
        </div>
        <Button as-child variant="outline" class="h-auto min-h-9 max-w-full py-1.5 text-left whitespace-normal">
          <a :href="api.scanDocumentsExportUrl(scanId, locale, type || undefined)" data-testid="documents-export" download>
            <DownloadIcon aria-hidden="true" />
            {{ t('documents.export') }}
          </a>
        </Button>
      </div>

      <p v-if="total === 0" data-testid="documents-empty">{{ t('documents.empty') }}</p>
      <p v-else class="text-sm" role="status" data-testid="documents-count">
        {{ t('documents.count', { shown: n(data.documents.length), total: n(total) }) }}
      </p>

      <ul class="grid gap-4" data-testid="documents-list">
        <li
          v-for="document in data.documents"
          :key="document.id"
          class="bg-card grid gap-3 rounded-lg border p-4"
          data-testid="document-item"
        >
          <div class="flex flex-wrap items-center gap-2">
            <h2 class="min-w-0 text-base font-semibold wrap-anywhere">{{ fileName(document) }}</h2>
            <Badge variant="outline">{{ t(`documents.type.${document.type}`) }}</Badge>
          </div>
          <dl class="grid gap-x-6 gap-y-1 text-sm sm:grid-cols-[max-content_1fr]">
            <dt class="text-muted-foreground">{{ t('documents.address') }}</dt>
            <dd class="min-w-0">
              <a
                :href="document.url"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 items-center gap-1 break-all underline underline-offset-4"
              >
                {{ document.url }}
                <span class="sr-only">{{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
              </a>
            </dd>
            <dt class="text-muted-foreground">{{ t('documents.size') }}</dt>
            <dd data-testid="document-size">{{ size(document.size) }}</dd>
            <dt class="text-muted-foreground">{{ t('documents.statusLabel') }}</dt>
            <dd :class="document.status === 'failed' ? 'text-destructive' : ''" data-testid="document-status">{{ statusText(document) }}</dd>
            <template v-if="document.type === 'pdf' && document.status === 'checked'">
              <dt class="text-muted-foreground">{{ t('documents.tagged') }}</dt>
              <dd data-testid="document-tagged">{{ answer(document.tagged) }}</dd>
              <dt class="text-muted-foreground">{{ t('documents.hasTitle') }}</dt>
              <dd data-testid="document-title">{{ answer(document.hasTitle) }}</dd>
              <dt class="text-muted-foreground">{{ t('documents.language') }}</dt>
              <dd data-testid="document-language">{{ language(document) }}</dd>
            </template>
          </dl>
          <p v-if="document.type === 'pdf' && document.status === 'checked'" class="text-muted-foreground text-xs">
            {{ t('documents.firstLook') }}
          </p>

          <section class="grid gap-2 border-t pt-3" :aria-label="t('documents.linkedFromLabel', { name: fileName(document) })">
            <h3 class="text-sm font-medium">{{ t('documents.linkedFrom', document.links.length) }}</h3>
            <ul class="grid gap-2 text-sm">
              <li v-for="link in document.links" :key="link.pageId" class="grid gap-0.5" data-testid="document-link">
                <span class="break-all">{{ link.pageTitle ? `${link.pageTitle} – ${link.pageUrl}` : link.pageUrl }}</span>
                <span class="text-muted-foreground wrap-anywhere">
                  {{ link.text ? t('documents.linkText', { text: link.text }) : t('documents.noLinkText') }}
                </span>
                <span v-if="!link.namesType || !link.namesSize" class="wrap-anywhere" data-testid="document-suggestion">
                  {{
                    t(
                      !link.namesType && !link.namesSize
                        ? 'documents.suggestion.both'
                        : !link.namesType
                          ? 'documents.suggestion.type'
                          : 'documents.suggestion.size',
                      { type: t(`documents.type.${document.type}`) },
                    )
                  }}
                </span>
              </li>
            </ul>
          </section>
        </li>
      </ul>
    </template>
  </div>
</template>
