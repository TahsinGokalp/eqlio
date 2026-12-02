<script setup lang="ts">
import { useI18n } from 'vue-i18n'

const props = withDefaults(defineProps<{ target?: string }>(), { target: 'main' })
const { t } = useI18n()

function skip(event: MouseEvent) {
  const main = document.getElementById(props.target)
  if (main) {
    event.preventDefault()
    main.focus()
  }
}
</script>

<template>
  <a
    :href="`#${target}`"
    class="bg-primary text-primary-foreground sr-only z-50 rounded-lg px-4 py-2 text-sm font-medium focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
    @click="skip"
  >
    {{ t('shell.skipToContent') }}
  </a>
</template>
