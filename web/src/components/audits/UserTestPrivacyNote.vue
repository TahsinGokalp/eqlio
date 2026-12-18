<script setup lang="ts">
import { ShieldIcon } from '@lucide/vue'
import { useId } from 'vue'
import { useI18n } from 'vue-i18n'

/**
 * The note on personal data shown with the user test sessions: keep data to a minimum, a disability category only
 * with consent, anonymous reports by default, and deleting a session (see docs/user-tests.md).
 */
const { t } = useI18n()
const id = useId()
</script>

<template>
  <section :aria-labelledby="`${id}-heading`" class="grid max-w-3xl gap-2 rounded-xl border p-4 text-sm" data-testid="user-test-privacy">
    <h2 :id="`${id}-heading`" class="flex items-center gap-2 text-lg font-semibold">
      <ShieldIcon class="size-5 shrink-0" aria-hidden="true" />
      {{ t('userTests.privacy.heading') }}
    </h2>
    <ul class="grid list-disc gap-1 pl-5">
      <li>{{ t('userTests.privacy.minimise') }}</li>
      <li>{{ t('userTests.privacy.health') }}</li>
      <li>{{ t('userTests.privacy.report') }}</li>
      <li>{{ t('userTests.privacy.delete') }}</li>
    </ul>
  </section>
</template>
