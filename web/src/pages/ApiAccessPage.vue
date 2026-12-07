<script setup lang="ts">
import { CopyIcon, ExternalLinkIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import {
  api,
  openApiPath,
  UnauthorizedError,
  ValidationError,
  type ApiToken,
  type ApiTokenLifetime,
  type ApiTokenScope,
  type CreatedApiToken,
  type OpenApiDescription,
} from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import RevokeApiTokenDialog from '@/components/tokens/RevokeApiTokenDialog.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

const { t, d } = useLocaleFormats()

const nameMaxLength = 100
const methods = ['get', 'post', 'put', 'patch', 'delete'] as const
/** A viewer's tokens can only read, like the viewer. */
const scopes: ApiTokenScope[] = hasRole('member') ? ['readWrite', 'read'] : ['read']
const lifetimes: ApiTokenLifetime[] = [7, 30, 90, 365, null]
const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

const tokens = ref<ApiToken[]>([])
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

const name = ref('')
const scope = ref<ApiTokenScope>(scopes[0]!)
/** The select's value: the number of days, or 'never'. */
const lifetime = ref<string>('90')
const nameError = ref('')
const formError = ref('')
const creating = ref(false)
const created = ref<CreatedApiToken | null>(null)

const revoking = ref<ApiToken | null>(null)
const revokeOpen = ref(false)

const description = ref<OpenApiDescription | null>(null)
const descriptionFailed = ref(false)

const origin = window.location.origin
/** A read-only token cannot start a scan, so its example only reads one. */
const readOnlyExample = computed(() => created.value?.token.scope === 'read')
const example = computed(() => {
  const secret = created.value?.secret ?? '<token>'
  const read = [`curl ${origin}/api/scans/<scan-id> \\`, `  -H "Authorization: Bearer ${secret}"`]
  if (readOnlyExample.value) {
    return read.join('\n')
  }
  return [
    `curl -X POST ${origin}/api/projects/<project-id>/scans \\`,
    `  -H "Authorization: Bearer ${secret}" \\`,
    `  -H "Content-Type: application/json" -d '{}'`,
    '',
    ...read,
  ].join('\n')
})

/** Read once per load, so an expired token's row does not change while the page is open. */
const now = ref(Date.now())

function isExpired(token: ApiToken): boolean {
  return token.expiresAt !== null && Date.parse(token.expiresAt) <= now.value
}

/** Operations grouped by their first tag, in the order the description lists them. */
const groups = computed(() => {
  const result = new Map<string, { method: string; path: string; summary: string }[]>()
  for (const [path, item] of Object.entries(description.value?.paths ?? {})) {
    for (const method of methods) {
      const operation = item[method]
      if (!operation) {
        continue
      }
      const tag = operation.tags?.[0] ?? 'Other'
      if (!result.has(tag)) {
        result.set(tag, [])
      }
      result.get(tag)!.push({ method: method.toUpperCase(), path, summary: operation.summary ?? '' })
    }
  }
  return [...result.entries()].map(([tag, operations]) => ({ tag, operations }))
})

async function loadTokens() {
  try {
    tokens.value = await api.listApiTokens()
    now.value = Date.now()
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

async function loadDescription() {
  try {
    description.value = await api.getOpenApi()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      descriptionFailed.value = true
    }
  }
}

onMounted(() => Promise.all([loadTokens(), loadDescription()]))

async function create() {
  formError.value = ''
  const value = name.value.trim()
  nameError.value = !value
    ? t('api.tokens.errors.nameRequired')
    : value.length > nameMaxLength
      ? t('api.tokens.errors.nameTooLong', { max: nameMaxLength })
      : ''
  if (nameError.value) {
    await nextTick()
    document.getElementById('token-name')?.focus()
    return
  }

  creating.value = true
  try {
    created.value = await api.createApiToken({
      name: value,
      scope: scope.value,
      expiresInDays: lifetime.value === 'never' ? null : (Number(lifetime.value) as ApiTokenLifetime),
    })
    name.value = ''
    await loadTokens()
    await nextTick()
    document.getElementById('token-secret')?.focus()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      nameError.value = failure.fields.name?.[0] ? t('api.tokens.errors.rejected') : t('api.tokens.createFailed')
      await nextTick()
      document.getElementById('token-name')?.focus()
    } else {
      formError.value = commonErrorMessage(failure, t, 'api.tokens.createFailed')
    }
  } finally {
    creating.value = false
  }
}

async function copy(text: string, message: string) {
  try {
    await navigator.clipboard.writeText(text)
    toast.success(message)
  } catch {
    toast.error(t('api.copyFailed'))
  }
}

function askRevoke(token: ApiToken) {
  revoking.value = token
  revokeOpen.value = true
}

async function revoked() {
  toast.success(t('api.revoke.revoked'))
  if (created.value && created.value.token.id === revoking.value?.id) {
    created.value = null
  }
  await loadTokens()
}

function formatDate(value: string | null): string {
  return value ? d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' }) : t('api.tokens.never')
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('api.title') }}</PageHeading>

    <div class="text-muted-foreground grid max-w-prose gap-2">
      <p>{{ t('api.intro') }}</p>
      <p>{{ t('api.security') }}</p>
    </div>

    <section aria-labelledby="api-tokens-heading">
      <Card>
        <CardHeader>
          <CardTitle id="api-tokens-heading" as="h2" class="text-lg font-semibold">{{ t('api.tokens.title') }}</CardTitle>
          <CardDescription>{{ t('api.tokens.hint') }}</CardDescription>
        </CardHeader>
        <CardContent class="grid gap-6">
          <form class="grid max-w-xl gap-4" novalidate @submit.prevent="create">
            <Alert v-if="formError" variant="destructive" role="alert">
              <AlertDescription>{{ formError }}</AlertDescription>
            </Alert>
            <FormField id="token-name" v-slot="field" :label="t('api.tokens.name')" :hint="t('api.tokens.nameHint')" :error="nameError">
              <Input v-bind="field" v-model="name" autocomplete="off" :maxlength="nameMaxLength + 50" class="h-9" />
            </FormField>
            <div class="grid gap-4 sm:grid-cols-2">
              <FormField id="token-scope" v-slot="field" :label="t('api.tokens.scope')" :hint="t('api.tokens.scopeHint')">
                <select v-bind="field" v-model="scope" :class="selectClass" data-testid="token-scope">
                  <option v-for="option in scopes" :key="option" :value="option">{{ t(`api.tokens.scopes.${option}`) }}</option>
                </select>
              </FormField>
              <FormField id="token-lifetime" v-slot="field" :label="t('api.tokens.lifetime')" :hint="t('api.tokens.lifetimeHint')">
                <select v-bind="field" v-model="lifetime" :class="selectClass" data-testid="token-lifetime">
                  <option v-for="option in lifetimes" :key="option ?? 'never'" :value="option === null ? 'never' : String(option)">
                    {{ t(`api.tokens.lifetimes.${option ?? 'never'}`) }}
                  </option>
                </select>
              </FormField>
            </div>
            <div>
              <Button type="submit" :disabled="creating" data-testid="create-token">
                {{ creating ? t('api.tokens.creating') : t('api.tokens.create') }}
              </Button>
            </div>
          </form>

          <div role="status" aria-live="polite">
            <Alert v-if="created" data-testid="created-token">
              <AlertTitle>{{ t('api.tokens.createdTitle', { name: created.token.name }) }}</AlertTitle>
              <AlertDescription class="grid gap-3">
                <p>{{ t('api.tokens.createdBody') }}</p>
                <div class="flex flex-wrap items-end gap-2">
                  <div class="grid min-w-0 flex-1 gap-1">
                    <label for="token-secret" class="text-foreground text-sm font-medium">{{ t('api.tokens.secret') }}</label>
                    <Input id="token-secret" :model-value="created.secret" readonly spellcheck="false" class="h-9 font-mono" @focus="($event.target as HTMLInputElement).select()" />
                  </div>
                  <Button type="button" variant="outline" data-testid="copy-secret" @click="copy(created.secret, t('api.tokens.copied'))">
                    <CopyIcon aria-hidden="true" />
                    {{ t('api.tokens.copy') }}
                  </Button>
                </div>
              </AlertDescription>
            </Alert>
          </div>

          <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
          <p v-else-if="loadState === 'loadFailed'" class="text-destructive">{{ t('api.tokens.loadFailed') }}</p>
          <p v-else-if="tokens.length === 0" class="text-muted-foreground">{{ t('api.tokens.empty') }}</p>
          <Table v-else :label="t('api.tokens.listLabel')">
            <TableHeader>
              <TableRow>
                <TableHead scope="col" class="whitespace-normal">{{ t('api.tokens.name') }}</TableHead>
                <TableHead scope="col" class="hidden sm:table-cell">{{ t('api.tokens.start') }}</TableHead>
                <TableHead scope="col" class="hidden sm:table-cell">{{ t('api.tokens.scope') }}</TableHead>
                <TableHead scope="col" class="hidden md:table-cell">{{ t('api.tokens.createdAt') }}</TableHead>
                <TableHead scope="col" class="hidden lg:table-cell">{{ t('api.tokens.expiresAt') }}</TableHead>
                <TableHead scope="col" class="whitespace-normal">{{ t('api.tokens.lastUsedAt') }}</TableHead>
                <TableHead scope="col" class="text-right whitespace-normal">
                  <!-- Below the small breakpoint the column holds only the revoke button; its name stays for screen readers. -->
                  <span class="sr-only sm:not-sr-only">{{ t('api.tokens.actions') }}</span>
                </TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              <TableRow v-for="token in tokens" :key="token.id" :data-token="token.id">
                <TableCell class="font-medium whitespace-normal">
                  {{ token.name }}
                  <span v-if="token.revokedAt" class="text-muted-foreground block text-xs font-normal">
                    {{ t('api.tokens.revokedAt', { date: formatDate(token.revokedAt) }) }}
                  </span>
                  <span v-else-if="isExpired(token)" class="text-muted-foreground block text-xs font-normal" data-testid="token-expired">
                    {{ t('api.tokens.expiredAt', { date: formatDate(token.expiresAt) }) }}
                  </span>
                  <span class="text-muted-foreground block text-xs font-normal sm:hidden">{{ t(`api.tokens.scopes.${token.scope}`) }}</span>
                  <span v-if="!token.revokedAt && !isExpired(token)" class="text-muted-foreground block text-xs font-normal lg:hidden" data-testid="token-expires-inline">
                    {{ token.expiresAt ? t('api.tokens.expiresOn', { date: formatDate(token.expiresAt) }) : t('api.tokens.neverExpires') }}
                  </span>
                </TableCell>
                <TableCell class="hidden font-mono sm:table-cell">{{ token.hint }}…</TableCell>
                <TableCell class="hidden whitespace-normal sm:table-cell" data-testid="token-scope-cell">{{ t(`api.tokens.scopes.${token.scope}`) }}</TableCell>
                <TableCell class="hidden whitespace-normal md:table-cell">{{ formatDate(token.createdAt) }}</TableCell>
                <TableCell class="hidden whitespace-normal lg:table-cell" data-testid="token-expires-cell">
                  {{ token.expiresAt ? formatDate(token.expiresAt) : t('api.tokens.noExpiry') }}
                </TableCell>
                <TableCell class="whitespace-normal">{{ formatDate(token.lastUsedAt) }}</TableCell>
                <TableCell class="text-right">
                  <Button
                    v-if="!token.revokedAt && !isExpired(token)"
                    type="button"
                    variant="outline"
                    size="icon"
                    :aria-label="t('api.tokens.revoke', { name: token.name })"
                    :title="t('api.tokens.revoke', { name: token.name })"
                    data-testid="revoke-token"
                    @click="askRevoke(token)"
                  >
                    <Trash2Icon aria-hidden="true" />
                  </Button>
                  <!-- The first column says the token was revoked or has expired; at narrow widths it is not repeated here. -->
                  <span v-else class="text-muted-foreground hidden text-sm sm:inline">{{ token.revokedAt ? t('api.tokens.revoked') : t('api.tokens.expired') }}</span>
                </TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="api-usage-heading">
      <Card>
        <CardHeader>
          <CardTitle id="api-usage-heading" as="h2" class="text-lg font-semibold">{{ t('api.usage.title') }}</CardTitle>
          <CardDescription>{{ t('api.usage.hint') }}</CardDescription>
        </CardHeader>
        <CardContent class="grid gap-3">
          <p v-if="readOnlyExample" class="text-muted-foreground text-sm" data-testid="read-only-example">{{ t('api.usage.readOnly') }}</p>
          <pre
            class="bg-muted overflow-x-auto rounded-md p-3 font-mono text-sm"
            tabindex="0"
            :aria-label="t('api.usage.exampleLabel')"
            data-testid="curl-example"
          >{{ example }}</pre>
          <div>
            <Button type="button" variant="outline" size="sm" @click="copy(example, t('api.usage.copied'))">
              <CopyIcon aria-hidden="true" />
              {{ t('api.usage.copy') }}
            </Button>
          </div>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="api-reference-heading">
      <Card>
        <CardHeader class="flex flex-wrap items-center justify-between gap-3">
          <div class="grid gap-1.5">
            <CardTitle id="api-reference-heading" as="h2" class="text-lg font-semibold">{{ t('api.reference.title') }}</CardTitle>
            <CardDescription>{{ t('api.reference.hint') }}</CardDescription>
          </div>
          <Button as-child variant="outline" size="sm">
            <a :href="openApiPath" target="_blank" rel="noopener" data-testid="openapi-link">
              <ExternalLinkIcon aria-hidden="true" />
              {{ t('api.reference.open') }}
              <span class="sr-only">{{ t('api.reference.newTab') }}</span>
            </a>
          </Button>
        </CardHeader>
        <CardContent class="grid gap-6">
          <p v-if="descriptionFailed" class="text-destructive">{{ t('api.reference.loadFailed') }}</p>
          <p v-else-if="!description" class="text-muted-foreground">{{ t('common.loading') }}</p>
          <div v-for="group in groups" v-else :key="group.tag" class="grid gap-2">
            <h3 :id="`api-tag-${group.tag}`" lang="en" class="font-semibold">{{ group.tag }}</h3>
            <Table :label="t('api.reference.tableLabel', { tag: group.tag })" class="md:table-fixed">
              <TableHeader>
                <TableRow>
                  <TableHead scope="col" class="w-24">{{ t('api.reference.method') }}</TableHead>
                  <TableHead scope="col" class="md:w-2/5">{{ t('api.reference.path') }}</TableHead>
                  <TableHead scope="col" class="hidden md:table-cell">{{ t('api.reference.summary') }}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow v-for="operation in group.operations" :key="operation.method + operation.path">
                  <TableCell class="font-mono text-xs font-semibold">{{ operation.method }}</TableCell>
                  <TableCell class="font-mono text-xs break-all whitespace-normal">
                    {{ operation.path }}
                    <span lang="en" class="text-muted-foreground block font-sans md:hidden">{{ operation.summary }}</span>
                  </TableCell>
                  <TableCell lang="en" class="hidden whitespace-normal md:table-cell">{{ operation.summary }}</TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </div>
        </CardContent>
      </Card>
    </section>

    <RevokeApiTokenDialog v-if="revoking" v-model:open="revokeOpen" :token="revoking" @revoked="revoked" />
  </div>
</template>
