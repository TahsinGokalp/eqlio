<script setup lang="ts">
import { BookOpenIcon, ScrollTextIcon, ContrastIcon, FolderKanbanIcon, HardDriveIcon, KeyRoundIcon, LogInIcon, MailIcon, PaletteIcon, ScanSearchIcon, SparklesIcon, UsersIcon, UsersRoundIcon } from '@lucide/vue'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import {
  Sidebar,
  SidebarContent,
  SidebarGroup,
  SidebarGroupContent,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarRail,
  useSidebar,
} from '@/components/ui/sidebar'
import type { UserRole } from '@/api'
import { hasInstallationRole } from '@/session'

const { t } = useI18n()
const route = useRoute()
const { isMobile, setOpenMobile } = useSidebar()

const allItems: { name: string; label: string; icon: typeof UsersIcon; section: string; role?: UserRole }[] = [
  { name: 'projects', label: 'shell.nav.projects', icon: FolderKanbanIcon, section: 'projects' },
  { name: 'scans', label: 'shell.nav.scans', icon: ScanSearchIcon, section: 'scans' },
  { name: 'color-tool', label: 'shell.nav.colors', icon: ContrastIcon, section: 'colors' },
  { name: 'guides', label: 'shell.nav.guides', icon: BookOpenIcon, section: 'guides' },
  { name: 'ai-settings', label: 'shell.nav.ai', icon: SparklesIcon, section: 'ai', role: 'admin' },
  { name: 'api-access', label: 'shell.nav.api', icon: KeyRoundIcon, section: 'api' },
  { name: 'mail-settings', label: 'shell.nav.mail', icon: MailIcon, section: 'mail', role: 'admin' },
  { name: 'appearance', label: 'shell.nav.appearance', icon: PaletteIcon, section: 'appearance', role: 'admin' },
  { name: 'storage', label: 'shell.nav.storage', icon: HardDriveIcon, section: 'storage', role: 'admin' },
  { name: 'users', label: 'shell.nav.users', icon: UsersIcon, section: 'users', role: 'admin' },
  { name: 'teams', label: 'shell.nav.teams', icon: UsersRoundIcon, section: 'teams', role: 'admin' },
  { name: 'audit-log', label: 'shell.nav.auditLog', icon: ScrollTextIcon, section: 'audit-log', role: 'admin' },
  { name: 'sso-settings', label: 'shell.nav.sso', icon: LogInIcon, section: 'sso', role: 'owner' },
]

/** Settings the user's role cannot change are left out of the menu. */
const items = computed(() => allItems.filter((item) => !item.role || hasInstallationRole(item.role)))

function isCurrent(section: string) {
  return route.meta.section === section
}

function navigated() {
  if (isMobile.value) {
    setOpenMobile(false)
  }
}
</script>

<template>
  <Sidebar collapsible="icon">
    <nav :aria-label="t('shell.mainNavigation')" class="flex min-h-0 flex-1 flex-col">
      <SidebarHeader>
        <div class="flex h-8 items-center gap-2 px-1 group-data-[collapsible=icon]:justify-center">
          <img src="/favicon.svg" alt="" class="size-6 shrink-0" />
          <span class="truncate font-semibold group-data-[collapsible=icon]:hidden">{{ t('common.appName') }}</span>
        </div>
      </SidebarHeader>
      <SidebarContent>
        <SidebarGroup>
          <SidebarGroupContent>
            <SidebarMenu>
              <SidebarMenuItem v-for="item in items" :key="item.name">
                <SidebarMenuButton
                  as-child
                  :is-active="isCurrent(item.section)"
                  :tooltip="t(item.label)"
                >
                  <RouterLink
                    :to="{ name: item.name }"
                    :aria-current="route.name === item.name ? 'page' : isCurrent(item.section) ? 'true' : undefined"
                    @click="navigated"
                  >
                    <component :is="item.icon" aria-hidden="true" />
                    <span>{{ t(item.label) }}</span>
                  </RouterLink>
                </SidebarMenuButton>
              </SidebarMenuItem>
            </SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
      </SidebarContent>
    </nav>
    <SidebarRail />
  </Sidebar>
</template>
