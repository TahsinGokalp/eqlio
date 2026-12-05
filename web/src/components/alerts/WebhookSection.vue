<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import {
  api,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  webhookEvents,
  webhookKinds,
  type Webhook,
  type WebhookDelivery,
  type WebhookEvent,
  type WebhookInput,
  type WebhookKind,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCaption, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { commonErrorMessage } from '@/lib/errors'

/**
 * The project's webhooks and chat channels (Slack, Microsoft Teams, Discord): where scan and issue events are posted,
 * how webhooks sign them, and what happened to them. A chat channel's address is its secret: it is entered once and only
 * its host is shown afterwards.
 */
const props = defineProps<{ projectId: string }>()

const { t, locale } = useI18n()

const maxWebhooks = 10
const secretMinLength = 16

const hooks = ref<Webhook[]>([])
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

onMounted(load)

async function load() {
  try {
    hooks.value = await api.listWebhooks(props.projectId)
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

// The form adds a webhook (editing null) or changes one.
const formOpen = ref(false)
const editing = ref<Webhook | null>(null)
interface Form {
  kind: WebhookKind
  url: string
  secret: string
  events: string[]
  enabled: string[]
}
const form = ref<Form>(emptyForm())
const errors = ref<Partial<Record<'url' | 'secret' | 'events', string>>>({})
const isChat = computed(() => form.value.kind !== 'webhook')
const formError = ref('')
const saving = ref(false)

function emptyForm(): Form {
  return { kind: 'webhook', url: '', secret: '', events: [...webhookEvents], enabled: ['on'] }
}

async function openForm(hook: Webhook | null) {
  editing.value = hook
  form.value = hook
    ? {
        kind: hook.kind,
        // A chat channel's address is never sent back; left empty, the stored one is kept.
        url: hook.kind === 'webhook' ? hook.url : '',
        secret: '',
        events: [...hook.events],
        enabled: hook.enabled ? ['on'] : [],
      }
    : emptyForm()
  errors.value = {}
  formError.value = ''
  formOpen.value = true
  await nextTick()
  document.getElementById(hook ? 'webhook-url' : 'webhook-kind')?.focus()
}

async function closeForm() {
  const id = editing.value?.id
  formOpen.value = false
  editing.value = null
  await nextTick()
  document.getElementById(id ? `webhook-edit-${id}` : 'webhook-add')?.focus()
}

const events = computed({
  get: () => form.value.events,
  set: (value: string[]) => {
    form.value.events = value
  },
})
const enabled = computed({
  get: () => form.value.enabled,
  set: (value: string[]) => {
    form.value.enabled = value
  },
})
const kind = computed({
  get: () => form.value.kind,
  set: (value: string | string[]) => {
    form.value.kind = value as WebhookKind
    errors.value = {}
  },
})
const kindOptions = computed(() => webhookKinds.map((value) => ({ value, label: t(`alerts.webhooks.kinds.${value}`) })))
const eventOptions = computed(() => webhookEvents.map((value) => ({ value, label: eventLabel(value) })))

/** What a webhook is called on the page: its address, or for a chat channel its service and host. */
function hookName(hook: Webhook) {
  if (hook.kind === 'webhook') {
    return hook.url
  }
  let host = hook.url
  try {
    host = new URL(hook.url).host
  } catch {
    // shown as it is
  }
  return t('alerts.webhooks.chatName', { kind: t(`alerts.webhooks.kinds.${hook.kind}`), host })
}

const urlHint = computed(() => {
  if (!isChat.value) {
    return t('alerts.webhooks.urlHint')
  }
  const first = editing.value ? t('alerts.webhooks.chatUrlHintEdit') : t(`alerts.webhooks.chatUrlHint.${form.value.kind}`)
  return `${first} ${t('alerts.webhooks.chatUrlSecret')}`
})

function eventLabel(event: WebhookEvent | 'ping') {
  return t(`alerts.webhooks.event.${event.replace('.', '_')}`)
}

/** A random secret of 32 bytes in hexadecimal, made in the browser, to copy into the receiving system. */
function generateSecret() {
  const bytes = crypto.getRandomValues(new Uint8Array(32))
  form.value.secret = Array.from(bytes, (byte) => byte.toString(16).padStart(2, '0')).join('')
  errors.value.secret = ''
}

async function copySecret() {
  try {
    await navigator.clipboard.writeText(form.value.secret)
    toast.success(t('alerts.webhooks.secretCopied'))
  } catch {
    toast.error(t('alerts.webhooks.secretCopyFailed'))
  }
}

function validate() {
  const result: typeof errors.value = {}
  const url = form.value.url.trim()
  const keepAddress = isChat.value && editing.value && url === ''
  if (!keepAddress && !/^https?:\/\/[^\s]+$/i.test(url)) {
    result.url = t('alerts.webhooks.errors.url')
  }
  const secret = form.value.secret
  if (!isChat.value && (!editing.value || secret) && (secret.length < secretMinLength || secret.length > 256 || secret.trim() !== secret)) {
    result.secret = t('alerts.webhooks.errors.secret', { min: secretMinLength })
  }
  if (form.value.events.length === 0) {
    result.events = t('alerts.webhooks.errors.events')
  }
  return result
}

async function save() {
  formError.value = ''
  errors.value = validate()
  if (await focusFirstError()) {
    return
  }

  const input: WebhookInput = {
    events: form.value.events as WebhookEvent[],
    enabled: form.value.enabled.length > 0,
  }
  const url = form.value.url.trim()
  if (url || !isChat.value) {
    input.url = url
  }
  if (!editing.value) {
    input.kind = form.value.kind
  }
  if (form.value.secret && !isChat.value) {
    input.secret = form.value.secret
  }

  saving.value = true
  try {
    if (editing.value) {
      const saved = await api.updateWebhook(props.projectId, editing.value.id, input)
      hooks.value = hooks.value.map((hook) => (hook.id === saved.id ? saved : hook))
      toast.success(t('alerts.webhooks.saved'))
    } else {
      const created = await api.createWebhook(props.projectId, input)
      hooks.value = [...hooks.value, created]
      toast.success(t('alerts.webhooks.created'))
    }
    // The secret, and a chat channel's address, is gone from the page as soon as it is saved.
    form.value.secret = ''
    form.value.url = ''
    await closeForm()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      if (failure.has('url')) {
        // A refused address comes with the server's reason (an internal address, a name that is not found), which is
        // shown as it is, after a translated sentence.
        const reason = failure.fields.url?.[0] ?? ''
        errors.value.url = reason.startsWith('Enter a full')
          ? t('alerts.webhooks.errors.url')
          : isChat.value && (reason.includes('is not an address of') || reason.startsWith('Use the https address') || reason.startsWith('This is not a'))
            ? t('alerts.webhooks.errors.chatUrl', { service: t(`alerts.webhooks.kinds.${form.value.kind}`) })
          : reason.startsWith('A project can have')
            ? t('alerts.webhooks.errors.tooMany', { max: maxWebhooks })
            : reason.includes('is on the internal network')
              ? t('alerts.webhooks.errors.internal')
              : reason.includes('could not be found')
                ? t('alerts.webhooks.errors.notFound')
                : t('alerts.webhooks.errors.refused', { reason })
      }
      if (failure.has('secret')) {
        errors.value.secret = t('alerts.webhooks.errors.secret', { min: secretMinLength })
      }
      if (failure.has('events')) {
        errors.value.events = t('alerts.webhooks.errors.events')
      }
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'alerts.webhooks.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

async function focusFirstError() {
  const field = (['url', 'secret', 'events'] as const).find((name) => errors.value[name])
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(`webhook-${field}`)?.focus()
  return true
}

// Test events, deliveries and removal.
const testing = ref<string | null>(null)
async function test(hook: Webhook) {
  testing.value = hook.id
  try {
    const delivery = await api.testWebhook(props.projectId, hook.id)
    hooks.value = hooks.value.map((item) => (item.id === hook.id ? { ...item, lastDelivery: delivery } : item))
    const chat = hook.kind !== 'webhook'
    if (delivery.status === 'succeeded') {
      toast.success(t(chat ? 'alerts.webhooks.testChatSucceeded' : 'alerts.webhooks.testSucceeded', { status: delivery.responseStatus ?? '' }))
    } else {
      toast.error(t(chat ? 'alerts.webhooks.testChatFailed' : 'alerts.webhooks.testFailed', { error: delivery.error ?? '' }))
    }
    if (shownDeliveries.value === hook.id) {
      await showDeliveries(hook, true)
    }
  } catch (failure) {
    toast.error(commonErrorMessage(failure, t, 'alerts.webhooks.testError'))
  } finally {
    testing.value = null
  }
}

const shownDeliveries = ref<string | null>(null)
const deliveries = ref<WebhookDelivery[]>([])
const deliveriesFailed = ref(false)
async function showDeliveries(hook: Webhook, keepOpen = false) {
  if (shownDeliveries.value === hook.id && !keepOpen) {
    shownDeliveries.value = null
    return
  }
  deliveriesFailed.value = false
  try {
    deliveries.value = await api.listWebhookDeliveries(props.projectId, hook.id)
    shownDeliveries.value = hook.id
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      deliveriesFailed.value = true
      shownDeliveries.value = hook.id
    }
  }
}

const removing = ref<Webhook | null>(null)
const removeOpen = ref(false)
const removeError = ref('')
function askRemove(hook: Webhook) {
  removing.value = hook
  removeError.value = ''
  removeOpen.value = true
}
async function confirmRemove() {
  const hook = removing.value
  if (!hook) {
    return
  }
  try {
    await api.deleteWebhook(props.projectId, hook.id)
  } catch (failure) {
    if (!(failure instanceof NotFoundError)) {
      removeError.value = commonErrorMessage(failure, t, 'alerts.webhooks.removeFailed')
      return
    }
  }
  hooks.value = hooks.value.filter((item) => item.id !== hook.id)
  if (shownDeliveries.value === hook.id) {
    shownDeliveries.value = null
  }
  removeOpen.value = false
  toast.success(t('alerts.webhooks.removed'))
  await nextTick()
  document.getElementById('webhook-add')?.focus()
}

function deliveryResult(delivery: WebhookDelivery) {
  if (delivery.status === 'succeeded') {
    return t('alerts.webhooks.delivery.succeeded', { status: delivery.responseStatus ?? '' })
  }
  if (delivery.status === 'pending') {
    return delivery.nextAttemptAt
      ? t('alerts.webhooks.delivery.retrying', { at: when(delivery.nextAttemptAt) })
      : t('alerts.webhooks.delivery.pending')
  }
  return t('alerts.webhooks.delivery.failed')
}

// The table wraps instead of scrolling on narrow screens; addresses and reasons break anywhere if they must.
const cellClass = 'px-1.5 align-top whitespace-normal [overflow-wrap:anywhere] sm:px-2'

function when(iso: string) {
  return new Intl.DateTimeFormat(locale.value, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(iso))
}
</script>

<template>
  <section aria-labelledby="webhooks-heading" data-testid="webhooks-section">
    <Card>
      <CardHeader>
        <CardTitle id="webhooks-heading" as="h2" class="text-lg font-semibold">{{ t('alerts.webhooks.heading') }}</CardTitle>
        <CardDescription class="max-w-3xl">{{ t('alerts.webhooks.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-6">
        <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
        <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
          <AlertDescription>{{ t('alerts.webhooks.loadFailed') }}</AlertDescription>
        </Alert>
        <template v-else>
          <p v-if="hooks.length === 0" class="text-muted-foreground text-sm" data-testid="webhooks-empty">{{ t('alerts.webhooks.none') }}</p>
          <ul v-else class="grid min-w-0 gap-4" data-testid="webhook-list">
            <li v-for="hook in hooks" :key="hook.id" class="grid min-w-0 gap-3 rounded-lg border p-4" data-testid="webhook-item">
              <h3 :class="hook.kind === 'webhook' ? 'font-mono text-sm break-all' : 'text-sm font-medium break-all'">{{ hookName(hook) }}</h3>
              <dl class="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
                <dt class="text-muted-foreground">{{ t('alerts.webhooks.kind') }}</dt>
                <dd>{{ t(`alerts.webhooks.kinds.${hook.kind}`) }}</dd>
                <dt class="text-muted-foreground">{{ t('alerts.webhooks.state') }}</dt>
                <dd>{{ hook.enabled ? t('alerts.webhooks.on') : t('alerts.webhooks.off') }}</dd>
                <dt class="text-muted-foreground">{{ t('alerts.webhooks.events') }}</dt>
                <dd>{{ hook.events.map(eventLabel).join(', ') }}</dd>
                <dt class="text-muted-foreground">{{ t('alerts.webhooks.lastDelivery') }}</dt>
                <dd data-testid="webhook-last-delivery">
                  <template v-if="hook.lastDelivery">
                    {{ when(hook.lastDelivery.createdAt) }}, {{ eventLabel(hook.lastDelivery.event) }}:
                    {{ deliveryResult(hook.lastDelivery) }}
                  </template>
                  <template v-else>{{ t('alerts.webhooks.noDelivery') }}</template>
                </dd>
              </dl>
              <Alert v-if="hook.secretUnreadable" variant="destructive">
                <AlertDescription>
                  {{ hook.kind === 'webhook' ? t('alerts.webhooks.secretUnreadable') : t('alerts.webhooks.chatUnreadable') }}
                </AlertDescription>
              </Alert>
              <div class="flex flex-wrap gap-2">
                <Button :id="`webhook-edit-${hook.id}`" type="button" variant="outline" size="sm" @click="openForm(hook)">
                  {{ t('alerts.webhooks.edit') }}<span class="sr-only">: {{ hookName(hook) }}</span>
                </Button>
                <Button type="button" variant="outline" size="sm" :disabled="testing === hook.id" data-testid="webhook-test" @click="test(hook)">
                  {{ testing === hook.id ? t('alerts.webhooks.testing') : hook.kind === 'webhook' ? t('alerts.webhooks.test') : t('alerts.webhooks.testChat') }}<span class="sr-only">: {{ hookName(hook) }}</span>
                </Button>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  :aria-expanded="shownDeliveries === hook.id"
                  :aria-controls="`webhook-deliveries-${hook.id}`"
                  data-testid="webhook-deliveries-toggle"
                  @click="showDeliveries(hook)"
                >
                  {{ t('alerts.webhooks.deliveries') }}<span class="sr-only">: {{ hookName(hook) }}</span>
                </Button>
                <Button type="button" variant="outline" size="sm" data-testid="webhook-remove" @click="askRemove(hook)">
                  {{ t('alerts.webhooks.remove') }}<span class="sr-only">: {{ hookName(hook) }}</span>
                </Button>
              </div>
              <div v-if="shownDeliveries === hook.id" :id="`webhook-deliveries-${hook.id}`" class="min-w-0" data-testid="webhook-deliveries">
                <Alert v-if="deliveriesFailed" variant="destructive">
                  <AlertDescription>{{ t('alerts.webhooks.deliveriesFailed') }}</AlertDescription>
                </Alert>
                <p v-else-if="deliveries.length === 0" class="text-muted-foreground text-sm">{{ t('alerts.webhooks.noDelivery') }}</p>
                <Table v-else>
                  <TableCaption class="mt-0 mb-2 text-left">{{ t('alerts.webhooks.deliveriesCaption') }}</TableCaption>
                  <TableHeader>
                    <TableRow>
                      <TableHead scope="col" :class="cellClass">{{ t('alerts.webhooks.delivery.time') }}</TableHead>
                      <TableHead scope="col" :class="cellClass">{{ t('alerts.webhooks.delivery.event') }}</TableHead>
                      <TableHead scope="col" :class="cellClass">{{ t('alerts.webhooks.delivery.result') }}</TableHead>
                      <TableHead scope="col" :class="cellClass">{{ t('alerts.webhooks.delivery.detail') }}</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    <TableRow v-for="delivery in deliveries" :key="delivery.id">
                      <TableCell :class="cellClass">{{ when(delivery.createdAt) }}</TableCell>
                      <TableCell :class="cellClass">{{ eventLabel(delivery.event) }}</TableCell>
                      <TableCell :class="cellClass">
                        {{ deliveryResult(delivery) }}
                        <span class="text-muted-foreground block">{{ t('alerts.webhooks.delivery.attempts', { count: delivery.attempts }) }}</span>
                      </TableCell>
                      <TableCell :class="cellClass">
                        <span v-if="delivery.error" lang="en">{{ delivery.error }}</span>
                      </TableCell>
                    </TableRow>
                  </TableBody>
                </Table>
              </div>
            </li>
          </ul>

          <Button
            v-if="!formOpen && hooks.length < maxWebhooks"
            id="webhook-add"
            type="button"
            class="w-full sm:w-fit"
            data-testid="webhook-add"
            @click="openForm(null)"
          >
            {{ t('alerts.webhooks.add') }}
          </Button>

          <form
            v-if="formOpen"
            class="grid max-w-3xl gap-5 rounded-lg border p-4"
            novalidate
            aria-labelledby="webhook-form-heading"
            data-testid="webhook-form"
            @submit.prevent="save"
          >
            <h3 id="webhook-form-heading" class="font-medium">
              {{ editing ? t('alerts.webhooks.editHeading') : t('alerts.webhooks.addHeading') }}
            </h3>
            <ChoiceGroup
              v-if="!editing"
              id="webhook-kind"
              v-model="kind"
              type="radio"
              :legend="t('alerts.webhooks.kind')"
              :hint="t('alerts.webhooks.kindHint')"
              :options="kindOptions"
            />
            <dl v-else class="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
              <dt class="text-muted-foreground">{{ t('alerts.webhooks.kind') }}</dt>
              <dd data-testid="webhook-kind-shown">{{ t(`alerts.webhooks.kinds.${form.kind}`) }}</dd>
            </dl>

            <FormField
              id="webhook-url"
              v-slot="field"
              :label="isChat ? t('alerts.webhooks.chatUrl') : t('alerts.webhooks.url')"
              :hint="urlHint"
              :error="errors.url"
            >
              <Input v-bind="field" v-model="form.url" type="url" autocomplete="off" spellcheck="false" maxlength="2048" />
            </FormField>

            <template v-if="!isChat">
              <FormField
                id="webhook-secret"
                v-slot="field"
                :label="t('alerts.webhooks.secret')"
                :hint="editing ? t('alerts.webhooks.secretHintEdit', { min: secretMinLength }) : t('alerts.webhooks.secretHint', { min: secretMinLength })"
                :error="errors.secret"
              >
                <Input v-bind="field" v-model="form.secret" autocomplete="off" spellcheck="false" maxlength="256" class="font-mono" />
              </FormField>
              <div class="flex flex-wrap gap-2">
                <Button type="button" variant="outline" size="sm" data-testid="webhook-generate" @click="generateSecret">
                  {{ t('alerts.webhooks.generate') }}
                </Button>
                <Button v-if="form.secret" type="button" variant="outline" size="sm" @click="copySecret">
                  {{ t('alerts.webhooks.copy') }}
                </Button>
              </div>
            </template>

            <ChoiceGroup id="webhook-events" v-model="events" type="checkbox" :legend="t('alerts.webhooks.events')" :options="eventOptions" :error="errors.events" />
            <ChoiceGroup
              id="webhook-enabled"
              v-model="enabled"
              type="checkbox"
              :legend="t('alerts.webhooks.state')"
              :options="[{ value: 'on', label: t('alerts.webhooks.enabled') }]"
            />

            <Alert v-if="formError" variant="destructive" role="alert">
              <AlertDescription>{{ formError }}</AlertDescription>
            </Alert>
            <div class="flex flex-wrap gap-3">
              <Button type="submit" :disabled="saving" data-testid="webhook-save">
                {{ saving ? t('alerts.saving') : editing ? t('alerts.webhooks.save') : t('alerts.webhooks.create') }}
              </Button>
              <Button type="button" variant="outline" @click="closeForm">{{ t('alerts.webhooks.cancel') }}</Button>
            </div>
          </form>
          <p class="text-muted-foreground text-sm">{{ t('alerts.webhooks.docsNote') }}</p>
        </template>
      </CardContent>
    </Card>

    <Dialog v-model:open="removeOpen">
      <DialogContent class="sm:max-w-md" role="alertdialog">
        <DialogHeader>
          <DialogTitle>{{ t('alerts.webhooks.removeTitle') }}</DialogTitle>
          <DialogDescription class="break-all">{{ t('alerts.webhooks.removeBody', { url: removing ? hookName(removing) : '' }) }}</DialogDescription>
        </DialogHeader>
        <Alert v-if="removeError" variant="destructive" role="alert">
          <AlertDescription>{{ removeError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="removeOpen = false">{{ t('alerts.webhooks.cancel') }}</Button>
          <Button type="button" variant="destructive" data-testid="webhook-remove-confirm" @click="confirmRemove">
            {{ t('alerts.webhooks.remove') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </section>
</template>
