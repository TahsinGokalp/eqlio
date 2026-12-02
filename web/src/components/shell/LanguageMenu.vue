<script setup lang="ts">
import { LanguagesIcon } from '@lucide/vue'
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
import { locales, setLocale, type LocaleCode } from '@/i18n'

const { t, locale } = useI18n()

const current = computed(() => locales.find((item) => item.code === locale.value) ?? locales[0])

function choose(value: unknown) {
  setLocale(value as LocaleCode)
}
</script>

<template>
  <DropdownMenu :modal="false">
    <DropdownMenuTrigger as-child>
      <Button variant="ghost" class="min-w-8 px-2" data-testid="language-menu">
        <LanguagesIcon aria-hidden="true" />
        <span class="sr-only">{{ t('common.language') }}:</span>
        <span class="sr-only sm:not-sr-only" :lang="current.code">{{ current.name }}</span>
      </Button>
    </DropdownMenuTrigger>
    <DropdownMenuContent align="end" :portal="false" class="min-w-40">
      <DropdownMenuLabel>{{ t('common.language') }}</DropdownMenuLabel>
      <DropdownMenuRadioGroup :model-value="locale" @update:model-value="choose">
        <DropdownMenuRadioItem v-for="item in locales" :key="item.code" :value="item.code" :lang="item.code">
          {{ item.name }}
        </DropdownMenuRadioItem>
      </DropdownMenuRadioGroup>
    </DropdownMenuContent>
  </DropdownMenu>
</template>
