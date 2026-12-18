<script setup lang="ts">
import { ArrowDownIcon, ArrowLeftIcon, ArrowUpIcon, DownloadIcon, ExternalLinkIcon, PlusIcon, Share2Icon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onBeforeUnmount, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import {
  api,
  ApiError,
  audioVersionExportPath,
  ConflictError,
  UnauthorizedError,
  ValidationError,
  type AudioVersion,
  type AudioVersionList,
} from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import ShareReportDialog from '@/components/scans/ShareReportDialog.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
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
const versionId = computed(() => String(route.params.versionId))

const version = ref<AudioVersion | null>(null)
const settings = ref<AudioVersionList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const announcement = ref('')
const canEdit = computed(() => hasRole('member'))

useDocumentTitle(() => (version.value ? `${version.value.title} – ${t('audioVersions.title')}` : t('audioVersions.title')))

/** Set by the page that made the version: it was just made, and which PDF pages were images without text. */
const navigationState = router.options.history.state as { created?: unknown; imageOnlyPages?: unknown } | undefined
const created = ref(Boolean(navigationState?.created))
const imageOnlyPages = ref<number[]>(Array.isArray(navigationState?.imageOnlyPages) ? (navigationState.imageOnlyPages as number[]) : [])

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'
const textareaClass =
  'border-input bg-background focus-visible:ring-ring w-full rounded-md border p-2 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

// The form

interface SectionDraft {
  heading: string
  level: number
  text: string
  key: number
}

let nextKey = 0
const title = ref('')
const language = ref('en')
const otherLanguage = ref('')
const sections = ref<SectionDraft[]>([])
const confirmed = ref(false)
const errors = ref<Record<string, string>>({})
const saving = ref(false)
const saveFailure = ref('')

function fill(value: AudioVersion): void {
  version.value = value
  title.value = value.title
  if (audioLanguages.includes(value.language)) {
    language.value = value.language
    otherLanguage.value = ''
  } else {
    language.value = 'other'
    otherLanguage.value = value.language
  }
  sections.value = value.sections.map((s) => ({ heading: s.heading ?? '', level: s.level, text: s.text, key: nextKey++ }))
  confirmed.value = value.confirmed
}

async function load(): Promise<void> {
  try {
    const [loaded, list] = await Promise.all([
      api.getAudioVersion(projectId.value, versionId.value),
      api.listAudioVersions(projectId.value),
    ])
    fill(loaded)
    settings.value = list
    error.value = null
    watchAudio()
  } catch (caught) {
    if (!(caught instanceof UnauthorizedError)) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

watch([projectId, versionId], () => void load(), { immediate: true })

const chosenLanguage = computed(() => (language.value === 'other' ? otherLanguage.value.trim() : language.value))

function languageName(tag: string): string {
  return audioLanguageName(tag, locale.value)
}

function sectionName(section: { heading: string | null }, index: number): string {
  return section.heading?.trim() || (index === 0 ? t('audioVersions.edit.beginning') : t('audioVersions.edit.untitled', { number: n(index + 1) }))
}

async function focus(id: string): Promise<void> {
  await nextTick()
  document.getElementById(id)?.focus()
}

async function move(index: number, by: -1 | 1): Promise<void> {
  const target = index + by
  if (target < 0 || target >= sections.value.length) return
  const list = sections.value
  ;[list[index], list[target]] = [list[target]!, list[index]!]
  announcement.value = t('audioVersions.edit.moved', { name: sectionName(list[target]!, target), position: n(target + 1), count: n(list.length) })
  const key = list[target]!.key
  await focus(by < 0 ? (target === 0 ? `section-${key}-down` : `section-${key}-up`) : target === list.length - 1 ? `section-${key}-up` : `section-${key}-down`)
}

async function remove(index: number): Promise<void> {
  const [removed] = sections.value.splice(index, 1)
  announcement.value = t('audioVersions.edit.removed', { name: sectionName(removed!, index) })
  const next = sections.value[Math.min(index, sections.value.length - 1)]
  await focus(next ? `section-${next.key}-heading` : 'add-section')
}

async function add(after: number): Promise<void> {
  const section: SectionDraft = { heading: '', level: sections.value[after]?.level ?? 1, text: '', key: nextKey++ }
  sections.value.splice(after + 1, 0, section)
  await focus(`section-${section.key}-heading`)
}

/** Joins a section's text to the one before it, for a heading the extraction took for a new section by mistake. */
async function merge(index: number): Promise<void> {
  if (index === 0) return
  const previous = sections.value[index - 1]!
  const current = sections.value[index]!
  const parts = [previous.text.trim(), current.heading.trim(), current.text.trim()].filter((p) => p.length > 0)
  previous.text = parts.join('\n\n')
  sections.value.splice(index, 1)
  announcement.value = t('audioVersions.edit.merged', { name: sectionName(previous, index - 1) })
  await focus(`section-${previous.key}-text`)
}

async function save(): Promise<void> {
  const found: Record<string, string> = {}
  if (!title.value.trim()) found.title = t('audioVersions.errors.title')
  if (language.value === 'other' && !isLanguageTag(otherLanguage.value)) found.other = t('audioVersions.errors.language')
  if (sections.value.length === 0) found.sections = t('audioVersions.errors.sections')
  sections.value.forEach((section, index) => {
    if (!section.heading.trim() && !section.text.trim()) found[`sections[${index}].text`] = t('audioVersions.errors.sectionEmpty')
  })
  errors.value = found
  saveFailure.value = ''
  if (Object.keys(found).length > 0) {
    await focusFirstError()
    return
  }

  saving.value = true
  try {
    const saved = await api.updateAudioVersion(projectId.value, versionId.value, {
      title: title.value.trim(),
      language: chosenLanguage.value,
      sections: sections.value.map((s) => ({ heading: s.heading.trim() || null, level: s.level, text: s.text })),
      confirmed: confirmed.value,
    })
    const hadAudio = version.value?.audioStatus === 'done'
    fill(saved)
    announcement.value = hadAudio && saved.audioStatus === 'none' ? t('audioVersions.edit.savedAudioRemoved') : t('audioVersions.edit.saved')
  } catch (caught) {
    if (caught instanceof ValidationError) {
      const server: Record<string, string> = {}
      for (const field of Object.keys(caught.fields)) {
        if (field === 'title') server.title = t('audioVersions.errors.title')
        else if (field === 'language') server[language.value === 'other' ? 'other' : 'language'] = t('audioVersions.errors.language')
        else if (field.endsWith('.heading')) server[field] = t('audioVersions.errors.heading')
        else if (field.endsWith('.text')) server[field] = t('audioVersions.errors.sectionText')
        else server.sections = t('audioVersions.errors.sectionsLimit')
      }
      errors.value = server
      await focusFirstError()
    } else if (!(caught instanceof UnauthorizedError)) {
      saveFailure.value = commonErrorMessage(caught, t, 'audioVersions.edit.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

async function focusFirstError(): Promise<void> {
  await nextTick()
  if (errors.value.title) return void document.getElementById('edit-title')?.focus()
  if (errors.value.language) return void document.getElementById('edit-language')?.focus()
  if (errors.value.other) return void document.getElementById('edit-other')?.focus()
  if (errors.value.sections) return void document.getElementById('sections-heading')?.focus()
  const index = sections.value.findIndex((_, i) => errors.value[`sections[${i}].heading`] || errors.value[`sections[${i}].text`])
  const section = sections.value[index]
  if (section) document.getElementById(errors.value[`sections[${index}].heading`] ? `section-${section.key}-heading` : `section-${section.key}-text`)?.focus()
}

// Server-made audio

const audioOpen = ref(false)
const audioBusy = ref(false)
const audioFailure = ref('')
let poll: ReturnType<typeof setTimeout> | undefined

const speaks = computed(() => {
  const speech = settings.value?.speech
  const tag = version.value?.language
  if (!speech?.configured || !tag) return false
  return speech.anyLanguage || speech.languages.some((l) => l.toLowerCase() === tag.toLowerCase() || l.toLowerCase() === tag.split('-')[0]!.toLowerCase())
})

const characters = computed(() => version.value?.sections.reduce((sum, s) => sum + s.text.length + (s.heading?.length ?? 0), 0) ?? 0)

function watchAudio(): void {
  clearTimeout(poll)
  if (version.value?.audioStatus !== 'pending') return
  poll = setTimeout(async () => {
    try {
      const loaded = await api.getAudioVersion(projectId.value, versionId.value)
      if (version.value) {
        const before = version.value.audioStatus
        Object.assign(version.value, {
          audioStatus: loaded.audioStatus,
          audioVoice: loaded.audioVoice,
          audioBytes: loaded.audioBytes,
          audioError: loaded.audioError,
        })
        if (before === 'pending' && loaded.audioStatus !== 'pending') {
          announcement.value = t(`audioVersions.audio.finished.${loaded.audioStatus === 'done' ? 'done' : 'failed'}`)
        }
      }
    } catch {
      // Tried again on the next round.
    }
    watchAudio()
  }, 3000)
}

onBeforeUnmount(() => clearTimeout(poll))

async function makeAudio(): Promise<void> {
  audioBusy.value = true
  audioFailure.value = ''
  try {
    const started = await api.makeAudioVersionAudio(projectId.value, versionId.value)
    if (version.value) Object.assign(version.value, { audioStatus: started.audioStatus, audioError: null, updatedAt: started.updatedAt })
    audioOpen.value = false
    announcement.value = t('audioVersions.audio.started')
    watchAudio()
  } catch (caught) {
    if (caught instanceof ConflictError) {
      audioFailure.value = t(caught.code === 'noVoice' ? 'audioVersions.audio.noVoice' : 'audioVersions.audio.notConfigured')
    } else if (!(caught instanceof UnauthorizedError)) {
      audioFailure.value = commonErrorMessage(caught, t, 'audioVersions.audio.failedToStart')
    }
  } finally {
    audioBusy.value = false
  }
}

async function removeAudio(): Promise<void> {
  try {
    const cleared = await api.deleteAudioVersionAudio(projectId.value, versionId.value)
    if (version.value) Object.assign(version.value, { audioStatus: cleared.audioStatus, audioVoice: null, audioBytes: 0, audioError: null })
    announcement.value = t('audioVersions.audio.removed')
    await focus('audio-heading')
  } catch (caught) {
    if (!(caught instanceof UnauthorizedError)) announcement.value = commonErrorMessage(caught, t)
  }
}

function fileSize(bytes: number): string {
  return bytes >= 1024 * 1024
    ? t('reports.megabytes', { size: n(bytes / 1024 / 1024, { maximumFractionDigits: 1 }) })
    : t('reports.kilobytes', { size: n(Math.max(1, Math.round(bytes / 1024))) })
}

// Sharing and deleting

const shareOpen = ref(false)
const deleteOpen = ref(false)
const deleteFailure = ref('')

async function deleteVersion(): Promise<void> {
  deleteFailure.value = ''
  try {
    await api.deleteAudioVersion(projectId.value, versionId.value)
    deleteOpen.value = false
    await router.push({ name: 'project-audio-versions', params: { id: projectId.value } })
  } catch (caught) {
    if (!(caught instanceof UnauthorizedError)) deleteFailure.value = commonErrorMessage(caught, t, 'audioVersions.edit.deleteFailed')
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'project-audio-versions', params: { id: projectId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('audioVersions.edit.back') }}
    </RouterLink>

    <p class="sr-only" role="status">{{ announcement }}</p>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('audioVersions.edit.notFound') : t('audioVersions.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!version && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="version && settings">
      <PageHeading>{{ version.title }}</PageHeading>

      <Alert v-if="created" class="max-w-3xl" data-testid="audio-created">
        <AlertTitle>{{ t('audioVersions.edit.createdTitle') }}</AlertTitle>
        <AlertDescription class="grid gap-2">
          <p>{{ t('audioVersions.edit.createdBody') }}</p>
          <p v-if="imageOnlyPages.length > 0" data-testid="audio-image-pages">
            {{ t('audioVersions.edit.imageOnlyPages', { pages: imageOnlyPages.map((p) => n(p)).join(', ') }, imageOnlyPages.length) }}
          </p>
        </AlertDescription>
      </Alert>

      <p class="text-muted-foreground max-w-3xl text-sm">{{ t('audioVersions.notice') }}</p>

      <section aria-labelledby="listen-heading" class="grid max-w-3xl gap-3">
        <h2 id="listen-heading" class="text-lg font-semibold">{{ t('audioVersions.edit.listenHeading') }}</h2>
        <p class="text-sm" data-testid="audio-confirmed-state">
          {{ version.confirmed ? t('audioVersions.edit.isConfirmed') : t('audioVersions.edit.isUnconfirmed') }}
        </p>
        <div class="flex flex-wrap gap-2">
          <Button as-child>
            <a :href="version.pagePath" target="_blank" rel="noopener" data-testid="audio-open">
              <ExternalLinkIcon aria-hidden="true" />
              {{ t('audioVersions.edit.open') }}
              <span class="sr-only">{{ t('audioVersions.newTab') }}</span>
            </a>
          </Button>
          <Button as-child variant="outline">
            <a :href="audioVersionExportPath(projectId, version.id)" download data-testid="audio-export">
              <DownloadIcon aria-hidden="true" />
              {{ t('audioVersions.edit.export') }}
            </a>
          </Button>
          <Button v-if="version.audioStatus === 'done'" as-child variant="outline">
            <a :href="audioVersionExportPath(projectId, version.id, true)" download data-testid="audio-export-audio">
              <DownloadIcon aria-hidden="true" />
              {{ t('audioVersions.edit.exportAudio', { size: fileSize(version.audioBytes) }) }}
            </a>
          </Button>
          <Button
            v-if="canEdit && settings.sharingEnabled"
            type="button"
            variant="outline"
            :disabled="!version.confirmed"
            :aria-describedby="version.confirmed ? undefined : 'share-hint'"
            data-testid="audio-share"
            @click="shareOpen = true"
          >
            <Share2Icon aria-hidden="true" />
            {{ t('audioVersions.edit.share') }}
          </Button>
        </div>
        <p v-if="canEdit && settings.sharingEnabled && !version.confirmed" id="share-hint" class="text-muted-foreground text-sm">
          {{ t('audioVersions.edit.shareHint') }}
        </p>
        <p class="text-muted-foreground text-sm">{{ t('audioVersions.edit.sharesListed') }}</p>
      </section>

      <section aria-labelledby="audio-heading" class="grid max-w-3xl gap-3" data-testid="audio-server">
        <h2 id="audio-heading" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('audioVersions.audio.heading') }}</h2>
        <p class="text-sm" data-testid="audio-status">
          <template v-if="version.audioStatus === 'done'">
            {{ t('audioVersions.audio.done', { voice: version.audioVoice ?? '—', size: fileSize(version.audioBytes) }) }}
          </template>
          <template v-else-if="version.audioStatus === 'pending'">{{ t('audioVersions.audio.pending') }}</template>
          <template v-else-if="version.audioStatus === 'failed'">{{ t('audioVersions.audio.failed', { reason: version.audioError ?? '' }) }}</template>
          <template v-else>{{ t('audioVersions.audio.none') }}</template>
        </p>
        <p v-if="!settings.speech.configured" class="text-muted-foreground text-sm">{{ t('audioVersions.audio.notConfigured') }}</p>
        <p v-else-if="!speaks" class="text-muted-foreground text-sm">{{ t('audioVersions.audio.noVoice') }}</p>
        <div v-if="canEdit && settings.speech.configured" class="flex flex-wrap gap-2">
          <Button
            v-if="speaks && version.audioStatus !== 'pending'"
            type="button"
            variant="outline"
            data-testid="audio-make"
            @click="(audioFailure = ''), (audioOpen = true)"
          >
            {{ version.audioStatus === 'done' ? t('audioVersions.audio.remake') : t('audioVersions.audio.make') }}
          </Button>
          <Button v-if="version.audioStatus === 'done' || version.audioStatus === 'failed'" type="button" variant="outline" data-testid="audio-remove" @click="removeAudio">
            {{ t('audioVersions.audio.remove') }}
          </Button>
        </div>
      </section>

      <form v-if="canEdit" class="grid max-w-4xl gap-5" novalidate data-testid="audio-edit" @submit.prevent="save">
        <h2 class="text-lg font-semibold">{{ t('audioVersions.edit.heading') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('audioVersions.edit.intro') }}</p>

        <div class="grid max-w-3xl gap-4 sm:grid-cols-2">
          <FormField id="edit-title" v-slot="field" :label="t('audioVersions.edit.title')" :error="errors.title">
            <Input v-bind="field" v-model="title" maxlength="300" autocomplete="off" class="h-9" />
          </FormField>
          <FormField id="edit-language" v-slot="field" :label="t('audioVersions.create.language')" :error="errors.language">
            <select v-bind="field" v-model="language" :class="selectClass">
              <option v-for="code in audioLanguages" :key="code" :value="code">{{ languageName(code) }}</option>
              <option value="other">{{ t('audioVersions.create.otherLanguage') }}</option>
            </select>
          </FormField>
          <FormField
            v-if="language === 'other'"
            id="edit-other"
            v-slot="field"
            :label="t('audioVersions.create.languageTag')"
            :hint="t('audioVersions.create.languageTagHint')"
            :error="errors.other"
          >
            <Input v-bind="field" v-model="otherLanguage" maxlength="35" autocomplete="off" spellcheck="false" class="h-9 w-48 font-mono" />
          </FormField>
        </div>

        <h3 id="sections-heading" tabindex="-1" class="text-base font-semibold outline-hidden">
          {{ t('audioVersions.edit.sections', { count: n(sections.length) }) }}
        </h3>
        <p v-if="errors.sections" class="text-destructive text-sm" role="alert">{{ errors.sections }}</p>
        <ol class="grid gap-4" data-testid="audio-sections">
          <li v-for="(section, index) in sections" :key="section.key" data-testid="audio-section">
            <fieldset class="bg-card grid gap-3 rounded-lg border p-4">
              <legend class="px-1 text-sm font-semibold">
                {{ t('audioVersions.edit.sectionLegend', { number: n(index + 1), name: sectionName(section, index) }) }}
              </legend>
              <div class="grid gap-3 sm:grid-cols-[1fr_auto]">
                <FormField
                  :id="`section-${section.key}-heading`"
                  v-slot="field"
                  :label="t('audioVersions.edit.headingLabel')"
                  :hint="index === 0 ? t('audioVersions.edit.headingHint') : undefined"
                  :error="errors[`sections[${index}].heading`]"
                >
                  <Input v-bind="field" v-model="section.heading" maxlength="500" autocomplete="off" class="h-9" />
                </FormField>
                <FormField :id="`section-${section.key}-level`" v-slot="field" :label="t('audioVersions.edit.level')">
                  <select v-bind="field" v-model.number="section.level" :class="`${selectClass} sm:w-28`">
                    <option v-for="level in 6" :key="level" :value="level">{{ n(level) }}</option>
                  </select>
                </FormField>
              </div>
              <FormField
                :id="`section-${section.key}-text`"
                v-slot="field"
                :label="t('audioVersions.edit.text')"
                :hint="t('audioVersions.edit.textHint')"
                :error="errors[`sections[${index}].text`]"
              >
                <textarea v-bind="field" v-model="section.text" rows="6" :class="textareaClass" />
              </FormField>
              <div class="flex flex-wrap gap-2">
                <Button :id="`section-${section.key}-up`" type="button" variant="outline" size="sm" :disabled="index === 0" @click="move(index, -1)">
                  <ArrowUpIcon aria-hidden="true" />
                  {{ t('audioVersions.edit.up') }}
                  <span class="sr-only">{{ sectionName(section, index) }}</span>
                </Button>
                <Button
                  :id="`section-${section.key}-down`"
                  type="button"
                  variant="outline"
                  size="sm"
                  :disabled="index === sections.length - 1"
                  @click="move(index, 1)"
                >
                  <ArrowDownIcon aria-hidden="true" />
                  {{ t('audioVersions.edit.down') }}
                  <span class="sr-only">{{ sectionName(section, index) }}</span>
                </Button>
                <Button v-if="index > 0" type="button" variant="outline" size="sm" data-testid="audio-merge" @click="merge(index)">
                  {{ t('audioVersions.edit.merge') }}
                  <span class="sr-only">{{ sectionName(section, index) }}</span>
                </Button>
                <Button type="button" variant="outline" size="sm" data-testid="audio-add-after" @click="add(index)">
                  <PlusIcon aria-hidden="true" />
                  {{ t('audioVersions.edit.addAfter') }}
                  <span class="sr-only">{{ sectionName(section, index) }}</span>
                </Button>
                <Button type="button" variant="outline" size="sm" :disabled="sections.length === 1" data-testid="audio-remove-section" @click="remove(index)">
                  <Trash2Icon aria-hidden="true" />
                  {{ t('audioVersions.edit.remove') }}
                  <span class="sr-only">{{ sectionName(section, index) }}</span>
                </Button>
              </div>
            </fieldset>
          </li>
        </ol>
        <Button v-if="sections.length === 0" id="add-section" type="button" variant="outline" class="w-fit" @click="add(-1)">
          <PlusIcon aria-hidden="true" />
          {{ t('audioVersions.edit.addSection') }}
        </Button>

        <label class="flex max-w-3xl items-start gap-2 text-sm">
          <input v-model="confirmed" type="checkbox" class="accent-primary mt-0.5 size-4 shrink-0" data-testid="audio-confirm" />
          <span>{{ t('audioVersions.edit.confirm') }}</span>
        </label>
        <p v-if="saveFailure" class="text-destructive text-sm" role="alert">{{ saveFailure }}</p>
        <div class="flex flex-wrap gap-2">
          <Button type="submit" :disabled="saving" data-testid="audio-save">{{ saving ? t('audioVersions.edit.saving') : t('audioVersions.edit.save') }}</Button>
          <Button type="button" variant="outline" data-testid="audio-delete" @click="(deleteFailure = ''), (deleteOpen = true)">
            <Trash2Icon aria-hidden="true" />
            {{ t('audioVersions.edit.delete') }}
          </Button>
        </div>
      </form>

      <section v-else aria-labelledby="text-heading" class="grid max-w-3xl gap-3">
        <h2 id="text-heading" class="text-lg font-semibold">{{ t('audioVersions.edit.textHeading') }}</h2>
        <ol class="grid gap-3">
          <li v-for="(section, index) in version.sections" :key="index">
            <p class="font-medium">{{ sectionName(section, index) }}</p>
            <p class="text-sm whitespace-pre-line" :lang="version.language">{{ section.text }}</p>
          </li>
        </ol>
      </section>

      <p class="text-muted-foreground text-sm">
        {{ t('audioVersions.edit.meta', { by: version.createdBy ?? t('audioVersions.edit.deletedUser'), date: d(new Date(version.createdAt), { dateStyle: 'medium' }) }) }}
      </p>

      <ShareReportDialog
        v-model:open="shareOpen"
        :report="{ audioVersionId: version.id, projectId }"
        :language="languageName(version.language)"
        :date="d(new Date(version.updatedAt), { dateStyle: 'medium' })"
        :default-days="30"
        :max-days="365"
      />

      <Dialog v-model:open="audioOpen">
        <DialogContent class="sm:max-w-lg" data-testid="audio-make-dialog">
          <DialogHeader>
            <DialogTitle>{{ t('audioVersions.audio.confirmTitle') }}</DialogTitle>
            <DialogDescription>
              {{ t('audioVersions.audio.confirmBody', { host: settings.speech.host ?? '', characters: n(characters) }) }}
            </DialogDescription>
          </DialogHeader>
          <p class="text-sm">{{ t('audioVersions.audio.confirmUnits', { count: n(version.units) }) }}</p>
          <Alert v-if="audioFailure" variant="destructive" role="alert">
            <AlertDescription>{{ audioFailure }}</AlertDescription>
          </Alert>
          <DialogFooter>
            <Button type="button" variant="outline" @click="audioOpen = false">{{ t('common.cancel') }}</Button>
            <Button type="button" :disabled="audioBusy" data-testid="audio-make-confirm" @click="makeAudio">{{ t('audioVersions.audio.send') }}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog v-model:open="deleteOpen">
        <DialogContent class="sm:max-w-lg" data-testid="audio-delete-dialog">
          <DialogHeader>
            <DialogTitle>{{ t('audioVersions.edit.deleteTitle') }}</DialogTitle>
            <DialogDescription>{{ t('audioVersions.edit.deleteBody', { title: version.title }) }}</DialogDescription>
          </DialogHeader>
          <Alert v-if="deleteFailure" variant="destructive" role="alert">
            <AlertDescription>{{ deleteFailure }}</AlertDescription>
          </Alert>
          <DialogFooter>
            <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('common.cancel') }}</Button>
            <Button type="button" variant="destructive" data-testid="audio-delete-confirm" @click="deleteVersion">{{ t('audioVersions.edit.delete') }}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </template>
  </div>
</template>
