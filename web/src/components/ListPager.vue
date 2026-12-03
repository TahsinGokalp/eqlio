<script setup lang="ts">
import { ChevronLeftIcon, ChevronRightIcon } from '@lucide/vue'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { Button } from '@/components/ui/button'

/**
 * Previous and next buttons for a list read a page at a time. Both buttons stay in place at the ends of the list
 * (marked unavailable instead of removed), so keyboard focus is never lost, and the page number is announced.
 */
const props = defineProps<{
  page: number
  total: number
  pageSize: number
  /** Names the navigation landmark. */
  label: string
}>()

const emit = defineEmits<{ 'update:page': [page: number] }>()

const { t } = useI18n()

const pageCount = computed(() => Math.max(1, Math.ceil(props.total / props.pageSize)))
const atStart = computed(() => props.page <= 1)
const atEnd = computed(() => props.page >= pageCount.value)

function go(page: number) {
  if (page >= 1 && page <= pageCount.value && page !== props.page) {
    emit('update:page', page)
  }
}
</script>

<template>
  <nav v-if="pageCount > 1" :aria-label="label" class="flex flex-wrap items-center gap-3" data-testid="list-pager">
    <Button
      variant="outline"
      :aria-disabled="atStart ? 'true' : undefined"
      class="aria-disabled:opacity-50"
      data-testid="pager-previous"
      @click="go(page - 1)"
    >
      <ChevronLeftIcon aria-hidden="true" />
      {{ t('issues.pagination.previous') }}
    </Button>
    <span class="text-sm" aria-live="polite" data-testid="pager-status">{{ t('issues.pagination.pageOf', { page, pages: pageCount }) }}</span>
    <Button
      variant="outline"
      :aria-disabled="atEnd ? 'true' : undefined"
      class="aria-disabled:opacity-50"
      data-testid="pager-next"
      @click="go(page + 1)"
    >
      {{ t('issues.pagination.next') }}
      <ChevronRightIcon aria-hidden="true" />
    </Button>
  </nav>
</template>
