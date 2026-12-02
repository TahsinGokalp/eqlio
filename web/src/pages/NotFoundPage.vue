<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import PageHeading from '@/components/PageHeading.vue'

const { t } = useI18n()
</script>

<template>
  <div class="grid gap-4">
    <PageHeading>{{ t('shell.notFound.title') }}</PageHeading>
    <p>{{ t('shell.notFound.body') }}</p>
    <RouterLink :to="{ name: 'projects' }" class="text-primary w-fit underline underline-offset-4">
      {{ t('shell.notFound.back') }}
    </RouterLink>
  </div>
</template>
