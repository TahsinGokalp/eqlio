<script setup lang="ts">
import { ArrowLeftIcon, DownloadIcon, ExternalLinkIcon, PencilIcon, Trash2Icon, UploadIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import {
  api,
  ApiError,
  signBindingKinds,
  signLanguageManifestPath,
  UnauthorizedError,
  ValidationError,
  type SignBindingKind,
  type SignLanguageLibrary,
  type SignLanguageVideo,
  type SignLanguageVideoInput,
} from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'
import { hasRole } from '@/session'

const { t, n, d, te } = useLocaleFormats()
const route = useRoute()
const projectId = computed(() => String(route.params.id))

useDocumentTitle(() => t('signLanguage.title'))

const library = ref<SignLanguageLibrary | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
/** Said to screen reader users after an action. */
const announcement = ref('')
const canEdit = computed(() => hasRole('member'))

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'
const textareaClass =
  'border-input bg-background focus-visible:ring-ring w-full rounded-md border p-2 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

async function load(): Promise<void> {
  try {
    library.value = await api.getSignLanguage(projectId.value)
    error.value = null
  } catch (caught) {
    if (!(caught instanceof UnauthorizedError)) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

watch(projectId, () => void load(), { immediate: true })

function languageName(code: string): string {
  return te(`signLanguage.languages.${code}`) ? t(`signLanguage.languages.${code}`) : code
}

function languageLabel(code: string): string {
  const abbreviation = library.value?.languages.find((l) => l.code === code)?.abbreviation
  return abbreviation ? `${languageName(code)} (${abbreviation})` : languageName(code)
}

function fileSize(bytes: number): string {
  return bytes >= 1024 * 1024
    ? t('reports.megabytes', { size: n(bytes / 1024 / 1024, { maximumFractionDigits: 1 }) })
    : t('reports.kilobytes', { size: n(Math.max(1, Math.round(bytes / 1024))) })
}

function duration(seconds: number | null): string {
  if (seconds === null) return t('signLanguage.videos.durationUnknown')
  const whole = Math.round(seconds)
  return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, '0')}`
}

function copies(video: SignLanguageVideo): string {
  switch (video.renditionStatus) {
    case 'pending':
      return t('signLanguage.videos.copiesPending')
    case 'failed':
      return t('signLanguage.videos.copiesFailed')
    case 'done':
      return video.renditions.map((r) => `${r.height}p (${fileSize(r.fileSize)})`).join(', ')
    default:
      return t('signLanguage.videos.copiesNone')
  }
}

/** The installation's public address for the embed code (the PublicUrl setting), else the address the interface was opened at. */
const origin = ref(window.location.origin)
void api
  .getToolbarScript()
  .then((info) => {
    if (info.publicUrl) origin.value = info.publicUrl.replace(/\/+$/, '')
  })
  .catch(() => undefined)
const manifestPath = computed(() => signLanguageManifestPath(projectId.value))

function embedCode(video: SignLanguageVideo): string {
  const title = t('signLanguage.videos.embedTitle', { title: video.title }).replace(/"/g, '&quot;')
  return `<iframe src="${origin.value}${video.playerPath}" title="${title}" width="480" height="420" allow="fullscreen" style="border:0;max-width:100%"></iframe>`
}

// Upload

const blankUpload = (): SignLanguageVideoInput => ({ title: '', language: '', interpreter: '', transcript: '' })
const upload = ref<SignLanguageVideoInput>(blankUpload())
const uploadErrors = ref<Record<string, string>>({})
const uploadError = ref('')
const uploading = ref(false)
const fileInput = ref<HTMLInputElement | null>(null)

const fileHint = computed(() =>
  library.value
    ? t('signLanguage.upload.fileHint', { size: fileSize(library.value.maxBytes), minutes: n(Math.round(library.value.maxSeconds / 60)) })
    : '',
)

/** The first field with an error, in the order of the form. */
async function focusFirst(prefix: string, errors: Record<string, string>, order: string[]): Promise<void> {
  await nextTick()
  const first = order.find((field) => errors[field])
  if (first) document.getElementById(`${prefix}-${first}`)?.focus()
}

function serverErrors(failure: ValidationError, fields: string[]): Record<string, string> {
  const errors: Record<string, string> = {}
  for (const field of fields) {
    if (failure.fields[field]) errors[field] = t(`signLanguage.errors.${field === 'file' ? 'file' : field}`)
  }
  return errors
}

async function submitUpload(): Promise<void> {
  const file = fileInput.value?.files?.[0]
  const errors: Record<string, string> = {}
  if (!file) errors.file = t('signLanguage.errors.fileRequired')
  if (!upload.value.title.trim()) errors.title = t('signLanguage.errors.title')
  if (!upload.value.language) errors.language = t('signLanguage.errors.language')
  if (!upload.value.transcript.trim()) errors.transcript = t('signLanguage.errors.transcript')
  uploadErrors.value = errors
  uploadError.value = ''
  const order = ['file', 'title', 'language', 'interpreter', 'transcript']
  if (Object.keys(errors).length > 0) {
    await focusFirst('upload', errors, order)
    return
  }

  uploading.value = true
  try {
    const video = await api.uploadSignLanguageVideo(projectId.value, upload.value, file!)
    upload.value = blankUpload()
    if (fileInput.value) fileInput.value.value = ''
    announcement.value = t('signLanguage.upload.done', { title: video.title })
    await load()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      uploadErrors.value = serverErrors(failure, order)
      await focusFirst('upload', uploadErrors.value, order)
    } else if (!(failure instanceof UnauthorizedError)) {
      uploadError.value = commonErrorMessage(failure, t, 'signLanguage.upload.failed')
    }
  } finally {
    uploading.value = false
  }
}

// Editing a video's details

const editing = ref<string | null>(null)
const edit = ref<SignLanguageVideoInput>(blankUpload())
const editErrors = ref<Record<string, string>>({})

async function startEdit(video: SignLanguageVideo): Promise<void> {
  editing.value = video.id
  edit.value = { title: video.title, language: video.language, interpreter: video.interpreter ?? '', transcript: video.transcript }
  editErrors.value = {}
  await nextTick()
  document.getElementById(`edit-${video.id}-title`)?.focus()
}

async function cancelEdit(video: SignLanguageVideo): Promise<void> {
  editing.value = null
  await nextTick()
  document.getElementById(`edit-button-${video.id}`)?.focus()
}

async function saveEdit(video: SignLanguageVideo): Promise<void> {
  const order = ['title', 'language', 'interpreter', 'transcript']
  try {
    await api.updateSignLanguageVideo(projectId.value, video.id, edit.value)
    editing.value = null
    announcement.value = t('signLanguage.videos.saved')
    await load()
    await nextTick()
    document.getElementById(`edit-button-${video.id}`)?.focus()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      editErrors.value = serverErrors(failure, order)
      await focusFirst(`edit-${video.id}`, editErrors.value, order)
    } else if (!(failure instanceof UnauthorizedError)) {
      announcement.value = commonErrorMessage(failure, t)
    }
  }
}

async function remove(video: SignLanguageVideo): Promise<void> {
  if (!window.confirm(t('signLanguage.videos.confirmDelete', { title: video.title }))) return
  try {
    await api.deleteSignLanguageVideo(projectId.value, video.id)
    announcement.value = t('signLanguage.videos.deleted')
    await load()
    await nextTick()
    document.getElementById('videos-heading')?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) announcement.value = commonErrorMessage(failure, t)
  }
}

// Bindings

interface BindingForm {
  kind: SignBindingKind
  url: string
  by: 'heading' | 'selector'
  section: string
}

const bindingForms = ref<Record<string, BindingForm>>({})
const bindingErrors = ref<Record<string, Record<string, string>>>({})

function bindingForm(video: SignLanguageVideo): BindingForm {
  if (!bindingForms.value[video.id]) {
    bindingForms.value[video.id] = { kind: 'page', url: library.value?.coverage.homePage ?? '', by: 'heading', section: '' }
  }
  return bindingForms.value[video.id]!
}

function targetText(binding: SignLanguageVideo['bindings'][number]): string {
  const section = binding.heading ?? binding.selector
  return section ? `${binding.url} (${section})` : binding.url
}

async function addBinding(video: SignLanguageVideo): Promise<void> {
  const form = bindingForm(video)
  const errors: Record<string, string> = {}
  if (!/^https?:\/\/\S+$/i.test(form.url.trim())) errors.url = t('signLanguage.errors.url')
  if (form.kind === 'section' && !form.section.trim()) errors.section = t('signLanguage.errors.section')
  bindingErrors.value[video.id] = errors
  const prefix = `binding-${video.id}`
  if (Object.keys(errors).length > 0) {
    await focusFirst(prefix, errors, ['url', 'section'])
    return
  }

  try {
    await api.addSignLanguageBinding(projectId.value, video.id, {
      kind: form.kind,
      url: form.url.trim(),
      ...(form.kind === 'section' ? { [form.by]: form.section.trim() } : {}),
    })
    form.section = ''
    announcement.value = t('signLanguage.bindings.added')
    await load()
  } catch (failure) {
    if (failure instanceof ValidationError) {
      const server: Record<string, string> = {}
      if (failure.fields.selector || failure.fields.heading) server.section = t('signLanguage.errors.section')
      if (failure.fields.url) server.url = t('signLanguage.errors.binding')
      if (Object.keys(server).length === 0) server.url = t('signLanguage.bindings.failed')
      bindingErrors.value[video.id] = server
      await focusFirst(prefix, server, ['url', 'section'])
    } else if (!(failure instanceof UnauthorizedError)) {
      announcement.value = commonErrorMessage(failure, t, 'signLanguage.bindings.failed')
    }
  }
}

async function removeBinding(video: SignLanguageVideo, bindingId: number): Promise<void> {
  try {
    await api.deleteSignLanguageBinding(projectId.value, video.id, bindingId)
    announcement.value = t('signLanguage.bindings.removed')
    await load()
    await nextTick()
    document.getElementById(`bindings-${video.id}`)?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) announcement.value = commonErrorMessage(failure, t)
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
      {{ t('signLanguage.back') }}
    </RouterLink>

    <PageHeading>{{ t('signLanguage.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-3xl">{{ t('signLanguage.intro') }}</p>

    <Alert data-testid="sign-public">
      <AlertTitle>{{ t('signLanguage.publicTitle') }}</AlertTitle>
      <AlertDescription>{{ t('signLanguage.public') }}</AlertDescription>
    </Alert>

    <p class="sr-only" role="status">{{ announcement }}</p>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('signLanguage.notFound') : t('signLanguage.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!library && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="library">
      <section aria-labelledby="coverage-heading" class="grid max-w-4xl gap-3" data-testid="sign-coverage">
        <h2 id="coverage-heading" class="text-lg font-semibold">{{ t('signLanguage.coverage.heading') }}</h2>
        <p class="wrap-anywhere" data-testid="sign-home">
          {{ library.coverage.homePageCovered ? t('signLanguage.coverage.homeCovered', { url: library.coverage.homePage }) : t('signLanguage.coverage.homeMissing', { url: library.coverage.homePage }) }}
        </p>
        <p class="text-muted-foreground text-sm">{{ t('signLanguage.coverage.bitv') }}</p>
        <p data-testid="sign-scanned">
          {{
            library.coverage.scannedAt
              ? t('signLanguage.coverage.scanned', {
                  date: d(new Date(library.coverage.scannedAt), { dateStyle: 'medium' }),
                  covered: n(library.coverage.coveredScannedPages),
                  total: n(library.coverage.scannedPages),
                })
              : t('signLanguage.coverage.noScan')
          }}
        </p>
        <h3 class="text-base font-semibold">{{ t('signLanguage.coverage.pagesHeading') }}</h3>
        <p v-if="library.coverage.pages.length === 0" class="text-muted-foreground text-sm">{{ t('signLanguage.coverage.none') }}</p>
        <table v-else class="w-full text-left text-sm" data-testid="sign-pages">
          <thead>
            <tr class="border-b">
              <th scope="col" class="py-2 pr-3 font-medium">{{ t('signLanguage.coverage.page') }}</th>
              <th scope="col" class="py-2 pr-3 font-medium">{{ t('signLanguage.coverage.bound') }}</th>
              <th scope="col" class="py-2 font-medium">{{ t('signLanguage.coverage.videos') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="page in library.coverage.pages" :key="page.url" class="border-b align-top">
              <td class="py-2 pr-3 break-all">{{ page.url }}</td>
              <td class="py-2 pr-3">
                <span v-if="page.wholePage">{{ t('signLanguage.coverage.wholePage') }}</span>
                <span v-if="page.sections > 0" class="block">{{ t('signLanguage.coverage.sections', { count: n(page.sections) }) }}</span>
              </td>
              <td class="py-2">{{ page.videos.join(', ') }}</td>
            </tr>
          </tbody>
        </table>
        <p v-if="library.coverage.documents + library.coverage.videos > 0" class="text-sm">
          {{ t('signLanguage.coverage.extra', { documents: n(library.coverage.documents), videos: n(library.coverage.videos) }) }}
        </p>
        <Button as-child variant="outline" class="w-fit">
          <a :href="manifestPath" download="eqlio-sign-language.json" data-testid="sign-download">
            <DownloadIcon aria-hidden="true" />
            {{ t('signLanguage.toolbar.download') }}
          </a>
        </Button>
      </section>

      <section v-if="canEdit" aria-labelledby="upload-heading" class="grid max-w-3xl gap-4" data-testid="sign-upload">
        <h2 id="upload-heading" class="text-lg font-semibold">{{ t('signLanguage.upload.heading') }}</h2>
        <form class="grid gap-4 rounded-xl border p-4" novalidate @submit.prevent="submitUpload">
          <FormField id="upload-file" v-slot="field" :label="t('signLanguage.upload.file')" :hint="fileHint" :error="uploadErrors.file">
            <input v-bind="field" ref="fileInput" type="file" accept="video/mp4,video/webm" class="text-sm" data-testid="sign-file" />
          </FormField>
          <FormField id="upload-title" v-slot="field" :label="t('signLanguage.upload.title')" :error="uploadErrors.title">
            <Input v-bind="field" v-model="upload.title" maxlength="200" autocomplete="off" />
          </FormField>
          <FormField id="upload-language" v-slot="field" :label="t('signLanguage.upload.language')" :error="uploadErrors.language">
            <select v-bind="field" v-model="upload.language" :class="selectClass">
              <option value="" disabled>{{ t('signLanguage.upload.choose') }}</option>
              <option v-for="language in library.languages" :key="language.code" :value="language.code">{{ languageLabel(language.code) }}</option>
            </select>
          </FormField>
          <FormField id="upload-interpreter" v-slot="field" :label="t('signLanguage.upload.interpreter')" :hint="t('signLanguage.upload.interpreterHint')" :error="uploadErrors.interpreter">
            <Input v-bind="field" v-model="upload.interpreter" maxlength="200" autocomplete="off" />
          </FormField>
          <FormField id="upload-transcript" v-slot="field" :label="t('signLanguage.upload.transcript')" :hint="t('signLanguage.upload.transcriptHint')" :error="uploadErrors.transcript">
            <textarea v-bind="field" v-model="upload.transcript" rows="5" :class="textareaClass" />
          </FormField>
          <p v-if="uploadError" class="text-destructive text-sm" role="alert">{{ uploadError }}</p>
          <Button type="submit" class="w-fit" :disabled="uploading" data-testid="sign-submit">
            <UploadIcon aria-hidden="true" />
            {{ uploading ? t('signLanguage.upload.uploading') : t('signLanguage.upload.submit') }}
          </Button>
        </form>
      </section>

      <section aria-labelledby="videos-heading" class="grid max-w-4xl gap-4">
        <h2 id="videos-heading" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('signLanguage.videos.heading') }}</h2>
        <p v-if="library.videos.length === 0" class="text-muted-foreground" data-testid="sign-empty">{{ t('signLanguage.videos.empty') }}</p>
        <ul v-else class="grid gap-4" data-testid="sign-videos">
          <li v-for="video in library.videos" :key="video.id" class="bg-card grid gap-3 rounded-lg border p-4" data-testid="sign-video">
            <h3 class="text-base font-semibold wrap-anywhere">{{ video.title }}</h3>

            <form v-if="editing === video.id" class="grid gap-4" novalidate @submit.prevent="saveEdit(video)">
              <FormField :id="`edit-${video.id}-title`" v-slot="field" :label="t('signLanguage.upload.title')" :error="editErrors.title">
                <Input v-bind="field" v-model="edit.title" maxlength="200" autocomplete="off" />
              </FormField>
              <FormField :id="`edit-${video.id}-language`" v-slot="field" :label="t('signLanguage.upload.language')" :error="editErrors.language">
                <select v-bind="field" v-model="edit.language" :class="selectClass">
                  <option v-for="language in library.languages" :key="language.code" :value="language.code">{{ languageLabel(language.code) }}</option>
                </select>
              </FormField>
              <FormField :id="`edit-${video.id}-interpreter`" v-slot="field" :label="t('signLanguage.upload.interpreter')" :error="editErrors.interpreter">
                <Input v-bind="field" v-model="edit.interpreter" maxlength="200" autocomplete="off" />
              </FormField>
              <FormField :id="`edit-${video.id}-transcript`" v-slot="field" :label="t('signLanguage.upload.transcript')" :error="editErrors.transcript">
                <textarea v-bind="field" v-model="edit.transcript" rows="5" :class="textareaClass" />
              </FormField>
              <div class="flex flex-wrap gap-2">
                <Button type="submit">{{ t('signLanguage.videos.save') }}</Button>
                <Button type="button" variant="outline" @click="cancelEdit(video)">{{ t('signLanguage.videos.cancel') }}</Button>
              </div>
            </form>

            <template v-else>
              <dl class="grid gap-x-4 gap-y-1 text-sm sm:grid-cols-[auto_1fr]">
                <dt class="text-muted-foreground">{{ t('signLanguage.videos.language') }}</dt>
                <dd>{{ languageLabel(video.language) }}</dd>
                <dt class="text-muted-foreground">{{ t('signLanguage.videos.duration') }}</dt>
                <dd>{{ duration(video.durationSeconds) }}</dd>
                <dt class="text-muted-foreground">{{ t('signLanguage.videos.size') }}</dt>
                <dd class="break-all">
                  <a :href="video.filePath" target="_blank" rel="noopener" class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4">
                    {{ video.fileName }}
                    <ExternalLinkIcon class="size-4 shrink-0" aria-hidden="true" />
                  </a>
                  ({{ fileSize(video.fileSize) }})
                </dd>
                <dt class="text-muted-foreground">{{ t('signLanguage.videos.copies') }}</dt>
                <dd data-testid="sign-copies">{{ copies(video) }}</dd>
                <template v-if="video.interpreter">
                  <dt class="text-muted-foreground">{{ t('signLanguage.videos.interpreter') }}</dt>
                  <dd>{{ video.interpreter }}</dd>
                </template>
              </dl>
              <details class="text-sm">
                <summary class="min-h-6 cursor-pointer font-medium">{{ t('signLanguage.videos.transcript') }}</summary>
                <p class="mt-1 whitespace-pre-line">{{ video.transcript }}</p>
              </details>
              <div v-if="canEdit" class="flex flex-wrap gap-2">
                <Button :id="`edit-button-${video.id}`" type="button" variant="outline" size="sm" @click="startEdit(video)">
                  <PencilIcon aria-hidden="true" />
                  {{ t('signLanguage.videos.edit') }}
                  <span class="sr-only">{{ video.title }}</span>
                </Button>
                <Button type="button" variant="outline" size="sm" data-testid="sign-delete" @click="remove(video)">
                  <Trash2Icon aria-hidden="true" />
                  {{ t('signLanguage.videos.delete') }}
                  <span class="sr-only">{{ video.title }}</span>
                </Button>
              </div>
            </template>

            <div class="grid gap-2">
              <h4 :id="`bindings-${video.id}`" tabindex="-1" class="text-sm font-semibold outline-hidden">{{ t('signLanguage.bindings.heading') }}</h4>
              <p v-if="video.bindings.length === 0" class="text-muted-foreground text-sm">{{ t('signLanguage.bindings.none') }}</p>
              <ul v-else class="grid gap-2 text-sm" data-testid="sign-bindings">
                <li v-for="binding in video.bindings" :key="binding.id" class="flex flex-wrap items-center gap-2" data-testid="sign-binding">
                  <span class="font-medium">{{ t(`signLanguage.bindings.kind.${binding.kind}`) }}:</span>
                  <span class="min-w-0 break-all">{{ targetText(binding) }}</span>
                  <Button v-if="canEdit" type="button" variant="outline" size="sm" @click="removeBinding(video, binding.id)">
                    {{ t('signLanguage.bindings.remove') }}
                    <span class="sr-only">{{ t(`signLanguage.bindings.kind.${binding.kind}`) }} {{ targetText(binding) }}</span>
                  </Button>
                </li>
              </ul>

              <form v-if="canEdit" class="grid gap-3 rounded-md border p-3" novalidate data-testid="sign-binding-form" @submit.prevent="addBinding(video)">
                <FormField :id="`binding-${video.id}-kind`" v-slot="field" :label="t('signLanguage.bindings.kindLabel')" :hint="t(`signLanguage.bindings.kindHint.${bindingForm(video).kind}`)">
                  <select v-bind="field" v-model="bindingForm(video).kind" :class="selectClass">
                    <option v-for="kind in signBindingKinds" :key="kind" :value="kind">{{ t(`signLanguage.bindings.kind.${kind}`) }}</option>
                  </select>
                </FormField>
                <FormField :id="`binding-${video.id}-url`" v-slot="field" :label="t(`signLanguage.bindings.url.${bindingForm(video).kind}`)" :error="bindingErrors[video.id]?.url">
                  <Input v-bind="field" v-model="bindingForm(video).url" type="url" inputmode="url" autocomplete="off" />
                </FormField>
                <template v-if="bindingForm(video).kind === 'section'">
                  <fieldset class="grid gap-2">
                    <legend class="text-sm font-medium">{{ t('signLanguage.bindings.sectionBy') }}</legend>
                    <div class="flex flex-wrap gap-4 text-sm">
                      <label class="flex min-h-6 items-center gap-2">
                        <input v-model="bindingForm(video).by" type="radio" value="heading" class="accent-primary size-4" />
                        {{ t('signLanguage.bindings.headingText') }}
                      </label>
                      <label class="flex min-h-6 items-center gap-2">
                        <input v-model="bindingForm(video).by" type="radio" value="selector" class="accent-primary size-4" />
                        {{ t('signLanguage.bindings.selector') }}
                      </label>
                    </div>
                  </fieldset>
                  <FormField
                    :id="`binding-${video.id}-section`"
                    v-slot="field"
                    :label="bindingForm(video).by === 'heading' ? t('signLanguage.bindings.headingText') : t('signLanguage.bindings.selector')"
                    :error="bindingErrors[video.id]?.section"
                  >
                    <Input v-bind="field" v-model="bindingForm(video).section" maxlength="500" autocomplete="off" :class="bindingForm(video).by === 'selector' ? 'font-mono' : ''" />
                  </FormField>
                </template>
                <Button type="submit" variant="outline" class="w-fit" data-testid="sign-bind">{{ t('signLanguage.bindings.add') }}</Button>
              </form>
            </div>

            <div class="grid gap-1">
              <label :for="`embed-${video.id}`" class="text-sm font-semibold">{{ t('signLanguage.videos.embed') }}</label>
              <p :id="`embed-${video.id}-hint`" class="text-muted-foreground text-sm">{{ t('signLanguage.videos.embedHint') }}</p>
              <textarea
                :id="`embed-${video.id}`"
                readonly
                rows="3"
                :aria-describedby="`embed-${video.id}-hint`"
                :class="`${textareaClass} font-mono`"
                :value="embedCode(video)"
                data-testid="sign-embed"
              />
            </div>
          </li>
        </ul>
      </section>
    </template>
  </div>
</template>
