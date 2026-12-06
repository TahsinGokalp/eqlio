<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, ValidationError, type IssueActivity, type IssueComment } from '@/api'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import CommentText from '@/components/issues/CommentText.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { changedBy, describeChange } from '@/lib/issueActivity'
import { commonErrorMessage } from '@/lib/errors'

/**
 * An issue's changes (status, review decision, note, assignee) and comments in one list, oldest first, with a form to
 * comment. `version` changes whenever the page changed the issue, so the list is read again.
 */
const props = defineProps<{ issueId: number; version: number }>()

const { t, d } = useLocaleFormats()
const maxLength = 5000

const activity = ref<IssueActivity | null>(null)
const loadFailed = ref(false)
let request = 0

async function load() {
  const current = ++request
  try {
    const loaded = await api.getIssueActivity(props.issueId)
    if (current === request) {
      activity.value = loaded
      loadFailed.value = false
    }
  } catch {
    if (current === request) {
      loadFailed.value = true
    }
  }
}

watch(() => [props.issueId, props.version], load, { immediate: true })

const shownMore = computed(() => !!activity.value && activity.value.total > activity.value.items.length)

function dateTime(value: string): string {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

function author(comment: IssueComment): string {
  return comment.author ?? t('issues.history.deletedUser')
}

/** One message for the outcome of the last action, read out by screen readers. */
const message = ref('')
const failure = ref('')

const body = ref('')
const bodyError = ref('')
const adding = ref(false)

async function add() {
  if (adding.value) {
    return
  }
  message.value = ''
  failure.value = ''
  bodyError.value = ''
  const text = body.value.trim()
  if (!text) {
    bodyError.value = t('issues.comments.required')
  } else if (text.length > maxLength) {
    bodyError.value = t('issues.comments.tooLong', { max: maxLength })
  }
  if (bodyError.value) {
    await nextTick()
    document.getElementById('issue-comment')?.focus()
    return
  }
  adding.value = true
  try {
    await api.addIssueComment(props.issueId, text)
    body.value = ''
    message.value = t('issues.comments.added')
    await load()
  } catch (error) {
    if (error instanceof ValidationError && error.has('body')) {
      bodyError.value = t('issues.comments.tooLong', { max: maxLength })
    } else {
      failure.value = commonErrorMessage(error, t, 'issues.comments.failed')
    }
  } finally {
    adding.value = false
  }
}

/** The comment being edited, and the one waiting for a confirmation to be deleted. */
const editing = ref<number | null>(null)
const editText = ref('')
const editError = ref('')
const confirming = ref<number | null>(null)
const busy = ref(false)

async function focus(id: string) {
  await nextTick()
  document.getElementById(id)?.focus()
}

function startEdit(comment: IssueComment) {
  confirming.value = null
  editing.value = comment.id
  editText.value = comment.body
  editError.value = ''
  message.value = ''
  void focus(`comment-edit-${comment.id}`)
}

function cancelEdit(comment: IssueComment) {
  editing.value = null
  void focus(`comment-edit-button-${comment.id}`)
}

async function saveEdit(comment: IssueComment) {
  if (busy.value) {
    return
  }
  const text = editText.value.trim()
  editError.value = !text ? t('issues.comments.required') : text.length > maxLength ? t('issues.comments.tooLong', { max: maxLength }) : ''
  if (editError.value) {
    void focus(`comment-edit-${comment.id}`)
    return
  }
  busy.value = true
  failure.value = ''
  try {
    await api.editIssueComment(props.issueId, comment.id, text)
    editing.value = null
    message.value = t('issues.comments.saved')
    await load()
    void focus(`comment-edit-button-${comment.id}`)
  } catch (error) {
    failure.value = commonErrorMessage(error, t, 'issues.comments.failed')
  } finally {
    busy.value = false
  }
}

function askDelete(comment: IssueComment) {
  editing.value = null
  confirming.value = comment.id
  message.value = ''
  void focus(`comment-confirm-${comment.id}`)
}

function cancelDelete(comment: IssueComment) {
  confirming.value = null
  void focus(`comment-delete-button-${comment.id}`)
}

async function remove(comment: IssueComment) {
  if (busy.value) {
    return
  }
  busy.value = true
  failure.value = ''
  try {
    await api.deleteIssueComment(props.issueId, comment.id)
    confirming.value = null
    message.value = t('issues.comments.deleted')
    await load()
    void focus('activity-heading')
  } catch (error) {
    failure.value = commonErrorMessage(error, t, 'issues.comments.deleteFailed')
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <section class="grid gap-3" aria-labelledby="activity-heading" data-testid="activity-panel">
    <h2 id="activity-heading" class="text-lg font-semibold outline-hidden" tabindex="-1">{{ t('issues.activity.heading') }}</h2>
    <p class="text-muted-foreground text-sm">{{ t('issues.activity.intro') }}</p>

    <Alert v-if="loadFailed" variant="destructive">
      <AlertDescription>{{ t('issues.activity.loadFailed') }}</AlertDescription>
    </Alert>

    <template v-if="activity">
      <p v-if="activity.items.length === 0" class="text-muted-foreground text-sm" data-testid="activity-empty">{{ t('issues.activity.empty') }}</p>
      <p v-if="shownMore" class="text-sm">{{ t('issues.activity.more', { shown: activity.items.length, total: activity.total }) }}</p>

      <ol v-if="activity.items.length > 0" class="grid max-w-3xl gap-3" data-testid="issue-activity">
        <li
          v-for="entry in activity.items"
          :key="entry.type + (entry.comment?.id ?? entry.at)"
          class="grid gap-1 border-l-2 pl-3"
          :data-testid="entry.type === 'comment' ? 'activity-comment' : 'activity-change'"
        >
          <template v-if="entry.change">
            <p class="text-sm">
              <span v-for="(line, index) in describeChange(entry.change, t)" :key="index" class="block">{{ line }}</span>
            </p>
            <p class="text-muted-foreground text-xs">
              <time :datetime="entry.at">{{ dateTime(entry.at) }}</time> ·
              <RouterLink
                v-if="(entry.change.cause === 'foundAgain' || entry.change.cause === 'notFound') && entry.change.scanId"
                :to="{ name: 'scan', params: { id: entry.change.scanId } }"
                class="text-primary underline underline-offset-4"
              >{{ changedBy(entry.change, t) }}</RouterLink>
              <template v-else>{{ t('issues.activity.changedBy', { who: changedBy(entry.change, t) }) }}</template>
            </p>
            <p v-if="entry.change.noteChanged && entry.change.note" class="text-xs whitespace-pre-wrap wrap-anywhere">
              {{ t('issues.history.note', { note: entry.change.note }) }}
            </p>
          </template>

          <template v-else-if="entry.comment">
            <h3 class="text-sm font-medium wrap-anywhere">{{ t('issues.activity.commentBy', { who: author(entry.comment) }) }}</h3>
            <p class="text-muted-foreground text-xs">
              <time :datetime="entry.comment.createdAt">{{ dateTime(entry.comment.createdAt) }}</time>
              <template v-if="entry.comment.editedAt">
                · {{ t('issues.activity.edited', { date: dateTime(entry.comment.editedAt) }) }}
              </template>
            </p>

            <form
              v-if="editing === entry.comment.id"
              class="grid gap-2"
              novalidate
              @submit.prevent="saveEdit(entry.comment)"
            >
              <FormField
                :id="`comment-edit-${entry.comment.id}`"
                v-slot="field"
                :label="t('issues.comments.editLabel')"
                :error="editError || undefined"
              >
                <Textarea v-bind="field" v-model="editText" :maxlength="maxLength" class="font-sans" />
              </FormField>
              <div class="flex flex-wrap gap-2">
                <Button type="submit" size="sm" :disabled="busy">{{ t('issues.comments.save') }}</Button>
                <Button type="button" size="sm" variant="outline" @click="cancelEdit(entry.comment)">{{ t('common.cancel') }}</Button>
              </div>
            </form>
            <CommentText v-else :text="entry.comment.body" />

            <div v-if="confirming === entry.comment.id" class="flex flex-wrap items-center gap-2" data-testid="comment-confirm">
              <p class="text-sm">{{ t('issues.comments.confirmDelete') }}</p>
              <Button :id="`comment-confirm-${entry.comment.id}`" type="button" size="sm" variant="destructive" :disabled="busy" @click="remove(entry.comment)">
                {{ t('issues.comments.confirm') }}
              </Button>
              <Button type="button" size="sm" variant="outline" @click="cancelDelete(entry.comment)">{{ t('common.cancel') }}</Button>
            </div>
            <div v-else-if="entry.comment.canChange && editing !== entry.comment.id" class="flex flex-wrap gap-2">
              <Button
                :id="`comment-edit-button-${entry.comment.id}`"
                type="button"
                size="sm"
                variant="ghost"
                :aria-label="t('issues.comments.editAction', { who: author(entry.comment), date: dateTime(entry.comment.createdAt) })"
                data-testid="comment-edit"
                @click="startEdit(entry.comment)"
              >
                {{ t('issues.comments.edit') }}
              </Button>
              <Button
                :id="`comment-delete-button-${entry.comment.id}`"
                type="button"
                size="sm"
                variant="ghost"
                :aria-label="t('issues.comments.deleteAction', { who: author(entry.comment), date: dateTime(entry.comment.createdAt) })"
                data-testid="comment-delete"
                @click="askDelete(entry.comment)"
              >
                {{ t('issues.comments.delete') }}
              </Button>
            </div>
          </template>
        </li>
      </ol>

      <form v-if="activity.canComment" class="grid max-w-3xl gap-3" novalidate data-testid="comment-form" @submit.prevent="add">
        <FormField
          id="issue-comment"
          v-slot="field"
          :label="t('issues.comments.label')"
          :hint="t('issues.comments.hint', { max: maxLength })"
          :error="bodyError || undefined"
        >
          <Textarea v-bind="field" v-model="body" :maxlength="maxLength" class="font-sans" />
        </FormField>
        <div>
          <Button type="submit" :disabled="adding">{{ t('issues.comments.submit') }}</Button>
        </div>
      </form>
      <p v-else class="text-muted-foreground text-sm" data-testid="comment-viewer-note">{{ t('issues.comments.viewerNote') }}</p>
    </template>

    <p role="status" class="text-sm" data-testid="activity-message">{{ message }}</p>
    <Alert v-if="failure" variant="destructive" role="alert">
      <AlertDescription>{{ failure }}</AlertDescription>
    </Alert>
  </section>
</template>
