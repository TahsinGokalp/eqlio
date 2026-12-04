<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { PageInventory } from '@/api'
import InventoryItem from './InventoryItem.vue'

/** What a step of a guided test shows of the scanned page, without judging it item by item. */
const props = defineProps<{
  show: string
  inventory: PageInventory
  headingId: string
}>()

const { t } = useI18n()

type ListKind = 'images' | 'headings' | 'fields' | 'media'

const list = computed(() => {
  switch (props.show) {
    case 'images':
      return { kind: 'images' as ListKind, items: props.inventory.images, truncated: props.inventory.imagesTruncated }
    case 'linkedImages':
      return { kind: 'images' as ListKind, items: props.inventory.images.filter((i) => i.inLink), truncated: props.inventory.imagesTruncated }
    case 'headings':
      return { kind: 'headings' as ListKind, items: props.inventory.headings, truncated: props.inventory.headingsTruncated }
    case 'fields':
      return { kind: 'fields' as ListKind, items: props.inventory.fields, truncated: props.inventory.fieldsTruncated }
    case 'media':
      return { kind: 'media' as ListKind, items: props.inventory.media, truncated: props.inventory.mediaTruncated }
    default:
      return null
  }
})
</script>

<template>
  <section :aria-labelledby="headingId" class="grid gap-2" data-testid="guided-inventory">
    <template v-if="show === 'title' || show === 'language'">
      <h3 :id="headingId" class="font-medium">{{ show === 'title' ? t('guided.pageInfo.title') : t('guided.pageInfo.language') }}</h3>
      <p class="wrap-anywhere text-sm" data-testid="guided-page-info">
        <template v-if="show === 'title'">{{ inventory.title ? `“${inventory.title}”` : t('guided.pageInfo.none') }}</template>
        <code v-else-if="inventory.language">{{ inventory.language }}</code>
        <template v-else>{{ t('guided.pageInfo.none') }}</template>
      </p>
    </template>

    <template v-else-if="show === 'landmarks'">
      <h3 :id="headingId" class="font-medium">{{ t('guided.landmark.heading') }}</h3>
      <p v-if="inventory.landmarks.length === 0" class="text-sm">{{ t('guided.landmark.none') }}</p>
      <ul v-else class="list-disc ps-5 text-sm" data-testid="guided-landmarks">
        <li v-for="(landmark, index) in inventory.landmarks" :key="index" class="wrap-anywhere">
          {{ t(`guided.landmark.role.${landmark.role}`) }}<template v-if="landmark.name">: “{{ landmark.name }}”</template>
        </li>
      </ul>
    </template>

    <template v-else-if="show === 'skipLinks'">
      <h3 :id="headingId" class="font-medium">{{ t('guided.skipLink.heading') }}</h3>
      <p v-if="inventory.skipLinks.length === 0" class="text-sm">{{ t('guided.skipLink.none') }}</p>
      <ul v-else class="list-disc ps-5 text-sm" data-testid="guided-skip-links">
        <li v-for="(link, index) in inventory.skipLinks" :key="index" class="wrap-anywhere">
          “{{ link.text }}” {{ t('guided.skipLink.target', { target: link.target }) }}
          <template v-if="!link.targetExists">({{ t('guided.skipLink.missing') }})</template>
        </li>
      </ul>
    </template>

    <template v-else-if="list">
      <h3 :id="headingId" class="font-medium">{{ t('guided.scan.itemsHeading') }}</h3>
      <p v-if="list.items.length === 0" class="text-sm">{{ t('guided.scan.empty') }}</p>
      <ul v-else-if="list.kind === 'headings'" class="grid gap-1 text-sm" data-testid="guided-items">
        <li
          v-for="(item, index) in inventory.headings"
          :key="index"
          class="wrap-anywhere"
          :style="{ paddingInlineStart: `${(item.level - 1) * 1.25}rem` }"
        >
          <span class="font-medium">{{ t('guided.heading.level', { level: item.level }) }}:</span>
          {{ item.text || t('guided.heading.empty') }}
        </li>
      </ul>
      <ul v-else class="grid gap-2" data-testid="guided-items">
        <li v-for="(item, index) in list.items" :key="index" class="rounded-md border p-3">
          <InventoryItem :kind="list.kind" :item="item" />
        </li>
      </ul>
      <p v-if="list.truncated" class="text-muted-foreground text-sm">{{ t('guided.scan.truncated', { count: list.items.length }) }}</p>
    </template>
  </section>
</template>
