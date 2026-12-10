<script setup lang="ts">
import { PencilIcon, PlugZapIcon, PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import {
  aiTasks,
  api,
  UnauthorizedError,
  ValidationError,
  type AiProvider,
  type AiSettings,
  type AiTaskName,
  type AiUsage,
} from '@/api'
import AiReviewSettingsCard from '@/components/ai/AiReviewSettingsCard.vue'
import AssistantSettingsCard from '@/components/ai/AssistantSettingsCard.vue'
import DeleteAiProviderDialog from '@/components/ai/DeleteAiProviderDialog.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { FieldDescription, FieldGroup, FieldLegend, FieldSet } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { refreshAiStatus } from '@/composables/useAiStatus'
import { commonErrorMessage } from '@/lib/errors'

const { t, n } = useLocaleFormats()

const modelMaxLength = 200

const settings = ref<AiSettings | null>(null)
const usage = ref<AiUsage | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')
const usageFailed = ref(false)

const testing = ref<string | null>(null)
const testMessage = ref('')
const testOk = ref(false)
/** The models each provider listed when its connection was last tested, offered as suggestions for the model field. */
const listedModels = ref<Record<string, string[]>>({})

function suggestions(task: AiTaskName): string[] {
  const providerId = taskForm.value[task].providerId
  return providerId ? (listedModels.value[providerId] ?? []) : []
}

const deleting = ref<AiProvider | null>(null)
const deleteOpen = ref(false)

type TaskForm = Record<AiTaskName, { providerId: string; model: string }>
const taskForm = ref<TaskForm>(emptyTaskForm())
const taskErrors = ref<Record<string, string>>({})
const taskFormError = ref('')
const savingTasks = ref(false)

function emptyTaskForm(): TaskForm {
  return { explain: { providerId: '', model: '' }, fix: { providerId: '', model: '' }, altText: { providerId: '', model: '' }, summary: { providerId: '', model: '' }, assistant: { providerId: '', model: '' }, review: { providerId: '', model: '' } }
}

function toTaskForm(value: AiSettings): TaskForm {
  const form = emptyTaskForm()
  for (const task of value.tasks) {
    form[task.task] = { providerId: task.providerId ?? '', model: task.model ?? '' }
  }
  return form
}

const providers = computed(() => settings.value?.providers ?? [])

async function load() {
  try {
    settings.value = await api.getAiSettings()
    taskForm.value = toTaskForm(settings.value)
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
    return
  }

  await loadUsage()
}

async function loadUsage() {
  try {
    usage.value = await api.getAiUsage()
    usageFailed.value = false
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      usageFailed.value = true
    }
  }
}

onMounted(load)

function keyLabel(provider: AiProvider): string {
  if (provider.apiKeyUnreadable) {
    return t('ai.providers.keyUnreadable')
  }
  return provider.hasApiKey ? t('ai.providers.keyStored') : t('ai.providers.keyNone')
}

async function test(provider: AiProvider) {
  testing.value = provider.id
  testMessage.value = ''
  try {
    const result = await api.testAiProvider(provider.id)
    testOk.value = result.ok
    if (result.ok && result.models && result.models.length > 0) {
      listedModels.value = { ...listedModels.value, [provider.id]: result.models }
    }
    if (result.ok) {
      testMessage.value =
        result.models && result.models.length > 0
          ? t('ai.providers.testOkModels', { name: provider.name, models: result.models.slice(0, 20).join(', ') })
          : t('ai.providers.testOk', { name: provider.name })
    } else {
      testMessage.value = t('ai.providers.testFailed', { name: provider.name, error: result.error ?? '' })
    }
  } catch (failure) {
    testOk.value = false
    testMessage.value = commonErrorMessage(failure, t, 'ai.providers.testError')
  } finally {
    testing.value = null
    await loadUsage()
  }
}

function askDelete(provider: AiProvider) {
  deleting.value = provider
  deleteOpen.value = true
}

async function deleted() {
  toast.success(t('ai.delete.deleted'))
  testMessage.value = ''
  await load()
  await refreshAiStatus()
}

function taskError(task: AiTaskName, field: 'providerId' | 'model'): string | undefined {
  return taskErrors.value[`${task}.${field}`]
}

