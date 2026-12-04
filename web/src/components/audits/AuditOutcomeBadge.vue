<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import type { AuditOutcome } from '@/api'
import { Badge } from '@/components/ui/badge'

/** A criterion's result as a badge; the result is always named in text, never by colour alone. */
defineProps<{ outcome: AuditOutcome }>()

const { t } = useI18n()
</script>

<template>
  <Badge
    :variant="outcome === 'fail' ? 'destructive' : outcome === 'notChecked' ? 'secondary' : 'outline'"
    data-testid="audit-outcome"
  >
    {{ t(`checklist.outcome.${outcome}`) }}
  </Badge>
</template>
