<script setup lang="ts">
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, UnauthorizedError, type ScanSummary } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import ScanTable from '@/components/scans/ScanTable.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { usePolling } from '@/composables/usePolling'

const { t } = useI18n()

const scans = ref<ScanSummary[] | null>(null)
const loadFailed = ref(false)

const hasActiveScans = computed(() =>
  (scans.value ?? []).some((scan) => scan.status === 'pending' || scan.status === 'running'),
)

usePolling(async () => {
  try {
    scans.value = await api.listScans()
    loadFailed.value = false
  } catch (error) {
    if (!(error instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }

  return hasActiveScans.value ? 2000 : 15000
})
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('scans.title') }}</PageHeading>

    <p class="text-muted-foreground">
      {{ t('scans.intro') }}
      <RouterLink :to="{ name: 'projects' }" class="text-primary underline underline-offset-4">{{ t('scans.toProjects') }}</RouterLink>
    </p>

    <Alert v-if="loadFailed" variant="destructive">
      <AlertDescription>{{ t('scans.list.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="scans === null && !loadFailed" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <p v-else-if="scans?.length === 0" class="text-muted-foreground">{{ t('scans.list.empty') }}</p>
    <ScanTable v-else-if="scans" :scans="scans" :label="t('scans.list.heading')" show-project />
  </div>
</template>
