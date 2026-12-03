<script setup lang="ts">
import { computed, useId } from 'vue'
import { Field, FieldDescription, FieldError, FieldLabel } from '@/components/ui/field'

/**
 * A labelled form field with an optional hint and error. The slot receives the
 * attributes the control needs: `id`, `aria-describedby` and `aria-invalid`.
 */
const props = defineProps<{
  label: string
  hint?: string
  error?: string
  id?: string
}>()

const generatedId = useId()
const controlId = computed(() => props.id ?? `field-${generatedId}`)
const hintId = computed(() => `${controlId.value}-hint`)
const errorId = computed(() => `${controlId.value}-error`)

const control = computed(() => ({
  id: controlId.value,
  'aria-describedby': [props.hint ? hintId.value : '', props.error ? errorId.value : ''].filter(Boolean).join(' ') || undefined,
  'aria-invalid': props.error ? ('true' as const) : undefined,
}))
</script>

<template>
  <Field :data-invalid="error ? 'true' : undefined">
    <FieldLabel :for="controlId">{{ label }}</FieldLabel>
    <FieldDescription v-if="hint" :id="hintId">{{ hint }}</FieldDescription>
    <slot v-bind="control" />
    <FieldError v-if="error" :id="errorId">{{ error }}</FieldError>
  </Field>
</template>
