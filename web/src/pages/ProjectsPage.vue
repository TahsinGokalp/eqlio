<script setup lang="ts">
import { PlusIcon } from '@lucide/vue'
import { computed, ref, useId } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, UnauthorizedError, type ProjectSummary } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import ScoreNote from '@/components/score/ScoreNote.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { usePolling } from '@/composables/usePolling'
import { hasRole } from '@/session'

const { t, d } = useLocaleFormats()

const projects = ref<ProjectSummary[] | null>(null)
const loadFailed = ref(false)
const noteId = useId()

const score = (project: ProjectSummary) => project.score?.value ?? null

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
      <Button v-if="hasRole('admin')" as-child size="lg">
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

    <div v-else-if="projects" class="grid grid-cols-1 gap-2">
      <div class="rounded-xl border">
        <Table :label="t('projects.title')">
          <TableHeader>
            <TableRow>
              <TableHead scope="col">{{ t('projects.list.name') }}</TableHead>
              <TableHead scope="col" class="text-right" :aria-describedby="noteId">{{ t('score.column') }}</TableHead>
              <TableHead scope="col" class="hidden sm:table-cell">{{ t('projects.list.lastScan') }}</TableHead>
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
                <span v-if="project.team" class="text-muted-foreground block text-xs" data-testid="project-team">
                  {{ t('projects.list.team', { team: project.team.name }) }}
                </span>
                <!-- At narrow widths the last scan follows here, so the table never scrolls sideways. -->
                <span class="mt-1 block sm:hidden">
                  <template v-if="project.lastScan">
                    <StatusBadge :status="project.lastScan.status" />
                    <span class="text-muted-foreground block text-xs">
                      {{ d(new Date(project.lastScan.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}
                    </span>
                  </template>
                  <span v-else class="text-muted-foreground text-xs">{{ t('projects.list.never') }}</span>
                </span>
              </TableCell>
              <TableCell class="text-right tabular-nums" data-testid="project-score">{{ score(project) ?? '–' }}</TableCell>
              <TableCell class="hidden whitespace-normal sm:table-cell">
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
      <ScoreNote :id="noteId" />
    </div>
  </div>
</template>
