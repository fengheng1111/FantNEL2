<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { motion, AnimatePresence } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faEllipsis, faXmark, faBrush } from '@fortawesome/free-solid-svg-icons'
import { mobileNavItems, navGroups } from '@/utils/nav'
import AccountChip from './AccountChip.vue'

const route = useRoute()
const router = useRouter()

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

const moreSheetOpen = ref(false)

function isActive(to: string): boolean {
  return route.name === to || route.name === `${to}-detail` || route.path.startsWith(`/${to}`)
}

const activeIndex = computed(() => mobileNavItems.findIndex((i) => isActive(i.to)))

function go(to: string) {
  router.push({ name: to })
  moreSheetOpen.value = false
}

defineProps<{ themeName: string }>()
const emit = defineEmits<{ 'switch-theme': [] }>()

watch(moreSheetOpen, (open) => {
  document.body.style.overflow = open ? 'hidden' : ''
})
</script>

<template>
  <div class="contents">
    <nav
      class="bottom-nav fixed bottom-3.5 left-3.5 right-3.5 z-50 hidden h-16 items-center gap-1 rounded-[22px] border border-fant-border-soft px-1.5 shadow-[var(--shadow-float)] backdrop-blur-2xl backdrop-saturate-150"
      :style="{ background: 'linear-gradient(180deg, var(--surface-nav-1) 0%, var(--surface-nav-2) 100%)' }">
      <motion.div v-if="activeIndex >= 0"
        class="pointer-events-none absolute bottom-1.5 left-1.5 top-1.5 z-0 rounded-[16px] bg-[var(--tint-strong)]"
        :style="{ width: 'calc((100% - 12px - 20px) / 6)' }" :initial="false"
        :animate="{ x: `calc(${activeIndex} * (100% + 4px))` }"
        :transition="{ type: 'spring', stiffness: 380, damping: 32 }" />
      <button v-for="(item, idx) in mobileNavItems" :key="item.to"
        class="relative z-1 flex h-13 flex-1 cursor-pointer flex-col items-center justify-center gap-0.5 border-none bg-transparent text-fant-text-mute transition-colors duration-200"
        :style="{ color: activeIndex === idx ? accentColor[item.accent] : undefined }"
        @click="go(item.to)">
        <FontAwesomeIcon :icon="item.icon" class="text-[17px]" />
        <span class="whitespace-nowrap text-[10px] font-medium">{{ item.label }}</span>
      </button>
      <button
        class="relative z-1 flex h-13 flex-1 cursor-pointer flex-col items-center justify-center gap-0.5 border-none bg-transparent text-fant-text-mute"
        @click="moreSheetOpen = true">
        <FontAwesomeIcon :icon="faEllipsis" class="text-[17px]" />
        <span class="text-[10px] font-medium">更多</span>
      </button>
    </nav>

    <AnimatePresence>
      <motion.div v-if="moreSheetOpen" class="fant-overlay fixed inset-0 z-[200] flex items-end"
        :initial="{ opacity: 0 }" :animate="{ opacity: 1 }" :exit="{ opacity: 0 }" :transition="{ duration: 0.18 }"
        @click="moreSheetOpen = false">
        <motion.div
          class="more-sheet max-h-[80vh] w-full overflow-y-auto rounded-t-[24px] border-t border-fant-border-soft bg-fant-panel px-4 pb-7 pt-3 shadow-[var(--shadow-modal)]"
          :initial="{ y: '100%' }" :animate="{ y: 0 }" :exit="{ y: '100%' }"
          :transition="{ type: 'spring', stiffness: 320, damping: 32 }" @click.stop>
          <div class="relative flex items-center justify-between pb-4 pt-1.5">
            <div class="absolute -top-0.5 left-1/2 h-1 w-10 -translate-x-1/2 rounded-full bg-fant-border" />
            <h3 class="m-0 text-[16px] font-semibold tracking-tight text-fant-text">全部功能</h3>
            <button
              class="flex h-8 w-8 cursor-pointer items-center justify-center rounded-[9px] border border-fant-border-soft bg-[var(--tint-weak)] text-fant-text-dim"
              @click="moreSheetOpen = false">
              <FontAwesomeIcon :icon="faXmark" />
            </button>
          </div>

          <div class="mb-4">
            <AccountChip @click="moreSheetOpen = false" />
          </div>

          <div v-for="(group, gi) in navGroups" :key="group.group ?? `g${gi}`" class="mb-4">
            <div v-if="group.group"
              class="pb-2 pt-1 text-[11px] font-semibold tracking-wide text-fant-text-mute">{{ group.group }}
            </div>
            <div class="grid grid-cols-4 gap-2.5">
              <button v-for="item in group.items" :key="item.to"
                class="flex flex-col items-center gap-2 rounded-[14px] border border-fant-border-soft bg-[var(--tint-weak)] px-1.5 py-3.5 cursor-pointer text-fant-text-dim transition-colors duration-150"
                :style="{ borderColor: isActive(item.to) ? `color-mix(in srgb, ${accentColor[item.accent]} 36%, transparent)` : undefined, color: isActive(item.to) ? accentColor[item.accent] : undefined, background: isActive(item.to) ? `color-mix(in srgb, ${accentColor[item.accent]} 10%, transparent)` : undefined }"
                @click="go(item.to)">
                <div class="text-[18px]">
                  <FontAwesomeIcon :icon="item.icon" />
                </div>
                <span class="text-[11px] font-medium">{{ item.label }}</span>
              </button>
            </div>
          </div>

          <button
            class="mt-3 flex h-11 w-full cursor-pointer items-center justify-center gap-2 rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] px-3 text-[13px] font-medium text-fant-text-dim transition-colors hover:bg-[var(--tint)]"
            @click="emit('switch-theme')">
            <FontAwesomeIcon :icon="faBrush" class="text-fant-violet" />
            <span>主题 · {{ themeLabels[themeName] ?? themeName }}</span>
          </button>
        </motion.div>
      </motion.div>
    </AnimatePresence>
  </div>
</template>

<style scoped>
@media (max-width: 767px) {
  .bottom-nav {
    display: flex !important;
  }
}
</style>
