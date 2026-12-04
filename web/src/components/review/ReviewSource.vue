<script setup lang="ts">
import { ExternalLinkIcon } from '@lucide/vue'
import { useI18n } from 'vue-i18n'
import type { TurkeyReview } from '@/api'
import { formatAuditDate } from '@/lib/audits'

/** Where the checklist comes from, with the link to the official text and the notice that the review is the institution's own. */
defineProps<{ source: TurkeyReview['source'] }>()

const { t, locale } = useI18n()
</script>

<template>
  <div class="grid max-w-3xl gap-2 text-sm" data-testid="review-source">
    <p class="border-l-4 pl-3 font-medium" data-testid="review-notice">{{ t('review.notice') }}</p>
    <p>
      <span lang="tr" class="font-medium">{{ source.title }}</span>
      <br />
      <span lang="tr">{{ source.publisher }}</span>
      <br />
      {{ t('review.source', { version: source.version, date: formatAuditDate(source.documentDate, locale) }) }}
    </p>
    <p>{{ t('review.sourceNote') }}</p>
    <p>
      <a
        :href="source.sourceUrl"
        target="_blank"
        rel="noopener noreferrer"
        hreflang="tr"
        class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
        data-testid="review-source-link"
      >
        {{ t('review.sourceLink') }}
        <ExternalLinkIcon class="size-4" aria-hidden="true" />
      </a>
    </p>
  </div>
</template>
