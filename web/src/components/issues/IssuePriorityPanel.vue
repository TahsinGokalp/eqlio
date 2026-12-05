<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { IssuePriority } from '@/api'
import { priorityReasons } from '@/lib/issuePriority'

const props = defineProps<{ priority: IssuePriority }>()

const { t } = useI18n()
const reasons = computed(() => priorityReasons(props.priority, t))
</script>

<template>
  <section class="grid gap-3" aria-labelledby="priority-heading" data-testid="issue-priority">
    <h2 id="priority-heading" class="text-lg font-semibold">{{ t('issues.priority.heading') }}</h2>
    <p class="text-sm">
      <span class="font-medium">{{ t('issues.priority.value') }}:</span>
      <span class="tabular-nums" data-testid="issue-priority-value"> {{ priority.value }}</span>
    </p>
    <h3 class="font-medium">{{ t('issues.priority.why') }}</h3>
    <ul class="grid list-disc gap-1 pl-5 text-sm" data-testid="issue-priority-reasons">
      <li v-for="reason in reasons" :key="reason">{{ reason }}</li>
    </ul>
    <p class="text-muted-foreground max-w-3xl text-xs">{{ t('issues.priority.note', { version: priority.version }) }}</p>
  </section>
</template>
