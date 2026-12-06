<script setup lang="ts">
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, UnauthorizedError, type IssueGroup } from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { priorityReasons } from '@/lib/issuePriority'
import { useRuleText } from '@/rules/ruleText'

/** How many issues the box lists. */
const count = 5

const props = defineProps<{
  projectId: string
  /** Changes when a new scan finishes, so the list is read again. */
  refreshKey: string | null
}>()

const { t, locale } = useI18n()
const { ruleHelp } = useRuleText()

const items = ref<IssueGroup[] | null>(null)
const failed = ref(false)

async function load() {
  try {
    const list = await api.listIssues(
      { projectId: props.projectId },
      { sort: 'priority', dir: 'desc', status: 'open', kind: 'violation', pageSize: count },
      locale.value,
    )
    items.value = list.items
    failed.value = false
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      failed.value = true
    }
  }
}

watch([() => props.projectId, () => props.refreshKey, locale], load, { immediate: true })

function text(item: IssueGroup) {
  return item.source === 'manual' ? { text: item.title ?? '', lang: undefined } : ruleHelp(item)
}

/** The first factors of the priority, enough to tell the issues apart. */
function reason(item: IssueGroup) {
  return item.priority ? priorityReasons(item.priority, t).slice(0, 3).join('; ') : ''
}
</script>

<template>
  <section aria-labelledby="top-fixes-heading" class="grid gap-3" data-testid="top-fixes">
    <h2 id="top-fixes-heading" class="text-lg font-semibold">{{ t('issues.priority.top.heading') }}</h2>
    <p class="max-w-3xl text-sm">{{ t('issues.priority.top.intro') }}</p>
    <Alert v-if="failed" variant="destructive">
      <AlertDescription>{{ t('issues.priority.top.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-else-if="!items" class="text-muted-foreground text-sm">{{ t('common.loading') }}</p>
    <p v-else-if="items.length === 0" class="text-sm" data-testid="top-fixes-empty">{{ t('issues.priority.top.empty') }}</p>
    <ol v-else class="grid gap-3">
      <li
        v-for="item in items"
        :key="item.id"
        class="bg-card text-card-foreground grid gap-1 rounded-xl border p-4"
        data-testid="top-fix"
      >
        <RouterLink
          :to="{ name: 'issue', params: { issueId: item.id } }"
          class="text-primary font-medium wrap-anywhere underline underline-offset-4"
        >
          <span :lang="text(item).lang">{{ text(item).text }}</span>
        </RouterLink>
        <p class="text-sm">
          <span class="font-medium">{{ t('issues.priority.value') }}:</span>
          <span class="tabular-nums"> {{ item.priority?.value ?? '–' }}</span>
        </p>
        <p class="text-muted-foreground text-sm">{{ reason(item) }}</p>
      </li>
    </ol>
  </section>
</template>
