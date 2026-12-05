<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { linkify } from '@/lib/linkify'

/**
 * Text a person wrote, shown as text: line breaks are kept and web addresses become links that open in a new tab.
 * Nothing in it is read as markup.
 */
const props = defineProps<{ text: string }>()
const { t } = useI18n()
const parts = computed(() => linkify(props.text))
</script>

<template>
  <p class="text-sm whitespace-pre-wrap wrap-anywhere" data-testid="comment-text"><template v-for="(part, index) in parts" :key="index"><a
    v-if="part.href"
    :href="part.href"
    target="_blank"
    rel="noopener noreferrer nofollow"
    class="text-primary underline underline-offset-4"
  >{{ part.text }}<span class="sr-only"> {{ t('results.newTab') }}</span></a><template v-else>{{ part.text }}</template></template></p>
</template>
