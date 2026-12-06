<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { guideKey } from '@/help/guideNames'
import { guidesForRule } from '@/help/guideRoles'

/** "Whose job is this?": the role that usually fixes an issue of the rule, with links to the guides that cover it. */
const props = defineProps<{ ruleId: string }>()

const { t } = useI18n()
const guides = computed(() => guidesForRule(props.ruleId))
</script>

<template>
  <section class="grid gap-2" aria-labelledby="guide-hint-heading" data-testid="guide-hint">
    <h3 id="guide-hint-heading" class="font-medium">{{ t('guides.hint.heading') }}</h3>
    <p class="text-sm">{{ t(`guides.hint.${guideKey(guides[0]!)}`) }}</p>
    <p class="flex flex-wrap items-center gap-x-3 gap-y-1 text-sm">
      <span>{{ t('guides.hint.read') }}</span>
      <RouterLink
        v-for="guide in guides"
        :key="guide"
        :to="{ name: 'guide', params: { guide } }"
        class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
        data-testid="guide-hint-link"
      >
        {{ t(`guides.name.${guideKey(guide)}`) }}
      </RouterLink>
    </p>
  </section>
</template>
