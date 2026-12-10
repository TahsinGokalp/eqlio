<script setup lang="ts">
import { MessageSquarePlusIcon, SendIcon, SparklesIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onBeforeUnmount, ref, watch } from 'vue'
import {
  api,
  ConflictError,
  NotFoundError,
  ProviderError,
  TooManyRequestsError,
  type AssistantConversation,
  type AssistantMessage,
} from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import Textarea from '@/components/form/Textarea.vue'
import { parseAnswer } from '@/lib/assistantText'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'

/**
 * Questions about the project's results, answered by the model of the `assistant` task with read-only tools. The
 * answer appears as it is written, inside a region marked busy; screen readers are told once that the data is being
 * read, once that the answer is being written and once that it is ready, so they are not interrupted by every word.
 */
const props = defineProps<{ projectId: string }>()

const { t, d, locale } = useLocaleFormats()

const conversations = ref<AssistantConversation[]>([])
const current = ref<AssistantConversation | null>(null)
const messages = ref<AssistantMessage[]>([])
const question = ref('')
const questionError = ref('')
const pendingQuestion = ref('')
const streamed = ref('')
const busy = ref(false)
const announcement = ref('')
const failure = ref<'notConfigured' | 'failed' | 'limitReached' | 'other' | null>(null)
const failureText = ref('')
const loadFailed = ref(false)

let controller: AbortController | null = null

const examples = computed(() => [t('assistant.example1'), t('assistant.example2'), t('assistant.example3')])

const streamedBlocks = computed(() => parseAnswer(streamed.value, []))

async function loadConversations() {
  try {
    conversations.value = await api.getAssistantConversations(props.projectId)
    loadFailed.value = false
  } catch {
    loadFailed.value = true
  }
}

function startNew() {
  controller?.abort()
  current.value = null
  messages.value = []
  streamed.value = ''
  pendingQuestion.value = ''
  failure.value = null
  announcement.value = t('assistant.newStarted')
  void nextTick(() => document.getElementById('assistant-question')?.focus())
}

async function open(conversation: AssistantConversation) {
  controller?.abort()
  failure.value = null
  try {
    const detail = await api.getAssistantConversation(props.projectId, conversation.id)
    current.value = detail
    messages.value = detail.messages
    streamed.value = ''
    pendingQuestion.value = ''
    announcement.value = t('assistant.opened', { title: detail.title })
  } catch (error) {
    if (error instanceof NotFoundError) {
      await loadConversations()
    }
    failure.value = 'other'
    failureText.value = commonErrorMessage(error, t)
  }
}

async function remove(conversation: AssistantConversation) {
  if (!window.confirm(t('assistant.deleteConfirm', { title: conversation.title }))) {
    return
  }
  try {
    await api.deleteAssistantConversation(props.projectId, conversation.id)
    if (current.value?.id === conversation.id) {
      current.value = null
      messages.value = []
    }
    await loadConversations()
    announcement.value = t('assistant.deleted')
  } catch (error) {
    failure.value = 'other'
    failureText.value = commonErrorMessage(error, t)
  }
}

async function removeAll() {
  if (!window.confirm(t('assistant.deleteAllConfirm'))) {
    return
  }
  try {
    await api.deleteAssistantConversations(props.projectId)
    current.value = null
    messages.value = []
    await loadConversations()
    announcement.value = t('assistant.deletedAll')
  } catch (error) {
    failure.value = 'other'
    failureText.value = commonErrorMessage(error, t)
  }
}

async function ask() {
  if (busy.value) {
    return
  }
  const text = question.value.trim()
  if (!text) {
    questionError.value = t('assistant.questionRequired')
    document.getElementById('assistant-question')?.focus()
    return
  }
  if (text.length > 2000) {
    questionError.value = t('assistant.questionTooLong', { max: 2000 })
    document.getElementById('assistant-question')?.focus()
    return
  }

  questionError.value = ''
  controller?.abort()
  const request = new AbortController()
  controller = request
  busy.value = true
  failure.value = null
  pendingQuestion.value = text
  streamed.value = ''
  announcement.value = t('assistant.thinking')
  let writing = false

  try {
    const answer = await api.askAssistant(
      props.projectId,
      { question: text, language: locale.value, conversationId: current.value?.id },
      {
        onTool: () => {
          if (controller !== request) {
            return
          }
          // What the model wrote before reading data is not part of the answer.
          streamed.value = ''
          writing = false
          announcement.value = t('assistant.reading')
        },
        onText: (piece) => {
          if (controller !== request) {
            return
          }
          if (!writing) {
            writing = true
            announcement.value = t('assistant.writing')
          }
          streamed.value += piece
        },
      },
      request.signal,
    )
    if (controller !== request) {
      return
    }
    const asked: AssistantMessage = {
      id: -answer.message.id,
      role: 'user',
      text,
      model: null,
      tools: [],
      links: [],
      unverifiedNumbers: [],
      conformanceClaims: [],
      createdAt: answer.message.createdAt,
    }
    messages.value = [...messages.value, asked, answer.message]
    current.value = answer.conversation
    question.value = ''
    streamed.value = ''
    pendingQuestion.value = ''
    announcement.value = t('assistant.ready')
    await loadConversations()
  } catch (error) {
    if (controller !== request) {
      return
    }
    streamed.value = ''
    pendingQuestion.value = ''
    announcement.value = ''
    if (error instanceof ConflictError) {
      failure.value = 'notConfigured'
    } else if (error instanceof TooManyRequestsError) {
      failure.value = 'limitReached'
    } else if (error instanceof ProviderError || error instanceof TypeError) {
      failure.value = 'failed'
    } else {
      failure.value = 'other'
      failureText.value = commonErrorMessage(error, t)
    }
  } finally {
    if (controller === request) {
      busy.value = false
      controller = null
    }
  }
}

