<script setup lang="ts">
import { ArrowLeftIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { api, type CriterionListItem } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { loadGuide, parseRelated, type Guide } from '@/help/guides'
import { loadRuleHelpTitle } from '@/help/ruleHelp'
import { locales } from '@/i18n'
import { useDocumentTitle } from '@/lib/documentTitle'

const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()

const guide = ref<Guide | null>(null)
const html = ref('')
useDocumentTitle(() => guide.value?.title)
const error = ref<'notFound' | 'loadFailed' | null>(null)

const guideId = computed(() => String(route.params.guide ?? ''))
const languageName = computed(() => locales.find((l) => l.code === locale.value)?.name ?? locale.value)
const untranslated = computed(() => !!guide.value && guide.value.language !== locale.value)

let request = 0

/** The rule help titles of the rules the guide links to, in the interface language where they are translated. */
async function ruleTitles(body: string, language: string) {
  const ids = [...new Set([...body.matchAll(/^```related\n([\s\S]*?)^```/gm)].flatMap((match) => parseRelated(match[1]!).rules))]
  const titles = await Promise.all(ids.map(async (id) => [id, await loadRuleHelpTitle(id, language)] as const))
  return new Map(titles)
}

async function criteriaList(language: string): Promise<CriterionListItem[]> {
  // The criterion names come from the installation; without them the numbers are still shown.
  try {
    return (await api.listCriteria('2.2', 'AAA', language)).criteria
  } catch {
    return []
  }
}

async function load() {
  const current = ++request
  const language = locale.value
  try {
    const loaded = await loadGuide(guideId.value, language)
    if (!loaded) {
      if (current === request) {
        guide.value = null
        error.value = 'notFound'
      }
      return
    }
    const [{ renderGuide }, titles, criteria] = await Promise.all([
      import('@/help/renderRuleHelp'),
      ruleTitles(loaded.body, language),
      criteriaList(language),
    ])
    if (current !== request) {
      return
    }
    html.value = renderGuide(
      loaded.body,
      { incorrect: t('help.example.incorrect'), correct: t('help.example.correct') },
      {
        labels: { rules: t('guides.relatedRules'), criteria: t('guides.relatedCriteria'), newTab: t('results.newTab') },
        rule: (ruleId) => {
          const title = titles.get(ruleId)
          return {
            href: router.resolve({ name: 'rule-help', params: { ruleId } }).href,
            text: title?.title ?? ruleId,
            lang: title && title.language !== language ? title.language : undefined,
          }
        },
        criterion: (number) => {
          const criterion = criteria.find((c) => c.number === number)
          return criterion
            ? { href: criterion.understandingUrl ?? null, text: t('results.criterion', { number, name: criterion.name, level: criterion.level }) }
            : { href: null, text: t('help.criterionNumber', { number }) }
        },
      },
    )
    guide.value = loaded
    error.value = null
  } catch {
    if (current === request) {
      guide.value = null
      error.value = 'loadFailed'
    }
  }
}

/** Links to rule help pages open inside the app, without loading the page again. */
function follow(event: MouseEvent) {
  const link = (event.target as Element | null)?.closest('a[data-internal]')
  if (!link || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
    return
  }
  event.preventDefault()
  void router.push(link.getAttribute('href')!)
}

watch([() => route.params.guide, locale], () => {
  if (route.name === 'guide') {
    void load()
  }
}, { immediate: true })
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'guides' }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('guides.back') }}
    </RouterLink>

    <PageHeading>
      <span v-if="guide" :lang="guide.language === locale ? undefined : guide.language">{{ guide.title }}</span>
      <template v-else>{{ t('guides.title') }}</template>
    </PageHeading>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>
        {{ error === 'notFound' ? t('guides.notFound', { guide: guideId }) : t('guides.loadFailed') }}
      </AlertDescription>
    </Alert>

    <p v-if="!guide && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="guide">
      <p v-if="untranslated" class="text-sm" data-testid="guide-untranslated">
        {{ t('guides.untranslated', { language: languageName }) }}
      </p>

      <p class="max-w-3xl text-lg" :lang="guide.language" data-testid="guide-summary">{{ guide.summary }}</p>

      <!-- eslint-disable-next-line vue/no-v-html -- rendered from bundled Markdown with raw HTML disabled; the click only routes its links, which keep their keyboard behaviour -->
      <article class="rule-help guide" :lang="guide.language" data-testid="guide" @click="follow" v-html="html" />

      <p class="text-muted-foreground max-w-3xl text-sm">{{ t('guides.notice') }}</p>
    </template>
  </div>
</template>
