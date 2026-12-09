<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { itemTitle, type ClauseItem } from '@/lib/en301549'
import { frenchLang, isRgaaKey } from '@/lib/rgaa'

/**
 * The heading of an audit item (see `itemTitle`). An RGAA criterion is its number and its question, which the
 * referential publishes in French only, so the question is marked as French when the interface is in another language.
 */
const props = defineProps<{ item: ClauseItem }>()
const { locale } = useI18n()

const rgaa = computed(() => isRgaaKey(props.item.number))
const number = computed(() => props.item.step ?? props.item.number.slice('RGAA-'.length))
</script>

<template>
  <template v-if="rgaa">{{ number }} <span :lang="frenchLang(locale)" data-testid="rgaa-name">{{ item.name }}</span></template>
  <template v-else>{{ itemTitle(item) }}</template>
</template>
