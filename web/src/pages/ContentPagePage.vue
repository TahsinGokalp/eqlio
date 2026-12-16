<script setup lang="ts">
import { ArrowLeftIcon, DownloadIcon, ExternalLinkIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onBeforeUnmount, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import {
  api,
  ApiError,
  UnauthorizedError,
  ValidationError,
  type ContentPage,
  type ContentPageList,
  type QrLevel,
  type QrOptions,
} from '@/api'
import ContentPageForm, { type ContentPageFields } from '@/components/contentPages/ContentPageForm.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import {
  checkFields,
  errorControl,
  errorOrder,
  fieldsOf,
  inputOf,
  pngPixels,
  printWidths,
  saveFile,
  serverErrors,
  svgToPng,
} from '@/lib/contentPages'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'
import { hasRole } from '@/session'

const { t, d, n } = useLocaleFormats()
const route = useRoute()
const router = useRouter()
const projectId = computed(() => String(route.params.id))
const pageId = computed(() => String(route.params.pageId))
const canEdit = computed(() => hasRole('member'))

const navigationState = router.options.history.state as { created?: unknown } | undefined
const created = ref(Boolean(navigationState?.created))

const page = ref<ContentPage | null>(null)
const options = ref<ContentPageList | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const fields = ref<ContentPageFields | null>(null)

useDocumentTitle(() => page.value?.title ?? t('contentPages.title'))

async function load(): Promise<void> {
  try {
    const [loaded, list] = await Promise.all([api.getContentPage(projectId.value, pageId.value), api.listContentPages(projectId.value)])
    page.value = loaded
    options.value = list
    fields.value = fieldsOf(loaded)
    error.value = null
  } catch (caught) {
    if (!(caught instanceof UnauthorizedError)) {
      error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
    }
  }
}

watch([projectId, pageId], () => void load(), { immediate: true })

// The QR code

const qr = ref<QrOptions>({ level: 'Q', frame: true, caption: '', address: true })
const width = ref<number>(30)
const preview = ref<string | null>(null)
const qrFailure = ref('')
const qrBusy = ref(false)
const levels: QrLevel[] = ['L', 'M', 'Q', 'H']
let svg: Blob | null = null
let sequence = 0

watch(
  () => page.value?.language,
  (language) => {
    // The default caption in the content's language when the interface has it.
    if (language && !qr.value.caption) {
      qr.value.caption = t('contentPages.qr.captionDefault', {}, { locale: language.split('-')[0]! })
    }
  },
)

async function refresh(): Promise<void> {
  if (!page.value?.address) return
  const current = ++sequence
  qrFailure.value = ''
  try {
    const blob = await api.getContentPageQr(projectId.value, pageId.value, { ...qr.value, caption: qr.value.caption.slice(0, 60) })
    if (current !== sequence) return
    svg = blob
    if (preview.value) URL.revokeObjectURL(preview.value)
    preview.value = URL.createObjectURL(blob)
  } catch (caught) {
    if (current === sequence && !(caught instanceof UnauthorizedError)) qrFailure.value = t('contentPages.qr.failed')
  }
}

let timer: ReturnType<typeof setTimeout> | undefined
watch([qr, () => page.value?.address], () => {
  clearTimeout(timer)
  timer = setTimeout(() => void refresh(), 250)
}, { deep: true })

onBeforeUnmount(() => {
  clearTimeout(timer)
  if (preview.value) URL.revokeObjectURL(preview.value)
})

async function download(format: 'svg' | 'png'): Promise<void> {
  if (!page.value) return
  qrBusy.value = true
  try {
    clearTimeout(timer)
    await refresh()
    if (!svg) return
    const name = `qr-${page.value.slug}.${format}`
    saveFile(format === 'svg' ? svg : await svgToPng(svg, pngPixels(width.value)), name)
  } catch {
    qrFailure.value = t('contentPages.qr.failed')
  } finally {
    qrBusy.value = false
  }
}

// Changing and deleting

const errors = ref<Record<string, string>>({})
const failure = ref('')
const saved = ref(false)
const saving = ref(false)

async function focusFirst(): Promise<void> {
  await nextTick()
  const first = errorOrder.find((field) => errors.value[field])
  if (first) document.getElementById(errorControl('edit', first))?.focus()
}

