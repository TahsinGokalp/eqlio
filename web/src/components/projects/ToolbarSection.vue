<script setup lang="ts">
import { CopyIcon, DownloadIcon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import {
  api,
  signLanguageManifestPath,
  toolbarFeatures,
  UnauthorizedError,
  ValidationError,
  type ProjectDetail,
  type ToolbarScriptInfo,
  type ToolbarSettings,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { locales } from '@/i18n'
import { commonErrorMessage } from '@/lib/errors'
import { contrastWithWhite, hostedEmbed, normalizeColor, selfHostedEmbed, toolbarMinContrast } from '@/lib/toolbar'

/** The visitor toolbar's settings for one project, and the code that adds it to the site. */
const props = defineProps<{ project: ProjectDetail }>()
const emit = defineEmits<{ saved: [toolbar: ToolbarSettings] }>()

const { t, n } = useLocaleFormats()

/** A plain copy; the project is reactive, which structuredClone refuses. */
const copyOf = (toolbar: ToolbarSettings): ToolbarSettings => ({ ...toolbar, features: [...toolbar.features] })

const form = ref<ToolbarSettings>(copyOf(props.project.toolbar))
// The project page reloads the project now and then; only a real change of the saved settings
// replaces what is being edited.
watch(
  () => JSON.stringify(props.project.toolbar),
  () => {
    form.value = copyOf(props.project.toolbar)
  },
)

const script = ref<ToolbarScriptInfo | null>(null)
const scriptFailed = ref(false)
/** Whether the project has sign-language videos; the code then names their list. */
const signVideos = ref(false)
onMounted(async () => {
  try {
    signVideos.value = (await api.getSignLanguage(props.project.id)).videos.length > 0
  } catch {
    // Without the list the code is written without it.
  }
})
onMounted(async () => {
  try {
    script.value = await api.getToolbarScript()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      scriptFailed.value = true
    }
  }
})

const saving = ref(false)
const formError = ref('')
const featuresError = ref('')
const serverColorError = ref(false)

const ratio = computed(() => contrastWithWhite(form.value.color))
const colorError = computed(() => {
  if (ratio.value === null) {
    return t('projects.toolbar.colorInvalid')
  }
  if (ratio.value < toolbarMinContrast || serverColorError.value) {
    return t('projects.toolbar.colorLowContrast', { ratio: formatRatio(ratio.value) })
  }
  return ''
})
const swatch = computed(() => normalizeColor(form.value.color) ?? '#ffffff')

function formatRatio(value: number) {
  return n(Math.floor(value * 100) / 100, { maximumFractionDigits: 2, minimumFractionDigits: 2 })
}

const pickerValue = computed({
  get: () => normalizeColor(form.value.color) ?? '#1d4ed8',
  set: (value: string) => {
    form.value.color = value
  },
})

const features = computed({
  get: () => form.value.features as string[],
  set: (value: string[]) => {
    form.value.features = value as ToolbarSettings['features']
    featuresError.value = ''
  },
})

const position = computed({
  get: () => form.value.position as string,
  set: (value: string) => {
    form.value.position = value as ToolbarSettings['position']
  },
})

watch(
  () => form.value.color,
  () => {
    serverColorError.value = false
  },
)

const featureOptions = computed(() => toolbarFeatures.map((value) => ({ value, label: t(`projects.toolbar.feature.${value}`) })))
const positionOptions = computed(() => [
  { value: 'right', label: t('projects.toolbar.positionRight') },
  { value: 'left', label: t('projects.toolbar.positionLeft') },
])

const ready = computed(() => script.value?.available && script.value.path && script.value.integrity)
const signPath = computed(() => (signVideos.value ? signLanguageManifestPath(props.project.id) : null))
const hosted = computed(() =>
  ready.value ? hostedEmbed(form.value, script.value!, script.value!.publicUrl || window.location.origin, signPath.value) : '',
)
const selfHosted = computed(() => (ready.value ? selfHostedEmbed(form.value, script.value!, signVideos.value) : ''))
const sizeKb = computed(() => n(Math.max(1, Math.round((script.value?.bytes ?? 0) / 1024))))

async function save() {
  formError.value = ''
  featuresError.value = form.value.features.length === 0 ? t('projects.toolbar.featuresRequired') : ''
  if (colorError.value || featuresError.value) {
    await nextTick()
    document.getElementById(colorError.value ? 'toolbar-color' : 'toolbar-features')?.focus()
    return
  }

  saving.value = true
  try {
    const saved = await api.updateProjectToolbar(props.project.id, {
      ...form.value,
      color: normalizeColor(form.value.color) ?? form.value.color,
    })
    form.value = copyOf(saved)
    emit('saved', saved)
    toast.success(t('projects.toolbar.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError && failure.fields.color) {
      serverColorError.value = true
      await nextTick()
      document.getElementById('toolbar-color')?.focus()
    } else if (failure instanceof ValidationError && failure.fields.features) {
      featuresError.value = t('projects.toolbar.featuresRequired')
    } else {
      formError.value = commonErrorMessage(failure, t, 'projects.toolbar.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

async function copy(text: string) {
  try {
    await navigator.clipboard.writeText(text)
    toast.success(t('projects.toolbar.copied'))
  } catch {
    toast.error(t('projects.toolbar.copyFailed'))
  }
}

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 sm:w-64'
</script>

<template>
  <section aria-labelledby="toolbar-heading" data-testid="toolbar-section">
    <Card>
      <CardHeader>
        <CardTitle id="toolbar-heading" as="h2" class="text-lg font-semibold">{{ t('projects.toolbar.heading') }}</CardTitle>
        <CardDescription class="max-w-3xl">{{ t('projects.toolbar.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-6">
        <Alert>
          <AlertDescription data-testid="toolbar-note">{{ t('projects.toolbar.note') }}</AlertDescription>
        </Alert>

        <form class="grid max-w-3xl gap-5" novalidate aria-labelledby="toolbar-settings-heading" @submit.prevent="save">
          <h3 id="toolbar-settings-heading" class="font-medium">{{ t('projects.toolbar.settingsHeading') }}</h3>
          <ChoiceGroup id="toolbar-position" v-model="position" type="radio" :legend="t('projects.toolbar.position')" :options="positionOptions" />

          <FormField
            id="toolbar-color"
            v-slot="field"
            :label="t('projects.toolbar.color')"
            :hint="t('projects.toolbar.colorHint')"
            :error="colorError"
          >
            <div class="flex flex-wrap items-center gap-3">
              <Input v-bind="field" v-model="form.color" class="h-9 w-36 font-mono" autocomplete="off" spellcheck="false" />
              <input
                v-model="pickerValue"
                type="color"
                class="border-input focus-visible:ring-ring h-9 w-12 cursor-pointer rounded-md border bg-transparent p-1 outline-hidden focus-visible:ring-2"
                :aria-label="t('projects.toolbar.colorPicker')"
                data-testid="toolbar-color-picker"
              />
              <span class="border-input size-9 rounded-full border" :style="{ backgroundColor: swatch }" aria-hidden="true"></span>
            </div>
            <p v-if="ratio !== null" class="text-sm" data-testid="toolbar-contrast">
              {{ t('projects.toolbar.contrast', { ratio: formatRatio(ratio) }) }}
            </p>
          </FormField>

          <FormField id="toolbar-language" v-slot="field" :label="t('projects.toolbar.language')" :hint="t('projects.toolbar.languageHint')">
            <select v-bind="field" v-model="form.language" :class="selectClass">
              <option v-for="option in locales" :key="option.code" :value="option.code" :lang="option.code">{{ option.name }}</option>
            </select>
          </FormField>

          <ChoiceGroup
            id="toolbar-features"
            v-model="features"
            type="checkbox"
            :legend="t('projects.toolbar.features')"
            :hint="t('projects.toolbar.featuresHint')"
            :options="featureOptions"
            :error="featuresError"
          />

          <Alert v-if="formError" variant="destructive" role="alert">
            <AlertDescription>{{ formError }}</AlertDescription>
          </Alert>
          <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="toolbar-save">
            {{ saving ? t('projects.form.saving') : t('projects.toolbar.save') }}
          </Button>
        </form>

        <div class="grid gap-4">
          <h3 class="font-medium">{{ t('projects.toolbar.embedHeading') }}</h3>
          <p class="max-w-3xl text-sm">{{ t('projects.toolbar.embedIntro') }}</p>
          <Alert v-if="scriptFailed" variant="destructive">
            <AlertDescription>{{ t('projects.toolbar.scriptFailed') }}</AlertDescription>
          </Alert>
          <Alert v-else-if="script && !ready" variant="destructive" data-testid="toolbar-unavailable">
            <AlertDescription>{{ t('projects.toolbar.unavailable') }}</AlertDescription>
          </Alert>
          <p v-else-if="!script" class="text-muted-foreground text-sm">{{ t('common.loading') }}</p>
          <template v-else>
            <div class="grid gap-2">
              <h4 id="toolbar-hosted-heading" class="text-sm font-medium">{{ t('projects.toolbar.hostedHeading') }}</h4>
              <p id="toolbar-hosted-hint" class="text-muted-foreground max-w-3xl text-sm">{{ t('projects.toolbar.hostedHint') }}</p>
              <pre
                class="bg-muted overflow-x-auto rounded-md p-3 font-mono text-sm"
                tabindex="0"
                aria-labelledby="toolbar-hosted-heading"
                data-testid="toolbar-hosted"
              >{{ hosted }}</pre>
              <Button type="button" variant="outline" size="sm" class="w-fit" aria-describedby="toolbar-hosted-heading" @click="copy(hosted)">
                <CopyIcon aria-hidden="true" />
                {{ t('projects.toolbar.copy') }}
              </Button>
            </div>
            <div class="grid gap-2">
              <h4 id="toolbar-self-heading" class="text-sm font-medium">{{ t('projects.toolbar.selfHeading') }}</h4>
              <p class="text-muted-foreground max-w-3xl text-sm">{{ t('projects.toolbar.selfHint') }}</p>
              <Button as-child variant="outline" size="sm" class="w-fit">
                <a :href="script!.path!" download="eqlio-toolbar.js" data-testid="toolbar-download">
                  <DownloadIcon aria-hidden="true" />
                  {{ t('projects.toolbar.download', { version: script!.version, size: sizeKb }) }}
                </a>
              </Button>
              <pre
                class="bg-muted overflow-x-auto rounded-md p-3 font-mono text-sm"
                tabindex="0"
                aria-labelledby="toolbar-self-heading"
                data-testid="toolbar-self"
              >{{ selfHosted }}</pre>
              <Button type="button" variant="outline" size="sm" class="w-fit" aria-describedby="toolbar-self-heading" @click="copy(selfHosted)">
                <CopyIcon aria-hidden="true" />
                {{ t('projects.toolbar.copy') }}
              </Button>
            </div>
            <div v-if="signPath" class="grid gap-2" data-testid="toolbar-sign-language">
              <p class="max-w-3xl text-sm">{{ t('signLanguage.toolbar.note') }}</p>
              <p class="text-muted-foreground max-w-3xl text-sm">{{ t('signLanguage.toolbar.selfHosted') }}</p>
              <Button as-child variant="outline" size="sm" class="w-fit">
                <a :href="signPath" download="eqlio-sign-language.json" data-testid="toolbar-sign-download">
                  <DownloadIcon aria-hidden="true" />
                  {{ t('signLanguage.toolbar.download') }}
                </a>
              </Button>
            </div>
            <p class="text-muted-foreground max-w-3xl text-sm">{{ t('projects.toolbar.upgradeHint') }}</p>
          </template>
        </div>
      </CardContent>
    </Card>
  </section>
</template>
