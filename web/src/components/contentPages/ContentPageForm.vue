<script setup lang="ts">
import { computed } from 'vue'
import type { ContentPageList } from '@/api'
import FormField from '@/components/form/FormField.vue'
import { Input } from '@/components/ui/input'
import { audioLanguageName, audioLanguages } from '@/lib/audioVersions'
import { useLocaleFormats } from '@/lib/localeFormats'

/** The fields of a content page, without the address; `language` is `other` while a tag is typed into `otherLanguage`. */
export interface ContentPageFields {
  title: string
  language: string
  otherLanguage: string
  audioVersionId: string
  signLanguageVideoId: string
  easyReadText: string
  fullText: string
  largePrint: boolean
  indexable: boolean
  unguessable: boolean
}

const props = defineProps<{
  /** The id prefix of the controls, `create` or `edit`. */
  prefix: string
  options: Pick<ContentPageList, 'audioVersions' | 'signLanguageVideos'>
  errors: Record<string, string>
  /** Whether the address kind can still be chosen. */
  creating?: boolean
}>()

const fields = defineModel<ContentPageFields>({ required: true })
const { t, locale } = useLocaleFormats()

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'
const textareaClass =
  'border-input bg-background focus-visible:ring-ring w-full rounded-md border p-2 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

const id = (name: string) => `${props.prefix}-${name}`
const languageName = (tag: string) => audioLanguageName(tag, locale.value)
const languages = computed(() =>
  audioLanguages.includes(fields.value.language) || fields.value.language === 'other' ? audioLanguages : [...audioLanguages, fields.value.language],
)
</script>

<template>
  <div class="grid gap-4">
    <FormField :id="id('title')" v-slot="field" :label="t('contentPages.form.titleLabel')" :hint="t('contentPages.form.titleHint')" :error="errors.title">
      <Input v-bind="field" v-model="fields.title" maxlength="200" autocomplete="off" class="h-9" data-testid="content-title" />
    </FormField>

    <FormField :id="id('language')" v-slot="field" :label="t('contentPages.form.language')" :hint="t('contentPages.form.languageHint')" :error="errors.language">
      <select v-bind="field" v-model="fields.language" :class="selectClass" data-testid="content-language">
        <option v-for="code in languages" :key="code" :value="code">{{ languageName(code) }}</option>
        <option value="other">{{ t('contentPages.form.otherLanguage') }}</option>
      </select>
    </FormField>
    <FormField
      v-if="fields.language === 'other'"
      :id="id('other')"
      v-slot="field"
      :label="t('contentPages.form.languageTag')"
      :hint="t('contentPages.form.languageTagHint')"
      :error="errors.other"
    >
      <Input v-bind="field" v-model="fields.otherLanguage" maxlength="35" autocomplete="off" spellcheck="false" class="h-9 w-48 font-mono" />
    </FormField>

    <fieldset
      :id="id('alternatives')"
      class="grid gap-4 rounded-lg border p-4"
      tabindex="-1"
      :aria-describedby="[id('alternatives-hint'), errors.alternatives ? id('alternatives-error') : ''].filter(Boolean).join(' ')"
    >
      <legend class="px-1 text-sm font-medium">{{ t('contentPages.form.versions') }}</legend>
      <p :id="id('alternatives-hint')" class="text-muted-foreground -mt-2 text-sm">{{ t('contentPages.form.versionsHint') }}</p>
      <p v-if="errors.alternatives" :id="id('alternatives-error')" class="text-destructive text-sm">{{ errors.alternatives }}</p>

      <FormField :id="id('audio')" v-slot="field" :label="t('contentPages.form.audio')" :hint="options.audioVersions.length ? t('contentPages.form.audioHint') : t('contentPages.form.noAudio')" :error="errors.audio">
        <select v-bind="field" v-model="fields.audioVersionId" :class="selectClass" :disabled="options.audioVersions.length === 0" data-testid="content-audio">
          <option value="">{{ t('contentPages.form.audioNone') }}</option>
          <option v-for="version in options.audioVersions" :key="version.id" :value="version.id">
            {{ version.confirmed ? version.title : t('contentPages.form.unchecked', { title: version.title }) }}
          </option>
        </select>
      </FormField>

      <FormField :id="id('sign')" v-slot="field" :label="t('contentPages.form.sign')" :hint="options.signLanguageVideos.length ? undefined : t('contentPages.form.noSign')" :error="errors.sign">
        <select v-bind="field" v-model="fields.signLanguageVideoId" :class="selectClass" :disabled="options.signLanguageVideos.length === 0" data-testid="content-sign">
          <option value="">{{ t('contentPages.form.signNone') }}</option>
          <option v-for="video in options.signLanguageVideos" :key="video.id" :value="video.id">{{ video.title }}</option>
        </select>
      </FormField>

      <FormField :id="id('easy-read')" v-slot="field" :label="t('contentPages.form.easyRead')" :hint="t('contentPages.form.easyReadHint')" :error="errors.easyRead">
        <textarea v-bind="field" v-model="fields.easyReadText" rows="6" maxlength="50000" :class="textareaClass" data-testid="content-easy-read" />
      </FormField>

      <FormField :id="id('full-text')" v-slot="field" :label="t('contentPages.form.fullText')" :hint="t('contentPages.form.fullTextHint')" :error="errors.fullText">
        <textarea v-bind="field" v-model="fields.fullText" rows="8" maxlength="200000" :class="textareaClass" data-testid="content-full-text" />
      </FormField>

      <div class="grid gap-1">
        <label class="flex min-h-6 items-start gap-2 text-sm">
          <input
            :id="id('large-print')"
            v-model="fields.largePrint"
            type="checkbox"
            class="accent-primary mt-0.5 size-4 shrink-0"
            :aria-invalid="errors.largePrint ? 'true' : undefined"
            :aria-describedby="errors.largePrint ? id('large-print-error') : undefined"
            data-testid="content-large-print"
          />
          <span>{{ t('contentPages.form.largePrint') }}</span>
        </label>
        <p v-if="errors.largePrint" :id="id('large-print-error')" class="text-destructive text-sm">{{ errors.largePrint }}</p>
      </div>
    </fieldset>

    <div class="grid gap-1">
      <label class="flex min-h-6 items-start gap-2 text-sm">
        <input v-model="fields.indexable" type="checkbox" class="accent-primary mt-0.5 size-4 shrink-0" :aria-describedby="id('indexable-hint')" data-testid="content-indexable" />
        <span>{{ t('contentPages.form.indexable') }}</span>
      </label>
      <p :id="id('indexable-hint')" class="text-muted-foreground ms-6 text-sm">{{ t('contentPages.form.indexableHint') }}</p>
    </div>

    <div v-if="creating" class="grid gap-1">
      <label class="flex min-h-6 items-start gap-2 text-sm">
        <input v-model="fields.unguessable" type="checkbox" class="accent-primary mt-0.5 size-4 shrink-0" :aria-describedby="id('unguessable-hint')" data-testid="content-unguessable" />
        <span>{{ t('contentPages.form.unguessable') }}</span>
      </label>
      <p :id="id('unguessable-hint')" class="text-muted-foreground ms-6 text-sm">{{ t('contentPages.form.unguessableHint') }}</p>
    </div>
  </div>
</template>
