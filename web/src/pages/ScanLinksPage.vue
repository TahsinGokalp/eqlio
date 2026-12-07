<script setup lang="ts">
import { ArrowLeftIcon, DownloadIcon, ExternalLinkIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { RouterLink, useRoute } from 'vue-router'
import { api, ApiError, linkStatuses, type LinkScope, type LinkStatus, type ScanLink, type ScanLinkList } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { usePolling } from '@/composables/usePolling'
import { useDocumentTitle } from '@/lib/documentTitle'

const { t, n, locale } = useLocaleFormats()
const route = useRoute()

const scanId = computed(() => String(route.params.id))

useDocumentTitle(() => t('links.title'))

const data = ref<ScanLinkList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
/** Broken links first: that is what the list is for. */
const status = ref<LinkStatus | ''>('broken')
const scope = ref<LinkScope | ''>('')

const all = computed(() => (data.value ? linkStatuses.reduce((sum, key) => sum + (data.value?.counts[key] ?? 0), 0) : 0))

let loadRequest = 0

async function load(): Promise<void> {
  const current = ++loadRequest
  try {
    const loaded = await api.getScanLinks(scanId.value, status.value || undefined, scope.value || undefined)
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

watch([scanId, status, scope], () => {
  void refreshNow()
})

function resultText(link: ScanLink): string {
  if (!link.problem) return t(`links.status.${link.status}`)
  return t(`links.problem.${link.problem}`, { status: link.httpStatus ?? '' })
}

const statusClass: Record<LinkStatus, string> = {
  broken: 'text-destructive',
  unverified: '',
  warning: '',
  ok: '',
  skipped: '',
  pending: '',
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'scan', params: { id: scanId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('links.back') }}
    </RouterLink>

    <PageHeading>{{ t('links.title') }}</PageHeading>

    <p class="text-muted-foreground max-w-3xl">{{ t('links.intro') }}</p>

    <Alert data-testid="links-notice">
      <AlertTitle>{{ t('links.noticeTitle') }}</AlertTitle>
      <AlertDescription>{{ t('links.notice') }}</AlertDescription>
    </Alert>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('links.notFound') : t('links.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!data && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="data">
      <p v-if="data.pending" role="status" data-testid="links-pending">{{ t('links.pending') }}</p>

      <div v-if="all > 0" class="flex flex-wrap items-end gap-3">
        <div class="grid gap-1">
          <label for="links-status" class="text-sm font-medium">{{ t('links.filter') }}</label>
          <select
            id="links-status"
            v-model="status"
            class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
            data-testid="links-status"
          >
            <option v-for="key in linkStatuses" :key="key" :value="key">
              {{ t('links.statusCount', { status: t(`links.statusName.${key}`), count: n(data.counts[key]) }) }}
            </option>
            <option value="">{{ t('links.allStatuses', { count: n(all) }) }}</option>
          </select>
        </div>
        <div class="grid gap-1">
          <label for="links-scope" class="text-sm font-medium">{{ t('links.scopeFilter') }}</label>
          <select
            id="links-scope"
            v-model="scope"
            class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
            data-testid="links-scope"
          >
            <option value="">{{ t('links.scope.all') }}</option>
            <option value="internal">{{ t('links.scope.internal') }}</option>
            <option value="external">{{ t('links.scope.external') }}</option>
          </select>
        </div>
        <Button as-child variant="outline" class="h-auto min-h-9 max-w-full py-1.5 text-left whitespace-normal">
          <a
            :href="api.scanLinksExportUrl(scanId, locale, status || undefined, scope || undefined)"
            data-testid="links-export"
            download
          >
            <DownloadIcon aria-hidden="true" />
            {{ t('links.export') }}
          </a>
        </Button>
      </div>

      <p v-if="all === 0" data-testid="links-empty">{{ t('links.empty') }}</p>
      <template v-else>
        <p class="text-sm" role="status" data-testid="links-count">
          {{
            data.links.length < data.total
              ? t('links.countLimited', { shown: n(data.links.length), total: n(data.total) })
              : t('links.count', { count: n(data.total) }, data.total)
          }}
        </p>
        <p v-if="data.total === 0" data-testid="links-none">{{ t('links.none') }}</p>
      </template>

      <ul class="grid gap-4" data-testid="links-list">
        <li v-for="link in data.links" :key="link.id" class="bg-card grid gap-3 rounded-lg border p-4" data-testid="link-item">
          <div class="flex flex-wrap items-center gap-2">
            <h2 class="min-w-0 text-base font-semibold break-all">{{ link.url }}</h2>
            <Badge variant="outline">{{ link.external ? t('links.scope.externalOne') : t('links.scope.internalOne') }}</Badge>
            <Badge v-if="link.criterion" variant="outline" data-testid="link-criterion">
              {{ t('links.criterion', { criterion: link.criterion }) }}
            </Badge>
          </div>
          <dl class="grid gap-x-6 gap-y-1 text-sm sm:grid-cols-[max-content_1fr]">
            <dt class="text-muted-foreground">{{ t('links.result') }}</dt>
            <dd :class="statusClass[link.status]" data-testid="link-result">
              <span class="font-medium">{{ t(`links.statusName.${link.status}`) }}</span>
              <template v-if="link.problem">: {{ resultText(link) }}</template>
            </dd>
            <template v-if="link.redirects > 0">
              <dt class="text-muted-foreground">{{ t('links.redirectsLabel') }}</dt>
              <dd class="min-w-0 break-all" data-testid="link-redirects">
                {{ t('links.redirects', { count: n(link.redirects), url: link.finalUrl ?? '' }, link.redirects) }}
              </dd>
            </template>
            <dt class="text-muted-foreground">{{ t('links.open') }}</dt>
            <dd class="min-w-0">
              <a
                :href="link.url"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
              >
                {{ t('links.openLink') }}
                <span class="sr-only">{{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
              </a>
            </dd>
          </dl>

          <section class="grid gap-2 border-t pt-3" :aria-label="t('links.foundOnLabel', { url: link.url })">
            <h3 class="text-sm font-medium">{{ t('links.foundOn', { count: n(link.occurrences.length) }, link.occurrences.length) }}</h3>
            <ul class="grid gap-2 text-sm">
              <li v-for="occurrence in link.occurrences" :key="occurrence.pageId" class="grid gap-0.5" data-testid="link-occurrence">
                <span class="break-all">
                  {{ occurrence.pageTitle ? `${occurrence.pageTitle} – ${occurrence.pageUrl}` : occurrence.pageUrl }}
                </span>
                <span class="text-muted-foreground wrap-anywhere">
                  {{ occurrence.text ? t('links.linkText', { text: occurrence.text }) : t('links.noLinkText') }}
                </span>
                <span v-if="occurrence.skipLink" data-testid="link-skip">{{ t('links.skipLink') }}</span>
              </li>
            </ul>
          </section>
        </li>
      </ul>
    </template>
  </div>
</template>
