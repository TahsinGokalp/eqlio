<script setup lang="ts">
import { BellIcon, KeyRoundIcon, LogOutIcon, UserRoundIcon } from '@lucide/vue'
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import { Button } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { commonErrorMessage } from '@/lib/errors'
import { session, signOut } from '@/session'
import ChangePasswordDialog from './ChangePasswordDialog.vue'
import NotificationSettingsDialog from './NotificationSettingsDialog.vue'

const { t } = useI18n()
const router = useRouter()

const passwordOpen = ref(false)
const notificationsOpen = ref(false)
const trigger = ref<InstanceType<typeof Button> | null>(null)

function focusTrigger() {
  ;(trigger.value?.$el as HTMLElement | undefined)?.focus()
}

async function logout() {
  try {
    await signOut()
    toast.success(t('shell.signedOut'))
  } catch (error) {
    toast.error(commonErrorMessage(error, t))
  }

  await router.push({ name: 'login' })
}
</script>

<template>
  <DropdownMenu :modal="false">
    <DropdownMenuTrigger as-child>
      <Button ref="trigger" variant="ghost" class="max-w-64 min-w-8 px-2" data-testid="user-menu">
        <UserRoundIcon aria-hidden="true" />
        <span class="sr-only">{{ t('shell.userMenu', { email: session.user?.email }) }}</span>
        <span class="hidden truncate md:inline" aria-hidden="true">{{ session.user?.email }}</span>
      </Button>
    </DropdownMenuTrigger>
    <DropdownMenuContent align="end" :portal="false" class="min-w-56">
      <DropdownMenuLabel class="font-normal">
        <span class="text-muted-foreground block text-xs">{{ t('shell.signedInAs') }}</span>
        <span class="block truncate font-medium">{{ session.user?.email }}</span>
      </DropdownMenuLabel>
      <DropdownMenuSeparator />
      <!-- Accounts made through single sign-on have no password; with password sign-in off there is none to change. -->
      <DropdownMenuItem v-if="session.user?.hasPassword && session.signIn.local" @select="passwordOpen = true">
        <KeyRoundIcon aria-hidden="true" />
        {{ t('shell.changePassword') }}
      </DropdownMenuItem>
      <DropdownMenuItem data-testid="open-notifications" @select="notificationsOpen = true">
        <BellIcon aria-hidden="true" />
        {{ t('shell.notifications') }}
      </DropdownMenuItem>
      <DropdownMenuItem @select="logout">
        <LogOutIcon aria-hidden="true" />
        {{ t('shell.signOut') }}
      </DropdownMenuItem>
    </DropdownMenuContent>
  </DropdownMenu>

  <ChangePasswordDialog v-model:open="passwordOpen" @closed="focusTrigger" />
  <NotificationSettingsDialog v-model:open="notificationsOpen" @closed="focusTrigger" />
</template>
