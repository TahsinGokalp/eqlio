<script setup lang="ts">
import type { HTMLAttributes } from 'vue'
import { cn } from '@/lib/utils'

const props = defineProps<{
  class?: HTMLAttributes['class']
  /** Names the scrolling container, which then becomes a keyboard-focusable region for narrow screens. */
  label?: string
}>()
</script>

<template>
  <div
    data-slot="table-container"
    class="relative w-full overflow-x-auto"
    :role="label ? 'region' : undefined"
    :aria-label="label"
    :tabindex="label ? 0 : undefined"
  >
    <table data-slot="table" :class="cn('w-full caption-bottom text-sm', props.class)">
      <slot />
    </table>
  </div>
</template>
