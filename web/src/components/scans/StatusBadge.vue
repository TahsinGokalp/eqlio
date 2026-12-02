<script setup lang="ts">
import { CircleCheckIcon, CircleSlashIcon, CircleXIcon, ClockIcon, LoaderCircleIcon, TriangleAlertIcon } from '@lucide/vue'
import { useI18n } from 'vue-i18n'
import type { ScanStatus } from '@/api'
import { Badge } from '@/components/ui/badge'

defineProps<{ status: ScanStatus }>()

const { t } = useI18n()

const icons = {
  pending: ClockIcon,
  running: LoaderCircleIcon,
  completed: CircleCheckIcon,
  failed: CircleXIcon,
  cancelled: CircleSlashIcon,
  interrupted: TriangleAlertIcon,
} as const
</script>

<template>
  <Badge
    :variant="status === 'failed' || status === 'interrupted' ? 'destructive' : status === 'completed' ? 'outline' : 'secondary'"
    :class="status === 'completed' ? 'text-success' : undefined"
    :data-status="status"
  >
    <component :is="icons[status]" aria-hidden="true" :class="status === 'running' ? 'motion-safe:animate-spin' : undefined" />
    {{ t(`scans.status.${status}`) }}
  </Badge>
</template>
