<script setup lang="ts">
import { MonitorIcon, MoonIcon, SunIcon } from '@lucide/vue'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { Button } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { setTheme, theme, themes, type ThemeChoice } from '@/theme'

const { t } = useI18n()

const icons = { light: SunIcon, dark: MoonIcon, system: MonitorIcon } as const
const icon = computed(() => icons[theme.value])

function choose(value: unknown) {
  setTheme(value as ThemeChoice)
}
</script>

<template>
  <DropdownMenu :modal="false">
    <DropdownMenuTrigger as-child>
      <Button variant="ghost" size="icon" data-testid="theme-menu">
        <component :is="icon" aria-hidden="true" />
        <span class="sr-only">{{ t('common.theme.label') }}: {{ t(`common.theme.${theme}`) }}</span>
      </Button>
    </DropdownMenuTrigger>
    <DropdownMenuContent align="end" :portal="false" class="min-w-40">
      <DropdownMenuLabel>{{ t('common.theme.label') }}</DropdownMenuLabel>
      <DropdownMenuRadioGroup :model-value="theme" @update:model-value="choose">
        <DropdownMenuRadioItem v-for="item in themes" :key="item" :value="item">
          {{ t(`common.theme.${item}`) }}
        </DropdownMenuRadioItem>
      </DropdownMenuRadioGroup>
    </DropdownMenuContent>
  </DropdownMenu>
</template>
