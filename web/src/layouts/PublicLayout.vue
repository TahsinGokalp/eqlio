<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import LanguageMenu from '@/components/shell/LanguageMenu.vue'
import SkipLink from '@/components/shell/SkipLink.vue'
import ThemeMenu from '@/components/shell/ThemeMenu.vue'

const { t } = useI18n()
</script>

<template>
  <SkipLink />
  <div class="flex min-h-svh flex-col">
    <header class="flex h-14 items-center gap-2 px-4">
      <img src="/favicon.svg" alt="" class="size-6" />
      <span class="font-semibold">{{ t('common.appName') }}</span>
      <span class="text-muted-foreground hidden text-sm sm:inline">{{ t('common.tagline') }}</span>
      <div class="flex-1" />
      <LanguageMenu />
      <ThemeMenu />
    </header>
    <main id="main" tabindex="-1" class="flex flex-1 items-start justify-center px-4 py-8 outline-hidden sm:items-center">
      <RouterView />
    </main>
  </div>
</template>
