<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import { api, UnauthorizedError, ValidationError, type Appearance } from '@/api'
import { appearance, applyAppearance, loadAppearance } from '@/appearance'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import ReportLogoForm from '@/components/ReportLogoForm.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { FieldLegend, FieldSet } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'
import {
  deriveTheme,
  lowestTextContrast,
  normalizeHex,
  paletteColors,
  paletteIds,
  suggestColor,
  textContrast,
  type PaletteId,
} from '@/lib/palette'
import { setTheme, theme, themes, type ThemeChoice } from '@/theme'

const { t, n } = useLocaleFormats()

const palette = ref<Appearance['palette']>(appearance.value.palette)
const customColor = ref(appearance.value.customColor ?? '')

function reset(setting: Appearance) {
  palette.value = setting.palette
  customColor.value = setting.customColor ?? ''
}

onMounted(async () => {
  await loadAppearance()
  reset(appearance.value)
})

const saving = ref(false)
const formError = ref('')
const serverColorError = ref(false)
watch(customColor, () => {
  serverColorError.value = false
})

/** Each ready palette's swatch, in the tone the current theme shows. */
const options = computed(() =>
  paletteIds.map((id: PaletteId) => {
    const derived = deriveTheme(paletteColors[id])
    return { id, label: t(`appearance.colour.palette.${id}`), light: derived.light.primary, dark: derived.dark.primary }
  }),
)

const custom = computed(() => palette.value === 'custom')
const hex = computed(() => normalizeHex(customColor.value))
const ratio = computed(() => (hex.value ? lowestTextContrast(hex.value, 'light') : null))
const suggestion = computed(() => (hex.value ? suggestColor(hex.value) : null))
const customSwatch = computed(() => {
  if (!hex.value) {
    return null
  }
  const usable = suggestion.value === null ? hex.value : suggestion.value
  return { light: hex.value, dark: deriveTheme(usable).dark.primary }
})

const colorError = computed(() => {
  if (!custom.value) {
    return ''
  }
  if (ratio.value === null) {
    return t('appearance.colour.invalid')
  }
  if (suggestion.value !== null || serverColorError.value) {
    return t('appearance.colour.lowContrast', { ratio: formatRatio(ratio.value), min: n(textContrast) })
  }
  return ''
})

function formatRatio(value: number) {
  return n(Math.floor(value * 100) / 100, { maximumFractionDigits: 2, minimumFractionDigits: 2 })
}

const pickerValue = computed({
  get: () => hex.value ?? paletteColors.indigo,
  set: (value: string) => {
    customColor.value = value
  },
})

async function useSuggestion() {
  if (suggestion.value) {
    customColor.value = suggestion.value
    await nextTick()
    document.getElementById('appearance-custom')?.focus()
  }
}