async function save(): Promise<void> {
  if (!fields.value) return
  errors.value = checkFields(fields.value, t)
  failure.value = ''
  saved.value = false
  if (Object.keys(errors.value).length > 0) {
    await focusFirst()
    return
  }

  saving.value = true
  try {
    page.value = await api.updateContentPage(projectId.value, pageId.value, inputOf(fields.value, false))
    fields.value = fieldsOf(page.value)
    saved.value = true
  } catch (caught) {
    if (caught instanceof ValidationError) {
      errors.value = serverErrors(caught.fields, fields.value.language, t)
      if (Object.keys(errors.value).length === 0) failure.value = t('contentPages.edit.failed')
      await focusFirst()
    } else if (!(caught instanceof UnauthorizedError)) {
      failure.value = commonErrorMessage(caught, t, 'contentPages.edit.failed')
    }
  } finally {
    saving.value = false
  }
}

const deleteOpen = ref(false)
const deleteFailure = ref('')

async function deletePage(): Promise<void> {
  deleteFailure.value = ''
  try {
    await api.deleteContentPage(projectId.value, pageId.value)
    deleteOpen.value = false
    await router.push({ name: 'project-content-pages', params: { id: projectId.value } })
  } catch (caught) {
    if (!(caught instanceof UnauthorizedError)) deleteFailure.value = commonErrorMessage(caught, t, 'contentPages.edit.deleteFailed')
  }
}

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2'
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'project-content-pages', params: { id: projectId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('contentPages.backToList') }}
    </RouterLink>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('contentPages.notFound') : t('contentPages.edit.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!page && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="page && options && fields">
      <PageHeading>{{ page.title }}</PageHeading>

      <Alert v-if="created" class="max-w-3xl" data-testid="content-created">
        <AlertTitle>{{ t('contentPages.edit.createdTitle') }}</AlertTitle>
        <AlertDescription>{{ t('contentPages.edit.createdBody') }}</AlertDescription>
      </Alert>

      <dl class="grid max-w-3xl gap-x-4 gap-y-1 text-sm sm:grid-cols-[auto_1fr]">
        <dt class="text-muted-foreground">{{ t('contentPages.edit.address') }}</dt>
        <dd class="font-mono break-all" data-testid="content-address">{{ page.address ?? page.path }}</dd>
        <dt class="text-muted-foreground">{{ t('contentPages.list.offers') }}</dt>
        <dd>
          {{ page.alternatives.length ? page.alternatives.map((a) => t(`contentPages.alternatives.${a}`)).join(', ') : t('contentPages.list.offersNothing') }}
        </dd>
        <dt class="text-muted-foreground">{{ t('contentPages.edit.opens') }}</dt>
        <dd data-testid="content-opens">{{ n(page.openCount) }}</dd>
        <dt class="text-muted-foreground">{{ t('contentPages.list.updated') }}</dt>
        <dd>{{ d(new Date(page.updatedAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</dd>
      </dl>
      <a
        :href="page.path"
        target="_blank"
        rel="noopener"
        class="text-primary -mt-3 inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
      >
        {{ t('contentPages.list.open') }}
        <span class="sr-only">{{ t('contentPages.newTab') }}</span>
        <ExternalLinkIcon class="size-4 shrink-0" aria-hidden="true" />
      </a>

      <section aria-labelledby="qr-heading" class="grid max-w-4xl gap-4" data-testid="content-qr">
        <h2 id="qr-heading" class="text-lg font-semibold">{{ t('contentPages.qr.heading') }}</h2>
        <p class="text-sm">{{ t('contentPages.qr.intro') }}</p>
        <Alert v-if="!page.address" variant="destructive">
          <AlertDescription>{{ t('contentPages.qr.noAddress') }}</AlertDescription>
        </Alert>
        <div v-else class="grid gap-6 md:grid-cols-[minmax(0,1fr)_16rem]">
          <div class="grid content-start gap-4">
            <FormField id="qr-level" v-slot="field" :label="t('contentPages.qr.level')" :hint="t('contentPages.qr.levelHint')">
              <select v-bind="field" v-model="qr.level" :class="selectClass" data-testid="qr-level">
                <option v-for="level in levels" :key="level" :value="level">{{ t(`contentPages.qr.levels.${level}`) }}</option>
              </select>
            </FormField>
            <FormField id="qr-caption" v-slot="field" :label="t('contentPages.qr.caption')" :hint="t('contentPages.qr.captionHint')">
              <Input v-bind="field" v-model="qr.caption" maxlength="60" autocomplete="off" class="h-9" :lang="page.language" data-testid="qr-caption" />
            </FormField>
            <label class="flex min-h-6 items-start gap-2 text-sm">
              <input v-model="qr.frame" type="checkbox" class="accent-primary mt-0.5 size-4 shrink-0" data-testid="qr-frame" />
              <span>{{ t('contentPages.qr.frame') }}</span>
            </label>
            <div class="grid gap-1">
              <label class="flex min-h-6 items-start gap-2 text-sm">
                <input v-model="qr.address" type="checkbox" class="accent-primary mt-0.5 size-4 shrink-0" aria-describedby="qr-address-hint" data-testid="qr-address" />
                <span>{{ t('contentPages.qr.address') }}</span>
              </label>
              <p id="qr-address-hint" class="text-muted-foreground ms-6 text-sm">{{ t('contentPages.qr.addressHint') }}</p>
            </div>
            <FormField id="qr-width" v-slot="field" :label="t('contentPages.qr.width')" :hint="t('contentPages.qr.widthHint')">
              <select v-bind="field" v-model.number="width" :class="selectClass" data-testid="qr-width">
                <option v-for="size in printWidths" :key="size" :value="size">{{ t('contentPages.qr.widthOption', { size: n(size) }) }}</option>
              </select>
            </FormField>
            <div class="flex flex-wrap gap-2">
              <Button type="button" :disabled="qrBusy" data-testid="qr-svg" @click="download('svg')">
                <DownloadIcon aria-hidden="true" />
                {{ t('contentPages.qr.downloadSvg') }}
              </Button>
              <Button type="button" variant="outline" :disabled="qrBusy" data-testid="qr-png" @click="download('png')">
                <DownloadIcon aria-hidden="true" />
                {{ t('contentPages.qr.downloadPng') }}
              </Button>
            </div>
            <p v-if="qrFailure" class="text-destructive text-sm" role="alert">{{ qrFailure }}</p>
          </div>
          <div class="grid content-start gap-2">
            <img
              v-if="preview"
              :src="preview"
              :alt="t('contentPages.qr.preview')"
              class="w-full max-w-64 rounded-md border bg-white"
              data-testid="qr-preview"
            />
          </div>
        </div>
      </section>

      <section aria-labelledby="guide-heading" class="grid max-w-3xl gap-2" data-testid="content-guide">
        <h2 id="guide-heading" class="text-lg font-semibold">{{ t('contentPages.guide.heading') }}</h2>
        <ul class="grid list-disc gap-1 ps-5 text-sm">
          <li v-for="key in ['size', 'quietZone', 'contrast', 'tactile', 'placement', 'test']" :key="key">{{ t(`contentPages.guide.${key}`) }}</li>
        </ul>
        <p class="text-muted-foreground text-sm">{{ t('contentPages.guide.more') }}</p>
      </section>

      <section v-if="canEdit" aria-labelledby="edit-heading" class="grid max-w-3xl gap-4" data-testid="content-edit">
        <h2 id="edit-heading" class="text-lg font-semibold">{{ t('contentPages.edit.heading') }}</h2>
        <form class="grid gap-4 rounded-xl border p-4" novalidate @submit.prevent="save">
          <ContentPageForm v-model="fields" prefix="edit" :options="options" :errors="errors" />
          <p v-if="failure" class="text-destructive text-sm" role="alert">{{ failure }}</p>
          <p v-if="saved" class="text-sm" role="status" data-testid="content-saved">{{ t('contentPages.edit.saved') }}</p>
          <div class="flex flex-wrap gap-2">
            <Button type="submit" :disabled="saving" data-testid="content-save">
              {{ saving ? t('contentPages.edit.saving') : t('contentPages.edit.save') }}
            </Button>
            <Button type="button" variant="outline" data-testid="content-delete" @click="(deleteFailure = ''), (deleteOpen = true)">
              <Trash2Icon aria-hidden="true" />
              {{ t('contentPages.edit.delete') }}
            </Button>
          </div>
        </form>
      </section>

      <Dialog v-model:open="deleteOpen">
        <DialogContent class="sm:max-w-lg" data-testid="content-delete-dialog">
          <DialogHeader>
            <DialogTitle>{{ t('contentPages.edit.deleteTitle') }}</DialogTitle>
            <DialogDescription>{{ t('contentPages.edit.deleteBody', { title: page.title }) }}</DialogDescription>
          </DialogHeader>
          <Alert v-if="deleteFailure" variant="destructive" role="alert">
            <AlertDescription>{{ deleteFailure }}</AlertDescription>
          </Alert>
          <DialogFooter>
            <Button type="button" variant="outline" @click="deleteOpen = false">{{ t('common.cancel') }}</Button>
            <Button type="button" variant="destructive" data-testid="content-delete-confirm" @click="deletePage">{{ t('contentPages.edit.delete') }}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </template>
  </div>
</template>
