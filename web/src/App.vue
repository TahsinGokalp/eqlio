<script setup lang="ts">
import { nextTick, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { Toaster } from '@/components/ui/sonner'
import { documentContent } from '@/lib/documentTitle'
import { handleUnauthorized } from './api'
import { followAppearance } from './appearance'
import { clearSession } from './session'

const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()

function updateTitle() {
  const name = route.meta.title ? t(route.meta.title) : ''
  // The shown content's name comes first, so tabs and history tell projects, scans and issues apart.
  const page = [documentContent(), name].filter(Boolean).join(' – ')
  document.title = page ? t('common.pageTitle', { page }) : t('common.appName')
}

watch([() => route.meta.title, documentContent, locale], updateTitle, { immediate: true })

// After moving to another page, put focus on its heading so keyboard and screen reader users start there.
router.afterEach(async (to, from, failure) => {
  if (failure || !from.matched.length || to.path === from.path) {
    return
  }

  await nextTick()
  const heading = document.querySelector<HTMLElement>('[data-page-heading]')
  ;(heading ?? document.getElementById('main'))?.focus()
})

followAppearance()

handleUnauthorized(() => {
  clearSession()
  if (!route.meta.public) {
    void router.push({ name: 'login', query: { redirect: route.fullPath } })
  }
})
</script>

<template>
  <RouterView />
  <Toaster position="bottom-right" :close-button="true" />
</template>
