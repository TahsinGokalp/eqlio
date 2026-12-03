<script setup lang="ts">
import type { IssueStatus } from '@/api'
import { Badge } from '@/components/ui/badge'
import { useI18n } from 'vue-i18n'

/** An issue's status as a badge; a reopened issue says so. */
defineProps<{ status: IssueStatus; reopened?: boolean }>()

const { t } = useI18n()
</script>

<template>
  <span class="inline-flex flex-wrap items-center gap-1">
    <Badge :variant="status === 'open' ? 'secondary' : 'outline'" data-testid="issue-status">
      {{ t(`issues.status.${status}`) }}
    </Badge>
    <Badge v-if="reopened && status === 'open'" variant="destructive">{{ t('issues.status.reopened') }}</Badge>
  </span>
</template>
