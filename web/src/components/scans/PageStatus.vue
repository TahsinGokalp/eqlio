<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import type { ScanPageStatus } from '@/api'

defineProps<{ status: ScanPageStatus }>()

const { t } = useI18n()
</script>

<template>
  <span
    class="text-sm"
    :class="status === 'failed' ? 'text-destructive font-medium' : status === 'completed' ? 'text-success' : undefined"
    :data-status="status"
  >
    {{ t(`results.pageStatus.${status}`) }}
  </span>
</template>
