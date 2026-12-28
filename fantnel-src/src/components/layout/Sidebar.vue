<script setup lang="ts">
import { useRoute } from 'vue-router'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faBrush } from '@fortawesome/free-solid-svg-icons'
import { navGroups, brand } from '@/utils/nav'
import AccountChip from './AccountChip.vue'

const route = useRoute()

const accentColor: Record<string, string> = {
  cyan: 'var(--color-fant-cyan)',
  violet: 'var(--color-fant-violet)',
  emerald: 'var(--color-fant-emerald)',
  amber: 'var(--color-fant-amber)',
  rose: 'var(--color-fant-rose)',
}

const themeLabels: Record<string, string> = {
  default: '原生',
  midnight: '午夜',
  aurora: '极光',
  light: '暖光',
}

function isActive(to: string): boolean {
  return route.name === to || route.name === `${to}-detail` || route.path.startsWith(`/${to}`)
}

function activeStyle(item: (typeof navGroups)[number]['items'][number]) {
  if (!isActive(item.to)) return undefined
  const color = accentColor[item.accent]
  return {
    background: `color-mix(in srgb, ${color} 12%, transparent)`,
    color,
  }
}

defineProps<{ themeName: string }>()
const emit = defineEmits<{ 'switch-theme': [] }>()
</script>

<template>
  <aside class="sidebar relative z-10 flex w-60 shrink-0 flex-col border-r border-fant-border-soft max-md:hidden">
    <div class="flex items-center gap-2.5 px-5 pb-4 pt-5">
      <div
        class="brand-mark flex h-9 w-9 items-center justify-center rounded-[10px] text-[15px] shadow-[0_2px_8px_rgba(10,132,255,0.28)]">
        <FontAwesomeIcon :icon="brand.icon" />
      </div>
      <div class="leading-tight">
        <div class="text-[15px] font-semibold tracking-tight text-fant-text">{{ brand.name }}</div>
        <div class="mt-0.5 text-[10px] text-fant-text-mute">{{ brand.tagline }}</div>
      </div>
    </div>

    <div class="px-3.5 pb-2">
      <AccountChip />
    </div>

    <nav class="flex-1 overflow-y-auto px-3 pb-3 pt-1">
      <div v-for="(group, gi) in navGroups" :key="group.group ?? `g${gi}`" class="mb-1">
        <div v-if="group.group"
          class="px-3 pb-1.5 pt-4 text-[11px] font-semibold tracking-wide text-fant-text-mute">{{ group.group }}</div>
        <div class="flex flex-col gap-0.5">
          <RouterLink v-for="item in group.items" :key="item.to" :to="{ name: item.to }"
            class="group flex h-9 items-center gap-2.5 rounded-[9px] px-3 text-[13px] font-medium text-fant-text-dim no-underline transition-colors duration-150 hover:bg-[var(--tint)] hover:text-fant-text"
            :class="{ 'sidebar-item--active': isActive(item.to) }" :style="activeStyle(item)">
            <FontAwesomeIcon :icon="item.icon" class="w-4 shrink-0 text-[13px] transition-colors duration-150"
              :class="isActive(item.to) ? '' : 'text-fant-text-mute group-hover:text-fant-text-dim'" />
            <span class="flex-1">{{ item.label }}</span>
          </RouterLink>
        </div>
        <div v-if="gi < navGroups.length - 1" class="mx-3 my-2 h-px bg-fant-border-soft" />
      </div>
    </nav>

    <div class="border-t border-fant-border-soft px-3.5 pb-4 pt-3">
      <button
        class="flex h-9 w-full cursor-pointer items-center justify-center gap-2 rounded-[10px] border border-fant-border-soft bg-fant-panel px-2.5 text-xs font-medium text-fant-text-dim shadow-[0_1px_2px_rgba(0,0,0,0.04)] transition-all duration-200 hover:border-fant-border hover:bg-[var(--tint)] hover:text-fant-text active:scale-[0.985]"
        @click="emit('switch-theme')">
        <FontAwesomeIcon :icon="faBrush" class="text-fant-violet" />
        <span>主题 · {{ themeLabels[themeName] ?? themeName }}</span>
      </button>
    </div>
  </aside>
</template>

<style scoped>
.sidebar {
  background: var(--color-fant-bg-soft);
  backdrop-filter: blur(26px) saturate(170%);
  -webkit-backdrop-filter: blur(26px) saturate(170%);
}

.sidebar-item--active {
  font-weight: 600;
}
</style>
