<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { toast } from 'vue-sonner'
import { aiReviewKinds, api, type AiReviewSettings } from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'

/** Which kinds of AI review the installation offers; each is switched on and off on its own. */
const { t } = useLocaleFormats()

const settings = reactive<AiReviewSettings>({ altText: true, links: true, headings: true, plainLanguage: true })
const formError = ref('')
const loaded = ref(false)
const saving = ref(false)

onMounted(async () => {
  try {
    Object.assign(settings, await api.getAiReviewSettings())
    loaded.value = true
  } catch (failure) {
    formError.value = commonErrorMessage(failure, t, 'ai.review.loadFailed')
  }
})

async function save() {
  formError.value = ''
  saving.value = true
  try {
    Object.assign(settings, await api.saveAiReviewSettings({ ...settings }))
    toast.success(t('ai.review.saved'))
  } catch (failure) {
    formError.value = commonErrorMessage(failure, t, 'ai.review.failed')
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <section aria-labelledby="ai-review-heading">
    <Card>
      <CardHeader>
        <CardTitle id="ai-review-heading" as="h2" class="text-lg font-semibold">{{ t('ai.review.title') }}</CardTitle>
        <CardDescription>{{ t('ai.review.hint') }}</CardDescription>
      </CardHeader>
      <CardContent>
        <form class="grid gap-4" novalidate data-testid="review-settings" @submit.prevent="save">
          <fieldset class="grid gap-2">
            <legend class="mb-1 text-sm font-medium">{{ t('ai.review.legend') }}</legend>
            <div v-for="kind in aiReviewKinds" :key="kind" class="flex items-start gap-2">
              <input
                :id="`ai-review-${kind}`"
                v-model="settings[kind]"
                type="checkbox"
                class="accent-primary mt-0.5 size-4"
                :disabled="!loaded"
                :data-testid="`ai-review-${kind}`"
              />
              <label :for="`ai-review-${kind}`" class="text-sm">{{ t(`aiReview.kind.${kind}`) }}</label>
            </div>
          </fieldset>
          <Alert v-if="formError" variant="destructive" role="alert">
            <AlertDescription>{{ formError }}</AlertDescription>
          </Alert>
          <div>
            <Button type="submit" :disabled="saving || !loaded">{{ t('ai.review.save') }}</Button>
          </div>
        </form>
      </CardContent>
    </Card>
  </section>
</template>
