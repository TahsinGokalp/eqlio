<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { api, ApiError, TooManyRequestsError } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader } from '@/components/ui/card'
import { commonErrorMessage } from '@/lib/errors'
import { session } from '@/session'

/**
 * Turns the weekly digest off by the link in a digest, with or without a session. The token is in the fragment, so it
 * never reaches a server log; nothing changes until the button is pressed, so a mail scanner opening the link does not
 * unsubscribe anyone.
 */
const { t } = useI18n()
const route = useRoute()
const router = useRouter()

const token = route.hash.replace(/^#/, '')
const state = ref<'ready' | 'done' | 'invalid' | 'failed'>(token ? 'ready' : 'invalid')
const failure = ref('')
const sending = ref(false)

async function unsubscribe() {
  sending.value = true
  try {
    await api.unsubscribeDigest(token)
    state.value = 'done'
    // The used link leaves the address bar.
    await router.replace({ name: 'unsubscribe' })
  } catch (error) {
    if (error instanceof ApiError && error.status === 400) {
      state.value = 'invalid'
    } else {
      state.value = 'failed'
      failure.value = error instanceof TooManyRequestsError ? commonErrorMessage(error, t) : t('shell.unsubscribe.failed')
    }
  } finally {
    sending.value = false
  }
}
</script>

<template>
  <Card class="w-full max-w-md">
    <CardHeader>
      <PageHeading>{{ t('shell.unsubscribe.title') }}</PageHeading>
      <CardDescription v-if="state === 'ready' || state === 'failed'">{{ t('shell.unsubscribe.intro') }}</CardDescription>
    </CardHeader>
    <CardContent class="grid gap-4">
      <div role="status" aria-live="polite">
        <Alert v-if="state === 'done'" data-testid="unsubscribe-done">
          <AlertDescription>{{ t('shell.unsubscribe.done') }}</AlertDescription>
        </Alert>
      </div>
      <Alert v-if="state === 'invalid'" variant="destructive" role="alert" data-testid="unsubscribe-invalid">
        <AlertDescription>{{ t('shell.unsubscribe.invalid') }}</AlertDescription>
      </Alert>
      <Alert v-if="state === 'failed'" variant="destructive" role="alert">
        <AlertDescription>{{ failure }}</AlertDescription>
      </Alert>
      <Button v-if="state === 'ready' || state === 'failed'" size="lg" class="w-full" :disabled="sending" data-testid="unsubscribe-submit" @click="unsubscribe">
        {{ sending ? t('shell.unsubscribe.sending') : t('shell.unsubscribe.submit') }}
      </Button>
      <p v-if="state !== 'ready'" class="text-muted-foreground text-sm">{{ t('shell.unsubscribe.settings') }}</p>
      <RouterLink :to="{ name: session.user ? 'projects' : 'login' }" class="text-primary w-fit underline underline-offset-4">
        {{ session.user ? t('shell.unsubscribe.toProjects') : t('shell.unsubscribe.toLogin') }}
      </RouterLink>
    </CardContent>
  </Card>
</template>
