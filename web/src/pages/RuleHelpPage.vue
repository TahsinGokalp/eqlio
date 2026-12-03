<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { api, type CriterionListItem } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { loadRuleHelp, type RuleHelp } from '@/help/ruleHelp'
import { locales } from '@/i18n'
import { useDocumentTitle } from '@/lib/documentTitle'

const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()

const help = ref<RuleHelp | null>(null)
useDocumentTitle(() => help.value?.title)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const criteria = ref<CriterionListItem[] | null>(null)

const ruleId = computed(() => String(route.params.ruleId ?? ''))
/** The page that linked here, when there is one in this tab's history. */
const canGoBack = computed(() => typeof window !== 'undefined' && typeof window.history.state?.back === 'string')

const languageName = computed(() => locales.find((l) => l.code === locale.value)?.name ?? locale.value)
const untranslated = computed(() => !!help.value && help.value.language !== locale.value)

const shownCriteria = computed(() =>
  (help.value?.criteria ?? []).map((number) => ({
    number,
    criterion: criteria.value?.find((c) => c.number === number) ?? null,
  })),
)

let request = 0

async function load() {
  const current = ++request
  const labels = { incorrect: t('help.example.incorrect'), correct: t('help.example.correct') }
  try {
    const loaded = await loadRuleHelp(ruleId.value, locale.value, labels)
    if (current !== request) {
      return
    }
    help.value = loaded
    error.value = loaded ? null : 'notFound'
  } catch {
    if (current === request) {
      help.value = null
      error.value = 'loadFailed'
    }
  }

  // The criterion names come from the installation; without them the numbers are still shown.
  try {
    const list = await api.listCriteria('2.2', 'AAA', locale.value)
    if (current === request) {
      criteria.value = list.criteria
    }
  } catch {
    if (current === request) {
      criteria.value = null
    }
  }
}

watch([() => route.params.ruleId, locale], () => {
  if (route.name === 'rule-help') {
    void load()
  }
}, { immediate: true })
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <button
      v-if="canGoBack"
      type="button"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
      @click="router.back()"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('help.back') }}
    </button>

    <PageHeading>
      <span class="sr-only">{{ t('help.title') }}: </span>
      <span v-if="help" :lang="help.language === locale ? undefined : help.language">{{ help.title }}</span>
      <template v-else>{{ t('help.title') }}</template>
    </PageHeading>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>
        {{ error === 'notFound' ? t('help.notFound', { rule: ruleId }) : t('help.loadFailed') }}
      </AlertDescription>
    </Alert>

    <p v-if="!help && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="help">
      <p v-if="untranslated" class="text-sm" data-testid="help-untranslated">
        {{ t('help.untranslated', { language: languageName }) }}
      </p>

      <dl class="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[max-content_1fr]">
        <dt class="text-muted-foreground">{{ t('help.rule') }}</dt>
        <dd><code class="bg-muted rounded px-1.5 py-0.5 text-xs">{{ help.ruleId }}</code></dd>
        <dt class="text-muted-foreground">{{ t('results.criteria') }}</dt>
        <dd>
          <ul class="grid gap-1" data-testid="help-criteria">
            <li v-for="item in shownCriteria" :key="item.number" class="flex flex-wrap items-center gap-x-3">
              <span v-if="item.criterion">
                {{ t('results.criterion', { number: item.number, name: item.criterion.name, level: item.criterion.level }) }}
              </span>
              <span v-else>{{ t('help.criterionNumber', { number: item.number }) }}</span>
              <a
                v-if="item.criterion?.understandingUrl"
                :href="item.criterion.understandingUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
              >
                {{ t('help.understanding') }}
                <span class="sr-only">{{ t('help.understandingOf', { number: item.number }) }} {{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5" aria-hidden="true" />
              </a>
            </li>
          </ul>
        </dd>
      </dl>

      <!-- eslint-disable-next-line vue/no-v-html -- rendered from bundled Markdown with raw HTML disabled -->
      <article class="rule-help" :lang="help.language" data-testid="rule-help" v-html="help.html" />

      <p class="text-muted-foreground text-sm">{{ t('help.notice') }}</p>
    </template>
  </div>
</template>
