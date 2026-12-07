<script setup lang="ts">
import { ArrowLeftIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { RouterLink, useRoute } from 'vue-router'
import { api, ApiError, type KeyboardStop, type ScanPageKeyboard } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { useDocumentTitle } from '@/lib/documentTitle'

const { t, n } = useLocaleFormats()
const route = useRoute()

const scanId = computed(() => String(route.params.id))
const pageId = computed(() => Number(route.params.pageId))

const data = ref<ScanPageKeyboard | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const imageFailed = ref(false)

const pageName = computed(() => data.value?.title || data.value?.url || '')
useDocumentTitle(() => (data.value ? t('keyboard.titleOf', { page: pageName.value }) : t('keyboard.title')))

const walk = computed(() => data.value?.walk ?? null)
const trapStops = computed(() => new Set(walk.value?.trap ?? []))

/** Stops placed on the screenshot: those inside its area. */
const placed = computed(() => {
  const current = walk.value
  if (!current || !data.value?.hasScreenshot || current.pageWidth <= 0 || current.pageHeight <= 0) {
    return []
  }
  return current.stops
    .filter((stop) => !stop.inFrame && stop.width * stop.height > 0 && stop.y < current.pageHeight && stop.x < current.pageWidth)
    .map((stop) => ({
      stop,
      left: `${(Math.max(0, stop.x) / current.pageWidth) * 100}%`,
      top: `${(Math.max(0, stop.y) / current.pageHeight) * 100}%`,
      width: `${(Math.min(stop.width, current.pageWidth - Math.max(0, stop.x)) / current.pageWidth) * 100}%`,
      height: `${(Math.min(stop.height, current.pageHeight - Math.max(0, stop.y)) / current.pageHeight) * 100}%`,
      problem: hasProblem(stop),
    }))
})

/** What the walk saw at a stop that needs attention, as messages; empty when nothing did. */
function notes(stop: KeyboardStop): string[] {
  const found: string[] = []
  if (stop.focusVisible === 'none') found.push(t('keyboard.stop.focusNone'))
  if (stop.focusVisible === 'faint') found.push(t('keyboard.stop.focusFaint', stop.changedPixels ?? 0))
  if (stop.focusVisible === 'offscreen') found.push(t('keyboard.stop.focusOffscreen'))
  if (stop.obscured === 'entirely') found.push(t('keyboard.stop.obscuredEntirely'))
  if (stop.obscured === 'partly') found.push(t('keyboard.stop.obscuredPartly'))
  if (stop.tabIndex !== null && stop.tabIndex > 0) found.push(t('keyboard.stop.positiveTabIndex', { value: stop.tabIndex }))
  if (trapStops.value.has(stop.number)) found.push(t('keyboard.stop.trap'))
  if (walk.value?.skipLink?.stop === stop.number) {
    const link = walk.value.skipLink
    found.push(
      !link.targetExists
        ? t('keyboard.stop.skipMissing', { target: link.target })
        : link.works
          ? t('keyboard.stop.skipWorks', { target: link.target })
          : t('keyboard.stop.skipBroken', { target: link.target }),
    )
  }
  return found
}

function hasProblem(stop: KeyboardStop): boolean {
  return (
    stop.focusVisible === 'none' ||
    stop.focusVisible === 'faint' ||
    stop.focusVisible === 'offscreen' ||
    stop.obscured === 'entirely' ||
    trapStops.value.has(stop.number) ||
    (walk.value?.skipLink?.stop === stop.number && !(walk.value.skipLink.targetExists && walk.value.skipLink.works))
  )
}

function focusText(stop: KeyboardStop): string {
  return t(`keyboard.focus.${stop.focusVisible}`)
}

const problemCount = computed(() => (walk.value?.stops ?? []).filter(hasProblem).length)

let request = 0

async function load() {
  const current = ++request
  data.value = null
  error.value = null
  imageFailed.value = false
  try {
    const loaded = await api.getPageKeyboard(scanId.value, pageId.value)
    if (current === request) {
      data.value = loaded
    }
  } catch (caught) {
    if (current === request) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

watch([scanId, pageId], () => void load(), { immediate: true })
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'scan', params: { id: scanId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('keyboard.back') }}
    </RouterLink>

    <PageHeading>
      {{ t('keyboard.title') }}<template v-if="data">: <span class="wrap-anywhere">{{ pageName }}</span></template>
    </PageHeading>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('keyboard.notFound') : t('keyboard.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!data && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="data && walk">
      <section aria-labelledby="keyboard-summary" class="grid gap-3">
        <h2 id="keyboard-summary" class="text-lg font-semibold">{{ t('keyboard.summary') }}</h2>
        <p class="text-muted-foreground text-sm break-all">{{ data.finalUrl ?? data.url }}</p>
        <dl class="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]" data-testid="keyboard-summary">
          <dt class="text-muted-foreground">{{ t('keyboard.stops') }}</dt>
          <dd>{{ t('keyboard.stopsValue', { count: walk.stops.length, tabbable: walk.tabbable }) }}</dd>
          <dt class="text-muted-foreground">{{ t('keyboard.end') }}</dt>
          <dd data-testid="keyboard-end">{{ t(`keyboard.ends.${walk.end}`) }}</dd>
          <dt class="text-muted-foreground">{{ t('keyboard.attention') }}</dt>
          <dd>{{ t('keyboard.attentionValue', problemCount) }}</dd>
          <dt class="text-muted-foreground">{{ t('keyboard.skipLink') }}</dt>
          <dd>
            {{
              !walk.skipLink
                ? t('keyboard.skipNone')
                : !walk.skipLink.targetExists
                  ? t('keyboard.stop.skipMissing', { target: walk.skipLink.target })
                  : walk.skipLink.works
                    ? t('keyboard.stop.skipWorks', { target: walk.skipLink.target })
                    : t('keyboard.stop.skipBroken', { target: walk.skipLink.target })
            }}
          </dd>
          <dt class="text-muted-foreground">{{ t('keyboard.screen') }}</dt>
          <dd>
            {{
              t('keyboard.screenValue', {
                viewport: data.viewport ? t(`projects.viewport.${data.viewport}`) : '–',
                width: walk.viewportWidth,
                height: walk.viewportHeight,
              })
            }}
          </dd>
          <dt class="text-muted-foreground">{{ t('keyboard.duration') }}</dt>
          <dd>{{ t('keyboard.durationValue', { seconds: n(walk.durationMs / 1000, { maximumFractionDigits: 1 }) }) }}</dd>
        </dl>
        <p class="text-muted-foreground text-sm">
          {{ t('keyboard.notice') }}
          <RouterLink
            :to="{ name: 'scan', params: { id: scanId }, query: { pageId: String(pageId) } }"
            class="text-primary underline underline-offset-4"
          >{{ t('keyboard.findings') }}</RouterLink>
        </p>
        <ul class="flex flex-wrap gap-x-4 gap-y-1 text-sm">
          <li v-for="rule in ['keyboard-focus-visible', 'keyboard-focus-obscured', 'keyboard-trap', 'keyboard-skip-link', 'keyboard-focus-order', 'keyboard-unreachable']" :key="rule">
            <RouterLink :to="{ name: 'rule-help', params: { ruleId: rule } }" class="text-primary inline-flex min-h-6 items-center underline underline-offset-4">
              {{ t(`keyboard.rules.${rule}`) }}
            </RouterLink>
          </li>
        </ul>
      </section>

      <section v-if="placed.length > 0 && !imageFailed" aria-labelledby="keyboard-picture" class="grid gap-3">
        <h2 id="keyboard-picture" class="text-lg font-semibold">{{ t('keyboard.picture') }}</h2>
        <p class="text-muted-foreground text-sm">{{ t('keyboard.pictureHint') }}</p>
        <figure class="grid gap-2">
          <div class="relative w-full max-w-5xl border" data-testid="keyboard-picture">
            <img
              :src="api.keyboardScreenshotUrl(scanId, pageId)"
              :alt="t('keyboard.pictureAlt', { count: placed.length })"
              class="block h-auto w-full"
              @error="imageFailed = true"
            />
            <div aria-hidden="true">
              <div
                v-for="item in placed"
                :key="item.stop.number"
                class="absolute"
                :class="item.problem ? 'keyboard-box keyboard-box-problem' : 'keyboard-box'"
                :style="{ left: item.left, top: item.top, width: item.width, height: item.height }"
              >
                <span class="keyboard-number" :class="item.problem ? 'keyboard-number-problem' : ''">{{ item.stop.number }}</span>
              </div>
            </div>
          </div>
          <figcaption class="text-muted-foreground text-sm">
            {{ t('keyboard.pictureCaption') }} <a href="#keyboard-list" class="text-primary underline underline-offset-4">{{ t('keyboard.toList') }}</a>
          </figcaption>
        </figure>
      </section>

      <section aria-labelledby="keyboard-list" class="grid gap-3">
        <h2 id="keyboard-list" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('keyboard.list') }}</h2>
        <p v-if="walk.stops.length === 0" class="text-muted-foreground text-sm">{{ t('keyboard.noStops') }}</p>
        <ol v-else class="grid gap-2" data-testid="keyboard-stops">
          <li
            v-for="stop in walk.stops"
            :key="stop.number"
            class="grid gap-1 rounded-md border p-3 text-sm"
            :class="hasProblem(stop) ? 'border-destructive' : ''"
            :data-problem="hasProblem(stop) ? 'true' : undefined"
          >
            <span class="flex flex-wrap items-baseline gap-x-2">
              <span class="font-semibold tabular-nums">{{ t('keyboard.stop.number', { number: stop.number }) }}</span>{{ ' ' }}<span
                class="font-medium wrap-anywhere"
              >{{ stop.name || t('keyboard.stop.noName') }}</span>{{ ' ' }}<span class="text-muted-foreground">({{ stop.role }})</span>
            </span>
            <code class="text-muted-foreground text-xs break-all">{{ stop.selector }}</code>
            <span>{{ t('keyboard.stop.focus') }}: {{ focusText(stop) }}<template v-if="stop.fixed"> · {{ t('keyboard.stop.fixed') }}</template><template v-if="stop.inFrame"> · {{ t('keyboard.stop.frame') }}</template></span>
            <ul v-if="notes(stop).length > 0" class="text-destructive grid gap-0.5 font-medium">
              <li v-for="note in notes(stop)" :key="note">{{ note }}</li>
            </ul>
          </li>
        </ol>
      </section>
    </template>
  </div>
</template>

<style scoped>
.keyboard-box {
  outline: 2px solid #1d4ed8;
  outline-offset: 1px;
}

.keyboard-box-problem {
  outline: 3px dashed #b91c1c;
}

.keyboard-number {
  position: absolute;
  top: -0.75rem;
  left: -0.75rem;
  min-width: 1.5rem;
  height: 1.5rem;
  padding: 0 0.25rem;
  border: 2px solid #ffffff;
  border-radius: 9999px;
  background: #1d4ed8;
  color: #ffffff;
  font-size: 0.75rem;
  font-weight: 600;
  line-height: 1.25rem;
  text-align: center;
}

.keyboard-number-problem {
  border-radius: 0.125rem;
  background: #b91c1c;
}
</style>
