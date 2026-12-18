<script setup lang="ts">
import { ArrowLeftIcon, LockIcon, PlusIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { api, NotFoundError, UnauthorizedError, type Audit, type TestCoverage, type UserTestList } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import UserTestPrivacyNote from '@/components/audits/UserTestPrivacyNote.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { formatAuditDate } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { hasRole } from '@/session'

/**
 * The assistive technology and user test sessions of an audit, for every standard: the note on personal data, the
 * coverage of assistive technology and browser combinations and the sessions themselves.
 */
const { t, locale } = useI18n()
const route = useRoute()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))

const audit = ref<Audit | null>(null)
const tests = ref<UserTestList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
useDocumentTitle(() => (audit.value ? `${t('userTests.title')}: ${audit.value.name}` : undefined))

async function load() {
  try {
    const [loadedAudit, loadedTests] = await Promise.all([
      api.getAudit(projectId.value, auditId.value),
      api.listUserTests(projectId.value, auditId.value),
    ])
    audit.value = loadedAudit
    tests.value = loadedTests
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId], load, { immediate: true })

const canEdit = computed(() => !!tests.value && !tests.value.locked && hasRole('member'))

function technology(row: { assistiveTechnology: TestCoverage['assistiveTechnology']; assistiveTechnologyName: string | null }) {
  const kind = t(`userTests.at.${row.assistiveTechnology}`)
  return row.assistiveTechnologyName ? `${kind}: ${row.assistiveTechnologyName}` : kind
}

function date(value: string) {
  return formatAuditDate(value, locale.value)
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('userTests.back') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        {{ t('userTests.title') }}<template v-if="audit">: {{ audit.name }}</template>
      </PageHeading>
      <p class="max-w-3xl text-sm">{{ t('userTests.intro') }}</p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('userTests.notFound') : t('userTests.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!tests && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="tests && audit">
      <UserTestPrivacyNote />

      <p v-if="tests.locked" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="user-tests-locked">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>{{ t('userTests.locked') }}</span>
      </p>

      <section aria-labelledby="coverage-heading" class="grid gap-3" data-testid="user-test-coverage">
        <h2 id="coverage-heading" class="text-lg font-semibold">{{ t('userTests.coverage.heading') }}</h2>
        <p v-if="tests.coverage.length === 0" class="text-muted-foreground text-sm">{{ t('userTests.coverage.empty') }}</p>
        <div v-else class="overflow-x-auto rounded-xl border" tabindex="0" role="region" :aria-label="t('userTests.coverage.caption')">
          <table class="w-full text-left text-sm">
            <caption class="sr-only">{{ t('userTests.coverage.caption') }}</caption>
            <thead class="bg-muted/50">
              <tr>
                <th scope="col" class="p-2 font-medium">{{ t('userTests.session.atKind') }}</th>
                <th scope="col" class="p-2 font-medium">{{ t('userTests.session.browser') }}</th>
                <th scope="col" class="p-2 font-medium">{{ t('userTests.session.system') }}</th>
                <th scope="col" class="p-2 text-right font-medium">{{ t('userTests.coverage.sessions') }}</th>
                <th scope="col" class="p-2 text-right font-medium">{{ t('userTests.outcome.completed') }}</th>
                <th scope="col" class="p-2 text-right font-medium">{{ t('userTests.outcome.struggled') }}</th>
                <th scope="col" class="p-2 text-right font-medium">{{ t('userTests.outcome.notCompleted') }}</th>
                <th scope="col" class="p-2 text-right font-medium">{{ t('userTests.outcome.none') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(row, index) in tests.coverage" :key="index" class="border-t">
                <th scope="row" class="p-2 font-medium">{{ technology(row) }}</th>
                <td class="p-2">{{ row.browser ?? t('userTests.coverage.notGiven') }}</td>
                <td class="p-2">{{ row.operatingSystem ?? t('userTests.coverage.notGiven') }}</td>
                <td class="p-2 text-right tabular-nums">{{ row.sessions }}</td>
                <td class="p-2 text-right tabular-nums">{{ row.completed }}</td>
                <td class="p-2 text-right tabular-nums">{{ row.struggled }}</td>
                <td class="p-2 text-right tabular-nums">{{ row.notCompleted }}</td>
                <td class="p-2 text-right tabular-nums">{{ row.notTried }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section aria-labelledby="sessions-heading" class="grid max-w-3xl gap-3" data-testid="user-test-sessions">
        <h2 id="sessions-heading" class="text-lg font-semibold">{{ t('userTests.list.heading') }}</h2>
        <p v-if="tests.sessions.length === 0" class="text-muted-foreground text-sm">{{ t('userTests.list.empty') }}</p>
        <ul v-else class="grid gap-2">
          <li v-for="session in tests.sessions" :key="session.id" class="grid gap-1 rounded-md border p-3 text-sm" data-testid="user-test-session">
            <p class="font-medium">
              {{ date(session.date) }} · {{ session.tester }} ·
              {{ t(session.participant ? 'userTests.kind.participant' : 'userTests.kind.expert') }}
            </p>
            <p>
              {{ technology(session) }}<template v-if="session.assistiveTechnologyVersion"> {{ session.assistiveTechnologyVersion }}</template>
              <template v-if="session.browser"> · {{ session.browser }}</template>
              <template v-if="session.operatingSystem"> · {{ session.operatingSystem }}</template>
              <template v-if="session.device"> · {{ session.device }}</template>
            </p>
            <p>
              {{ t('userTests.list.tasks', { count: session.tasks }, session.tasks) }}
              <template v-if="session.tasks > 0">
                ({{ t('userTests.list.results', { completed: session.completed, struggled: session.struggled, notCompleted: session.notCompleted }) }})
              </template>
              · {{ t('userTests.list.files', { count: session.files }, session.files) }}
              · {{ t('userTests.list.issues', { count: session.issues }, session.issues) }}
            </p>
            <p>
              <RouterLink
                :to="{ name: 'audit-user-test', params: { id: projectId, auditId, sessionId: session.id } }"
                class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
              >
                {{ t('userTests.list.open') }}
                <span class="sr-only">: {{ t('userTests.list.openLabel', { tester: session.tester, date: date(session.date) }) }}</span>
              </RouterLink>
            </p>
          </li>
        </ul>
        <Button v-if="canEdit" as-child class="w-full sm:w-fit">
          <RouterLink :to="{ name: 'audit-user-test', params: { id: projectId, auditId, sessionId: 'new' } }" data-testid="user-test-new">
            <PlusIcon aria-hidden="true" />
            {{ t('userTests.list.new') }}
          </RouterLink>
        </Button>
      </section>
    </template>
  </div>
</template>
