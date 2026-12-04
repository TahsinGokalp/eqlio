<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { InventoryField, InventoryHeading, InventoryImage, InventoryMedia } from '@/api'

/** One item of a scanned page as a guided test lists it: an image, a heading, a form field or a media player. */
const props = defineProps<{
  kind: 'images' | 'headings' | 'fields' | 'media'
  item: InventoryImage | InventoryHeading | InventoryField | InventoryMedia
}>()

const { t } = useI18n()

const image = computed(() => (props.kind === 'images' ? (props.item as InventoryImage) : null))
const heading = computed(() => (props.kind === 'headings' ? (props.item as InventoryHeading) : null))
const field = computed(() => (props.kind === 'fields' ? (props.item as InventoryField) : null))
const usesAlt = computed(() => image.value !== null && ['img', 'input', 'area'].includes(image.value.kind))
const media = computed(() => (props.kind === 'media' ? (props.item as InventoryMedia) : null))
</script>

<template>
  <dl class="grid gap-x-3 gap-y-1 text-sm sm:grid-cols-[max-content_minmax(0,1fr)]">
    <template v-if="image">
      <dt class="font-medium">{{ t(`guided.image.kind.${image.kind}`) }}</dt>
      <dd class="wrap-anywhere">
        <code>{{ image.selector }}</code>
      </dd>
      <!-- SVG graphics and elements with the role img take no alt attribute; only the name read out counts. -->
      <template v-if="usesAlt">
        <dt class="font-medium">{{ t('guided.image.alt') }}</dt>
        <dd class="wrap-anywhere">
          <template v-if="image.alt === null">{{ t('guided.image.noAlt') }}</template>
          <template v-else-if="image.alt === ''">{{ t('guided.image.emptyAlt') }}</template>
          <template v-else>“{{ image.alt }}”</template>
        </dd>
      </template>
      <template v-if="!usesAlt || image.name !== image.alt">
        <dt class="font-medium">{{ t('guided.image.name') }}</dt>
        <dd class="wrap-anywhere">{{ image.name ? `“${image.name}”` : t('guided.image.noName') }}</dd>
      </template>
      <template v-if="image.source">
        <dt class="font-medium">{{ t('guided.image.source') }}</dt>
        <dd class="wrap-anywhere">{{ image.source }}</dd>
      </template>
      <dd v-if="image.inLink" class="sm:col-span-2">{{ t('guided.image.inLink', { text: image.linkText ?? '' }) }}</dd>
      <dd v-if="image.hidden && image.alt !== ''" class="sm:col-span-2">{{ t('guided.image.hidden') }}</dd>
    </template>

    <template v-else-if="heading">
      <dt class="font-medium">{{ t('guided.heading.level', { level: heading.level }) }}</dt>
      <dd class="wrap-anywhere">{{ heading.text || t('guided.heading.empty') }}</dd>
    </template>

    <template v-else-if="field">
      <dt class="font-medium">{{ field.type }}</dt>
      <dd class="wrap-anywhere">
        <code>{{ field.selector }}</code>
      </dd>
      <dt class="font-medium">{{ t('guided.field.label') }}</dt>
      <dd class="wrap-anywhere">{{ field.label ? `“${field.label}”` : t('guided.field.noLabel') }}</dd>
      <dt class="font-medium">{{ t('guided.field.source') }}</dt>
      <dd>{{ t(`guided.field.labelSource.${field.labelSource}`) }}</dd>
      <dd v-if="field.required" class="sm:col-span-2">{{ t('guided.field.required') }}</dd>
      <dd v-if="field.autocomplete" class="wrap-anywhere sm:col-span-2">{{ t('guided.field.autocomplete', { value: field.autocomplete }) }}</dd>
    </template>

    <template v-else-if="media">
      <dt class="font-medium">{{ t(`guided.media.kind.${media.kind}`) }}</dt>
      <dd class="wrap-anywhere">{{ media.source || media.selector }}</dd>
      <dd class="sm:col-span-2">
        <ul class="flex flex-wrap gap-x-4 gap-y-1">
          <li v-if="media.kind !== 'embed'">{{ media.captions ? t('guided.media.captions') : t('guided.media.noCaptions') }}</li>
          <li v-if="media.autoplay">{{ t('guided.media.autoplay') }}</li>
          <li v-if="media.muted">{{ t('guided.media.muted') }}</li>
          <li v-if="media.kind !== 'embed'">{{ media.controls ? t('guided.media.controls') : t('guided.media.noControls') }}</li>
        </ul>
      </dd>
    </template>
  </dl>
</template>