function validateTasks(): Record<string, string> {
  const errors: Record<string, string> = {}
  for (const task of aiTasks) {
    const entry = taskForm.value[task]
    if (!entry.providerId) {
      continue
    }
    const model = entry.model.trim()
    if (!model) {
      errors[`${task}.model`] = t('ai.tasks.errors.modelRequired')
    } else if (model.length > modelMaxLength) {
      errors[`${task}.model`] = t('ai.tasks.errors.modelTooLong', { max: modelMaxLength })
    }
  }
  return errors
}

async function focusFirstTaskError() {
  await nextTick()
  for (const task of aiTasks) {
    for (const field of ['providerId', 'model'] as const) {
      if (taskErrors.value[`${task}.${field}`]) {
        document.getElementById(`ai-task-${task}-${field}`)?.focus()
        return
      }
    }
  }
}

async function saveTasks() {
  taskFormError.value = ''
  taskErrors.value = validateTasks()
  if (Object.keys(taskErrors.value).length > 0) {
    await focusFirstTaskError()
    return
  }

  savingTasks.value = true
  try {
    const body: Partial<Record<AiTaskName, { providerId: string; model: string } | null>> = {}
    for (const task of aiTasks) {
      const entry = taskForm.value[task]
      body[task] = entry.providerId ? { providerId: entry.providerId, model: entry.model.trim() } : null
    }
    settings.value = await api.setAiTasks(body)
    taskForm.value = toTaskForm(settings.value)
    toast.success(t('ai.tasks.saved'))
    await refreshAiStatus()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      const errors: Record<string, string> = {}
      for (const key of Object.keys(failure.fields)) {
        if (key.endsWith('.providerId')) {
          errors[key] = t('ai.tasks.errors.providerRequired')
        } else if (key.endsWith('.model')) {
          errors[key] = t('ai.tasks.errors.modelRequired')
        }
      }
      taskErrors.value = errors
      if (Object.keys(errors).length === 0) {
        taskFormError.value = t('ai.tasks.failed')
      }
      await focusFirstTaskError()
    } else {
      taskFormError.value = commonErrorMessage(failure, t, 'ai.tasks.failed')
    }
  } finally {
    savingTasks.value = false
  }
}

