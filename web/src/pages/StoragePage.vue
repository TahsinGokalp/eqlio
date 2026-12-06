<script setup lang="ts">
import { createReusableTemplate } from '@vueuse/core'
import { computed, nextTick, onMounted, ref } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import {
  api,
  UnauthorizedError,
  ValidationError,
  type CleanupCounts,
  type CleanupRecord,
  type ProjectStorage,
  type Retention,
  type Storage,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { commonErrorMessage } from '@/lib/errors'

const { t, d, n } = useLocaleFormats()

/** The actions of a project row: in their own column on wide screens, under the name on narrow ones. */
const [DefineActions, ReuseActions] = createReusableTemplate<{ project: ProjectStorage }>()

const storage = ref<Storage | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

async function load() {
  try {
    storage.value = await api.getStorage()
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

onMounted(async () => {
  await load()
  if (storage.value) {
    setFields(rule.value, storage.value.retention)
  }
})

/** A rule as typed: empty text is no limit. */
interface RuleFields {
  keepScans: string
  keepDays: string
  keepScansError: string
  keepDaysError: string
}

function emptyFields(): RuleFields {
  return { keepScans: '', keepDays: '', keepScansError: '', keepDaysError: '' }
}

function setFields(fields: RuleFields, retention: Retention | null) {
  fields.keepScans = retention?.keepScans?.toString() ?? ''
  fields.keepDays = retention?.keepDays?.toString() ?? ''
  fields.keepScansError = ''
  fields.keepDaysError = ''
}

function parseLimit(text: string, max: number): number | null | undefined {
  const value = text.trim()
  if (value === '') {
    return null
  }
  return /^\d+$/.test(value) && Number(value) >= 1 && Number(value) <= max ? Number(value) : undefined
}

/** Checks the fields; returns the rule, or null after showing the errors. */
function readFields(fields: RuleFields): Retention | null {
  const keepScans = parseLimit(fields.keepScans, 10000)
  const keepDays = parseLimit(fields.keepDays, 36500)
  fields.keepScansError = keepScans === undefined ? t('storage.rule.keepScansInvalid', { max: n(10000) }) : ''
  fields.keepDaysError = keepDays === undefined ? t('storage.rule.keepDaysInvalid', { max: n(36500) }) : ''
  return keepScans === undefined || keepDays === undefined ? null : { keepScans, keepDays }
}

function showServerErrors(fields: RuleFields, failure: ValidationError) {
  if (failure.has('keepScans')) {
    fields.keepScansError = t('storage.rule.keepScansInvalid', { max: n(10000) })
  }
  if (failure.has('keepDays')) {
    fields.keepDaysError = t('storage.rule.keepDaysInvalid', { max: n(36500) })
  }
}

async function focusFirstError(fields: RuleFields, prefix: string) {
  await nextTick()
  document.getElementById(fields.keepScansError ? `${prefix}-keep-scans` : `${prefix}-keep-days`)?.focus()
}

function ruleText(retention: Retention | null): string {
  if (!retention || (retention.keepScans === null && retention.keepDays === null)) {
    return t('storage.rule.unlimited')
  }
  const parts = []
  if (retention.keepScans !== null) {
    parts.push(t('storage.rule.latestScans', { count: n(retention.keepScans) }, retention.keepScans))
  }
  if (retention.keepDays !== null) {
    parts.push(t('storage.rule.lastDays', { count: n(retention.keepDays) }, retention.keepDays))
  }
  return parts.join(t('storage.rule.and'))
}

// The installation's rule.
const rule = ref<RuleFields>(emptyFields())
const ruleError = ref('')
const savingRule = ref(false)

async function saveRule() {
  ruleError.value = ''
  const retention = readFields(rule.value)
  if (!retention) {
    await focusFirstError(rule.value, 'retention')
    return
  }

  savingRule.value = true
  try {
    const saved = await api.updateRetention(retention)
    setFields(rule.value, saved)
    toast.success(t('storage.rule.saved'))
    await load()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      showServerErrors(rule.value, failure)
      await focusFirstError(rule.value, 'retention')
    } else {
      ruleError.value = commonErrorMessage(failure, t, 'storage.rule.saveFailed')
    }
  } finally {
    savingRule.value = false
  }
}

const cleaning = ref(false)

async function cleanUp() {
  cleaning.value = true
  try {
    const counts = await api.cleanUpNow()
    toast.success(counts.scans === 0 ? t('storage.cleanUp.nothing') : t('storage.cleanUp.done', { removed: removedText(counts) }))
    await load()
  } catch (failure) {
    toast.error(commonErrorMessage(failure, t, 'storage.cleanUp.failed'))
  } finally {
    cleaning.value = false
  }
}

// A project's own rule.
const editing = ref<ProjectStorage | null>(null)
const editOpen = ref(false)
const editMode = ref<'installation' | 'own'>('installation')
const editFields = ref<RuleFields>(emptyFields())
const editError = ref('')
const editBusy = ref(false)

const modeOptions = computed(() => [
  { value: 'installation', label: t('storage.project.followInstallation') },
  { value: 'own', label: t('storage.project.own') },
])

function askEdit(project: ProjectStorage) {
  editing.value = project
  editMode.value = project.retention ? 'own' : 'installation'
  setFields(editFields.value, project.retention)
  editError.value = ''
  editOpen.value = true
}

async function saveEdit() {
  const project = editing.value
  if (!project) {
    return
  }

  editError.value = ''
  let retention: Retention | null = null
  if (editMode.value === 'own') {
    retention = readFields(editFields.value)
    if (!retention) {
      await focusFirstError(editFields.value, 'project-retention')
      return
    }
  }

  editBusy.value = true
  try {
    await api.updateProjectRetention(project.id, retention)
    editOpen.value = false
    toast.success(t('storage.project.saved', { name: project.name }))
    await load()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      showServerErrors(editFields.value, failure)
      await focusFirstError(editFields.value, 'project-retention')
    } else {
      editError.value = commonErrorMessage(failure, t, 'storage.rule.saveFailed')
    }
  } finally {
    editBusy.value = false
  }
}

// Deleting all scan data of a project.
const deleting = ref<ProjectStorage | null>(null)
const deleteOpen = ref(false)
const deleteError = ref('')
const deleteBusy = ref(false)

function askDelete(project: ProjectStorage) {
  deleting.value = project
  deleteError.value = ''
  deleteOpen.value = true
}

async function confirmDelete() {
  const project = deleting.value
  if (!project) {
    return
  }

  deleteError.value = ''
  deleteBusy.value = true
  try {
    const counts = await api.deleteProjectScans(project.id)
    deleteOpen.value = false
    toast.success(
      counts.scans === 0
        ? t('storage.delete.nothing', { name: project.name })
        : t('storage.delete.done', { name: project.name, removed: removedText(counts) }),
    )
    await load()
  } catch (failure) {
    deleteError.value = commonErrorMessage(failure, t, 'storage.delete.failed')
  } finally {
    deleteBusy.value = false
  }
}

function bytes(value: number): string {
  if (value >= 1024 * 1024 * 1024) {
    return t('storage.gigabytes', { size: n(value / 1024 / 1024 / 1024, { maximumFractionDigits: 1 }) })
  }
  if (value >= 1024 * 1024) {
    return t('storage.megabytes', { size: n(value / 1024 / 1024, { maximumFractionDigits: 1 }) })
  }
  return t('storage.kilobytes', { size: n(value === 0 ? 0 : Math.max(1, Math.round(value / 1024))) })
}

function removedText(counts: CleanupCounts): string {
  return t('storage.removed', {
    scans: t('storage.counts.scans', { count: n(counts.scans) }, counts.scans),
    findings: t('storage.counts.findings', { count: n(counts.findings) }, counts.findings),
    files: t('storage.counts.files', { count: n(counts.files) }, counts.files),
    size: bytes(counts.bytes),
  })
}

function recordText(record: CleanupRecord): string {
  return t(`storage.cleanups.kinds.${record.kind}`, { project: record.projectName ?? t('storage.cleanups.deletedProject') })
}

function scanCount(project: ProjectStorage): string {
  const scans = t('storage.counts.scans', { count: n(project.scans) }, project.scans)
  return project.prunedScans === 0 ? scans : t('storage.usage.scanCount', { scans, pruned: n(project.prunedScans) })
}

function formatDate(value: string): string {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}
</script>

<template>
  <DefineActions v-slot="{ project }">
    <div class="flex flex-col items-start gap-2 sm:flex-row sm:flex-wrap">
      <Button
        type="button"
        variant="outline"
        size="sm"
        :aria-label="t('storage.project.editOf', { name: project.name })"
        data-testid="edit-retention"
        @click="askEdit(project)"
      >
        {{ t('storage.project.edit') }}
      </Button>
      <Button
        type="button"
        variant="destructive"
        size="sm"
        :disabled="project.scans === 0"
        :aria-label="t('storage.delete.buttonOf', { name: project.name })"
        data-testid="delete-project-scans"
        @click="askDelete(project)"
      >
        {{ t('storage.delete.button') }}
      </Button>
    </div>
  </DefineActions>

  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('storage.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-prose">{{ t('storage.intro') }}</p>

    <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
      <AlertDescription>{{ t('storage.loadFailed') }}</AlertDescription>
    </Alert>

    <template v-else-if="storage">
      <section aria-labelledby="retention-heading">
        <Card>
          <CardHeader>
            <CardTitle id="retention-heading" as="h2" class="text-lg font-semibold">{{ t('storage.rule.title') }}</CardTitle>
            <CardDescription>{{ t('storage.rule.hint') }}</CardDescription>
          </CardHeader>
          <CardContent class="grid gap-4">
            <ul class="text-muted-foreground grid max-w-prose list-disc gap-1 ps-5 text-sm">
              <li>{{ t('storage.rule.removed') }}</li>
              <li>{{ t('storage.rule.kept') }}</li>
              <li>{{ t('storage.rule.exempt') }}</li>
              <li>{{ t('storage.rule.nightly') }}</li>
            </ul>
            <form class="grid max-w-xl gap-4" novalidate data-testid="retention-form" @submit.prevent="saveRule">
              <Alert v-if="ruleError" variant="destructive" role="alert">
                <AlertDescription>{{ ruleError }}</AlertDescription>
              </Alert>
              <div class="grid gap-4 sm:grid-cols-2">
                <FormField
                  id="retention-keep-scans"
                  v-slot="field"
                  :label="t('storage.rule.keepScans')"
                  :hint="t('storage.rule.emptyHint')"
                  :error="rule.keepScansError"
                >
                  <Input v-bind="field" v-model="rule.keepScans" inputmode="numeric" autocomplete="off" class="h-9" />
                </FormField>
                <FormField
                  id="retention-keep-days"
                  v-slot="field"
                  :label="t('storage.rule.keepDays')"
                  :hint="t('storage.rule.emptyHint')"
                  :error="rule.keepDaysError"
                >
                  <Input v-bind="field" v-model="rule.keepDays" inputmode="numeric" autocomplete="off" class="h-9" />
                </FormField>
              </div>
              <p class="text-sm" data-testid="retention-current">{{ t('storage.rule.current', { rule: ruleText(storage.retention) }) }}</p>
              <div class="flex flex-wrap gap-2">
                <Button type="submit" :disabled="savingRule" data-testid="retention-save">
                  {{ savingRule ? t('storage.rule.saving') : t('storage.rule.save') }}
                </Button>
                <Button type="button" variant="outline" :disabled="cleaning" data-testid="clean-up-now" @click="cleanUp">
                  {{ cleaning ? t('storage.cleanUp.running') : t('storage.cleanUp.button') }}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      </section>

      <section aria-labelledby="usage-heading">
        <Card>
          <CardHeader>
            <CardTitle id="usage-heading" as="h2" class="text-lg font-semibold">{{ t('storage.usage.title') }}</CardTitle>
            <CardDescription>{{ t('storage.usage.hint') }}</CardDescription>
          </CardHeader>
          <CardContent class="grid gap-4">
            <dl class="grid gap-3 sm:grid-cols-2" data-testid="storage-totals">
              <div>
                <dt class="text-muted-foreground text-sm">{{ t('storage.usage.database') }}</dt>
                <dd class="text-lg font-semibold">{{ bytes(storage.databaseBytes) }}</dd>
              </div>
              <div>
                <dt class="text-muted-foreground text-sm">{{ t('storage.usage.files') }}</dt>
                <dd class="text-lg font-semibold">
                  {{ bytes(storage.fileBytes) }}
                  <span class="text-muted-foreground text-sm font-normal">{{ t('storage.counts.files', { count: n(storage.files) }, storage.files) }}</span>
                </dd>
              </div>
            </dl>
            <p v-if="storage.projects.length === 0" class="text-muted-foreground">{{ t('storage.usage.empty') }}</p>
            <Table v-else :label="t('storage.usage.label')">
              <TableHeader>
                <TableRow>
                  <TableHead scope="col">{{ t('storage.usage.project') }}</TableHead>
                  <TableHead scope="col" class="hidden md:table-cell">{{ t('storage.usage.rule') }}</TableHead>
                  <TableHead scope="col" class="hidden lg:table-cell">{{ t('storage.usage.scans') }}</TableHead>
                  <TableHead scope="col" class="hidden sm:table-cell">{{ t('storage.usage.databaseColumn') }}</TableHead>
                  <TableHead scope="col" class="hidden sm:table-cell">{{ t('storage.usage.filesColumn') }}</TableHead>
                  <TableHead scope="col" class="hidden sm:table-cell">{{ t('storage.usage.actions') }}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow v-for="project in storage.projects" :key="project.id" :data-project="project.name" data-testid="storage-project">
                  <TableHead scope="row" class="font-medium break-words whitespace-normal">
                    <RouterLink :to="{ name: 'project', params: { id: project.id } }" class="inline-flex min-h-6 items-center underline-offset-4 hover:underline">{{ project.name }}</RouterLink>
                    <span class="text-muted-foreground block text-xs font-normal md:hidden">{{
                      project.retention ? ruleText(project.retention) : t('storage.usage.followsInstallation')
                    }}</span>
                    <span class="text-muted-foreground block text-xs font-normal lg:hidden">{{
                      scanCount(project)
                    }}</span>
                    <span class="text-muted-foreground block text-xs font-normal sm:hidden">
                      {{ t('storage.usage.narrowSizes', { database: bytes(project.databaseBytes), files: bytes(project.fileBytes) }) }}
                    </span>
                    <span class="mt-2 block font-normal sm:hidden"><ReuseActions :project="project" /></span>
                  </TableHead>
                  <TableCell class="hidden whitespace-normal md:table-cell" data-testid="project-rule">
                    {{ project.retention ? ruleText(project.retention) : t('storage.usage.followsInstallation') }}
                  </TableCell>
                  <TableCell class="hidden whitespace-normal lg:table-cell">
                    {{ scanCount(project) }}
                  </TableCell>
                  <TableCell class="hidden whitespace-normal sm:table-cell" data-testid="project-database">{{ bytes(project.databaseBytes) }}</TableCell>
                  <TableCell class="hidden whitespace-normal sm:table-cell" data-testid="project-files">
                    {{ bytes(project.fileBytes) }}
                    <span class="text-muted-foreground block text-xs">{{ t('storage.counts.files', { count: n(project.files) }, project.files) }}</span>
                  </TableCell>
                  <TableCell class="hidden whitespace-normal sm:table-cell"><ReuseActions :project="project" /></TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      </section>

      <section aria-labelledby="cleanups-heading">
        <Card>
          <CardHeader>
            <CardTitle id="cleanups-heading" as="h2" class="text-lg font-semibold">{{ t('storage.cleanups.title') }}</CardTitle>
            <CardDescription>{{ t('storage.cleanups.hint') }}</CardDescription>
          </CardHeader>
          <CardContent>
            <p v-if="storage.cleanups.length === 0" class="text-muted-foreground">{{ t('storage.cleanups.empty') }}</p>
            <Table v-else :label="t('storage.cleanups.label')">
              <TableHeader>
                <TableRow>
                  <TableHead scope="col">{{ t('storage.cleanups.at') }}</TableHead>
                  <TableHead scope="col">{{ t('storage.cleanups.what') }}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow v-for="record in storage.cleanups" :key="record.id" data-testid="cleanup-record">
                  <TableCell class="whitespace-normal">{{ formatDate(record.at) }}</TableCell>
                  <TableCell class="whitespace-normal">
                    {{ recordText(record) }}
                    <span class="text-muted-foreground block text-xs">{{ removedText(record) }}</span>
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      </section>
    </template>

    <Dialog v-model:open="editOpen">
      <DialogContent v-if="editing" class="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{{ t('storage.project.title', { name: editing.name }) }}</DialogTitle>
          <DialogDescription>{{ t('storage.project.hint', { rule: storage ? ruleText(storage.retention) : '' }) }}</DialogDescription>
        </DialogHeader>
        <form id="project-retention-form" class="grid gap-4" novalidate @submit.prevent="saveEdit">
          <Alert v-if="editError" variant="destructive" role="alert">
            <AlertDescription>{{ editError }}</AlertDescription>
          </Alert>
          <ChoiceGroup id="project-retention-mode" v-model="editMode" type="radio" :legend="t('storage.project.legend')" :options="modeOptions" />
          <template v-if="editMode === 'own'">
            <FormField
              id="project-retention-keep-scans"
              v-slot="field"
              :label="t('storage.rule.keepScans')"
              :hint="t('storage.rule.emptyHint')"
              :error="editFields.keepScansError"
            >
              <Input v-bind="field" v-model="editFields.keepScans" inputmode="numeric" autocomplete="off" class="h-9" />
            </FormField>
            <FormField
              id="project-retention-keep-days"
              v-slot="field"
              :label="t('storage.rule.keepDays')"
              :hint="t('storage.rule.emptyHint')"
              :error="editFields.keepDaysError"
            >
              <Input v-bind="field" v-model="editFields.keepDays" inputmode="numeric" autocomplete="off" class="h-9" />
            </FormField>
          </template>
        </form>
        <DialogFooter>
          <Button type="button" variant="outline" @click="editOpen = false">{{ t('common.cancel') }}</Button>
          <Button type="submit" form="project-retention-form" :disabled="editBusy" data-testid="project-retention-save">
            {{ editBusy ? t('storage.rule.saving') : t('storage.rule.save') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>

    <Dialog v-model:open="deleteOpen">
      <DialogContent v-if="deleting" class="sm:max-w-md" role="alertdialog">
        <DialogHeader>
          <DialogTitle>{{ t('storage.delete.title', { name: deleting.name }) }}</DialogTitle>
          <DialogDescription>{{ t('storage.delete.body', { count: n(deleting.scans) }) }}</DialogDescription>
        </DialogHeader>
        <Alert v-if="deleteError" variant="destructive" role="alert">
          <AlertDescription>{{ deleteError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('common.cancel') }}</Button>
          <Button type="button" variant="destructive" :disabled="deleteBusy" data-testid="delete-project-scans-confirm" @click="confirmDelete">
            {{ deleteBusy ? t('storage.delete.deleting') : t('storage.delete.confirm') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </div>
</template>
