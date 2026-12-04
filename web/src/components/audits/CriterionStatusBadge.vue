<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import type { CriterionStatus } from '@/api'
import { Badge } from '@/components/ui/badge'

/** A criterion's status in an audit as a badge; the status is always named in text, never by colour alone. */
defineProps<{ status: CriterionStatus }>()

const { t } = useI18n()
</script>

<template>
  <Badge
    :variant="status === 'failed' ? 'destructive' : status === 'notEvaluated' ? 'secondary' : 'outline'"
    data-testid="criterion-status"
  >
    {{ t(`auditResults.status.${status}`) }}
  </Badge>
</template>
