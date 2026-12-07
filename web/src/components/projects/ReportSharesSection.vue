<script setup lang="ts">
import { LinkIcon } from '@lucide/vue'
import { nextTick, onMounted, ref } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, NotFoundError, UnauthorizedError, type ReportShare } from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { locales } from '@/i18n'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

/** The project's read-only links to reports that still work: who made them, when, and how often they were opened. */
const props = defineProps<{ projectId: string }>()

const { t, d } = useLocaleFormats()

const shares = ref<ReportShare[] | null>(null)
const enabled = ref(true)
const loadFailed = ref(false)
const announcement = ref('')

function languageName(code: string): string {
  return locales.find((locale) => locale.code === code)?.name ?? code
}

function when(value: string): string {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

function label(share: ReportShare): string {
  return t('reports.shares.label', {
    kind: t(`reports.shares.kind.${share.kind}`),
    title: share.title,
    language: languageName(share.language),
    date: when(share.reportCreatedAt),
  })
}

async function load() {
  try {
    const list = await api.listReportShares(props.projectId)
    shares.value = list.items
    enabled.value = list.enabled
    loadFailed.value = false
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }
}

onMounted(load)

const revoking = ref<ReportShare | null>(null)
const revokeOpen = ref(false)
const revokeError = ref('')
const busy = ref(false)

function askRevoke(share: ReportShare) {
  revoking.value = share
  revokeError.value = ''
  revokeOpen.value = true
}

async function revoke() {
  const share = revoking.value
  if (!share) {
    return
  }
  busy.value = true
  revokeError.value = ''
  try {
    await api.revokeReportShare(share.id)
  } catch (failure) {
    if (!(failure instanceof NotFoundError)) {
      revokeError.value = commonErrorMessage(failure, t, 'reports.shares.revokeFailed')
      busy.value = false
      return
    }
  }
  busy.value = false
  revokeOpen.value = false
  shares.value = (shares.value ?? []).filter((item) => item.id !== share.id)
  announcement.value = t('reports.shares.revoked')
  // The button that opened the dialog is gone; keep focus in the section.
  await nextTick()
  document.getElementById('report-shares-heading')?.focus()
}
</script>

<template>
  <section aria-labelledby="report-shares-heading" data-testid="report-shares">
    <Card>
      <CardHeader>
        <CardTitle id="report-shares-heading" as="h2" tabindex="-1" class="text-lg font-semibold outline-hidden">
          {{ t('reports.shares.heading') }}
        </CardTitle>
        <CardDescription class="max-w-3xl">{{ t('reports.shares.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-3">
        <p class="sr-only" role="status">{{ announcement }}</p>
        <Alert v-if="!enabled" data-testid="report-shares-disabled">
          <AlertDescription>{{ t('reports.shares.disabled') }}</AlertDescription>
        </Alert>
        <p v-if="loadFailed" class="text-destructive text-sm">{{ t('reports.shares.loadFailed') }}</p>
        <p v-else-if="shares && shares.length === 0" class="text-muted-foreground text-sm">{{ t('reports.shares.empty') }}</p>
        <ul v-else-if="shares" class="grid gap-3" :aria-label="t('reports.shares.listLabel')">
          <li v-for="share in shares" :key="share.id" class="grid gap-2 border-t pt-3 text-sm first:border-t-0 first:pt-0" data-testid="report-share">
            <p class="flex items-start gap-2 font-medium">
              <LinkIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
              <span class="break-all">{{ label(share) }}</span>
            </p>
            <dl class="grid gap-x-4 gap-y-1 sm:grid-cols-[max-content_1fr]">
              <dt class="text-muted-foreground">{{ t('reports.shares.createdBy') }}</dt>
              <dd class="break-all">{{ share.createdBy ?? t('reports.shares.deletedUser') }}, {{ when(share.createdAt) }}</dd>
              <dt class="text-muted-foreground">{{ t('reports.shares.expires') }}</dt>
              <dd>{{ when(share.expiresAt) }}</dd>
              <dt class="text-muted-foreground">{{ t('reports.shares.lastOpened') }}</dt>
              <dd>{{ share.lastAccessedAt ? when(share.lastAccessedAt) : t('reports.shares.never') }}</dd>
              <dt class="text-muted-foreground">{{ t('reports.shares.opened') }}</dt>
              <dd>{{ t('reports.shares.openedCount', share.accessCount) }}</dd>
              <dt class="text-muted-foreground">{{ t('reports.shares.password') }}</dt>
              <dd>{{ share.hasPassword ? t('reports.shares.passwordYes') : t('reports.shares.passwordNo') }}</dd>
            </dl>
            <p v-if="hasRole('member')">
              <Button type="button" variant="outline" size="sm" :data-testid="`revoke-share-${share.id}`" @click="askRevoke(share)">
                {{ t('reports.shares.revoke') }}
                <span class="sr-only">{{ label(share) }}</span>
              </Button>
            </p>
          </li>
        </ul>
      </CardContent>
    </Card>

    <Dialog v-model:open="revokeOpen">
      <DialogContent class="sm:max-w-md" role="alertdialog" data-testid="revoke-share-dialog">
        <DialogHeader>
          <DialogTitle>{{ t('reports.shares.revokeTitle') }}</DialogTitle>
          <DialogDescription class="break-all">{{ t('reports.shares.revokeBody', { report: revoking ? label(revoking) : '' }) }}</DialogDescription>
        </DialogHeader>
        <Alert v-if="revokeError" variant="destructive" role="alert">
          <AlertDescription>{{ revokeError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="revokeOpen = false">{{ t('common.cancel') }}</Button>
          <Button type="button" variant="destructive" :disabled="busy" data-testid="revoke-share-confirm" @click="revoke">
            {{ t('reports.shares.revokeConfirm') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </section>
</template>