async function save() {
  formError.value = ''
  if (colorError.value) {
    await nextTick()
    document.getElementById('appearance-custom')?.focus()
    return
  }

  saving.value = true
  try {
    const saved = await api.updateAppearance(
      custom.value ? { palette: 'custom', customColor: hex.value } : { palette: palette.value, customColor: null },
    )
    applyAppearance(saved)
    reset(saved)
    toast.success(t('appearance.colour.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError && failure.fields.customColor) {
      serverColorError.value = true
      await nextTick()
      document.getElementById('appearance-custom')?.focus()
    } else if (!(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'appearance.colour.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

const themeChoice = computed({
  get: () => theme.value as string,
  set: (value: string) => setTheme(value as ThemeChoice),
})
const themeOptions = computed(() => themes.map((value) => ({ value, label: t(`common.theme.${value}`) })))

const maxName = 200
const reportState = ref<'loading' | 'ready' | 'loadFailed'>('loading')
const organisationName = ref('')
const reportColour = ref('')
const nameError = ref('')
const nameFormError = ref('')
const savingName = ref(false)

onMounted(async () => {
  try {
    const branding = await api.getReportBranding()
    organisationName.value = branding.organisationName ?? ''
    reportColour.value = branding.color
    reportState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      reportState.value = 'loadFailed'
    }
  }
})

async function saveName() {
  nameFormError.value = ''
  nameError.value = organisationName.value.trim().length > maxName ? t('appearance.report.nameTooLong', { max: n(maxName) }) : ''
  if (nameError.value) {
    await nextTick()
    document.getElementById('report-organisation-name')?.focus()
    return
  }
  savingName.value = true
  try {
    const saved = await api.updateReportOrganisationName(organisationName.value.trim())
    organisationName.value = saved.organisationName ?? ''
    toast.success(t('appearance.report.nameSaved'))
  } catch (failure) {
    if (failure instanceof ValidationError && failure.has('organisationName')) {
      nameError.value = t('appearance.report.nameTooLong', { max: n(maxName) })
      await nextTick()
      document.getElementById('report-organisation-name')?.focus()
    } else if (!(failure instanceof UnauthorizedError)) {
      nameFormError.value = commonErrorMessage(failure, t, 'appearance.report.nameSaveFailed')
    }
  } finally {
    savingName.value = false
  }
}

async function loadLogo() {
  return (await api.getReportBranding()).logo
}

const swatchClass = 'border-input size-6 shrink-0 rounded-full border bg-(--swatch-light) dark:bg-(--swatch-dark)'
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('appearance.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-prose">{{ t('appearance.intro') }}</p>

    <section aria-labelledby="appearance-colour-heading">
      <Card>
        <CardHeader>
          <CardTitle id="appearance-colour-heading" as="h2" class="text-lg font-semibold">
            {{ t('appearance.colour.heading') }}
          </CardTitle>
          <CardDescription class="max-w-prose">{{ t('appearance.colour.hint') }}</CardDescription>
        </CardHeader>
        <CardContent>
          <form class="grid max-w-3xl gap-6" novalidate data-testid="appearance-form" @submit.prevent="save">
            <Alert v-if="formError" variant="destructive" role="alert">
              <AlertDescription>{{ formError }}</AlertDescription>
            </Alert>

            <FieldSet class="gap-3">
              <FieldLegend variant="label" class="mb-0">{{ t('appearance.colour.legend') }}</FieldLegend>
              <div class="grid grid-cols-1 gap-2 sm:grid-cols-2 lg:grid-cols-3">
                <label
                  v-for="option in options"
                  :key="option.id"
                  :for="`palette-${option.id}`"
                  class="has-checked:border-primary flex min-h-11 cursor-pointer items-center gap-3 rounded-lg border px-3 py-2 text-sm has-checked:border-2"
                >
                  <input
                    :id="`palette-${option.id}`"
                    v-model="palette"
                    type="radio"
                    name="palette"
                    :value="option.id"
                    class="accent-primary focus-visible:ring-ring size-4 shrink-0 outline-hidden focus-visible:ring-3"
                  />
                  <span :class="swatchClass" :style="{ '--swatch-light': option.light, '--swatch-dark': option.dark }" aria-hidden="true"></span>
                  <span>{{ option.label }}</span>
                </label>
                <label
                  for="palette-custom"
                  class="has-checked:border-primary flex min-h-11 cursor-pointer items-center gap-3 rounded-lg border px-3 py-2 text-sm has-checked:border-2"
                >
                  <input
                    id="palette-custom"
                    v-model="palette"
                    type="radio"
                    name="palette"
                    value="custom"
                    class="accent-primary focus-visible:ring-ring size-4 shrink-0 outline-hidden focus-visible:ring-3"
                  />
                  <span
                    v-if="customSwatch"
                    :class="swatchClass"
                    :style="{ '--swatch-light': customSwatch.light, '--swatch-dark': customSwatch.dark }"
                    aria-hidden="true"
                  ></span>
                  <span v-else class="border-input size-6 shrink-0 rounded-full border border-dashed" aria-hidden="true"></span>
                  <span>{{ t('appearance.colour.palette.custom') }}</span>
                </label>
              </div>
            </FieldSet>

            <div v-if="custom" class="grid gap-3">
              <FormField
                id="appearance-custom"
                v-slot="field"
                :label="t('appearance.colour.custom')"
                :hint="t('appearance.colour.customHint', { min: n(textContrast) })"
                :error="colorError"
              >
                <div class="flex flex-wrap items-center gap-3">
                  <Input
                    v-bind="field"
                    v-model="customColor"
                    class="h-9 w-36 font-mono"
                    autocomplete="off"
                    spellcheck="false"
                    placeholder="#3b3fd8"
                  />
                  <input
                    v-model="pickerValue"
                    type="color"
                    class="border-input focus-visible:ring-ring h-9 w-12 cursor-pointer rounded-md border bg-transparent p-1 outline-hidden focus-visible:ring-2"
                    :aria-label="t('appearance.colour.picker')"
                    data-testid="appearance-picker"
                  />
                </div>
              </FormField>

              <div aria-live="polite" class="grid gap-2 text-sm" data-testid="appearance-contrast">
                <p v-if="ratio !== null && !colorError" class="text-muted-foreground">
                  {{ t('appearance.colour.contrast', { ratio: formatRatio(ratio) }) }}
                </p>
                <template v-if="suggestion">
                  <p>{{ t('appearance.colour.suggestion', { colour: suggestion }) }}</p>
                  <div>
                    <Button type="button" variant="outline" data-testid="use-suggestion" @click="useSuggestion">
                      <span
                        :class="swatchClass"
                        class="size-4"
                        :style="{ '--swatch-light': suggestion, '--swatch-dark': deriveTheme(suggestion).dark.primary }"
                        aria-hidden="true"
                      ></span>
                      {{ t('appearance.colour.useSuggestion', { colour: suggestion }) }}
                    </Button>
                  </div>
                </template>
              </div>
            </div>

            <div>
              <Button type="submit" :disabled="saving" data-testid="save-appearance">{{ t('appearance.colour.save') }}</Button>
            </div>
          </form>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="appearance-report-heading">
      <Card>
        <CardHeader>
          <CardTitle id="appearance-report-heading" as="h2" class="text-lg font-semibold">
            {{ t('appearance.report.heading') }}
          </CardTitle>
          <CardDescription class="max-w-prose">{{ t('appearance.report.hint') }}</CardDescription>
        </CardHeader>
        <CardContent class="grid gap-8">
          <p v-if="reportState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
          <Alert v-else-if="reportState === 'loadFailed'" variant="destructive">
            <AlertDescription>{{ t('appearance.report.loadFailed') }}</AlertDescription>
          </Alert>
          <template v-else>
            <p class="flex items-center gap-2 text-sm" data-testid="report-colour">
              <span class="border-input size-4 shrink-0 rounded-full border" :style="{ background: reportColour }" aria-hidden="true"></span>
              {{ t('appearance.report.colour', { colour: reportColour }) }}
            </p>
            <form class="grid max-w-3xl gap-4" novalidate data-testid="report-name-form" @submit.prevent="saveName">
              <Alert v-if="nameFormError" variant="destructive" role="alert">
                <AlertDescription>{{ nameFormError }}</AlertDescription>
              </Alert>
              <FormField
                id="report-organisation-name"
                v-slot="field"
                :label="t('appearance.report.name')"
                :hint="t('appearance.report.nameHint')"
                :error="nameError"
              >
                <Input v-bind="field" v-model="organisationName" class="h-9" autocomplete="organization" :maxlength="maxName" />
              </FormField>
              <div>
                <Button type="submit" :disabled="savingName" data-testid="save-report-name">{{ t('appearance.report.saveName') }}</Button>
              </div>
            </form>
          </template>

          <div class="grid gap-3">
            <h3 class="text-base font-semibold">{{ t('appearance.report.logoHeading') }}</h3>
            <p class="text-muted-foreground max-w-prose text-sm">{{ t('appearance.report.logoHint') }}</p>
            <ReportLogoForm id-prefix="report-logo" :load="loadLogo" :save="api.saveReportLogo" :remove="api.deleteReportLogo" />
          </div>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="appearance-mode-heading">
      <Card>
        <CardHeader>
          <CardTitle id="appearance-mode-heading" as="h2" class="text-lg font-semibold">{{ t('appearance.mode.heading') }}</CardTitle>
        </CardHeader>
        <CardContent>
          <ChoiceGroup
            id="appearance-mode"
            v-model="themeChoice"
            type="radio"
            :legend="t('appearance.mode.legend')"
            :hint="t('appearance.mode.hint')"
            :options="themeOptions"
          />
        </CardContent>
      </Card>
    </section>
  </div>
</template>
