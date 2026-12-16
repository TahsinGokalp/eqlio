<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon, PlusIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { api, ApiError, UnauthorizedError, ValidationError, type ContentPageList } from '@/api'
import ContentPageForm, { type ContentPageFields } from '@/components/contentPages/ContentPageForm.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { audioLanguageName } from '@/lib/audioVersions'
import { checkFields, emptyFields, errorControl, errorOrder, inputOf, serverErrors } from '@/lib/contentPages'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'
import { hasRole } from '@/session'

const { t, d, n, locale } = useLocaleFormats()
const route = useRoute()
const router = useRouter()
const projectId = computed(() => String(route.params.id))

useDocumentTitle(() => t('contentPages.title'))

const list = ref<ContentPageList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const canEdit = computed(() => hasRole('member'))

async function load(): Promise<void> {
  try {
    list.value = await api.listContentPages(projectId.value)
    error.value = null
  } catch (caught) {
    if (!(caught instanceof UnauthorizedError)) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

watch(projectId, () => void load(), { immediate: true })

const fields = ref<ContentPageFields>(emptyFields(locale.value))
const errors = ref<Record<string, string>>({})
const failure = ref('')
const creating = ref(false)

async function focusFirst(): Promise<void> {
  await nextTick()
  const first = errorOrder.find((field) => errors.value[field])
  if (first) document.getElementById(errorControl('create', first))?.focus()
}

async function create(): Promise<void> {
  errors.value = checkFields(fields.value, t)
  failure.value = ''
  if (Object.keys(errors.value).length > 0) {
    await focusFirst()
    return
  }

  creating.value = true
  try {
    const page = await api.createContentPage(projectId.value, inputOf(fields.value, true))
    await router.push({ name: 'project-content-page', params: { id: projectId.value, pageId: page.id }, state: { created: true } })
  } catch (caught) {
    if (caught instanceof ValidationError) {
      errors.value = serverErrors(caught.fields, fields.value.language, t)
      if (Object.keys(errors.value).length === 0) failure.value = t('contentPages.create.failed')
      await focusFirst()
    } else if (!(caught instanceof UnauthorizedError)) {
      failure.value = commonErrorMessage(caught, t, 'contentPages.create.failed')
    }
  } finally {
    creating.value = false
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'project', params: { id: projectId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('contentPages.back') }}
    </RouterLink>

    <PageHeading>{{ t('contentPages.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-3xl">{{ t('contentPages.intro') }}</p>

    <Alert class="max-w-3xl" data-testid="content-notice">
      <AlertTitle>{{ t('contentPages.noticeTitle') }}</AlertTitle>
      <AlertDescription>{{ t('contentPages.notice') }}</AlertDescription>
    </Alert>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('contentPages.notFound') : t('contentPages.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!list && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="list">
      <p v-if="list.baseUrl" class="max-w-3xl text-sm break-words" data-testid="content-base">
        {{ t(`contentPages.base.${list.baseSource}`, { url: list.baseUrl }) }}
      </p>
      <Alert v-else variant="destructive" class="max-w-3xl">
        <AlertDescription>{{ t('contentPages.qr.noAddress') }}</AlertDescription>
      </Alert>

      <section aria-labelledby="pages-heading" class="grid max-w-4xl gap-3">
        <h2 id="pages-heading" class="text-lg font-semibold">{{ t('contentPages.list.heading') }}</h2>
        <p v-if="list.items.length === 0" class="text-muted-foreground" data-testid="content-empty">{{ t('contentPages.list.empty') }}</p>
        <ul v-else class="grid gap-3" data-testid="content-pages">
          <li v-for="page in list.items" :key="page.id" class="bg-card grid gap-2 rounded-lg border p-4" data-testid="content-page">
            <h3 class="text-base font-semibold wrap-anywhere">
              <RouterLink
                :to="{ name: 'project-content-page', params: { id: projectId, pageId: page.id } }"
                class="text-primary underline underline-offset-4"
              >
                {{ page.title }}
              </RouterLink>
            </h3>
            <dl class="grid gap-x-4 gap-y-1 text-sm sm:grid-cols-[auto_1fr]">
              <dt class="text-muted-foreground">{{ t('contentPages.list.address') }}</dt>
              <dd class="font-mono break-all">{{ page.address ?? page.path }}</dd>
              <dt class="text-muted-foreground">{{ t('contentPages.list.language') }}</dt>
              <dd :lang="locale">{{ audioLanguageName(page.language, locale) }}</dd>
              <dt class="text-muted-foreground">{{ t('contentPages.list.offers') }}</dt>
              <dd data-testid="content-offers">
                {{ page.alternatives.length ? page.alternatives.map((a) => t(`contentPages.alternatives.${a}`)).join(', ') : t('contentPages.list.offersNothing') }}
              </dd>
              <dt class="text-muted-foreground">{{ t('contentPages.list.opens') }}</dt>
              <dd>{{ n(page.openCount) }}</dd>
              <dt class="text-muted-foreground">{{ t('contentPages.list.updated') }}</dt>
              <dd>{{ d(new Date(page.updatedAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</dd>
            </dl>
            <a
              :href="page.path"
              target="_blank"
              rel="noopener"
              class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
            >
              {{ t('contentPages.list.open') }}
              <span class="sr-only">{{ page.title }} {{ t('contentPages.newTab') }}</span>
              <ExternalLinkIcon class="size-4 shrink-0" aria-hidden="true" />
            </a>
          </li>
        </ul>
      </section>

      <section v-if="canEdit" aria-labelledby="create-heading" class="grid max-w-3xl gap-4" data-testid="content-create">
        <h2 id="create-heading" class="text-lg font-semibold">{{ t('contentPages.create.heading') }}</h2>
        <form class="grid gap-4 rounded-xl border p-4" novalidate @submit.prevent="create">
          <ContentPageForm v-model="fields" prefix="create" :options="list" :errors="errors" creating />
          <p v-if="failure" class="text-destructive text-sm" role="alert">{{ failure }}</p>
          <Button type="submit" class="w-fit" :disabled="creating" data-testid="content-submit">
            <PlusIcon aria-hidden="true" />
            {{ creating ? t('contentPages.create.creating') : t('contentPages.create.submit') }}
          </Button>
        </form>
      </section>
    </template>
  </div>
</template>
