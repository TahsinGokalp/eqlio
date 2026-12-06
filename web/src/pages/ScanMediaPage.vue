<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { RouterLink, useRoute } from 'vue-router'
import { api, ApiError, mediaKinds, type MediaFinding, type MediaKind, type ScanMedia, type ScanMediaList } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { useDocumentTitle } from '@/lib/documentTitle'

const { t, n } = useLocaleFormats()
const route = useRoute()

const scanId = computed(() => String(route.params.id))

useDocumentTitle(() => t('media.title'))

const data = ref<ScanMediaList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const kind = ref<MediaKind | ''>('')

const total = computed(() => (data.value ? mediaKinds.reduce((sum, key) => sum + (data.value?.counts[key] ?? 0), 0) : 0))

let loadRequest = 0

async function load(): Promise<void> {
  const current = ++loadRequest
  try {
    const loaded = await api.getScanMedia(scanId.value, kind.value || undefined)
    if (current !== loadRequest) return
    data.value = loaded
    error.value = null
  } catch (caught) {
    if (current === loadRequest) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

watch([scanId, kind], () => void load(), { immediate: true })

function title(media: ScanMedia): string {
  if (media.name) return media.name
  if (media.source && !media.source.startsWith('data:')) {
    try {
      const url = new URL(media.source)
      const name = url.pathname.split('/').filter(Boolean).pop()
      if (name) return decodeURIComponent(name)
      return url.host
    } catch {
      // Not an address; named by its kind below.
    }
  }
  return t('media.untitled', { kind: t(`media.kind.${media.kind}`) })
}

function provider(media: ScanMedia): string {
  if (!media.provider || media.provider === 'other') return t('media.providerOther')
  const names: Record<string, string> = {
    youtube: 'YouTube',
    vimeo: 'Vimeo',
    dailymotion: 'Dailymotion',
    wistia: 'Wistia',
    brightcove: 'Brightcove',
    jwplayer: 'JW Player',
    kaltura: 'Kaltura',
    twitch: 'Twitch',
    tiktok: 'TikTok',
    loom: 'Loom',
    ted: 'TED',
    soundcloud: 'SoundCloud',
    spotify: 'Spotify',
    mixcloud: 'Mixcloud',
    podbean: 'Podbean',
  }
  return names[media.provider] ?? media.provider
}

function playback(media: ScanMedia): string {
  if (!media.autoplay) return t('media.noAutoplay')
  const parts = [t('media.autoplay')]
  if (media.muted) parts.push(t('media.muted'))
  if (media.loop) parts.push(t('media.loops'))
  return parts.join(', ')
}

function controls(media: ScanMedia): string {
  if (media.controls) return t('media.browserControls')
  return media.pauseNearby ? t('media.buttonNearby') : t('media.noControls')
}

function findingText(finding: MediaFinding): string {
  if (finding.code === 'captions' || finding.code === 'audioControl') {
    return t(`media.finding.${finding.code}.${finding.failure ? 'failure' : 'review'}`)
  }
  return t(`media.finding.${finding.code}`)
}

function verdictVariant(media: ScanMedia): 'destructive' | 'secondary' | 'outline' {
  return media.verdict === 'failure' ? 'destructive' : media.verdict === 'review' ? 'secondary' : 'outline'
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'scan', params: { id: scanId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('media.back') }}
    </RouterLink>

    <PageHeading>{{ t('media.title') }}</PageHeading>

    <p class="text-muted-foreground max-w-3xl">{{ t('media.intro') }}</p>

    <Alert data-testid="media-notice">
      <AlertTitle>{{ t('media.noticeTitle') }}</AlertTitle>
      <AlertDescription>{{ t('media.notice') }}</AlertDescription>
    </Alert>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('media.notFound') : t('media.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!data && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="data">
      <div v-if="total > 0" class="grid w-fit gap-1">
        <label for="media-kind" class="text-sm font-medium">{{ t('media.filter') }}</label>
        <select
          id="media-kind"
          v-model="kind"
          class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
          data-testid="media-kind"
        >
          <option value="">{{ t('media.allKinds', { count: n(total) }) }}</option>
          <option v-for="key in mediaKinds" :key="key" :value="key">
            {{ t('media.kindCount', { kind: t(`media.kind.${key}`), count: n(data.counts[key]) }) }}
          </option>
        </select>
      </div>

      <p v-if="total === 0" data-testid="media-empty">{{ t('media.empty') }}</p>
      <p v-else class="text-sm" role="status" data-testid="media-count">
        {{ t('media.count', { shown: n(data.media.length), total: n(total), failures: n(data.failures) }) }}
      </p>
      <p v-if="data.truncated" class="text-sm" data-testid="media-truncated">{{ t('media.truncated') }}</p>

      <ul class="grid gap-4" data-testid="media-list">
        <li
          v-for="(media, index) in data.media"
          :key="`${media.kind}-${media.source}-${index}`"
          class="bg-card grid gap-3 rounded-lg border p-4"
          data-testid="media-item"
        >
          <div class="flex flex-wrap items-center gap-2">
            <h2 class="min-w-0 text-base font-semibold wrap-anywhere">{{ title(media) }}</h2>
            <Badge variant="outline">{{ t(`media.kind.${media.kind}`) }}</Badge>
            <Badge :variant="verdictVariant(media)" data-testid="media-verdict">{{ t(`media.verdict.${media.verdict}`) }}</Badge>
          </div>

          <dl class="grid gap-x-6 gap-y-1 text-sm sm:grid-cols-[max-content_1fr]">
            <dt class="text-muted-foreground">{{ t('media.source') }}</dt>
            <dd class="min-w-0">
              <a
                v-if="media.source && /^https?:/.test(media.source)"
                :href="media.source"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 items-center gap-1 break-all underline underline-offset-4"
              >
                {{ media.source }}
                <span class="sr-only">{{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
              </a>
              <span v-else class="break-all">{{ media.source || t('media.noSource') }}</span>
            </dd>
            <template v-if="media.kind === 'embed'">
              <dt class="text-muted-foreground">{{ t('media.provider') }}</dt>
              <dd data-testid="media-provider">{{ provider(media) }}</dd>
            </template>
            <template v-else>
              <dt class="text-muted-foreground">{{ t('media.captionsTrack') }}</dt>
              <dd data-testid="media-captions">{{ media.captions ? t('media.yes') : t('media.no') }}</dd>
              <template v-if="media.kind === 'video'">
                <dt class="text-muted-foreground">{{ t('media.descriptionsTrack') }}</dt>
                <dd>{{ media.descriptions ? t('media.yes') : t('media.no') }}</dd>
              </template>
              <dt class="text-muted-foreground">{{ t('media.controls') }}</dt>
              <dd>{{ controls(media) }}</dd>
              <template v-if="media.duration !== null">
                <dt class="text-muted-foreground">{{ t('media.length') }}</dt>
                <dd>{{ t('media.seconds', { count: n(Math.round(media.duration)) }) }}</dd>
              </template>
            </template>
            <dt class="text-muted-foreground">{{ t('media.playback') }}</dt>
            <dd>{{ playback(media) }}<template v-if="media.hidden">. {{ t('media.hidden') }}</template></dd>
            <dt class="text-muted-foreground">{{ t('media.transcript') }}</dt>
            <dd class="wrap-anywhere" data-testid="media-transcript">
              {{ media.transcript ? t('media.transcriptMaybe', { text: media.transcript }) : t('media.transcriptNone') }}
            </dd>
          </dl>
          <p v-if="media.transcript" class="text-muted-foreground text-xs">{{ t('media.transcriptHint') }}</p>

          <section
            v-if="media.findings.length > 0"
            class="grid gap-2 border-t pt-3"
            :aria-label="t('media.findingsLabel', { name: title(media) })"
          >
            <ul class="grid gap-2 text-sm">
              <li v-for="finding in media.findings" :key="finding.code" class="grid gap-0.5" data-testid="media-finding">
                <span class="font-medium" :class="finding.failure ? 'text-destructive' : ''">
                  {{
                    t('media.findingHeading', {
                      verdict: finding.failure ? t('media.verdict.failure') : t('media.verdict.review'),
                      criteria: finding.criteria.map((number) => t('media.criterion', { number })).join(', '),
                    })
                  }}
                </span>
                <span class="wrap-anywhere">{{ findingText(finding) }}</span>
              </li>
            </ul>
          </section>

          <section class="grid gap-2 border-t pt-3" :aria-label="t('media.pagesLabel', { name: title(media) })">
            <h3 class="text-sm font-medium">{{ t('media.pages', media.pages.length) }}</h3>
            <ul class="grid gap-1 text-sm">
              <li v-for="page in media.pages" :key="`${page.pageId}-${page.selector}`" class="break-all" data-testid="media-page">
                {{ page.pageTitle ? `${page.pageTitle} – ${page.pageUrl}` : page.pageUrl }}
              </li>
            </ul>
          </section>
        </li>
      </ul>
    </template>
  </div>
</template>
