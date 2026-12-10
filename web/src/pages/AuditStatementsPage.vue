<script setup lang="ts">
import { ArrowLeftIcon, FilePlusIcon, LockIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute, useRouter } from 'vue-router'
import {
  api,
  ConflictError,
  germanBases,
  NotFoundError,
  statementLanguages,
  statementTemplates,
  UnauthorizedError,
  type Audit,
  type GermanBasis,
  type ProjectLanguage,
  type StatementSummary,
  type StatementTemplate,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { locales } from '@/i18n'
import { selectClass } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'

/**
 * The accessibility statements of an audit, and a new one drafted from it once the audit is completed and locked:
 * the EU model, Germany's statement or service information, or the United Kingdom's statement; an audit under the RGAA
 * is declared with France's statement only, which no other audit offers.
 */
const { t, d } = useLocaleFormats()
const route = useRoute()
const router = useRouter()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const audit = ref<Audit | null>(null)
const statements = ref<StatementSummary[]>([])
const error = ref<'notFound' | 'loadFailed' | null>(null)
const locked = computed(() => !!audit.value?.lockedAt)
useDocumentTitle(() => (audit.value ? t('statements.documentTitle', { name: audit.value.name }) : undefined))

async function load() {
  try {
    const [loaded, list] = await Promise.all([
      api.getAudit(projectId.value, auditId.value),
      api.listStatements(projectId.value, auditId.value),
    ])
    audit.value = loaded
    statements.value = list
    if (!available.value.includes(template.value)) {
      templateModel.value = available.value[0] ?? 'eu'
    }
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId], load, { immediate: true })

const template = ref<StatementTemplate>('eu')
const language = ref<ProjectLanguage>('en')
const basis = ref<GermanBasis>('bitv')
const creating = ref(false)
const createError = ref('')

const templateModel = computed({
  get: () => template.value as string,
  set: (value: string) => {
    template.value = value as StatementTemplate
    language.value = statementLanguages[template.value][0] ?? 'en'
  },
})
const basisModel = computed({
  get: () => basis.value as string,
  set: (value: string) => {
    basis.value = value as GermanBasis
  },
})
/** The templates the audit can be declared with: France's for an audit under the RGAA, the others otherwise. */
const available = computed(() =>
  statementTemplates.filter((value) => (value === 'france') === (audit.value?.standard === 'rgaa')),
)
const templateOptions = computed(() => available.value.map((value) => ({ value, label: templateName(value) })))

/** France's template is named in the RGAA's messages, the others in the statements'. */
function templateName(value: StatementTemplate) {
  return value === 'france' ? t('rgaa.statement.template') : t(`statements.template.${value}`)
}

function templateHint(value: StatementTemplate) {
  return value === 'france' ? t('rgaa.statement.templateHint') : t(`statements.templateHint.${value}`)
}
const basisOptions = computed(() => germanBases.map((value) => ({ value, label: t(`statements.basis.${value}`) })))
const languages = computed(() => locales.filter((locale) => statementLanguages[template.value].includes(locale.code)))

async function create() {
  createError.value = ''
  creating.value = true
  try {
    const statement = await api.createStatement(projectId.value, auditId.value, {
      template: template.value,
      language: language.value,
      basis: template.value === 'germany' ? basis.value : null,
    })
    await router.push({ name: 'audit-statement', params: { id: projectId.value, auditId: auditId.value, statementId: statement.id } })
  } catch (failure) {
    if (failure instanceof ConflictError && failure.code === 'notCompleted') {
      createError.value = t('statements.notCompleted')
    } else if (!(failure instanceof UnauthorizedError)) {
      createError.value = commonErrorMessage(failure, t, 'statements.createFailed')
    }
  } finally {
    creating.value = false
  }
}

function languageName(code: string) {
  return locales.find((locale) => locale.code === code)?.name ?? code
}

function describe(statement: StatementSummary) {
  return statement.basis ? t(`statements.basis.${statement.basis}`) : templateName(statement.template)
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('statements.backToAudit') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        {{ t('statements.title') }}<template v-if="audit">: {{ audit.name }}</template>
      </PageHeading>
      <p class="max-w-3xl text-sm">{{ t('statements.intro') }}</p>
    </div>

    <p class="max-w-3xl rounded-md border-2 p-3 text-sm font-medium" data-testid="statement-responsibility">
      {{ t('statements.responsibility') }}
    </p>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('statements.notFound') : t('statements.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-if="!audit && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="audit">
      <section aria-labelledby="statement-list-heading" class="grid max-w-3xl gap-3" data-testid="statement-list">
        <h2 id="statement-list-heading" class="text-lg font-semibold">{{ t('statements.listHeading') }}</h2>
        <p v-if="statements.length === 0" class="text-muted-foreground text-sm">{{ t('statements.empty') }}</p>
        <ul v-else class="grid gap-2">
          <li v-for="statement in statements" :key="statement.id" class="grid gap-1 rounded-md border p-3 text-sm">
            <RouterLink
              :to="{ name: 'audit-statement', params: { id: projectId, auditId, statementId: statement.id } }"
              class="text-primary w-fit font-medium underline underline-offset-4"
            >
              {{ describe(statement) }} · <span :lang="statement.language">{{ languageName(statement.language) }}</span>
            </RouterLink>
            <p>
              {{ statement.status ? t(`statements.status.${statement.status}`) : t('statements.noStatus') }}
              ·
              {{ statement.missing > 0 ? t('statements.missingCount', { count: statement.missing }, statement.missing) : t('statements.complete') }}
            </p>
            <p class="text-muted-foreground">{{ t('statements.updated', { date: d(new Date(statement.updatedAt), { dateStyle: 'medium', timeStyle: 'short' }) }) }}</p>
          </li>
        </ul>
      </section>

      <p v-if="!locked" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="statement-not-completed">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>
          {{ t('statements.notCompleted') }}
          <RouterLink :to="{ name: 'audit-checklist', params: { id: projectId, auditId } }" class="text-primary underline underline-offset-4">
            {{ t('statements.openChecklist') }}
          </RouterLink>
        </span>
      </p>

      <Card v-else class="max-w-3xl">
        <CardHeader>
          <CardTitle as="h2" class="text-lg font-semibold">{{ t('statements.newHeading') }}</CardTitle>
        </CardHeader>
        <CardContent>
          <form class="grid gap-4" novalidate data-testid="statement-create" @submit.prevent="create">
            <ChoiceGroup
              v-if="templateOptions.length > 1"
              id="statement-template"
              v-model="templateModel"
              type="radio"
              :legend="t('statements.templateLegend')"
              :options="templateOptions"
            />
            <p v-else class="text-sm" data-testid="statement-only-template">
              <span class="font-semibold">{{ t('statements.templateLegend') }}: {{ templateName(template) }}.</span>
              {{ t('rgaa.statement.onlyFrance') }}
            </p>
            <p class="text-sm" data-testid="statement-template-hint">{{ templateHint(template) }}</p>
            <ChoiceGroup
              v-if="template === 'germany'"
              id="statement-basis"
              v-model="basisModel"
              type="radio"
              :legend="t('statements.basisLegend')"
              :options="basisOptions"
            />
            <FormField v-if="languages.length > 1" id="statement-language" v-slot="field" :label="t('statements.language')">
              <select v-bind="field" v-model="language" :class="selectClass" data-testid="statement-language">
                <option v-for="locale in languages" :key="locale.code" :value="locale.code" :lang="locale.code">{{ locale.name }}</option>
              </select>
            </FormField>
            <p v-else class="text-sm">{{ t('statements.onlyLanguage', { language: languageName(language) }) }}</p>
            <Alert v-if="createError" variant="destructive" role="alert">
              <AlertDescription>{{ createError }}</AlertDescription>
            </Alert>
            <Button type="submit" class="w-full sm:w-fit" :disabled="creating" data-testid="statement-create-submit">
              <FilePlusIcon aria-hidden="true" />
              {{ creating ? t('statements.creating') : t('statements.create') }}
            </Button>
          </form>
        </CardContent>
      </Card>
    </template>
  </div>
</template>
