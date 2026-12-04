<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import {
  api,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  type NamedValueInput,
  type SiteAuthentication,
  type SiteAuthenticationInput,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'

/**
 * The sign-in details the project's scans send to its site: basic authentication, headers and cookies. Values are
 * stored encrypted and never shown again; a stored value is kept by leaving its field empty.
 */
const props = defineProps<{ projectId: string }>()
const emit = defineEmits<{ addExcludes: [patterns: string[]] }>()

const { t } = useI18n()

const maxEntries = 20

const kinds = ['headers', 'cookies'] as const
type Kind = (typeof kinds)[number]

interface Row {
  key: number
  name: string
  value: string
  /** The value is stored on the server; an empty field keeps it. */
  stored: boolean
}

const auth = ref<SiteAuthentication | null>(null)
const loadState = ref<'loading' | 'loaded' | 'loadFailed'>('loading')

const basicOn = ref<string[]>([])
const userName = ref('')
const password = ref('')
const rows = ref<Record<Kind, Row[]>>({ headers: [], cookies: [] })
const signInPattern = ref('')

const errors = ref<Record<string, string>>({})
const formError = ref('')
const saving = ref(false)
const removeOpen = ref(false)
const removeError = ref('')
const adding = ref(false)

let nextKey = 0

/** Stored values can only be kept while the project is still on the site they were entered for. */
const canKeep = computed(() => !!auth.value?.configured && auth.value.originMatches && !auth.value.unreadable)

function reset(saved: SiteAuthentication | null) {
  const keep = !!saved?.configured && saved.originMatches && !saved.unreadable
  basicOn.value = saved?.hasBasic ? ['on'] : []
  userName.value = ''
  password.value = ''
  rows.value = {
    headers: (saved?.headerNames ?? []).map((name) => ({ key: nextKey++, name, value: '', stored: keep })),
    cookies: (saved?.cookieNames ?? []).map((name) => ({ key: nextKey++, name, value: '', stored: keep })),
  }
  signInPattern.value = saved?.signInPattern ?? ''
  errors.value = {}
  formError.value = ''
}

onMounted(async () => {
  try {
    auth.value = await api.getProjectAuthentication(props.projectId)
    reset(auth.value)
    loadState.value = 'loaded'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
})

const basic = computed({
  get: () => basicOn.value,
  set: (value: string[]) => {
    basicOn.value = value
  },
})
const basicStored = computed(() => canKeep.value && !!auth.value?.hasBasic)

const summary = computed(() => {
  const saved = auth.value
  if (!saved?.configured) {
    return ''
  }
  const parts: string[] = []
  if (saved.hasBasic) {
    parts.push(t('siteAuth.summary.basic'))
  }
  if (saved.headerNames.length > 0) {
    parts.push(t('siteAuth.summary.headers', { names: saved.headerNames.join(', ') }))
  }
  if (saved.cookieNames.length > 0) {
    parts.push(t('siteAuth.summary.cookies', { names: saved.cookieNames.join(', ') }))
  }
  return parts.join('; ')
})

function addRow(kind: Kind) {
  const row: Row = { key: nextKey++, name: '', value: '', stored: false }
  rows.value[kind].push(row)
  void nextTick(() => document.getElementById(`auth-${kind}-${row.key}-name`)?.focus())
}

async function removeRow(kind: Kind, index: number) {
  rows.value[kind].splice(index, 1)
  errors.value = {}
  await nextTick()
  document.getElementById(`auth-${kind}-add`)?.focus()
}

function rowLabel(kind: Kind, index: number) {
  return t(`siteAuth.${kind}.item`, { number: index + 1 })
}

function valueHint(kind: Kind, row: Row) {
  return row.stored ? t('siteAuth.keepHint') : kind === 'headers' ? t('siteAuth.headers.valueHint') : undefined
}

function input(): SiteAuthenticationInput | null {
  const found: Record<string, string> = {}
  let basicInput: SiteAuthenticationInput['basic'] = null
  if (basicOn.value.length > 0) {
    if (userName.value.trim() === '' && password.value === '' && basicStored.value) {
      basicInput = {}
    } else if (userName.value.trim() === '') {
      found['basic.userName'] = t('siteAuth.errors.userName')
    } else {
      basicInput = { userName: userName.value.trim(), password: password.value }
    }
  }

  const lists: Record<Kind, NamedValueInput[]> = { headers: [], cookies: [] }
  for (const kind of ['headers', 'cookies'] as const) {
    rows.value[kind].forEach((row, index) => {
      if (row.name.trim() === '') {
        found[`${kind}[${index}].name`] = t(`siteAuth.errors.${kind}.name`)
      }
      if (row.value === '' && !row.stored) {
        found[`${kind}[${index}].value`] = t(`siteAuth.errors.${kind}.valueMissing`)
      }
      lists[kind].push({ name: row.name.trim(), value: row.value === '' && row.stored ? null : row.value })
    })
  }

  if (Object.keys(found).length === 0 && !basicInput && lists.headers.length === 0 && lists.cookies.length === 0) {
    found.basic = t('siteAuth.errors.none')
  }

  errors.value = found
  if (Object.keys(found).length > 0) {
    return null
  }
  return { basic: basicInput, headers: lists.headers, cookies: lists.cookies, signInPattern: signInPattern.value.trim() || null }
}

/** Server errors by field, in the interface's language. */
function serverErrors(failure: ValidationError) {
  const found: Record<string, string> = {}
  for (const field of Object.keys(failure.fields)) {
    const match = /^(headers|cookies)\[(\d+)\]\.(name|value)$/.exec(field)
    if (match) {
      const kind = match[1] as Kind
      const row = rows.value[kind][Number(match[2])]
      found[field] =
        match[3] === 'name'
          ? t(`siteAuth.errors.${kind}.name`)
          : row && row.value === ''
            ? t('siteAuth.errors.enterAgain')
            : t(`siteAuth.errors.${kind}.value`)
    } else if (field === 'basic.userName') {
      found[field] = userName.value.trim() === '' ? t('siteAuth.errors.enterAgain') : t('siteAuth.errors.userName')
    } else if (field === 'basic.password') {
      found[field] = t('siteAuth.errors.password')
    } else if (field === 'signInPattern') {
      found[field] = t('siteAuth.errors.signInPattern')
    } else if (field === 'headers' || field === 'cookies') {
      found[field] = t('siteAuth.errors.tooMany', { max: maxEntries })
    } else {
      found.basic = t('siteAuth.errors.none')
    }
  }
  return found
}

/** The id of the control a field's error belongs to. */
function controlId(field: string) {
  const match = /^(headers|cookies)\[(\d+)\]\.(name|value)$/.exec(field)
  if (match) {
    const row = rows.value[match[1] as Kind][Number(match[2])]
    return row ? `auth-${match[1]}-${row.key}-${match[3]}` : `auth-${match[1]}-add`
  }
  return (
    { 'basic.userName': 'auth-user-name', 'basic.password': 'auth-password', signInPattern: 'auth-sign-in-pattern', basic: 'auth-basic' } as Record<
      string,
      string
    >
  )[field] ?? (field === 'headers' || field === 'cookies' ? `auth-${field}-add` : 'auth-basic')
}

function errorFor(kind: Kind, index: number, part: 'name' | 'value') {
  return errors.value[`${kind}[${index}].${part}`]
}

async function focusFirstError() {
  const first = Object.keys(errors.value)[0]
  if (!first) {
    return false
  }
  await nextTick()
  const id = controlId(first)
  const element = document.getElementById(id) ?? document.querySelector<HTMLElement>(`#${id} input`)
  element?.focus()
  return true
}

async function save() {
  formError.value = ''
  const body = input()
  if (!body) {
    await focusFirstError()
    return
  }
  saving.value = true
  try {
    auth.value = await api.updateProjectAuthentication(props.projectId, body)
    reset(auth.value)
    toast.success(t('siteAuth.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      errors.value = serverErrors(failure)
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'siteAuth.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

function askRemove() {
  removeError.value = ''
  removeOpen.value = true
}

async function confirmRemove() {
  removeError.value = ''
  try {
    await api.deleteProjectAuthentication(props.projectId)
  } catch (failure) {
    if (!(failure instanceof NotFoundError)) {
      removeError.value = commonErrorMessage(failure, t, 'siteAuth.removeFailed')
      return
    }
  }
  auth.value = auth.value ? { ...auth.value, configured: false, hasBasic: false, headerNames: [], cookieNames: [], signInPattern: null, suggestedExcludePatterns: [] } : null
  reset(null)
  removeOpen.value = false
  toast.success(t('siteAuth.removed'))
  await nextTick()
  document.getElementById('auth-heading')?.focus()
}

async function addSuggestions() {
  if (!auth.value) {
    return
  }
  adding.value = true
  emit('addExcludes', [...auth.value.suggestedExcludePatterns])
}

/** Called by the page once the exclude patterns were saved (or not), so the suggestion shows what is left. */
async function refresh() {
  adding.value = false
  try {
    const fresh = await api.getProjectAuthentication(props.projectId)
    if (auth.value) {
      auth.value.suggestedExcludePatterns = fresh.suggestedExcludePatterns
    }
  } catch {
    // The suggestion stays as it was.
  }
}

defineExpose({ refresh })
</script>

<template>
  <section aria-labelledby="auth-heading" data-testid="auth-section">
    <Card>
      <CardHeader>
        <CardTitle id="auth-heading" as="h2" tabindex="-1" class="text-lg font-semibold">{{ t('siteAuth.heading') }}</CardTitle>
        <CardDescription class="max-w-3xl">{{ t('siteAuth.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-6">
        <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
        <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
          <AlertDescription>{{ t('siteAuth.loadFailed') }}</AlertDescription>
        </Alert>
        <template v-else-if="auth">
          <div class="grid max-w-3xl gap-3" data-testid="auth-status">
            <p v-if="!auth.configured" class="text-muted-foreground text-sm">{{ t('siteAuth.none') }}</p>
            <template v-else>
              <p class="text-sm">{{ t('siteAuth.set', { origin: auth.origin }) }}</p>
              <p class="text-sm">{{ summary }}</p>
            </template>
            <Alert v-if="auth.configured && auth.unreadable" variant="destructive" data-testid="auth-unreadable">
              <AlertDescription>{{ t('siteAuth.unreadable') }}</AlertDescription>
            </Alert>
            <Alert v-else-if="auth.configured && !auth.originMatches" variant="destructive" data-testid="auth-moved">
              <AlertDescription>{{ t('siteAuth.moved', { origin: auth.origin }) }}</AlertDescription>
            </Alert>
            <div
              v-if="auth.configured && auth.suggestedExcludePatterns.length > 0"
              class="grid gap-2 rounded-lg border p-4 text-sm"
              data-testid="auth-suggestion"
            >
              <p>{{ t('siteAuth.suggestion') }}</p>
              <p class="font-mono break-all">{{ auth.suggestedExcludePatterns.join(' ') }}</p>
              <Button type="button" variant="outline" size="sm" class="w-full sm:w-fit" :disabled="adding" data-testid="auth-add-excludes" @click="addSuggestions">
                {{ t('siteAuth.addSuggestion') }}
              </Button>
            </div>
          </div>

          <form class="grid max-w-3xl gap-5" novalidate data-testid="auth-form" @submit.prevent="save">
            <ChoiceGroup
              id="auth-basic"
              v-model="basic"
              type="checkbox"
              :legend="t('siteAuth.basic.legend')"
              :hint="t('siteAuth.basic.hint')"
              :options="[{ value: 'on', label: t('siteAuth.basic.label') }]"
              :error="errors.basic"
            />
            <div v-if="basicOn.length > 0" class="grid gap-4 sm:grid-cols-2">
              <FormField
                id="auth-user-name"
                v-slot="field"
                :label="t('siteAuth.basic.userName')"
                :hint="basicStored ? t('siteAuth.basic.keepHint') : undefined"
                :error="errors['basic.userName']"
              >
                <Input v-bind="field" v-model="userName" autocomplete="off" spellcheck="false" maxlength="200" class="h-9" />
              </FormField>
              <FormField id="auth-password" v-slot="field" :label="t('siteAuth.basic.password')" :error="errors['basic.password']">
                <Input v-bind="field" v-model="password" type="password" autocomplete="new-password" maxlength="500" class="h-9" />
              </FormField>
            </div>

            <fieldset v-for="kind in kinds" :key="kind" class="grid min-w-0 gap-3" :data-testid="`auth-${kind}`">
              <legend class="mb-1 text-sm font-medium">{{ t(`siteAuth.${kind}.legend`) }}</legend>
              <p class="text-muted-foreground text-sm">{{ t(`siteAuth.${kind}.hint`) }}</p>
              <div v-for="(row, index) in rows[kind]" :key="row.key" class="grid min-w-0 gap-3 rounded-lg border p-3" role="group" :aria-label="rowLabel(kind, index)">
                <div class="grid gap-3 sm:grid-cols-2">
                  <FormField :id="`auth-${kind}-${row.key}-name`" v-slot="field" :label="t(`siteAuth.${kind}.name`)" :error="errorFor(kind, index, 'name')">
                    <Input v-bind="field" v-model="row.name" autocomplete="off" spellcheck="false" maxlength="100" class="h-9 font-mono" :readonly="row.stored" />
                  </FormField>
                  <FormField
                    :id="`auth-${kind}-${row.key}-value`"
                    v-slot="field"
                    :label="t(`siteAuth.${kind}.value`)"
                    :hint="valueHint(kind, row)"
                    :error="errorFor(kind, index, 'value')"
                  >
                    <Input v-bind="field" v-model="row.value" type="password" autocomplete="new-password" spellcheck="false" maxlength="4000" class="h-9 font-mono" />
                  </FormField>
                </div>
                <Button type="button" variant="outline" size="sm" class="w-full sm:w-fit" @click="removeRow(kind, index)">
                  {{ t(`siteAuth.${kind}.remove`) }}<span class="sr-only">: {{ row.name || rowLabel(kind, index) }}</span>
                </Button>
              </div>
              <p v-if="errors[kind]" class="text-destructive text-sm">{{ errors[kind] }}</p>
              <Button
                v-if="rows[kind].length < maxEntries"
                :id="`auth-${kind}-add`"
                type="button"
                variant="outline"
                size="sm"
                class="w-full sm:w-fit"
                :data-testid="`auth-${kind}-add`"
                @click="addRow(kind)"
              >
                {{ t(`siteAuth.${kind}.add`) }}
              </Button>
            </fieldset>

            <FormField id="auth-sign-in-pattern" v-slot="field" :label="t('siteAuth.signInPattern')" :hint="t('siteAuth.signInPatternHint')" :error="errors.signInPattern">
              <Input v-bind="field" v-model="signInPattern" autocomplete="off" spellcheck="false" maxlength="500" class="h-9 font-mono" />
            </FormField>

            <p class="text-muted-foreground text-sm">{{ t('siteAuth.formNote') }}</p>

            <Alert v-if="formError" variant="destructive" role="alert">
              <AlertDescription>{{ formError }}</AlertDescription>
            </Alert>
            <div class="flex flex-wrap gap-3">
              <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="auth-save">
                {{ saving ? t('siteAuth.saving') : t('siteAuth.save') }}
              </Button>
              <Button
                v-if="auth.configured"
                type="button"
                variant="outline"
                class="w-full sm:w-fit"
                data-testid="auth-remove"
                @click="askRemove"
              >
                {{ t('siteAuth.remove') }}
              </Button>
            </div>
          </form>
        </template>
      </CardContent>
    </Card>

    <Dialog v-model:open="removeOpen">
      <DialogContent class="sm:max-w-md" role="alertdialog">
        <DialogHeader>
          <DialogTitle>{{ t('siteAuth.removeTitle') }}</DialogTitle>
          <DialogDescription>{{ t('siteAuth.removeBody') }}</DialogDescription>
        </DialogHeader>
        <Alert v-if="removeError" variant="destructive" role="alert">
          <AlertDescription>{{ removeError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="removeOpen = false">{{ t('siteAuth.cancel') }}</Button>
          <Button type="button" variant="destructive" data-testid="auth-remove-confirm" @click="confirmRemove">{{ t('siteAuth.remove') }}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </section>
</template>
