<script setup lang="ts">
import { ExternalLinkIcon } from '@lucide/vue'
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import {
  api,
  ConflictError,
  ProviderError,
  UnauthorizedError,
  ValidationError,
  type IssueTrackerLink,
  type IssueTrackerStatus,
} from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

/**
 * The issue in the project's tracker: a button to open it there (with the screenshot only when chosen), then its number,
 * its state there and whether the tracker was told it is fixed. Hidden while the project has no tracker and the issue
 * was never opened in one.
 */
const props = defineProps<{ issueId: number }>()

const { t, locale } = useI18n()

const status = ref<IssueTrackerStatus | null>(null)
const loadFailed = ref(false)
const includeScreenshot = ref(false)
const busy = ref(false)
const message = ref('')
const failure = ref('')
let timer: ReturnType<typeof setTimeout> | undefined
let polls = 0

onMounted(load)
onBeforeUnmount(() => clearTimeout(timer))

async function load() {
  try {
    status.value = await api.getIssueTrackerStatus(props.issueId)
    loadFailed.value = false
    follow()
  } catch (problem) {
    if (!(problem instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }
}

/** While a step waits for its first attempt, the state is read again for a short while. */
function follow() {
  clearTimeout(timer)
  const current = link.value
  const waiting = current && current.attempts === 0 && (current.status === 'pending' || current.fixStatus === 'pending')
  if (waiting && polls < 15) {
    polls++
    timer = setTimeout(() => void load(), 2000)
  }
}

const link = computed(() => status.value?.link ?? null)
const connection = computed(() => status.value?.tracker ?? null)
const trackerName = computed(() => {
  const kind = link.value?.kind ?? connection.value?.kind
  return kind ? t(`trackers.kinds.${kind}`) : ''
})
const shown = computed(() => !!link.value || !!connection.value)

function setLink(value: IssueTrackerLink) {
  status.value = { tracker: connection.value, link: value }
  polls = 0
  follow()
}

async function open() {
  if (busy.value) {
    return
  }
  busy.value = true
  message.value = ''
  failure.value = ''
  try {
    setLink(await api.openInIssueTracker(props.issueId, includeScreenshot.value && !!connection.value?.supportsAttachments))
    message.value = t('trackers.issue.queued', { tracker: trackerName.value })
  } catch (problem) {
    if (problem instanceof ConflictError) {
      failure.value = t('trackers.issue.alreadyOpened')
      await load()
    } else if (problem instanceof ValidationError && problem.has('tracker')) {
      failure.value = t('trackers.issue.notConnected')
      await load()
    } else if (!(problem instanceof UnauthorizedError)) {
      failure.value = commonErrorMessage(problem, t, 'trackers.issue.openFailed')
    }
  } finally {
    busy.value = false
  }
}

async function retry() {
  if (busy.value) {
    return
  }
  busy.value = true
  message.value = ''
  failure.value = ''
  try {
    setLink(await api.retryIssueTrackerLink(props.issueId))
    message.value = t('trackers.issue.retried')
  } catch (problem) {
    if (!(problem instanceof UnauthorizedError)) {
      failure.value = commonErrorMessage(problem, t, 'trackers.issue.retryFailed')
    }
  } finally {
    busy.value = false
  }
}

async function refresh() {
  if (busy.value) {
    return
  }
  busy.value = true
  message.value = ''
  failure.value = ''
  try {
    setLink(await api.refreshIssueTrackerLink(props.issueId))
    message.value = link.value?.externalClosed ? t('trackers.issue.externalClosed') : t('trackers.issue.externalOpen')
  } catch (problem) {
    if (problem instanceof ProviderError) {
      failure.value = t('trackers.issue.refreshError')
    } else if (!(problem instanceof UnauthorizedError)) {
      failure.value = commonErrorMessage(problem, t, 'trackers.issue.refreshError')
    }
  } finally {
    busy.value = false
  }
}

function when(iso: string) {
  return new Intl.DateTimeFormat(locale.value, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(iso))
}

/** GitHub and GitLab issues are known by their number, Jira's by their key, Azure DevOps work items by their id. */
const externalName = computed(() => {
  const current = link.value
  if (!current?.externalId) {
    return ''
  }
  return current.kind === 'gitHub' || current.kind === 'gitLab' ? `#${current.externalId}` : current.externalId
})

const externalState = computed(() => {
  const closed = link.value?.externalClosed
  return closed === true ? t('trackers.issue.externalClosed') : closed === false ? t('trackers.issue.externalOpen') : t('trackers.issue.externalUnknown')
})
</script>

<template>
  <section v-if="shown" class="grid gap-3" aria-labelledby="tracker-panel-heading" data-testid="tracker-panel">
    <h2 id="tracker-panel-heading" class="text-lg font-semibold">{{ t('trackers.issue.heading') }}</h2>

    <template v-if="!link">
      <p class="text-sm">{{ t('trackers.issue.notOpened', { tracker: trackerName }) }}</p>
      <p v-if="connection && !connection.enabled" class="text-muted-foreground text-sm">{{ t('trackers.issue.turnedOff', { tracker: trackerName }) }}</p>
      <form v-else-if="connection && hasRole('member')" class="grid max-w-2xl gap-3" novalidate data-testid="tracker-open-form" @submit.prevent="open">
        <div v-if="connection.supportsAttachments" class="grid gap-1">
          <div class="flex min-h-6 items-center gap-2">
            <input
              id="tracker-screenshot"
              v-model="includeScreenshot"
              type="checkbox"
              class="accent-primary focus-visible:ring-ring size-4 rounded outline-hidden focus-visible:ring-2"
              aria-describedby="tracker-screenshot-hint"
              data-testid="tracker-screenshot"
            />
            <label for="tracker-screenshot" class="text-sm">{{ t('trackers.issue.screenshot') }}</label>
          </div>
          <p id="tracker-screenshot-hint" class="text-muted-foreground text-xs">{{ t('trackers.issue.screenshotHint') }}</p>
        </div>
        <p v-else class="text-muted-foreground text-xs">{{ t('trackers.issue.screenshotUnsupported', { tracker: trackerName }) }}</p>
        <div>
          <Button type="submit" variant="outline" :disabled="busy" data-testid="tracker-open">
            {{ busy ? t('trackers.issue.opening') : t('trackers.issue.open', { tracker: trackerName }) }}
          </Button>
        </div>
      </form>
    </template>

    <template v-else>
      <template v-if="link.status === 'open'">
        <p class="text-sm" data-testid="tracker-opened">
          <a
            v-if="link.url"
            :href="link.url"
            target="_blank"
            rel="noopener noreferrer"
            class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
          >
            {{ t('trackers.issue.opened', { tracker: trackerName, id: externalName }) }}
            <ExternalLinkIcon class="size-4" aria-hidden="true" />
            <span class="sr-only">{{ t('results.newTab') }}</span>
          </a>
          <template v-else>{{ t('trackers.issue.opened', { tracker: trackerName, id: externalName }) }}</template>
        </p>
        <p v-if="link.automatic" class="text-muted-foreground text-sm">{{ t('trackers.issue.automatic') }}</p>
        <dl class="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
          <dt class="text-muted-foreground">{{ t('trackers.issue.externalState') }}</dt>
          <dd data-testid="tracker-external-state">
            {{ externalState }}
            <span v-if="link.stateCheckedAt" class="text-muted-foreground">({{ t('trackers.issue.checkedAt', { at: when(link.stateCheckedAt) }) }})</span>
          </dd>
          <template v-if="link.fixStatus !== 'none'">
            <dt class="text-muted-foreground">{{ t('trackers.issue.fix.label') }}</dt>
            <dd data-testid="tracker-fix-state">
              <template v-if="link.fixStatus === 'done' && link.fixedSentAt">{{ t('trackers.issue.fix.done', { at: when(link.fixedSentAt) }) }}</template>
              <template v-else-if="link.fixStatus === 'failed'">{{ t('trackers.issue.fix.failed') }}</template>
              <template v-else>{{ t('trackers.issue.fix.pending') }}</template>
            </dd>
          </template>
        </dl>
        <p class="text-muted-foreground text-xs">{{ t('trackers.issue.followNote') }}</p>
      </template>
      <p v-else-if="link.status === 'pending'" class="text-sm" data-testid="tracker-pending">{{ t('trackers.issue.pending', { tracker: trackerName }) }}</p>
      <p v-else class="text-destructive text-sm" data-testid="tracker-failed">{{ t('trackers.issue.failed', { tracker: trackerName }) }}</p>

      <p v-if="link.attempts > 0 && link.nextAttemptAt" class="text-sm">
        {{ t('trackers.issue.retrying', { attempts: link.attempts, at: when(link.nextAttemptAt) }) }}
      </p>
      <p v-if="link.error" class="text-muted-foreground text-sm break-words" data-testid="tracker-error">
        {{ link.status === 'open' && link.fixStatus !== 'failed' ? t('trackers.issue.warning') : t('trackers.issue.reason') }}
        <span lang="en">{{ link.error }}</span>
      </p>

      <div v-if="hasRole('member')" class="flex flex-wrap gap-2">
        <Button
          v-if="link.status === 'failed' || link.fixStatus === 'failed'"
          type="button"
          variant="outline"
          size="sm"
          :disabled="busy"
          data-testid="tracker-retry"
          @click="retry"
        >
          {{ t('trackers.issue.retry') }}
        </Button>
        <Button v-if="link.status === 'open'" type="button" variant="outline" size="sm" :disabled="busy" data-testid="tracker-refresh" @click="refresh">
          {{ busy ? t('trackers.issue.refreshing') : t('trackers.issue.refresh') }}
        </Button>
      </div>
    </template>

    <p role="status" class="text-sm">{{ message }}</p>
    <Alert v-if="failure" variant="destructive" role="alert">
      <AlertDescription>{{ failure }}</AlertDescription>
    </Alert>
    <Alert v-if="loadFailed" variant="destructive">
      <AlertDescription>{{ t('trackers.issue.openFailed') }}</AlertDescription>
    </Alert>
  </section>
</template>
