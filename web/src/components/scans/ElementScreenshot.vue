<script setup lang="ts">
// The framed screenshot of a finding's element. For findings of the layout checks it shows the element before the
// page was changed and after (narrowed, zoomed or re-spaced), side by side when there is room.
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, type ScreenshotSkip } from '@/api'

const props = defineProps<{
  scanId: string
  ruleId: string
  /** The rule's name, for the text alternative. */
  rule: string
  element: {
    id: number
    selector: string | null
    hasScreenshot: boolean
    hasBeforeScreenshot?: boolean
    screenshotSkip: ScreenshotSkip | null
  }
}>()

const { t, te } = useI18n()

const alt = computed(() =>
  props.element.selector
    ? t('results.screenshot.alt', { selector: props.element.selector, rule: props.rule })
    : t('results.screenshot.altNoSelector', { rule: props.rule }),
)

const beforeAlt = computed(() =>
  props.element.selector
    ? t('results.screenshot.beforeAlt', { selector: props.element.selector })
    : t('results.screenshot.beforeAltNoSelector'),
)

const afterCaption = computed(() =>
  te(`results.screenshot.after.${props.ruleId}`)
    ? t(`results.screenshot.after.${props.ruleId}`)
    : t('results.screenshot.afterOther'),
)

const imageClass = 'h-auto max-w-full rounded-md border'
</script>

<template>
  <div
    v-if="element.hasScreenshot && element.hasBeforeScreenshot"
    class="flex flex-wrap items-start gap-3"
    data-testid="element-screenshots"
  >
    <figure class="grid max-w-full gap-1">
      <figcaption class="text-muted-foreground text-xs font-medium">{{ t('results.screenshot.before') }}</figcaption>
      <img
        :src="api.issueBeforeScreenshotUrl(scanId, element.id)"
        :alt="beforeAlt"
        loading="lazy"
        decoding="async"
        :class="imageClass"
        data-testid="element-screenshot-before"
      />
    </figure>
    <figure class="grid max-w-full gap-1">
      <figcaption class="text-muted-foreground text-xs font-medium">{{ afterCaption }}</figcaption>
      <img
        :src="api.issueScreenshotUrl(scanId, element.id)"
        :alt="alt"
        loading="lazy"
        decoding="async"
        :class="imageClass"
        data-testid="element-screenshot"
      />
    </figure>
  </div>
  <img
    v-else-if="element.hasScreenshot"
    :src="api.issueScreenshotUrl(scanId, element.id)"
    :alt="alt"
    loading="lazy"
    decoding="async"
    :class="[imageClass, 'justify-self-start']"
    data-testid="element-screenshot"
  />
  <p v-else-if="element.screenshotSkip" class="text-muted-foreground text-xs" data-testid="screenshot-skip">
    {{ t(`results.screenshot.skip.${element.screenshotSkip}`) }}
  </p>
</template>
