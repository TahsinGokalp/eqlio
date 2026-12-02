<script setup lang="ts">
/** A multi-line text field styled like `Input`. */
const model = defineModel<string>({ required: true })
</script>

<template>
  <textarea
    v-model="model"
    data-slot="textarea"
    class="dark:bg-input/30 border-input focus-visible:border-ring focus-visible:ring-ring aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 placeholder:text-muted-foreground min-h-20 w-full min-w-0 rounded-lg border bg-transparent px-2.5 py-1.5 font-mono text-base outline-hidden transition-colors focus-visible:ring-3 aria-invalid:ring-3 md:text-sm"
  />
</template>
