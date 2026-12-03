<script setup lang="ts">
import { ExternalLinkIcon } from '@lucide/vue'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { hasRuleHelp } from '@/help/ruleHelp'

/** "How to fix this": the rule's help page in Eqlio, or the engine's page for a rule that has none yet. */
const props = defineProps<{ ruleId: string; help: string; helpUrl: string | null }>()

const { t } = useI18n()
const local = computed(() => hasRuleHelp(props.ruleId))
const linkClass = 'text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4'
</script>

<template>
  <RouterLink
    v-if="local"
    :to="{ name: 'rule-help', params: { ruleId } }"
    :class="linkClass"
    data-testid="rule-help-link"
  >
    {{ t('results.learnMore') }}<span class="sr-only">: {{ help }}</span>
  </RouterLink>
  <a v-else-if="helpUrl" :href="helpUrl" target="_blank" rel="noopener noreferrer" :class="linkClass">
    {{ t('results.learnMore') }}
    <span class="sr-only">: {{ help }} {{ t('results.newTab') }}</span>
    <ExternalLinkIcon class="size-3.5" aria-hidden="true" />
  </a>
</template>
