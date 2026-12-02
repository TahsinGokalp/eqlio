<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import type { ScanSummary } from '@/api'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'

defineProps<{
  scans: ScanSummary[]
  label: string
  /** Show which project each scan belongs to. */
  showProject?: boolean
}>()

const { t, d } = useI18n()
</script>

<template>
  <div class="rounded-xl border">
    <Table :label="label">
      <TableHeader>
        <TableRow>
          <TableHead scope="col">{{ t('scans.list.page') }}</TableHead>
          <TableHead v-if="showProject" scope="col" class="hidden md:table-cell">{{ t('scans.list.project') }}</TableHead>
          <TableHead scope="col">{{ t('scans.list.status') }}</TableHead>
          <TableHead scope="col" class="text-right">{{ t('scans.list.issues') }}</TableHead>
          <TableHead scope="col" class="hidden sm:table-cell">{{ t('scans.list.started') }}</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        <TableRow v-for="scan in scans" :key="scan.id">
          <TableCell class="min-w-32 whitespace-normal sm:w-1/2">
            <RouterLink
              :to="{ name: 'scan', params: { id: scan.id } }"
              class="text-primary font-medium wrap-anywhere underline underline-offset-4"
            >
              {{ scan.pageTitle || scan.url }}
            </RouterLink>
            <span v-if="scan.pageTitle" class="text-muted-foreground block text-xs break-all">{{ scan.url }}</span>
            <span v-if="showProject" class="text-muted-foreground block text-xs md:hidden">{{ scan.projectName }}</span>
            <span class="text-muted-foreground block text-xs sm:hidden">
              {{ d(new Date(scan.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}
            </span>
          </TableCell>
          <TableCell v-if="showProject" class="hidden whitespace-normal md:table-cell">
            <RouterLink
              :to="{ name: 'project', params: { id: scan.projectId } }"
              class="text-primary wrap-anywhere underline underline-offset-4"
            >
              {{ scan.projectName }}
            </RouterLink>
          </TableCell>
          <TableCell><StatusBadge :status="scan.status" /></TableCell>
          <TableCell class="text-right tabular-nums">{{ scan.status === 'completed' ? scan.issueCount : '–' }}</TableCell>
          <TableCell class="hidden sm:table-cell">
            {{ d(new Date(scan.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}
          </TableCell>
        </TableRow>
      </TableBody>
    </Table>
  </div>
</template>
