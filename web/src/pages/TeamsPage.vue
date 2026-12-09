<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { toast } from 'vue-sonner'
import {
  api,
  ConflictError,
  UnauthorizedError,
  ValidationError,
  teamRoles,
  type Team,
  type TeamOverview,
  type TeamOverviewRow,
  type TeamRole,
  type UserSummary,
} from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'

const { t, n } = useLocaleFormats()

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

const teams = ref<Team[]>([])
const users = ref<UserSummary[]>([])
const overview = ref<TeamOverview | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

/** The form of a new team, or of the team being changed. */
interface TeamForm {
  name: string
  group: string
  groupRole: TeamRole
}

const created = ref<TeamForm>({ name: '', group: '', groupRole: 'member' })
const createError = ref('')
const createFormError = ref('')
const creating = ref(false)

/** Each team's form while it is open, by team id. */
const editing = ref<Record<string, TeamForm>>({})
const editErrors = ref<Record<string, string>>({})
/** The user and role chosen to add to each team, by team id. */
const adding = ref<Record<string, { userId: string; role: TeamRole }>>({})
const busy = ref<string | null>(null)

const deleting = ref<Team | null>(null)
const deleteOpen = ref(false)
const deleteError = ref('')
const deleteBusy = ref(false)

const overviewRows = computed<TeamOverviewRow[]>(() =>
  overview.value ? [...overview.value.teams, overview.value.general] : [],
)

