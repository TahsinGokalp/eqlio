<script setup lang="ts">
import { computed } from 'vue'
import { FieldDescription, FieldError, FieldLegend, FieldSet } from '@/components/ui/field'

/**
 * A group of radio buttons or checkboxes in a fieldset, with an optional hint and error.
 * The first option gets `id`, so focusing the field focuses the group.
 */
const props = defineProps<{
  id: string
  legend: string
  type: 'radio' | 'checkbox'
  options: { value: string; label: string; lang?: string }[]
  hint?: string
  error?: string
}>()

const model = defineModel<string | string[]>({ required: true })

const hintId = computed(() => `${props.id}-hint`)
const errorId = computed(() => `${props.id}-error`)
const describedBy = computed(
  () => [props.hint ? hintId.value : '', props.error ? errorId.value : ''].filter(Boolean).join(' ') || undefined,
)

function optionId(index: number) {
  return index === 0 ? props.id : `${props.id}-${index}`
}

function isChecked(value: string) {
  return Array.isArray(model.value) ? model.value.includes(value) : model.value === value
}

function toggle(value: string, checked: boolean) {
  if (props.type === 'radio') {
    model.value = value
    return
  }

  const current = Array.isArray(model.value) ? model.value : []
  // Keep the order of the options, whatever order they were ticked in.
  model.value = props.options
    .map((option) => option.value)
    .filter((option) => (option === value ? checked : current.includes(option)))
}
</script>

<template>
  <FieldSet :aria-describedby="describedBy" :data-invalid="error ? 'true' : undefined" class="gap-2">
    <FieldLegend variant="label" class="mb-0">{{ legend }}</FieldLegend>
    <FieldDescription v-if="hint" :id="hintId">{{ hint }}</FieldDescription>
    <div class="flex flex-wrap gap-x-6 gap-y-2">
      <label
        v-for="(option, index) in options"
        :key="option.value"
        :for="optionId(index)"
        class="flex min-h-6 min-w-0 cursor-pointer items-center gap-2 text-sm"
      >
        <input
          :id="optionId(index)"
          :type="type"
          :name="id"
          :value="option.value"
          :checked="isChecked(option.value)"
          class="accent-primary focus-visible:ring-ring size-4 shrink-0 outline-hidden focus-visible:ring-3"
          @change="toggle(option.value, ($event.target as HTMLInputElement).checked)"
        />
        <span :lang="option.lang" class="min-w-0 wrap-anywhere">{{ option.label }}</span>
      </label>
    </div>
    <FieldError v-if="error" :id="errorId">{{ error }}</FieldError>
  </FieldSet>
</template>