function taskName(task: AiTaskName | null): string {
  return task ? t(`ai.task.${task}`) : t('ai.usage.connectionTest')
}

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('ai.title') }}</PageHeading>

    <div class="text-muted-foreground grid max-w-prose gap-2">
      <p>{{ t('ai.intro') }}</p>
      <p>{{ t('ai.privacy') }}</p>
    </div>

    <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
      <AlertDescription>{{ t('ai.loadFailed') }}</AlertDescription>
    </Alert>

    <template v-else>
      <section aria-labelledby="ai-providers-heading">
        <Card>
          <CardHeader class="flex flex-wrap items-center justify-between gap-3">
            <CardTitle id="ai-providers-heading" as="h2" class="text-lg font-semibold">{{ t('ai.providers.title') }}</CardTitle>
            <Button as-child size="sm">
              <RouterLink :to="{ name: 'ai-provider-new' }" data-testid="add-provider">
                <PlusIcon aria-hidden="true" />
                {{ t('ai.providers.add') }}
              </RouterLink>
            </Button>
          </CardHeader>
          <CardContent class="grid gap-4">
            <p v-if="providers.length === 0" class="text-muted-foreground">{{ t('ai.providers.empty') }}</p>
            <Table v-else :label="t('ai.providers.listLabel')">
              <TableHeader>
                <TableRow>
                  <TableHead scope="col">{{ t('ai.providers.name') }}</TableHead>
                  <TableHead scope="col" class="hidden sm:table-cell">{{ t('ai.providers.kind') }}</TableHead>
                  <TableHead scope="col" class="hidden md:table-cell">{{ t('ai.providers.baseUrl') }}</TableHead>
                  <TableHead scope="col">{{ t('ai.providers.key') }}</TableHead>
                  <TableHead scope="col" class="text-right">{{ t('ai.providers.actions') }}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow v-for="provider in providers" :key="provider.id" :data-provider="provider.id">
                  <TableCell class="font-medium whitespace-normal">
                    {{ provider.name }}
                    <span class="text-muted-foreground block text-xs font-normal sm:hidden">{{ t(`ai.kind.${provider.kind}`) }}</span>
                  </TableCell>
                  <TableCell class="hidden sm:table-cell">{{ t(`ai.kind.${provider.kind}`) }}</TableCell>
                  <TableCell class="hidden max-w-64 break-all whitespace-normal md:table-cell">{{ provider.baseUrl }}</TableCell>
                  <TableCell class="whitespace-normal" :class="provider.apiKeyUnreadable ? 'text-destructive font-medium' : ''">
                    {{ keyLabel(provider) }}
                  </TableCell>
                  <TableCell>
                    <div class="flex flex-wrap justify-end gap-1 sm:flex-nowrap">
                      <Button
                        type="button"
                        variant="outline"
                        size="icon"
                        :aria-label="testing === provider.id ? t('ai.providers.testing', { name: provider.name }) : t('ai.providers.test', { name: provider.name })"
                        :title="t('ai.providers.test', { name: provider.name })"
                        :disabled="testing !== null"
                        data-testid="test-provider"
                        @click="test(provider)"
                      >
                        <PlugZapIcon aria-hidden="true" />
                      </Button>
                      <Button as-child variant="outline" size="icon">
                        <RouterLink
                          :to="{ name: 'ai-provider-edit', params: { id: provider.id } }"
                          :aria-label="t('ai.providers.edit', { name: provider.name })"
                          :title="t('ai.providers.edit', { name: provider.name })"
                        >
                          <PencilIcon aria-hidden="true" />
                        </RouterLink>
                      </Button>
                      <Button
                        type="button"
                        variant="outline"
                        size="icon"
                        :aria-label="t('ai.providers.delete', { name: provider.name })"
                        :title="t('ai.providers.delete', { name: provider.name })"
                        data-testid="delete-provider"
                        @click="askDelete(provider)"
                      >
                        <Trash2Icon aria-hidden="true" />
                      </Button>
                    </div>
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>
            <div role="status" aria-live="polite" data-testid="test-result">
              <p
                v-if="testMessage"
                class="rounded-md border px-3 py-2 text-sm break-words"
                :class="testOk ? 'border-border' : 'border-destructive text-destructive'"
              >
                {{ testMessage }}
              </p>
            </div>
          </CardContent>
        </Card>
      </section>

      <section aria-labelledby="ai-tasks-heading">
        <Card>
          <CardHeader>
            <CardTitle id="ai-tasks-heading" as="h2" class="text-lg font-semibold">{{ t('ai.tasks.title') }}</CardTitle>
            <CardDescription>{{ providers.length === 0 ? t('ai.tasks.noProviders') : t('ai.tasks.hint') }}</CardDescription>
          </CardHeader>
          <CardContent>
            <form v-if="providers.length > 0" class="grid gap-6" novalidate @submit.prevent="saveTasks">
              <Alert v-if="taskFormError" variant="destructive" role="alert">
                <AlertDescription>{{ taskFormError }}</AlertDescription>
              </Alert>
              <FieldGroup>
                <FieldSet v-for="task in aiTasks" :key="task" :aria-describedby="`ai-task-${task}-hint`" class="gap-3">
                  <FieldLegend class="mb-0">{{ t(`ai.task.${task}`) }}</FieldLegend>
                  <FieldDescription :id="`ai-task-${task}-hint`">{{ t(`ai.task.${task}Hint`) }}</FieldDescription>
                  <div class="grid gap-4 sm:grid-cols-2">
                    <FormField :id="`ai-task-${task}-providerId`" v-slot="field" :label="t('ai.tasks.provider')" :error="taskError(task, 'providerId')">
                      <select v-bind="field" v-model="taskForm[task].providerId" :class="selectClass">
                        <option value="">{{ t('ai.tasks.off') }}</option>
                        <option v-for="provider in providers" :key="provider.id" :value="provider.id">{{ provider.name }}</option>
                      </select>
                    </FormField>
                    <FormField
                      :id="`ai-task-${task}-model`"
                      v-slot="field"
                      :label="t('ai.tasks.model')"
                      :hint="suggestions(task).length > 0 ? t('ai.tasks.modelSuggested') : t('ai.tasks.modelHint')"
                      :error="taskError(task, 'model')"
                    >
                      <!-- The listed models are suggestions; any other id can still be typed. -->
                      <Input
                        v-bind="field"
                        v-model="taskForm[task].model"
                        :disabled="!taskForm[task].providerId"
                        :list="suggestions(task).length > 0 ? `ai-task-${task}-models` : undefined"
                        autocomplete="off"
                        spellcheck="false"
                        autocapitalize="off"
                        class="h-9"
                        :data-testid="`ai-task-${task}-model`"
                      />
                      <datalist v-if="suggestions(task).length > 0" :id="`ai-task-${task}-models`">
                        <option v-for="model in suggestions(task)" :key="model" :value="model" />
                      </datalist>
                    </FormField>
                  </div>
                </FieldSet>
              </FieldGroup>
              <div>
                <Button type="submit" :disabled="savingTasks">{{ savingTasks ? t('ai.tasks.saving') : t('ai.tasks.save') }}</Button>
              </div>
            </form>
          </CardContent>
        </Card>
      </section>

      <AssistantSettingsCard />

      <AiReviewSettingsCard />

      <section aria-labelledby="ai-usage-heading">
        <Card>
          <CardHeader>
            <CardTitle id="ai-usage-heading" as="h2" class="text-lg font-semibold">{{ t('ai.usage.title') }}</CardTitle>
          </CardHeader>
          <CardContent>
            <p v-if="usageFailed" class="text-destructive">{{ t('ai.usage.loadFailed') }}</p>
            <p v-else-if="!usage || usage.totals.length === 0" class="text-muted-foreground">{{ t('ai.usage.empty') }}</p>
            <Table v-else :label="t('ai.usage.listLabel')">
              <TableHeader>
                <TableRow>
                  <TableHead scope="col" class="whitespace-normal">{{ t('ai.usage.provider') }}</TableHead>
                  <TableHead scope="col" class="whitespace-normal">{{ t('ai.usage.task') }}</TableHead>
                  <TableHead scope="col" class="hidden whitespace-normal md:table-cell">{{ t('ai.usage.model') }}</TableHead>
                  <TableHead scope="col" class="hidden text-right whitespace-normal sm:table-cell">{{ t('ai.usage.requests') }}</TableHead>
                  <TableHead scope="col" class="hidden text-right whitespace-normal sm:table-cell">{{ t('ai.usage.failures') }}</TableHead>
                  <TableHead scope="col" class="hidden text-right whitespace-normal sm:table-cell">{{ t('ai.usage.inputTokens') }}</TableHead>
                  <TableHead scope="col" class="hidden text-right whitespace-normal sm:table-cell">{{ t('ai.usage.outputTokens') }}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow v-for="(row, index) in usage.totals" :key="index">
                  <TableCell class="whitespace-normal">{{ row.providerName }}</TableCell>
                  <TableCell class="whitespace-normal">
                    {{ taskName(row.task) }}
                    <span v-if="row.model" class="text-muted-foreground block text-xs break-all md:hidden">{{ row.model }}</span>
                    <!-- At narrow widths the counts follow here, so the table never scrolls sideways. -->
                    <span class="block text-xs tabular-nums sm:hidden">{{ t('ai.usage.requestsInline', { value: n(row.requests) }) }}</span>
                    <span class="block text-xs tabular-nums sm:hidden">{{ t('ai.usage.failuresInline', { value: n(row.failures) }) }}</span>
                  </TableCell>
                  <TableCell class="hidden break-all whitespace-normal md:table-cell">{{ row.model }}</TableCell>
                  <TableCell class="hidden text-right tabular-nums sm:table-cell">{{ n(row.requests) }}</TableCell>
                  <TableCell class="hidden text-right tabular-nums sm:table-cell">{{ n(row.failures) }}</TableCell>
                  <TableCell class="hidden text-right tabular-nums sm:table-cell">{{ n(row.inputTokens) }}</TableCell>
                  <TableCell class="hidden text-right tabular-nums sm:table-cell">{{ n(row.outputTokens) }}</TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      </section>
    </template>

    <DeleteAiProviderDialog v-if="deleting" v-model:open="deleteOpen" :provider="deleting" @deleted="deleted" />
  </div>
</template>
