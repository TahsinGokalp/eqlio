<script setup lang="ts">
import { useId } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import type { ScanSummary } from '@/api'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import ScoreNote from '@/components/score/ScoreNote.vue'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'

defineProps<{
  scans: ScanSummary[]
  label: string
  /** Show which project each scan belongs to. */
  showProject?: boolean
}>()

const { t, d } = useLocaleFormats()
const noteId = useId()

/** Results exist once a page has been checked, also for a scan that stopped early. */
function hasResults(scan: ScanSummary) {
  return scan.status === 'completed' || ((scan.status === 'cancelled' || scan.status === 'interrupted') && scan.pagesDone > 0)
}

function pages(scan: ScanSummary) {
  if (scan.pageCount === 0) {
    return '–'
  }
  return scan.status === 'pending' || scan.status === 'running'
    ? t('scans.list.pagesProgress', { done: scan.pagesDone, total: scan.pageCount })
    : String(scan.pagesDone)
}
</script>

<template>
  <div class="grid grid-cols-1 gap-2">
    <div class="rounded-xl border">
      <Table :label="label">
        <TableHeader>
          <TableRow>
            <TableHead scope="col">{{ t('scans.list.page') }}</TableHead>
            <TableHead v-if="showProject" scope="col" class="hidden md:table-cell">{{ t('scans.list.project') }}</TableHead>
            <TableHead scope="col" class="hidden sm:table-cell">{{ t('scans.list.status') }}</TableHead>
            <TableHead scope="col" class="hidden text-right sm:table-cell">{{ t('scans.list.pages') }}</TableHead>
            <TableHead scope="col" class="hidden text-right sm:table-cell">{{ t('scans.list.issues') }}</TableHead>
            <TableHead scope="col" class="hidden text-right sm:table-cell" :aria-describedby="noteId">{{ t('score.column') }}</TableHead>
            <TableHead scope="col" class="hidden md:table-cell">{{ t('scans.list.started') }}</TableHead>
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
              <span v-if="scan.trigger === 'scheduled'" class="text-muted-foreground block text-xs" data-testid="scan-scheduled">
                {{ t('scans.trigger.scheduled') }}
              </span>
              <span v-if="showProject" class="text-muted-foreground block text-xs md:hidden">{{ scan.projectName }}</span>
              <!-- At narrow widths the other columns are hidden and their values follow here, so the table never scrolls sideways. -->
              <span class="mt-1 block sm:hidden"><StatusBadge :status="scan.status" /></span>
              <span class="block text-xs tabular-nums sm:hidden">{{ t('scans.list.pagesInline', { value: pages(scan) }) }}</span>
              <span class="block text-xs tabular-nums sm:hidden">{{ t('scans.list.issuesInline', { value: hasResults(scan) ? scan.issueCount : '–' }) }}</span>
              <span class="text-muted-foreground block text-xs md:hidden">
                {{ d(new Date(scan.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}
              </span>
              <span v-if="hasResults(scan) && scan.score?.value != null" class="block text-xs sm:hidden">
                {{ t('score.inline', { value: scan.score.value }) }}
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
            <TableCell class="hidden sm:table-cell"><StatusBadge :status="scan.status" /></TableCell>
            <TableCell class="hidden text-right tabular-nums sm:table-cell">{{ pages(scan) }}</TableCell>
            <TableCell class="hidden text-right tabular-nums sm:table-cell">{{ hasResults(scan) ? scan.issueCount : '–' }}</TableCell>
            <TableCell class="hidden text-right tabular-nums sm:table-cell" data-testid="scan-score">
              {{ hasResults(scan) && scan.score?.value != null ? scan.score.value : '–' }}
            </TableCell>
            <TableCell class="hidden md:table-cell">
              {{ d(new Date(scan.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}
            </TableCell>
          </TableRow>
        </TableBody>
      </Table>
    </div>
    <ScoreNote :id="noteId" />
  </div>
</template>
