<script setup lang="ts">
import { BookOpenIcon } from '@lucide/vue'
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import PageHeading from '@/components/PageHeading.vue'
import { guideIds, loadGuide, type Guide } from '@/help/guides'

const { t, locale } = useI18n()

const guides = ref<Guide[]>([])
const failed = ref(false)
let request = 0

async function load() {
  const current = ++request
  try {
    const loaded = await Promise.all(guideIds.map((id) => loadGuide(id, locale.value)))
    if (current === request) {
      guides.value = loaded.filter((guide): guide is Guide => guide !== null)
      failed.value = false
    }
  } catch {
    if (current === request) {
      failed.value = true
    }
  }
}

watch(locale, () => void load(), { immediate: true })
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('guides.title') }}</PageHeading>
    <p class="max-w-3xl">{{ t('guides.intro') }}</p>

    <p v-if="failed" class="text-destructive" role="alert">{{ t('guides.loadFailed') }}</p>
    <p v-else-if="guides.length === 0" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <ul v-else class="grid max-w-3xl gap-4" data-testid="guide-list">
      <li v-for="guide in guides" :key="guide.guideId" class="bg-card rounded-lg border p-4">
        <h2 class="text-lg font-semibold">
          <RouterLink
            :to="{ name: 'guide', params: { guide: guide.guideId } }"
            class="text-primary inline-flex min-h-6 items-center gap-2 underline underline-offset-4"
            :lang="guide.language === locale ? undefined : guide.language"
          >
            <BookOpenIcon class="size-4 shrink-0" aria-hidden="true" />
            {{ guide.title }}
          </RouterLink>
        </h2>
        <p class="mt-1 text-sm" :lang="guide.language === locale ? undefined : guide.language">{{ guide.summary }}</p>
      </li>
    </ul>
  </div>
</template>
