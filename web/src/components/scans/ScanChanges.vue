<script setup lang="ts">
import { computed, useId } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import type { IssueGroup, ScanChangeGroup, ScanComparison } from '@/api'
import { Badge } from '@/components/ui/badge'
import { useRuleText } from '@/rules/ruleText'

/**
 * What changed since the scan before: the counts of new, reopened, fixed and recurring issues and the most severe of
 * the first three, with the note that only pages both scans checked are compared.
 */
const props = defineProps<{
  comparison: ScanComparison
}>()

const { t, d } = useLocaleFormats()
const { ruleHelp } = useRuleText()
const id = useId()

type ChangeKey = 'new' | 'reopened' | 'fixed' | 'recurring'
const kinds: ChangeKey[] = ['new', 'reopened', 'fixed', 'recurring']
/** The groups listed by issue; issues found by both scans are only counted. */
const listed: ChangeKey[] = ['new', 'reopened', 'fixed']

/** Compared with a scan, or there was a comparison and the earlier scan was deleted since. */
const compared = computed(() => props.comparison.laterScanId !== null)
const hasChanges = computed(() => kinds.some((kind) => props.comparison[kind].count > 0))

function group(kind: ChangeKey): ScanChangeGroup {
  return props.comparison[kind]
}

function impactVariant(item: IssueGroup) {
  return item.impact === 'critical' || item.impact === 'serious' ? 'destructive' : 'secondary'
}
</script>

<template>
  <section :aria-labelledby="`${id}-heading`" class="grid gap-3 rounded-xl border p-4" data-testid="scan-changes">
    <h2 :id="`${id}-heading`" class="text-lg font-semibold">{{ t('results.changes.heading') }}</h2>

    <p v-if="!compared" data-testid="changes-none">{{ t('results.changes.nothingBefore') }}</p>
    <template v-else>
      <p data-testid="changes-against">
        <template v-if="comparison.earlierScanId && comparison.earlierCreatedAt">
          {{ t('results.changes.comparedWith', comparison.commonPageCount) }}
          <RouterLink
            :to="{ name: 'scan', params: { id: comparison.earlierScanId } }"
            class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
          >{{ t('results.changes.earlierScan', { date: d(new Date(comparison.earlierCreatedAt), { dateStyle: 'medium', timeStyle: 'short' }) }) }}</RouterLink>
        </template>
        <template v-else>{{ t('results.changes.earlierDeleted', comparison.commonPageCount) }}</template>
      </p>
      <p class="text-muted-foreground max-w-3xl text-sm">{{ t('results.changes.note') }}</p>

      <dl class="grid w-fit grid-cols-[auto_auto] gap-x-6 gap-y-1 text-sm" data-testid="changes-counts">
        <template v-for="kind in kinds" :key="kind">
          <dt>{{ t(`results.changes.kinds.${kind}`) }}</dt>
          <dd class="text-right tabular-nums" :data-testid="`changes-count-${kind}`">{{ group(kind).count }}</dd>
        </template>
      </dl>

      <p v-if="!hasChanges">{{ t('results.changes.none') }}</p>

      <template v-for="kind in listed" :key="kind">
        <div v-if="group(kind).count > 0" class="grid gap-2" :data-testid="`changes-${kind}`">
          <h3 class="font-medium">{{ t(`results.changes.listHeading.${kind}`, group(kind).count) }}</h3>
          <ul class="grid gap-2">
            <li v-for="item in group(kind).items" :key="item.id" class="flex flex-wrap items-baseline gap-x-3 gap-y-1">
              <RouterLink
                :to="{ name: 'issue', params: { issueId: item.id }, query: { scan: item.scanId } }"
                class="text-primary inline-flex min-h-6 items-center font-medium wrap-anywhere underline underline-offset-4"
              >
                <span :lang="ruleHelp(item).lang">{{ ruleHelp(item).text }}</span>
              </RouterLink>
              <Badge :variant="impactVariant(item)">{{ t(`results.impact.${item.impact}`) }}</Badge>
              <span class="text-muted-foreground text-sm">{{ t('results.changes.pages', item.pageCount) }}</span>
            </li>
          </ul>
          <p v-if="group(kind).count > group(kind).items.length" class="text-sm">
            <RouterLink
              v-if="kind !== 'fixed'"
              :to="{ name: 'scan-issues', params: { id: comparison.scanId }, query: { change: kind, status: 'all' } }"
              class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
              :data-testid="`changes-all-${kind}`"
            >{{ t(`results.changes.showAll.${kind}`, group(kind).count) }}</RouterLink>
            <template v-else>{{ t('results.changes.more', group(kind).count - group(kind).items.length) }}</template>
          </p>
        </div>
      </template>
    </template>
  </section>
</template>
