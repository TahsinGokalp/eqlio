<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import PageHeading from '@/components/PageHeading.vue'

const { t } = useI18n()
</script>

<template>
  <div class="grid gap-4" data-testid="forbidden">
    <PageHeading>{{ t('users.forbidden.title') }}</PageHeading>
    <p>{{ t('users.forbidden.body') }}</p>
    <RouterLink :to="{ name: 'projects' }" class="text-primary w-fit underline underline-offset-4">
      {{ t('users.forbidden.back') }}
    </RouterLink>
  </div>
</template>
