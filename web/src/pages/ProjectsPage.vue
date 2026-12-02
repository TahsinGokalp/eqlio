<script setup lang="ts">
import { PlusIcon } from '@lucide/vue'
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, UnauthorizedError, type ProjectSummary } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { usePolling } from '@/composables/usePolling'

const { t, d } = useI18n()

const projects = ref<ProjectSummary[] | null>(null)
const loadFailed = ref(false)

const hasActiveScans = computed(() =>
  (projects.value ?? []).some((project) => project.lastScan?.status === 'pending' || project.lastScan?.status === 'running'),
)

usePolling(async () => {
  try {
    projects.value = await api.listProjects()
    loadFailed.value = false
  } catch (error) {
    if (!(error instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }

  return hasActiveScans.value ? 3000 : 30000
})
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <PageHeading>{{ t('projects.title') }}</PageHeading>
      <Button as-child size="lg">
        <RouterLink :to="{ name: 'project-new' }">
          <PlusIcon aria-hidden="true" />
          {{ t('projects.new') }}
        </RouterLink>
      </Button>
    </div>

    <p class="text-muted-foreground">{{ t('projects.intro') }}</p>

    <Alert v-if="loadFailed" variant="destructive">
      <AlertDescription>{{ t('projects.list.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="projects === null && !loadFailed" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <p v-else-if="projects?.length === 0">{{ t('projects.list.empty') }}</p>

    <div v-else-if="projects" class="rounded-xl border">
      <Table :label="t('projects.title')">
        <TableHeader>
          <TableRow>
            <TableHead scope="col">{{ t('projects.list.name') }}</TableHead>
            <TableHead scope="col">{{ t('projects.list.lastScan') }}</TableHead>
            <TableHead scope="col" class="hidden text-right sm:table-cell">{{ t('projects.list.scans') }}</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          <TableRow v-for="project in projects" :key="project.id">
            <TableCell class="min-w-32 whitespace-normal sm:w-1/2">
              <RouterLink
                :to="{ name: 'project', params: { id: project.id } }"
                class="text-primary font-medium wrap-anywhere underline underline-offset-4"
              >
                {{ project.name }}
              </RouterLink>
              <span class="text-muted-foreground block text-xs break-all">{{ project.baseUrl }}</span>
            </TableCell>
            <TableCell class="whitespace-normal">
              <template v-if="project.lastScan">
                <StatusBadge :status="project.lastScan.status" />
                <span class="text-muted-foreground block text-xs">
                  {{ d(new Date(project.lastScan.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}
                </span>
              </template>
              <span v-else class="text-muted-foreground">{{ t('projects.list.never') }}</span>
            </TableCell>
            <TableCell class="hidden text-right tabular-nums sm:table-cell">{{ project.scanCount }}</TableCell>
          </TableRow>
        </TableBody>
      </Table>
    </div>
  </div>
</template>
