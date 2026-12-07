<script setup lang="ts">
import { PlusIcon } from '@lucide/vue'
import { onMounted, ref } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, UnauthorizedError, type UserFlow } from '@/api'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { hasRole } from '@/session'

/** The project's user flows: the sign-in flow first, then the journeys, each with how its latest run went. */
const props = defineProps<{ projectId: string }>()

const { t, d } = useLocaleFormats()

const flows = ref<UserFlow[] | null>(null)
const loadFailed = ref(false)

onMounted(async () => {
  try {
    flows.value = await api.listFlows(props.projectId)
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }
})
</script>

<template>
  <section aria-labelledby="flows-heading" data-testid="flows-section">
    <Card>
      <CardHeader>
        <CardTitle id="flows-heading" as="h2" class="text-lg font-semibold">{{ t('flows.heading') }}</CardTitle>
        <CardDescription class="max-w-3xl">{{ t('flows.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-4">
        <Alert v-if="loadFailed" variant="destructive">
          <AlertDescription>{{ t('flows.loadFailed') }}</AlertDescription>
        </Alert>
        <p v-else-if="!flows" class="text-muted-foreground">{{ t('common.loading') }}</p>
        <template v-else>
          <p v-if="flows.length === 0" class="text-muted-foreground text-sm">{{ t('flows.none') }}</p>
          <ul v-else class="grid gap-3" :aria-label="t('flows.list.label')">
            <li v-for="flow in flows" :key="flow.id" class="grid gap-1 rounded-lg border p-3 text-sm" data-testid="flow-item">
              <RouterLink
                :to="{ name: 'flow', params: { id: projectId, flowId: flow.id } }"
                class="text-primary w-fit font-medium wrap-anywhere underline underline-offset-4"
              >
                {{ flow.name }}<span class="sr-only">: {{ t('flows.list.edit') }}</span>
              </RouterLink>
              <p class="text-muted-foreground">
                {{ t(`flows.kind.${flow.kind}`) }} · {{ t('flows.list.steps', { count: flow.steps.length }, flow.steps.length) }}
              </p>
              <p v-if="flow.lastRun" class="flex flex-wrap items-center gap-2">
                <span class="text-muted-foreground">{{ t('flows.list.lastRun') }}:</span>
                <StatusBadge :status="flow.lastRun.status" />
                <span>{{ d(new Date(flow.lastRun.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</span>
              </p>
              <p v-else class="text-muted-foreground">{{ t('flows.list.never') }}</p>
            </li>
          </ul>
          <Button v-if="hasRole('admin')" as-child variant="outline" class="w-full sm:w-fit">
            <RouterLink :to="{ name: 'flow-new', params: { id: projectId } }" data-testid="flow-add">
              <PlusIcon aria-hidden="true" />
              {{ t('flows.add') }}
            </RouterLink>
          </Button>
        </template>
      </CardContent>
    </Card>
  </section>
</template>