function onKeydown(event: KeyboardEvent) {
  // Ctrl+Enter or Cmd+Enter sends; Enter alone starts a new line.
  if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
    event.preventDefault()
    void ask()
  }
}

watch(
  () => props.projectId,
  () => {
    startNew()
    announcement.value = ''
    void loadConversations()
  },
  { immediate: true },
)
onBeforeUnmount(() => controller?.abort())

function when(date: string) {
  return d(new Date(date), { dateStyle: 'medium', timeStyle: 'short' })
}
</script>

<template>
  <section class="grid gap-4" aria-labelledby="assistant-heading" data-testid="assistant-panel">
    <div class="grid gap-1">
      <h2 id="assistant-heading" class="flex items-center gap-2 text-lg font-semibold">
        <SparklesIcon class="size-5" aria-hidden="true" />
        {{ t('assistant.heading') }}
      </h2>
      <p class="max-w-3xl text-sm">{{ t('assistant.intro') }}</p>
      <p class="text-muted-foreground max-w-3xl text-sm" data-testid="assistant-disclaimer">{{ t('assistant.disclaimer') }}</p>
    </div>

    <div class="grid gap-4 lg:grid-cols-[16rem_1fr]">
      <nav class="grid content-start gap-2" :aria-label="t('assistant.conversations')" data-testid="assistant-conversations">
        <h3 class="text-sm font-medium">{{ t('assistant.conversations') }}</h3>
        <Button type="button" variant="outline" size="sm" class="w-fit" data-testid="assistant-new" @click="startNew">
          <MessageSquarePlusIcon aria-hidden="true" />
          {{ t('assistant.new') }}
        </Button>
        <p v-if="loadFailed" class="text-sm">{{ t('assistant.loadFailed') }}</p>
        <p v-else-if="conversations.length === 0" class="text-muted-foreground text-sm">{{ t('assistant.noConversations') }}</p>
        <ul v-else class="grid gap-1">
          <li v-for="conversation in conversations" :key="conversation.id" class="flex items-start gap-1">
            <button
              type="button"
              class="hover:bg-accent focus-visible:ring-ring min-w-0 flex-1 rounded-md px-2 py-1 text-start text-sm focus-visible:ring-3 focus-visible:outline-hidden"
              :aria-current="current?.id === conversation.id ? 'true' : undefined"
              :class="current?.id === conversation.id ? 'bg-accent font-medium' : ''"
              data-testid="assistant-open"
              @click="open(conversation)"
            >
              <span class="block wrap-anywhere">{{ conversation.title }}</span>
              <span class="text-muted-foreground block text-xs">{{ when(conversation.updatedAt) }}</span>
            </button>
            <Button
              type="button"
              variant="ghost"
              size="icon-sm"
              :aria-label="t('assistant.delete', { title: conversation.title })"
              data-testid="assistant-delete"
              @click="remove(conversation)"
            >
              <Trash2Icon aria-hidden="true" />
            </Button>
          </li>
        </ul>
        <Button
          v-if="conversations.length > 0"
          type="button"
          variant="ghost"
          size="sm"
          class="w-fit"
          data-testid="assistant-delete-all"
          @click="removeAll"
        >
          {{ t('assistant.deleteAll') }}
        </Button>
        <p class="text-muted-foreground text-xs">{{ t('assistant.private') }}</p>
      </nav>

      <div class="grid min-w-0 content-start gap-4">
        <h3 class="sr-only">{{ current ? current.title : t('assistant.newConversation') }}</h3>
        <ol v-if="messages.length > 0 || pendingQuestion" class="grid gap-3" data-testid="assistant-messages">
          <li
            v-for="message in messages"
            :key="message.id"
            :class="message.role === 'user' ? 'bg-muted justify-self-end' : 'bg-card text-card-foreground border'"
            class="grid max-w-3xl gap-2 rounded-xl p-3"
            data-testid="assistant-message"
          >
            <p class="text-muted-foreground text-xs font-medium">
              {{ message.role === 'user' ? t('assistant.you') : t('assistant.assistant') }}
            </p>
            <p v-if="message.role === 'user'" class="text-sm whitespace-pre-line wrap-anywhere">{{ message.text }}</p>
            <template v-else>
              <div class="grid gap-2 text-sm leading-relaxed wrap-anywhere" data-testid="assistant-answer">
                <template v-for="(block, index) in parseAnswer(message.text, message.links)" :key="index">
                  <p v-if="block.kind === 'paragraph'">
                    <template v-for="(part, partIndex) in block.content" :key="partIndex">
                      <RouterLink v-if="part.kind === 'link'" :to="part.to" class="text-primary underline underline-offset-4">{{ part.text }}</RouterLink>
                      <template v-else>{{ part.text }}</template>
                    </template>
                  </p>
                  <ul v-else class="list-disc ps-5">
                    <li v-for="(item, itemIndex) in block.items" :key="itemIndex">
                      <template v-for="(part, partIndex) in item" :key="partIndex">
                        <RouterLink v-if="part.kind === 'link'" :to="part.to" class="text-primary underline underline-offset-4">{{ part.text }}</RouterLink>
                        <template v-else>{{ part.text }}</template>
                      </template>
                    </li>
                  </ul>
                </template>
              </div>
              <p v-if="message.tools.length === 0" class="bg-muted rounded-md border px-3 py-2 text-sm" data-testid="assistant-no-data">
                {{ t('assistant.noData') }}
              </p>
              <p
                v-if="message.unverifiedNumbers.length > 0"
                class="bg-muted rounded-md border px-3 py-2 text-sm"
                data-testid="assistant-unverified"
              >
                {{ t('assistant.unverified', { numbers: message.unverifiedNumbers.join(', ') }) }}
              </p>
              <p
                v-if="message.conformanceClaims.length > 0"
                class="bg-muted rounded-md border px-3 py-2 text-sm"
                data-testid="assistant-conformance"
              >
                {{ t('assistant.conformance') }}
              </p>
              <p class="text-muted-foreground border-t pt-2 text-xs">
                {{ t('assistant.notice', { model: message.model ?? '', date: when(message.createdAt) }) }}
              </p>
            </template>
          </li>
          <li v-if="pendingQuestion" class="bg-muted grid max-w-3xl gap-2 justify-self-end rounded-xl p-3">
            <p class="text-muted-foreground text-xs font-medium">{{ t('assistant.you') }}</p>
            <p class="text-sm whitespace-pre-line wrap-anywhere">{{ pendingQuestion }}</p>
          </li>
          <li
            v-if="pendingQuestion"
            class="bg-card text-card-foreground grid max-w-3xl gap-2 rounded-xl border p-3"
            :aria-busy="busy ? 'true' : 'false'"
            data-testid="assistant-streaming"
          >
            <p class="text-muted-foreground text-xs font-medium">{{ t('assistant.assistant') }}</p>
            <div v-if="streamed" class="grid gap-2 text-sm leading-relaxed wrap-anywhere">
              <template v-for="(block, index) in streamedBlocks" :key="index">
                <p v-if="block.kind === 'paragraph'">{{ block.content.map((part) => part.text).join('') }}</p>
                <ul v-else class="list-disc ps-5">
                  <li v-for="(item, itemIndex) in block.items" :key="itemIndex">{{ item.map((part) => part.text).join('') }}</li>
                </ul>
              </template>
            </div>
            <p v-else class="text-muted-foreground text-sm">{{ announcement }}</p>
          </li>
        </ol>

        <form class="grid max-w-3xl gap-2" novalidate data-testid="assistant-form" @submit.prevent="ask">
          <label for="assistant-question" class="text-sm font-medium">{{ t('assistant.questionLabel') }}</label>
          <p id="assistant-question-hint" class="text-muted-foreground text-sm">
            {{ t('assistant.questionHint') }}
          </p>
          <ul class="text-muted-foreground list-disc ps-5 text-sm" :aria-label="t('assistant.examples')">
            <li v-for="example in examples" :key="example">{{ example }}</li>
          </ul>
          <Textarea
            id="assistant-question"
            v-model="question"
            rows="3"
            maxlength="2000"
            class="font-sans"
            :aria-describedby="questionError ? 'assistant-question-hint assistant-question-error' : 'assistant-question-hint'"
            :aria-invalid="questionError ? 'true' : undefined"
            data-testid="assistant-question"
            @keydown="onKeydown"
          />
          <p v-if="questionError" id="assistant-question-error" class="text-destructive text-sm">{{ questionError }}</p>
          <div class="flex flex-wrap items-center gap-3">
            <Button type="submit" :aria-disabled="busy ? 'true' : undefined" data-testid="assistant-ask">
              <SendIcon aria-hidden="true" />
              {{ t('assistant.ask') }}
            </Button>
            <p role="status" class="text-sm" data-testid="assistant-status">{{ announcement }}</p>
          </div>
        </form>

        <Alert v-if="failure" variant="destructive" role="alert" data-testid="assistant-error">
          <AlertDescription>
            <template v-if="failure === 'other'">{{ failureText }}</template>
            <template v-else>{{ t(`assistant.${failure}`) }}</template>
          </AlertDescription>
        </Alert>
      </div>
    </div>
  </section>
</template>
