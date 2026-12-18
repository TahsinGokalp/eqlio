<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon, PlusIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import {
  api,
  ApiError,
  ConflictError,
  UnauthorizedError,
  ValidationError,
  type AudioTextFormat,
  type AudioVersion,
  type AudioVersionList,
} from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { audioLanguages, audioLanguageName, isLanguageTag } from '@/lib/audioVersions'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'
import { hasRole } from '@/session'

const { t, d, n, locale } = useLocaleFormats()
const route = useRoute()
const router = useRouter()
const projectId = computed(() => String(route.params.id))

useDocumentTitle(() => t('audioVersions.title'))

const list = ref<AudioVersionList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const canEdit = computed(() => hasRole('member'))

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'
const textareaClass =
  'border-input bg-background focus-visible:ring-ring w-full rounded-md border p-2 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

async function load(): Promise<void> {
  try {
    list.value = await api.listAudioVersions(projectId.value)
    error.value = null
  } catch (caught) {
    if (!(caught instanceof UnauthorizedError)) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

watch(projectId, () => void load(), { immediate: true })

function languageName(tag: string): string {
  return audioLanguageName(tag, locale.value)
}

function fileSize(bytes: number): string {
  return bytes >= 1024 * 1024
    ? t('reports.megabytes', { size: n(bytes / 1024 / 1024, { maximumFractionDigits: 1 }) })
    : t('reports.kilobytes', { size: n(Math.max(1, Math.round(bytes / 1024))) })
}

// Making a version

const mode = ref<'file' | 'text'>('file')
const title = ref('')
const language = ref<string>(audioLanguages.includes(locale.value) ? locale.value : 'en')
const otherLanguage = ref('')
const text = ref('')
const format = ref<AudioTextFormat>('text')
const fileInput = ref<HTMLInputElement | null>(null)
const errors = ref<Record<string, string>>({})
const failure = ref('')
const creating = ref(false)

const chosenLanguage = computed(() => (language.value === 'other' ? otherLanguage.value.trim() : language.value))

async function focusFirst(): Promise<void> {
  await nextTick()
  const first = ['file', 'text', 'language', 'other', 'title'].find((field) => errors.value[field])
  if (first) document.getElementById(`create-${first}`)?.focus()
}

async function create(): Promise<void> {
  const found: Record<string, string> = {}
  const file = fileInput.value?.files?.[0]
  if (mode.value === 'file' && !file) found.file = t('audioVersions.errors.fileRequired')
  if (mode.value === 'text' && !text.value.trim()) found.text = t('audioVersions.errors.textRequired')
  if (language.value === 'other' && !isLanguageTag(otherLanguage.value)) found.other = t('audioVersions.errors.language')
  errors.value = found
  failure.value = ''
  if (Object.keys(found).length > 0) {
    await focusFirst()
    return
  }

  creating.value = true
  try {
    const version: AudioVersion =
      mode.value === 'file'
        ? await api.uploadAudioVersion(projectId.value, file!, chosenLanguage.value, title.value.trim())
        : await api.createAudioVersionFromText(projectId.value, text.value, format.value, chosenLanguage.value, title.value.trim())
    await router.push({
      name: 'project-audio-version',
      params: { id: projectId.value, versionId: version.id },
      state: { created: true, imageOnlyPages: [...version.imageOnlyPages] },
    })
  } catch (caught) {
    if (caught instanceof ConflictError) {
      const code = caught.code ?? 'noText'
      errors.value = { [mode.value === 'file' ? 'file' : 'text']: t(`audioVersions.problems.${['scanned', 'encrypted', 'unreadable'].includes(code) ? code : 'noText'}`) }
      await focusFirst()
    } else if (caught instanceof ValidationError) {
      const server: Record<string, string> = {}
      if (caught.fields.file) server.file = t('audioVersions.errors.file', { size: fileSize(list.value?.maxBytes ?? 0) })
      if (caught.fields.text) server.text = t('audioVersions.errors.textRequired')
      if (caught.fields.language) server[language.value === 'other' ? 'other' : 'language'] = t('audioVersions.errors.language')
      if (caught.fields.title) server.title = t('audioVersions.errors.title')
      if (Object.keys(server).length === 0) failure.value = t('audioVersions.create.failed')
      errors.value = server
      await focusFirst()
    } else if (!(caught instanceof UnauthorizedError)) {
      failure.value = commonErrorMessage(caught, t, 'audioVersions.create.failed')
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
      {{ t('audioVersions.back') }}
    </RouterLink>

    <PageHeading>{{ t('audioVersions.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-3xl">{{ t('audioVersions.intro') }}</p>

    <Alert class="max-w-3xl" data-testid="audio-notice">
      <AlertTitle>{{ t('audioVersions.noticeTitle') }}</AlertTitle>
      <AlertDescription>{{ t('audioVersions.notice') }}</AlertDescription>
    </Alert>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('audioVersions.notFound') : t('audioVersions.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!list && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="list">
      <p class="max-w-3xl text-sm" data-testid="audio-speech">
        {{
          list.speech.configured
            ? t('audioVersions.speech.configured', { host: list.speech.host })
            : t('audioVersions.speech.browserOnly')
        }}
      </p>

      <section aria-labelledby="versions-heading" class="grid max-w-4xl gap-3">
        <h2 id="versions-heading" class="text-lg font-semibold">{{ t('audioVersions.list.heading') }}</h2>
        <p v-if="list.items.length === 0" class="text-muted-foreground" data-testid="audio-empty">{{ t('audioVersions.list.empty') }}</p>
        <ul v-else class="grid gap-3" data-testid="audio-versions">
          <li v-for="version in list.items" :key="version.id" class="bg-card grid gap-2 rounded-lg border p-4" data-testid="audio-version">
            <h3 class="text-base font-semibold wrap-anywhere">
              <RouterLink
                :to="{ name: 'project-audio-version', params: { id: projectId, versionId: version.id } }"
                class="text-primary underline underline-offset-4"
              >
                {{ version.title }}
              </RouterLink>
            </h3>
            <dl class="grid gap-x-4 gap-y-1 text-sm sm:grid-cols-[auto_1fr]">
              <dt class="text-muted-foreground">{{ t('audioVersions.list.language') }}</dt>
              <dd :lang="locale">{{ languageName(version.language) }}</dd>
              <dt class="text-muted-foreground">{{ t('audioVersions.list.source') }}</dt>
              <dd class="break-all">{{ version.fileName ?? t(`audioVersions.source.${version.source}`) }}</dd>
              <dt class="text-muted-foreground">{{ t('audioVersions.list.sections') }}</dt>
              <dd>{{ n(version.sections) }}</dd>
              <dt class="text-muted-foreground">{{ t('audioVersions.list.state') }}</dt>
              <dd data-testid="audio-state">
                {{ version.confirmed ? t('audioVersions.list.confirmed') : t('audioVersions.list.unconfirmed') }}
                · {{ t(`audioVersions.audio.status.${version.audioStatus}`) }}
              </dd>
              <dt class="text-muted-foreground">{{ t('audioVersions.list.updated') }}</dt>
              <dd>{{ d(new Date(version.updatedAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</dd>
            </dl>
            <a
              :href="`/api/projects/${projectId}/audio-versions/${version.id}/page`"
              target="_blank"
              rel="noopener"
              class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
            >
              {{ t('audioVersions.list.listen') }}
              <span class="sr-only">{{ version.title }} {{ t('audioVersions.newTab') }}</span>
              <ExternalLinkIcon class="size-4 shrink-0" aria-hidden="true" />
            </a>
          </li>
        </ul>
      </section>

      <section v-if="canEdit" aria-labelledby="create-heading" class="grid max-w-3xl gap-4" data-testid="audio-create">
        <h2 id="create-heading" class="text-lg font-semibold">{{ t('audioVersions.create.heading') }}</h2>
        <form class="grid gap-4 rounded-xl border p-4" novalidate @submit.prevent="create">
          <fieldset class="grid gap-2">
            <legend class="text-sm font-medium">{{ t('audioVersions.create.from') }}</legend>
            <div class="flex flex-wrap gap-4 text-sm">
              <label class="flex min-h-6 items-center gap-2">
                <input v-model="mode" type="radio" value="file" class="accent-primary size-4" data-testid="audio-mode-file" />
                {{ t('audioVersions.create.fromFile') }}
              </label>
              <label class="flex min-h-6 items-center gap-2">
                <input v-model="mode" type="radio" value="text" class="accent-primary size-4" data-testid="audio-mode-text" />
                {{ t('audioVersions.create.fromText') }}
              </label>
            </div>
          </fieldset>

          <FormField
            v-if="mode === 'file'"
            id="create-file"
            v-slot="field"
            :label="t('audioVersions.create.file')"
            :hint="t('audioVersions.create.fileHint', { size: fileSize(list.maxBytes) })"
            :error="errors.file"
          >
            <input
              v-bind="field"
              ref="fileInput"
              type="file"
              accept=".pdf,.html,.htm,.md,.markdown,.txt,application/pdf,text/html,text/markdown,text/plain"
              class="text-sm"
              data-testid="audio-file"
            />
          </FormField>
          <template v-else>
            <FormField id="create-format" v-slot="field" :label="t('audioVersions.create.format')">
              <select v-bind="field" v-model="format" :class="selectClass" data-testid="audio-format">
                <option value="text">{{ t('audioVersions.source.text') }}</option>
                <option value="markdown">{{ t('audioVersions.source.markdown') }}</option>
                <option value="html">{{ t('audioVersions.source.html') }}</option>
              </select>
            </FormField>
            <FormField id="create-text" v-slot="field" :label="t('audioVersions.create.text')" :hint="t('audioVersions.create.textHint')" :error="errors.text">
              <textarea v-bind="field" v-model="text" rows="10" :class="textareaClass" data-testid="audio-text" />
            </FormField>
          </template>

          <FormField id="create-language" v-slot="field" :label="t('audioVersions.create.language')" :hint="t('audioVersions.create.languageHint')" :error="errors.language">
            <select v-bind="field" v-model="language" :class="selectClass" data-testid="audio-language">
              <option v-for="code in audioLanguages" :key="code" :value="code">{{ languageName(code) }}</option>
              <option value="other">{{ t('audioVersions.create.otherLanguage') }}</option>
            </select>
          </FormField>
          <FormField
            v-if="language === 'other'"
            id="create-other"
            v-slot="field"
            :label="t('audioVersions.create.languageTag')"
            :hint="t('audioVersions.create.languageTagHint')"
            :error="errors.other"
          >
            <Input v-bind="field" v-model="otherLanguage" maxlength="35" autocomplete="off" spellcheck="false" class="h-9 w-48 font-mono" />
          </FormField>
          <FormField id="create-title" v-slot="field" :label="t('audioVersions.create.titleLabel')" :hint="t('audioVersions.create.titleHint')" :error="errors.title">
            <Input v-bind="field" v-model="title" maxlength="300" autocomplete="off" class="h-9" />
          </FormField>

          <p v-if="failure" class="text-destructive text-sm" role="alert">{{ failure }}</p>
          <Button type="submit" class="w-fit" :disabled="creating" data-testid="audio-submit">
            <PlusIcon aria-hidden="true" />
            {{ creating ? t('audioVersions.create.creating') : t('audioVersions.create.submit') }}
          </Button>
        </form>
      </section>
    </template>
  </div>
</template>
