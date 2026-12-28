<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from 'vue'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faNetworkWired, faXmark, faCopy, faCheck, faServer } from '@fortawesome/free-solid-svg-icons'
import useClipboard from 'vue-clipboard3'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { ProxyInstance } from '@/api/types'
import { useToast, useModal } from '@/stores/app'

const { toClipboard } = useClipboard()
const toast = useToast()
const modal = useModal()

const proxies = ref<ProxyInstance[]>([])
const loading = ref(true)
const copiedId = ref<string | null>(null)
// 自动刷新间隔，后台刷新不显示骨架屏
const REFRESH_INTERVAL = 5000
let refreshTimer: number | undefined

async function load(silent = false) {
  if (!silent) loading.value = true
  const r = await api.getRunningProxies()
  if (r.code === 1) proxies.value = r.data ?? []
  if (!silent) loading.value = false
}

onMounted(() => {
  void load()
  // 页面可见时定时刷新运行中的代理列表
  refreshTimer = window.setInterval(() => {
    if (document.visibilityState === 'visible') void load(true)
  }, REFRESH_INTERVAL)
})

onBeforeUnmount(() => {
  if (refreshTimer !== undefined) {
    window.clearInterval(refreshTimer)
    refreshTimer = undefined
  }
})

function addressFor(proxy: ProxyInstance): string {
  return `${proxy.interceptor_service.server_ip}:${proxy.interceptor_service.server_port}`
}

async function copy(addr: string, id: string) {
  try {
    await toClipboard(addr)
    copiedId.value = id
    toast.success('已复制到剪贴板')
    setTimeout(() => (copiedId.value = null), 2000)
  } catch {
    toast.error('复制失败')
  }
}

async function close(id: string) {
  const ok = await modal.showConfirm('确定要关闭此代理实例吗？', { title: '关闭代理' })
  if (!ok) return
  const r = await api.closeProxy(id)
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) await load(true)
}
</script>

<template>
  <PageShell title="代理管理" subtitle="查看并管理当前运行的代理实例">
    <div v-if="loading" class="grid grid-cols-[repeat(auto-fill,minmax(320px,1fr))] gap-4">
      <GlassCard v-for="i in 2" :key="i" :padding="'20px'">
        <div class="flex items-center gap-3">
          <Skeleton width="44px" height="44px" rounded="11px" />
          <div class="flex flex-1 flex-col gap-2">
            <Skeleton width="55%" height="16px" rounded="6px" />
            <Skeleton width="35%" height="11px" rounded="6px" />
          </div>
        </div>
        <Skeleton class="mt-5" width="100%" height="66px" rounded="12px" />
      </GlassCard>
    </div>

    <EmptyState
      v-else-if="proxies.length === 0"
      :icon="faNetworkWired"
      title="当前没有运行中的代理"
      description="前往网络服或租赁服详情页启动代理"
    />

    <motion.div v-else class="grid grid-cols-[repeat(auto-fill,minmax(320px,1fr))] gap-4" :initial="{ opacity: 0 }" :animate="{ opacity: 1 }">
      <motion.div
        v-for="(p, idx) in proxies"
        :key="p.id"
        class="h-full"
        :initial="{ opacity: 0, y: 16 }"
        :animate="{ opacity: 1, y: 0 }"
        :transition="{ type: 'spring', stiffness: 240, damping: 22, delay: idx * 0.05 }"
      >
        <GlassCard
          :padding="'0px'"
          class="h-full overflow-hidden"
        >
          <div class="p-5">
            <div class="flex items-center gap-3.5">
              <div
                class="flex h-11 w-11 shrink-0 items-center justify-center rounded-[11px] bg-fant-cyan/10 text-[17px] text-fant-cyan"
              >
                <FontAwesomeIcon :icon="faNetworkWired" />
              </div>
              <div class="min-w-0 flex-1">
                <div class="flex items-center gap-2">
                  <h2 class="m-0 min-w-0 truncate text-[15px] font-semibold leading-5 text-fant-text" :title="p.launcher.character_name">
                    {{ p.launcher.character_name }}
                  </h2>
                  <span v-if="p.launcher.start_name.startsWith('租赁服')"
                    class="fant-badge shrink-0 bg-fant-emerald/12 text-fant-emerald">
                    租赁服
                  </span>
                </div>
                <div class="mt-1.5 flex items-center gap-1.5 text-xs text-fant-text-mute">
                  <FontAwesomeIcon :icon="faServer" class="text-[10px]" />
                  <span class="truncate">{{ p.launcher.server_name }}</span>
                </div>
              </div>
            </div>

            <div class="mt-5 grid grid-cols-[minmax(0,1fr)_auto] gap-4 rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] px-4 py-3.5">
              <div class="min-w-0">
                <div class="text-[11px] font-semibold tracking-wide text-fant-text-mute">本地地址</div>
                <div class="mt-1.5 flex items-center gap-1.5">
                  <code class="min-w-0 truncate bg-transparent font-mono text-xs text-fant-cyan selectable" :title="addressFor(p)">
                    {{ addressFor(p) }}
                  </code>
                  <button
                    class="flex h-6 w-6 shrink-0 cursor-pointer items-center justify-center rounded-[7px] border border-fant-border-soft bg-fant-panel text-[10px] text-fant-text-dim shadow-[0_1px_2px_rgba(0,0,0,0.04)] transition-[color,background-color,border-color] duration-150 hover:border-fant-cyan/30 hover:bg-fant-cyan/10 hover:text-fant-cyan"
                    :class="{ 'text-fant-emerald': copiedId === p.id }"
                    title="复制地址"
                    aria-label="复制地址"
                    @click="copy(addressFor(p), p.id)"
                  >
                    <FontAwesomeIcon :icon="copiedId === p.id ? faCheck : faCopy" />
                  </button>
                </div>
              </div>
              <div class="min-w-[76px] border-l border-fant-border-soft pl-4">
                <div class="text-[11px] font-semibold tracking-wide text-fant-text-mute">游戏版本</div>
                <div class="mt-1.5 font-mono text-xs leading-6 text-fant-text-dim">v{{ p.launcher.game_version }}</div>
              </div>
            </div>
          </div>

          <div class="flex items-center justify-between border-t border-fant-border-soft bg-[var(--tint-weak)] px-5 py-2.5">
            <span class="flex items-center gap-2 text-[11px] font-medium text-fant-emerald">
              <span class="h-1.5 w-1.5 rounded-full bg-fant-emerald ring-2 ring-fant-emerald/15" />
              运行中
            </span>
            <button
              class="flex cursor-pointer items-center gap-1.5 rounded-[9px] border border-transparent bg-transparent px-2.5 py-1.5 text-[11px] text-fant-text-mute transition-[color,background-color,border-color] duration-150 hover:border-fant-rose/25 hover:bg-fant-rose/10 hover:text-fant-rose"
              title="关闭代理"
              @click="close(p.id)"
            >
              <FontAwesomeIcon :icon="faXmark" />
              关闭代理
            </button>
          </div>
        </GlassCard>
      </motion.div>
    </motion.div>
  </PageShell>
</template>
