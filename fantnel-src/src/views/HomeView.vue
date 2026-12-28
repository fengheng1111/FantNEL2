<script setup lang="ts">
import { computed, onActivated, onMounted, ref } from 'vue'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faBell,
  faCloudArrowUp,
  faChevronRight,
  faBolt,
  faFire,
  faUserSecret,
  faServer,
  faKey,
  faStore,
} from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { HomeInfo } from '@/api/types'

const homeInfo = ref<HomeInfo | null>(null)
const loading = ref(true)

const adAccents = [
  { accent: 'cyan', icon: faBolt },
  { accent: 'violet', icon: faFire },
  { accent: 'emerald', icon: faCloudArrowUp },
] as const

const cards = computed(() => {
  const info = homeInfo.value
  if (!info) return []
  const ads = info.advertisement.map((a, i) => {
    const style = adAccents[i % adAccents.length]!
    return {
      id: `ad-${i}`,
      tag: '推荐',
      name: a.name,
      text: a.description,
      accent: style.accent,
      icon: style.icon,
    }
  })
  const announcements = info.announcement.map((a, i) => ({
    id: `ann-${i}`,
    tag: '公告',
    name: a.name,
    text: a.description,
    accent: 'emerald' as const,
    icon: faBell,
  }))
  return [...announcements, ...ads]
})

const quickEntries = [
  { to: 'gameaccount', label: '游戏账号', desc: '管理本地账号', icon: faUserSecret, accent: 'violet' },
  { to: 'netserver', label: '网络服', desc: '浏览与启动代理', icon: faServer, accent: 'cyan' },
  { to: 'rental-server', label: '租赁服', desc: '连接租赁服务器', icon: faKey, accent: 'emerald' },
  { to: 'plugin-store', label: '插件商城', desc: '发现新插件', icon: faStore, accent: 'amber' },
] as const

async function loadHomeInfo(): Promise<void> {
  loading.value = true
  try {
    homeInfo.value = await api.getHomeInfo()
  } catch {
    homeInfo.value = null
  } finally {
    loading.value = false
  }
}

onMounted(loadHomeInfo)
onActivated(loadHomeInfo)
</script>

<template>
  <PageShell title="主页" subtitle="FantNEL2 · 涅槃科技旗下的开端工具">
    <div class="flex flex-col gap-4">
      <div class="grid grid-cols-[repeat(auto-fit,minmax(280px,1fr))] gap-4">
        <template v-if="loading">
          <GlassCard v-for="i in 3" :key="`sk-${i}`" :padding="'24px'" class="min-h-[152px]">
            <div class="flex h-full flex-col gap-2.5">
              <Skeleton width="36px" height="36px" rounded="10px" />
              <Skeleton width="60%" height="18px" rounded="6px" />
              <Skeleton width="100%" height="13px" />
              <Skeleton width="80%" height="13px" />
            </div>
          </GlassCard>
        </template>

        <template v-else-if="homeInfo">
          <GlassCard v-for="(card, idx) in cards" :key="card.id" :accent="card.accent" :padding="'24px'" class="min-h-[152px]">
            <motion.div :initial="{ opacity: 0, y: 14 }" :animate="{ opacity: 1, y: 0 }"
              :transition="{ duration: 0.28, ease: 'easeOut', delay: idx * 0.05 }"
              class="flex h-full flex-col">
              <div class="mb-3.5 flex items-center justify-between">
                <div
                  class="flex h-9 w-9 items-center justify-center rounded-[11px] text-[15px]"
                  :style="{
                    color: `var(--color-fant-${card.accent})`,
                    background: `color-mix(in srgb, var(--color-fant-${card.accent}) 11%, transparent)`,
                  }">
                  <FontAwesomeIcon :icon="card.icon" />
                </div>
                <span
                  class="fant-badge border"
                  :style="{
                    color: `var(--color-fant-${card.accent})`,
                    borderColor: `color-mix(in srgb, var(--color-fant-${card.accent}) 22%, transparent)`,
                    background: `color-mix(in srgb, var(--color-fant-${card.accent}) 8%, transparent)`,
                  }">{{ card.tag }}</span>
              </div>
              <h3 class="m-0 mb-1.5 text-[15px] font-semibold tracking-tight text-fant-text" v-html="card.name"></h3>
              <p class="m-0 text-[13px] leading-relaxed text-fant-text-dim selectable" v-html="card.text"></p>
            </motion.div>
          </GlassCard>
        </template>

        <EmptyState v-else title="加载失败" description="后端服务未启动" />
      </div>

      <GlassCard :padding="'22px'" :hover="false">
        <h3 class="m-0 mb-3.5 text-[13px] font-semibold text-fant-text-dim">快速入口</h3>
        <div class="grid grid-cols-[repeat(auto-fit,minmax(190px,1fr))] gap-2.5">
          <RouterLink v-for="q in quickEntries" :key="q.to" :to="{ name: q.to }"
            class="group flex items-center gap-3 rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] px-3.5 py-3 no-underline transition-all duration-200 hover:border-fant-border hover:bg-[var(--tint)]">
            <span
              class="flex h-8 w-8 shrink-0 items-center justify-center rounded-[9px] text-[13px]"
              :style="{
                color: `var(--color-fant-${q.accent})`,
                background: `color-mix(in srgb, var(--color-fant-${q.accent}) 11%, transparent)`,
              }">
              <FontAwesomeIcon :icon="q.icon" />
            </span>
            <span class="flex min-w-0 flex-1 flex-col">
              <span class="text-[13px] font-medium text-fant-text">{{ q.label }}</span>
              <span class="text-[11px] text-fant-text-mute">{{ q.desc }}</span>
            </span>
            <FontAwesomeIcon :icon="faChevronRight"
              class="text-[11px] text-fant-text-mute transition-transform duration-200 group-hover:translate-x-0.5" />
          </RouterLink>
        </div>
      </GlassCard>
    </div>
  </PageShell>
</template>