async function load() {
  try {
    const [teamList, userList, summary] = await Promise.all([api.listTeams(), api.listUsers(), api.getTeamOverview()])
    teams.value = teamList
    users.value = userList
    overview.value = summary
    for (const team of teamList) {
      adding.value[team.id] ??= { userId: '', role: 'member' }
    }
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

onMounted(load)

function input(form: TeamForm) {
  return { name: form.name.trim(), singleSignOnGroup: form.group.trim() || null, singleSignOnRole: form.groupRole }
}

function nameError(failure: unknown): string | null {
  if (failure instanceof ConflictError) {
    return t('teams.form.nameTaken')
  }
  if (failure instanceof ValidationError && failure.has('name')) {
    return t('teams.form.nameInvalid')
  }
  return null
}

async function create() {
  createError.value = created.value.name.trim() ? '' : t('teams.form.nameRequired')
  createFormError.value = ''
  if (createError.value) {
    await nextTick()
    document.getElementById('team-name')?.focus()
    return
  }

  creating.value = true
  try {
    const team = await api.createTeam(input(created.value))
    toast.success(t('teams.create.done', { name: team.name }))
    created.value = { name: '', group: '', groupRole: 'member' }
    await load()
  } catch (failure) {
    const message = nameError(failure)
    if (message) {
      createError.value = message
      await nextTick()
      document.getElementById('team-name')?.focus()
    } else {
      createFormError.value = commonErrorMessage(failure, t, 'teams.create.failed')
    }
  } finally {
    creating.value = false
  }
}

async function startEdit(team: Team) {
  editing.value[team.id] = { name: team.name, group: team.singleSignOnGroup ?? '', groupRole: team.singleSignOnRole }
  editErrors.value[team.id] = ''
  await nextTick()
  document.getElementById(`team-${team.id}-name`)?.focus()
}

async function saveEdit(team: Team) {
  const form = editing.value[team.id]
  if (!form) {
    return
  }

  if (!form.name.trim()) {
    editErrors.value[team.id] = t('teams.form.nameRequired')
    return
  }

  busy.value = team.id
  try {
    await api.updateTeam(team.id, input(form))
    delete editing.value[team.id]
    toast.success(t('teams.list.saved', { name: form.name.trim() }))
    await load()
  } catch (failure) {
    editErrors.value[team.id] = nameError(failure) ?? commonErrorMessage(failure, t, 'teams.list.actionFailed')
  } finally {
    busy.value = null
  }
}

/** Runs a change to a team's members and reports it; the lists are reloaded either way. */
async function change(team: Team, action: () => Promise<unknown>, done: string) {
  busy.value = team.id
  try {
    await action()
    toast.success(done)
  } catch (failure) {
    toast.error(commonErrorMessage(failure, t, 'teams.list.actionFailed'))
  } finally {
    busy.value = null
    await load()
  }
}

function addMember(team: Team) {
  const choice = adding.value[team.id]
  const user = users.value.find((candidate) => candidate.id === choice?.userId)
  if (!choice || !user) {
    toast.error(t('teams.members.chooseUser'))
    return
  }

  void change(
    team,
    async () => {
      await api.setTeamMember(team.id, user.id, choice.role)
      choice.userId = ''
    },
    t('teams.members.added', { email: user.email, team: team.name, role: t(`teams.roles.${choice.role}`) }),
  )
}

function candidates(team: Team): UserSummary[] {
  const members = new Set(team.members.map((member) => member.userId))
  return users.value.filter((user) => !members.has(user.id) && user.role !== 'owner' && user.role !== 'admin')
}

function askDelete(team: Team) {
  deleting.value = team
  deleteError.value = ''
  deleteOpen.value = true
}

async function confirmDelete() {
  const team = deleting.value
  if (!team) {
    return
  }

  deleteBusy.value = true
  deleteError.value = ''
  try {
    await api.deleteTeam(team.id)
    deleteOpen.value = false
    toast.success(t('teams.delete.done', { name: team.name }))
    await load()
  } catch (failure) {
    deleteError.value =
      failure instanceof ConflictError && failure.code === 'teamHasProjects'
        ? t('teams.delete.hasProjects')
        : commonErrorMessage(failure, t, 'teams.list.actionFailed')
  } finally {
    deleteBusy.value = false
  }
}

function score(value: number | null): string {
  return value === null ? '–' : n(value)
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('teams.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-prose">{{ t('teams.intro') }}</p>

    <section aria-labelledby="team-roles-heading">
      <Card>
        <CardHeader>
          <CardTitle id="team-roles-heading" as="h2" class="text-lg font-semibold">{{ t('teams.rolesTitle') }}</CardTitle>
        </CardHeader>
        <CardContent>
          <dl class="grid max-w-prose gap-3">
            <div v-for="option in teamRoles" :key="option">
              <dt class="font-medium">{{ t(`teams.roles.${option}`) }}</dt>
              <dd class="text-muted-foreground">{{ t(`teams.roleDescriptions.${option}`) }}</dd>
            </div>
          </dl>
        </CardContent>
      </Card>
    </section>

    <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
      <AlertDescription>{{ t('teams.loadFailed') }}</AlertDescription>
    </Alert>

    <section v-if="overview" aria-labelledby="team-overview-heading">
      <Card>
        <CardHeader>
          <CardTitle id="team-overview-heading" as="h2" class="text-lg font-semibold">{{ t('teams.overview.title') }}</CardTitle>
          <CardDescription>{{ t('teams.overview.hint') }}</CardDescription>
        </CardHeader>
        <CardContent>
          <Table :label="t('teams.overview.tableLabel')">
            <TableHeader>
              <TableRow>
                <TableHead scope="col">{{ t('teams.overview.team') }}</TableHead>
                <TableHead scope="col" class="text-right">{{ t('teams.overview.projects') }}</TableHead>
                <TableHead scope="col" class="text-right">{{ t('teams.overview.average') }}</TableHead>
                <TableHead scope="col" class="hidden text-right sm:table-cell">{{ t('teams.overview.lowest') }}</TableHead>
                <TableHead scope="col" class="text-right">{{ t('teams.overview.open') }}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              <TableRow v-for="row in overviewRows" :key="row.teamId ?? 'general'" data-testid="team-overview-row">
                <TableHead scope="row" class="font-medium whitespace-normal">{{ row.name ?? t('teams.overview.general') }}</TableHead>
                <TableCell class="text-right tabular-nums">{{ n(row.projects) }}</TableCell>
                <TableCell class="text-right tabular-nums">{{ score(row.averageScore) }}</TableCell>
                <TableCell class="hidden text-right tabular-nums sm:table-cell">{{ score(row.lowestScore) }}</TableCell>
                <TableCell class="text-right whitespace-normal tabular-nums">
                  {{ n(row.openTotal) }}
                  <span class="text-muted-foreground block text-xs">
                    {{ t('teams.overview.bySeverity', { critical: n(row.openIssues.critical), serious: n(row.openIssues.serious) }) }}
                  </span>
                </TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="team-create-heading">
      <Card>
        <CardHeader>
          <CardTitle id="team-create-heading" as="h2" class="text-lg font-semibold">{{ t('teams.create.title') }}</CardTitle>
          <CardDescription>{{ t('teams.create.hint') }}</CardDescription>
        </CardHeader>
        <CardContent>
          <form class="grid max-w-xl gap-4" novalidate data-testid="team-create-form" @submit.prevent="create">
            <Alert v-if="createFormError" variant="destructive" role="alert">
              <AlertDescription>{{ createFormError }}</AlertDescription>
            </Alert>
            <FormField id="team-name" v-slot="field" :label="t('teams.form.name')" :error="createError">
              <Input v-bind="field" v-model="created.name" autocomplete="off" maxlength="100" class="h-9" />
            </FormField>
            <div class="grid gap-4 sm:grid-cols-2">
              <FormField id="team-group" v-slot="field" :label="t('teams.form.group')" :hint="t('teams.form.groupHint')">
                <Input v-bind="field" v-model="created.group" autocomplete="off" spellcheck="false" class="h-9" />
              </FormField>
              <FormField id="team-group-role" v-slot="field" :label="t('teams.form.groupRole')">
                <select v-bind="field" v-model="created.groupRole" :class="selectClass">
                  <option v-for="option in teamRoles" :key="option" :value="option">{{ t(`teams.roles.${option}`) }}</option>
                </select>
              </FormField>
            </div>
            <div>
              <Button type="submit" :disabled="creating" data-testid="team-create-submit">
                {{ creating ? t('teams.create.submitting') : t('teams.create.submit') }}
              </Button>
            </div>
          </form>
        </CardContent>
      </Card>
    </section>

    <p v-if="loadState === 'ready' && teams.length === 0" class="text-muted-foreground">{{ t('teams.list.empty') }}</p>

    <section v-for="team in teams" :key="team.id" :aria-labelledby="`team-${team.id}-heading`" data-testid="team">
      <Card>
        <CardHeader>
          <CardTitle :id="`team-${team.id}-heading`" as="h2" class="text-lg font-semibold break-words">{{ team.name }}</CardTitle>
          <CardDescription>
            {{ t('teams.list.projects', team.projects) }}
            <template v-if="team.singleSignOnGroup">
              · {{ t('teams.list.group', { group: team.singleSignOnGroup, role: t(`teams.roles.${team.singleSignOnRole}`) }) }}
            </template>
          </CardDescription>
        </CardHeader>
        <CardContent class="grid gap-6">
          <form
            v-if="editing[team.id]"
            class="grid max-w-xl gap-4"
            novalidate
            :aria-label="t('teams.list.editOf', { name: team.name })"
            @submit.prevent="saveEdit(team)"
          >
            <FormField :id="`team-${team.id}-name`" v-slot="field" :label="t('teams.form.name')" :error="editErrors[team.id]">
              <Input v-bind="field" v-model="editing[team.id]!.name" autocomplete="off" maxlength="100" class="h-9" />
            </FormField>
            <div class="grid gap-4 sm:grid-cols-2">
              <FormField :id="`team-${team.id}-group`" v-slot="field" :label="t('teams.form.group')" :hint="t('teams.form.groupHint')">
                <Input v-bind="field" v-model="editing[team.id]!.group" autocomplete="off" spellcheck="false" class="h-9" />
              </FormField>
              <FormField :id="`team-${team.id}-group-role`" v-slot="field" :label="t('teams.form.groupRole')">
                <select v-bind="field" v-model="editing[team.id]!.groupRole" :class="selectClass">
                  <option v-for="option in teamRoles" :key="option" :value="option">{{ t(`teams.roles.${option}`) }}</option>
                </select>
              </FormField>
            </div>
            <div class="flex flex-wrap gap-2">
              <Button type="submit" :disabled="busy === team.id">{{ t('teams.list.save') }}</Button>
              <Button type="button" variant="outline" @click="delete editing[team.id]">{{ t('common.cancel') }}</Button>
            </div>
          </form>
          <div v-else class="flex flex-wrap gap-2">
            <Button type="button" variant="outline" size="sm" :aria-label="t('teams.list.editOf', { name: team.name })" @click="startEdit(team)">
              {{ t('teams.list.edit') }}
            </Button>
            <Button
              type="button"
              variant="destructive"
              size="sm"
              :aria-label="t('teams.list.deleteOf', { name: team.name })"
              data-testid="team-delete"
              @click="askDelete(team)"
            >
              {{ t('teams.list.delete') }}
            </Button>
          </div>

          <div class="grid gap-3">
            <h3 class="font-semibold">{{ t('teams.members.title') }}</h3>
            <p v-if="team.members.length === 0" class="text-muted-foreground">{{ t('teams.members.empty') }}</p>
            <Table v-else :label="t('teams.members.label', { name: team.name })">
              <TableHeader>
                <TableRow>
                  <TableHead scope="col">{{ t('teams.members.email') }}</TableHead>
                  <TableHead scope="col">{{ t('teams.members.role') }}</TableHead>
                  <TableHead scope="col" class="hidden sm:table-cell">{{ t('teams.members.actions') }}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow v-for="member in team.members" :key="member.userId" :data-member="member.email">
                  <TableCell class="font-medium break-all whitespace-normal">
                    {{ member.email }}
                    <span v-if="member.fromSingleSignOn" class="text-muted-foreground block text-xs font-normal">{{ t('teams.members.fromSso') }}</span>
                    <span v-if="member.disabled" class="text-muted-foreground block text-xs font-normal">{{ t('teams.members.disabled') }}</span>
                  </TableCell>
                  <TableCell class="whitespace-normal">
                    <select
                      :value="member.role"
                      :class="selectClass"
                      :aria-label="t('teams.members.roleOf', { email: member.email })"
                      :disabled="busy === team.id"
                      data-testid="member-role"
                      @change="
                        change(
                          team,
                          () => api.setTeamMember(team.id, member.userId, ($event.target as HTMLSelectElement).value as TeamRole),
                          t('teams.members.roleChanged', { email: member.email }),
                        )
                      "
                    >
                      <option v-for="option in teamRoles" :key="option" :value="option">{{ t(`teams.roles.${option}`) }}</option>
                    </select>
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      class="mt-2 sm:hidden"
                      :disabled="busy === team.id"
                      :aria-label="t('teams.members.removeOf', { email: member.email, team: team.name })"
                      @click="change(team, () => api.removeTeamMember(team.id, member.userId), t('teams.members.removed', { email: member.email }))"
                    >
                      {{ t('teams.members.remove') }}
                    </Button>
                  </TableCell>
                  <TableCell class="hidden sm:table-cell">
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      :disabled="busy === team.id"
                      :aria-label="t('teams.members.removeOf', { email: member.email, team: team.name })"
                      data-testid="member-remove"
                      @click="change(team, () => api.removeTeamMember(team.id, member.userId), t('teams.members.removed', { email: member.email }))"
                    >
                      {{ t('teams.members.remove') }}
                    </Button>
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>

            <form
              v-if="adding[team.id]"
              class="grid max-w-xl gap-4 sm:grid-cols-[1fr_auto_auto] sm:items-end"
              novalidate
              :aria-label="t('teams.members.addTo', { name: team.name })"
              data-testid="member-add-form"
              @submit.prevent="addMember(team)"
            >
              <FormField :id="`team-${team.id}-user`" v-slot="field" :label="t('teams.members.user')" :hint="t('teams.members.userHint')">
                <select v-bind="field" v-model="adding[team.id]!.userId" :class="selectClass" data-testid="member-user">
                  <option value="">{{ t('teams.members.chooseUser') }}</option>
                  <option v-for="user in candidates(team)" :key="user.id" :value="user.id">{{ user.email }}</option>
                </select>
              </FormField>
              <FormField :id="`team-${team.id}-role`" v-slot="field" :label="t('teams.members.role')">
                <select v-bind="field" v-model="adding[team.id]!.role" :class="selectClass" data-testid="member-new-role">
                  <option v-for="option in teamRoles" :key="option" :value="option">{{ t(`teams.roles.${option}`) }}</option>
                </select>
              </FormField>
              <div>
                <Button type="submit" :disabled="busy === team.id" data-testid="member-add">{{ t('teams.members.add') }}</Button>
              </div>
            </form>
          </div>
        </CardContent>
      </Card>
    </section>

    <Dialog v-model:open="deleteOpen">
      <DialogContent v-if="deleting" class="sm:max-w-md" role="alertdialog">
        <DialogHeader>
          <DialogTitle>{{ t('teams.delete.title', { name: deleting.name }) }}</DialogTitle>
          <DialogDescription>{{ t('teams.delete.body') }}</DialogDescription>
        </DialogHeader>
        <Alert v-if="deleteError" variant="destructive" role="alert">
          <AlertDescription>{{ deleteError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('common.cancel') }}</Button>
          <Button type="button" variant="destructive" :disabled="deleteBusy" data-testid="team-delete-confirm" @click="confirmDelete">
            {{ deleteBusy ? t('teams.delete.deleting') : t('teams.delete.confirm') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </div>
</template>
