<script setup lang="ts">
import { useI18n } from 'vue-i18n'

/** The note shown wherever a score is: what the score does and does not mean. */
defineProps<{ id?: string }>()

const { t } = useI18n()
</script>

<template>
  <p :id="id" class="text-muted-foreground max-w-3xl text-sm" data-testid="score-note">{{ t('score.note') }}</p>
</template>
