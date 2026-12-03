<script setup lang="ts">
/** The page's main heading. It takes focus after navigation, so it must stay the first `h1`. */
</script>

<template>
  <h1 tabindex="-1" data-page-heading class="text-2xl font-semibold tracking-tight outline-hidden">
    <slot />
  </h1>
</template>
