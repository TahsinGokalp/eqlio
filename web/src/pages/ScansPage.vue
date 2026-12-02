<script setup lang="ts">
import { computed, nextTick, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import { api, UnauthorizedError, ValidationError, type ScanSummary } from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { usePolling } from '@/composables/usePolling'
import { commonErrorMessage } from '@/lib/errors'

const { t, d } = useI18n()
const router = useRouter()

const url = ref('')
const submitting = ref(false)
const formError = ref('')
const scans = ref<ScanSummary[] | null>(null)
const loadFailed = ref(false)

const hasActiveScans = computed(() =>
  (scans.value ?? []).some((scan) => scan.status === 'pending' || scan.status === 'running'),
)

usePolling(async () => {
  try {
    scans.value = await api.listScans()
    loadFailed.value = false
  } catch (error) {
    if (!(error instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }

  return hasActiveScans.value ? 2000 : 15000
})

async function submit() {
  formError.value = ''
  submitting.value = true

  try {
    const scan = await api.createScan(url.value.trim())
    url.value = ''
    toast.success(t('scans.form.started'))
    await router.push({ name: 'scan', params: { id: scan.id } })
  } catch (error) {
    formError.value =
      error instanceof ValidationError ? t('scans.form.invalidUrl') : commonErrorMessage(error, t, 'scans.form.failedToStart')
    await nextTick()
    document.getElementById('scan-url')?.focus()
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('scans.title') }}</PageHeading>

    <section aria-labelledby="scan-form-heading">
    <Card>
      <CardHeader>
        <CardTitle id="scan-form-heading" as="h2" class="text-lg font-semibold">{{ t('scans.form.heading') }}</CardTitle>
      </CardHeader>
      <CardContent>
        <form class="grid gap-4" novalidate @submit.prevent="submit">
          <FormField
            id="scan-url"
            v-slot="field"
            :label="t('scans.form.urlLabel')"
            :hint="t('scans.form.urlHint')"
            :error="formError"
          >
            <Input v-bind="field" v-model="url" type="url" inputmode="url" autocomplete="url" required class="h-9" />
          </FormField>
          <Button type="submit" size="lg" class="w-full sm:w-fit" :disabled="submitting">
            {{ submitting ? t('scans.form.submitting') : t('scans.form.submit') }}
          </Button>
        </form>
      </CardContent>
    </Card>
    </section>

    <section class="grid grid-cols-1 gap-3">
      <h2 id="scans-heading" class="text-lg font-semibold">{{ t('scans.list.heading') }}</h2>

      <Alert v-if="loadFailed" variant="destructive">
        <AlertDescription>{{ t('scans.list.loadFailed') }}</AlertDescription>
      </Alert>

      <p v-if="scans === null && !loadFailed" class="text-muted-foreground">{{ t('common.loading') }}</p>
      <p v-else-if="scans?.length === 0" class="text-muted-foreground">{{ t('scans.list.empty') }}</p>

      <div v-else-if="scans" class="rounded-xl border">
        <Table :label="t('scans.list.heading')">
          <TableHeader>
            <TableRow>
              <TableHead scope="col">{{ t('scans.list.page') }}</TableHead>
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
                <span class="text-muted-foreground block text-xs sm:hidden">
                  {{ d(new Date(scan.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}
                </span>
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
    </section>
  </div>
</template>
