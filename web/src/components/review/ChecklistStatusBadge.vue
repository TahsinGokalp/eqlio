<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import type { ChecklistCriterionStatus } from '@/api'
import { Badge } from '@/components/ui/badge'

/** A checklist criterion's status as a badge; the status is always named in text, never by colour alone. */
defineProps<{ status: ChecklistCriterionStatus }>()

const { t } = useI18n()
</script>

<template>
  <Badge :variant="status === 'notMet' ? 'destructive' : status === 'open' ? 'secondary' : 'outline'" data-testid="checklist-status">
    {{ t(`review.status.${status}`) }}
  </Badge>
</template>
