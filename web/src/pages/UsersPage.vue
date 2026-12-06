<script setup lang="ts">
import { CopyIcon } from '@lucide/vue'
import { createReusableTemplate } from '@vueuse/core'
import { computed, nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import {
  api,
  ConflictError,
  UnauthorizedError,
  userRoles,
  ValidationError,
  type Invitation,
  type SecurityEvent,
  type UserRole,
  type UserSummary,
} from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { commonErrorMessage, isEmail } from '@/lib/errors'
import { hasRole, loadSession } from '@/session'

const { t, d, locale } = useI18n()

/** The actions of a row: in their own column on wide screens, under the address on narrow ones. */
const [DefineActions, ReuseActions] = createReusableTemplate<{ user: UserSummary }>()

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

const isOwner = computed(() => hasRole('owner'))
/** Administrators invite up to their own role; only owners invite owners. */
const invitableRoles = computed(() => userRoles.filter((role) => role !== 'owner' || isOwner.value))

const users = ref<UserSummary[]>([])
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')
const events = ref<SecurityEvent[]>([])
const eventsState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

const email = ref('')
const role = ref<UserRole>('member')
const emailError = ref('')
const formError = ref('')
const inviting = ref(false)
const invitation = ref<Invitation | null>(null)

/** The role chosen in each row's select, by user id, before it is saved. */
const chosenRoles = ref<Record<string, UserRole>>({})
const busy = ref<string | null>(null)

const deleting = ref<UserSummary | null>(null)
const deleteOpen = ref(false)
const deleteError = ref('')
const deleteBusy = ref(false)

async function loadUsers() {
  try {
    users.value = await api.listUsers()
    chosenRoles.value = Object.fromEntries(users.value.map((user) => [user.id, user.role]))
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

async function loadEvents() {
  try {
    events.value = await api.listSecurityEvents()
    eventsState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      eventsState.value = 'loadFailed'
    }
  }
}

onMounted(() => Promise.all([loadUsers(), loadEvents()]))

async function invite() {
  formError.value = ''
  invitation.value = null
  emailError.value = isEmail(email.value) ? '' : t('auth.invalidEmail')
  if (emailError.value) {
    await nextTick()
    document.getElementById('invite-email')?.focus()
    return
  }

  inviting.value = true
  try {
    invitation.value = await api.inviteUser(email.value.trim(), role.value, locale.value)
    email.value = ''
    await Promise.all([loadUsers(), loadEvents()])
    await nextTick()
    document.getElementById(invitation.value.link ? 'invitation-link' : 'invitation-result')?.focus()
  } catch (failure) {
    if (failure instanceof ValidationError && failure.has('email')) {
      emailError.value = t('users.invite.exists')
      await nextTick()
      document.getElementById('invite-email')?.focus()
    } else {
      formError.value = commonErrorMessage(failure, t, 'users.invite.failed')
    }
  } finally {
    inviting.value = false
  }
}

async function copy(text: string) {
  try {
    await navigator.clipboard.writeText(text)
    toast.success(t('users.invite.copied'))
  } catch {
    toast.error(t('api.copyFailed'))
  }
}

/** Runs a change to one user and reports it; the list and the log are reloaded either way. */
async function change(user: UserSummary, action: () => Promise<unknown>, done: string) {
  busy.value = user.id
  try {
    await action()
    toast.success(done)
  } catch (failure) {
    toast.error(
      failure instanceof ConflictError && failure.code === 'lastOwner'
        ? t('users.list.lastOwner')
        : commonErrorMessage(failure, t, 'users.list.actionFailed'),
    )
  } finally {
    busy.value = null
    await Promise.all([loadUsers(), loadEvents()])
    if (user.isYou) {
      // Your own role may have changed: the menu and pages follow it.
      await loadSession(true)
    }
  }
}

function saveRole(user: UserSummary) {
  const chosen = chosenRoles.value[user.id] ?? user.role
  return change(
    user,
    () => api.changeUserRole(user.id, chosen),
    t('users.list.roleChanged', { email: user.email, role: t(`users.roles.${chosen}`) }),
  )
}

async function renew(user: UserSummary) {
  busy.value = user.id
  try {
    invitation.value = await api.renewInvitation(user.id, locale.value)
    await Promise.all([loadUsers(), loadEvents()])
    await nextTick()
    document.getElementById(invitation.value.link ? 'invitation-link' : 'invitation-result')?.focus()
  } catch (failure) {
    toast.error(commonErrorMessage(failure, t, 'users.list.actionFailed'))
  } finally {
    busy.value = null
  }
}

function askDelete(user: UserSummary) {
  deleting.value = user
  deleteError.value = ''
  deleteOpen.value = true
}

async function confirmDelete() {
  const user = deleting.value
  if (!user) {
    return
  }

  deleteError.value = ''
  deleteBusy.value = true
  try {
    await api.deleteUser(user.id)
    deleteOpen.value = false
    toast.success(t('users.delete.done', { email: user.email }))
    await Promise.all([loadUsers(), loadEvents()])
  } catch (failure) {
    deleteError.value =
      failure instanceof ConflictError && failure.code === 'lastOwner'
        ? t('users.list.lastOwner')
        : commonErrorMessage(failure, t, 'users.list.actionFailed')
  } finally {
    deleteBusy.value = false
  }
}

function formatDate(value: string): string {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

function statusText(user: UserSummary): string {
  return t(`users.list.statuses.${user.status}`, {
    date: user.invitationExpiresAt ? formatDate(user.invitationExpiresAt) : '',
  })
}

function eventText(event: SecurityEvent): string {
  let detail = event.detail ?? ''
  if (event.kind === 'userInvited' && (userRoles as readonly string[]).includes(detail)) {
    detail = t(`users.roles.${detail}`)
  } else if (event.kind === 'roleChanged') {
    detail = detail
      .split(' → ')
      .map((part) => ((userRoles as readonly string[]).includes(part) ? t(`users.roles.${part}`) : part))
      .join(' → ')
  }
  return t(`users.events.kinds.${event.kind}`, { target: event.targetEmail ?? t('users.events.unknown'), detail })
}
</script>

<template>
  <DefineActions v-slot="{ user }">
    <div class="flex flex-col items-start gap-2 sm:flex-row sm:flex-wrap">
      <Button
        v-if="isOwner && chosenRoles[user.id] !== user.role"
        type="button"
        size="sm"
        :disabled="busy === user.id"
        :aria-label="t('users.list.changeRoleOf', { email: user.email })"
        data-testid="save-role"
        @click="saveRole(user)"
      >
        {{ t('users.list.changeRole') }}
      </Button>
      <Button
        v-if="(user.status === 'invited' || user.status === 'invitationExpired') && (isOwner || user.role !== 'owner')"
        type="button"
        variant="outline"
        size="sm"
        :disabled="busy === user.id"
        :aria-label="t('users.list.renewOf', { email: user.email })"
        data-testid="renew-invitation"
        @click="renew(user)"
      >
        {{ t('users.list.renew') }}
      </Button>
      <template v-if="isOwner">
        <Button
          v-if="user.status === 'disabled'"
          type="button"
          variant="outline"
          size="sm"
          :disabled="busy === user.id"
          :aria-label="t('users.list.enableOf', { email: user.email })"
          data-testid="enable-user"
          @click="change(user, () => api.enableUser(user.id), t('users.list.enabled', { email: user.email }))"
        >
          {{ t('users.list.enable') }}
        </Button>
        <Button
          v-else
          type="button"
          variant="outline"
          size="sm"
          :disabled="busy === user.id"
          :aria-label="t('users.list.disableOf', { email: user.email })"
          data-testid="disable-user"
          @click="change(user, () => api.disableUser(user.id), t('users.list.disabled', { email: user.email }))"
        >
          {{ t('users.list.disable') }}
        </Button>
        <Button
          type="button"
          variant="destructive"
          size="sm"
          :disabled="busy === user.id"
          :aria-label="t('users.list.deleteOf', { email: user.email })"
          data-testid="delete-user"
          @click="askDelete(user)"
        >
          {{ t('users.list.delete') }}
        </Button>
      </template>
    </div>
  </DefineActions>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('users.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-prose">{{ t('users.intro') }}</p>

    <section aria-labelledby="roles-heading">
      <Card>
        <CardHeader>
          <CardTitle id="roles-heading" as="h2" class="text-lg font-semibold">{{ t('users.rolesTitle') }}</CardTitle>
        </CardHeader>
        <CardContent>
          <dl class="grid max-w-prose gap-3">
            <div v-for="option in userRoles" :key="option">
              <dt class="font-medium">{{ t(`users.roles.${option}`) }}</dt>
              <dd class="text-muted-foreground">{{ t(`users.roleDescriptions.${option}`) }}</dd>
            </div>
          </dl>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="invite-heading">
      <Card>
        <CardHeader>
          <CardTitle id="invite-heading" as="h2" class="text-lg font-semibold">{{ t('users.invite.title') }}</CardTitle>
          <CardDescription>{{ t('users.invite.hint') }}</CardDescription>
        </CardHeader>
        <CardContent class="grid gap-6">
          <form class="grid max-w-xl gap-4" novalidate data-testid="invite-form" @submit.prevent="invite">
            <Alert v-if="formError" variant="destructive" role="alert">
              <AlertDescription>{{ formError }}</AlertDescription>
            </Alert>
            <div class="grid gap-4 sm:grid-cols-2">
              <FormField id="invite-email" v-slot="field" :label="t('users.invite.email')" :error="emailError">
                <Input v-bind="field" v-model="email" type="email" autocomplete="off" class="h-9" />
              </FormField>
              <FormField id="invite-role" v-slot="field" :label="t('users.invite.role')" :hint="isOwner ? undefined : t('users.invite.roleHint')">
                <select v-bind="field" v-model="role" :class="selectClass" data-testid="invite-role">
                  <option v-for="option in invitableRoles" :key="option" :value="option">{{ t(`users.roles.${option}`) }}</option>
                </select>
              </FormField>
            </div>
            <div>
              <Button type="submit" :disabled="inviting" data-testid="invite-submit">
                {{ inviting ? t('users.invite.submitting') : t('users.invite.submit') }}
              </Button>
            </div>
          </form>

          <div role="status" aria-live="polite">
            <Alert v-if="invitation" id="invitation-result" tabindex="-1" data-testid="invitation-result">
              <template v-if="invitation.link">
                <AlertTitle>{{ t('users.invite.linkTitle', { email: invitation.user.email }) }}</AlertTitle>
                <AlertDescription class="grid gap-3">
                  <p v-if="invitation.mailError">{{ t('users.invite.mailFailed', { error: invitation.mailError }) }}</p>
                  <p>{{ t('users.invite.linkBody', { email: invitation.user.email }) }}</p>
                  <div class="flex flex-wrap items-end gap-2">
                    <div class="grid min-w-0 flex-1 gap-1">
                      <label for="invitation-link" class="text-foreground text-sm font-medium">{{ t('users.invite.link') }}</label>
                      <Input
                        id="invitation-link"
                        :model-value="invitation.link"
                        readonly
                        spellcheck="false"
                        class="h-9 font-mono"
                        data-testid="invitation-link"
                        @focus="($event.target as HTMLInputElement).select()"
                      />
                    </div>
                    <Button type="button" variant="outline" @click="copy(invitation.link)">
                      <CopyIcon aria-hidden="true" />
                      {{ t('users.invite.copy') }}
                    </Button>
                  </div>
                </AlertDescription>
              </template>
              <AlertDescription v-else>{{ t('users.invite.mailed', { email: invitation.user.email }) }}</AlertDescription>
            </Alert>
          </div>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="users-heading">
      <Card>
        <CardHeader>
          <CardTitle id="users-heading" as="h2" class="text-lg font-semibold">{{ t('users.list.title') }}</CardTitle>
        </CardHeader>
        <CardContent>
          <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
          <p v-else-if="loadState === 'loadFailed'" class="text-destructive">{{ t('users.list.loadFailed') }}</p>
          <Table v-else :label="t('users.list.label')">
            <TableHeader>
              <TableRow>
                <TableHead scope="col">{{ t('users.list.email') }}</TableHead>
                <TableHead scope="col" class="hidden sm:table-cell">{{ t('users.list.role') }}</TableHead>
                <TableHead scope="col" class="hidden md:table-cell">{{ t('users.list.status') }}</TableHead>
                <TableHead scope="col" class="hidden sm:table-cell">{{ t('users.list.actions') }}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              <TableRow v-for="user in users" :key="user.id" :data-user="user.email">
                <TableCell class="font-medium break-all whitespace-normal">
                  {{ user.email }}
                  <span v-if="user.isYou" class="text-muted-foreground font-normal">{{ t('users.list.you') }}</span>
                  <span class="text-muted-foreground block text-xs font-normal md:hidden">{{ statusText(user) }}</span>
                  <span class="mt-2 block font-normal sm:hidden">
                    <select
                      v-if="isOwner"
                      v-model="chosenRoles[user.id]"
                      :class="selectClass"
                      :aria-label="t('users.list.roleOf', { email: user.email })"
                      data-testid="user-role-narrow"
                    >
                      <option v-for="option in userRoles" :key="option" :value="option">{{ t(`users.roles.${option}`) }}</option>
                    </select>
                    <template v-else>{{ t(`users.roles.${user.role}`) }}</template>
                  </span>
                  <span class="mt-2 block font-normal sm:hidden"><ReuseActions :user="user" /></span>
                </TableCell>
                <TableCell class="hidden whitespace-normal sm:table-cell">
                  <select
                    v-if="isOwner"
                    v-model="chosenRoles[user.id]"
                    :class="selectClass"
                                        :aria-label="t('users.list.roleOf', { email: user.email })"
                    data-testid="user-role"
                  >
                    <option v-for="option in userRoles" :key="option" :value="option">{{ t(`users.roles.${option}`) }}</option>
                  </select>
                  <span v-else data-testid="user-role-text">{{ t(`users.roles.${user.role}`) }}</span>
                </TableCell>
                <TableCell class="hidden whitespace-normal md:table-cell" data-testid="user-status">{{ statusText(user) }}</TableCell>
                <TableCell class="hidden whitespace-normal sm:table-cell">
                  <ReuseActions :user="user" />
                </TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="events-heading">
      <Card>
        <CardHeader>
          <CardTitle id="events-heading" as="h2" class="text-lg font-semibold">{{ t('users.events.title') }}</CardTitle>
          <CardDescription>{{ t('users.events.hint') }}</CardDescription>
        </CardHeader>
        <CardContent>
          <p v-if="eventsState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
          <p v-else-if="eventsState === 'loadFailed'" class="text-destructive">{{ t('users.events.loadFailed') }}</p>
          <p v-else-if="events.length === 0" class="text-muted-foreground">{{ t('users.events.empty') }}</p>
          <Table v-else :label="t('users.events.label')">
            <TableHeader>
              <TableRow>
                <TableHead scope="col">{{ t('users.events.at') }}</TableHead>
                <TableHead scope="col" class="hidden sm:table-cell">{{ t('users.events.actor') }}</TableHead>
                <TableHead scope="col">{{ t('users.events.change') }}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              <TableRow v-for="event in events" :key="event.id" data-testid="security-event">
                <TableCell class="whitespace-normal">{{ formatDate(event.at) }}</TableCell>
                <TableCell class="hidden break-all whitespace-normal sm:table-cell">{{ event.actorEmail ?? t('users.events.unknown') }}</TableCell>
                <TableCell class="whitespace-normal">
                  {{ eventText(event) }}
                  <span class="text-muted-foreground block text-xs break-all sm:hidden">{{ event.actorEmail ?? t('users.events.unknown') }}</span>
                </TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </section>

    <Dialog v-model:open="deleteOpen">
      <DialogContent v-if="deleting" class="sm:max-w-md" role="alertdialog">
        <DialogHeader>
          <DialogTitle>{{ t('users.delete.title', { email: deleting.email }) }}</DialogTitle>
          <DialogDescription>{{ t('users.delete.body') }}</DialogDescription>
        </DialogHeader>
        <Alert v-if="deleteError" variant="destructive" role="alert">
          <AlertDescription>{{ deleteError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('common.cancel') }}</Button>
          <Button type="button" variant="destructive" :disabled="deleteBusy" data-testid="delete-confirm" @click="confirmDelete">
            {{ deleteBusy ? t('users.delete.deleting') : t('users.delete.confirm') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </div>
</template>
