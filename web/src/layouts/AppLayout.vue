<script setup lang="ts">
import LanguageMenu from '@/components/shell/LanguageMenu.vue'
import AppSidebar from '@/components/shell/AppSidebar.vue'
import SkipLink from '@/components/shell/SkipLink.vue'
import ThemeMenu from '@/components/shell/ThemeMenu.vue'
import UserMenu from '@/components/shell/UserMenu.vue'
import { Separator } from '@/components/ui/separator'
import { SidebarInset, SidebarProvider, SidebarTrigger } from '@/components/ui/sidebar'
</script>

<template>
  <SkipLink />
  <SidebarProvider>
    <AppSidebar />
    <SidebarInset class="min-w-0">
      <header class="bg-background sticky top-0 z-10 flex h-14 shrink-0 items-center gap-1 border-b px-2 sm:gap-2 sm:px-4">
        <SidebarTrigger class="size-8" />
        <Separator orientation="vertical" class="mx-1 h-5! self-center" />
        <div class="flex-1" />
        <LanguageMenu />
        <ThemeMenu />
        <UserMenu />
      </header>
      <main id="main" tabindex="-1" class="mx-auto w-full max-w-6xl flex-1 px-4 py-6 outline-hidden sm:px-6">
        <RouterView />
      </main>
    </SidebarInset>
  </SidebarProvider>
</template>
