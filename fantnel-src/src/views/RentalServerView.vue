<script setup lang="ts">
import { onMounted, onUnmounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faServer,
  faCube,
  faLock,
  faArrowRight,
  faChevronLeft,
  faChevronRight,
  faMagnifyingGlass,
  faXmark,
} from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { RentalServerSummary } from '@/api/types'
import { useModal } from '@/stores/app'

const router = useRouter()
const modal = useModal()

const list = ref<RentalServerSummary[]>([])
const loading = ref(true)
const page = ref(1)
// 后端不返回总页数：向前翻到空页时回退页码并锁定下一页
const noMore = ref(false)
const keyword = ref('')
const isSearchMode = ref(false)

const HISTORY_KEY = 'fantnel:rentalserver-search-history'
const HISTORY_LIMIT = 8
const history = ref<string[]>([])
const showHistory = ref(false)
const searchBox = ref<HTMLElement | null>(null)

function readHistory() {
  try {
    const raw = window.localStorage.getItem(HISTORY_KEY)
    const parsed = raw ? JSON.parse(raw) : []
    if (Array.isArray(parsed)) {
      history.value = parsed.filter((v): v is string => typeof v === 'string').slice(0, HISTORY_LIMIT)
    }
  } catch {
    // localStorage 不可用时忽略
  }
}

function saveHistory() {
  try {
    window.localStorage.setItem(HISTORY_KEY, JSON.stringify(history.value))
  } catch {
    // ignored
  }
}

function pushHistory(kw: string) {
  history.value = [kw, ...history.value.filter((h) => h !== kw)].slice(0, HISTORY_LIMIT)
  saveHistory()
}

function removeHistory(kw: string) {
  history.value = history.value.filter((h) => h !== kw)
  saveHistory()
}

function clearHistory() {
  history.value = []
  try {
    window.localStorage.removeItem(HISTORY_KEY)
  } catch {
    // ignored
  }
}

function pickHistory(kw: string) {
  keyword.value = kw
  doSearch()
}

function onDocClick(e: MouseEvent) {
  if (!showHistory.value) return
  if (searchBox.value && !searchBox.value.contains(e.target as Node)) showHistory.value = false
}

async function load() {
  loading.value = true
  const r = await api.getRentalServerList(page.value)
  if (r.code !== 1) {
    modal.showMessage(r.msg, { navigateTo: 'gameaccount' })
    list.value = []
  } else {
    list.value = r.data ?? []
    if (page.value === 1) noMore.value = list.value.length === 0
  }
  loading.value = false
}

async function goPage(p: number) {
  if (loading.value || p < 1) return
  if (p > page.value && noMore.value) return
  const from = page.value
  page.value = p
  loading.value = true
  const r = await api.getRentalServerList(p)
  loading.value = false
  if (r.code !== 1) {
    modal.showMessage(r.msg, { navigateTo: 'gameaccount' })
    page.value = from
    return
  }
  const batch = r.data ?? []
  if (batch.length === 0) {
    if (p > from) {
      noMore.value = true
      page.value = from
    } else {
      list.value = []
    }
    return
  }
  noMore.value = false
  list.value = batch
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

onMounted(() => {
  readHistory()
  load()
  document.addEventListener('click', onDocClick)
})

onUnmounted(() => {
  document.removeEventListener('click', onDocClick)
})

async function doSearch() {
  const kw = keyword.value.trim()
  showHistory.value = false
  if (!kw) {
    await clearSearch()
    return
  }
  loading.value = true
  const r = await api.searchRentalServer(kw)
  loading.value = false
  if (r.code !== 1) {
    modal.showMessage(r.msg, { navigateTo: 'gameaccount' })
    return
  }
  pushHistory(kw)
  isSearchMode.value = true
  list.value = r.data ?? []
}

async function clearSearch() {
  keyword.value = ''
  showHistory.value = false
  if (!isSearchMode.value) return
  isSearchMode.value = false
  page.value = 1
  await load()
}

function open(item: RentalServerSummary) {
  router.push({ name: 'rental-server-detail', params: { id: item.entity_id } })
}
</script>

<template>
  <PageShell title="租赁服" subtitle="分页展示全部可加入的租赁服务器">
    <template #actions>
      <div class="flex items-center gap-2">
        <div ref="searchBox" class="relative">
          <FontAwesomeIcon
            :icon="faMagnifyingGlass"
            class="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-[11px] text-fant-text-mute"
          />
          <input
            v-model="keyword"
            type="text"
            placeholder="搜索服务器名称…"
            class="fant-input h-9 w-56 pr-8 pl-8 text-xs"
            @focus="showHistory = true"
            @keydown.enter="doSearch"
          />
          <button
            v-if="keyword"
            class="absolute top-1/2 right-2 z-10 flex h-5 w-5 -translate-y-1/2 cursor-pointer items-center justify-center rounded-[5px] text-[11px] text-fant-text-mute transition-colors hover:bg-[var(--tint)] hover:text-fant-text"
            aria-label="清空"
            @click="clearSearch"
          >
            <FontAwesomeIcon :icon="faXmark" />
          </button>

          <div
            v-if="showHistory && history.length > 0"
            class="absolute top-full left-0 z-50 mt-1.5 w-64 max-w-[calc(100vw-2rem)] overflow-hidden rounded-[12px] border border-fant-border-soft bg-fant-panel p-1.5 shadow-[var(--shadow-float)]"
          >
            <div class="flex items-center justify-between px-2 pb-1 pt-0.5">
              <span class="text-[11px] font-medium text-fant-text-mute">搜索记录</span>
              <button class="cursor-pointer border-none bg-transparent text-[11px] text-fant-text-mute transition-colors hover:text-fant-rose" @click="clearHistory">
                清空
              </button>
            </div>
            <div v-for="h in history" :key="h" class="flex items-center gap-1">
              <button
                class="min-w-0 flex-1 cursor-pointer break-words rounded-[7px] border-none bg-transparent px-2 py-1.5 text-left text-[12px] text-fant-text-dim transition-colors hover:bg-[var(--tint)] hover:text-fant-text"
                :title="h"
                @click="pickHistory(h)"
              >
                {{ h }}
              </button>
              <button
                class="flex h-6 w-6 shrink-0 cursor-pointer items-center justify-center rounded-[6px] border-none bg-transparent text-[10px] text-fant-text-mute transition-colors hover:bg-[var(--tint)] hover:text-fant-text"
                aria-label="删除记录"
                @click="removeHistory(h)"
              >
                <FontAwesomeIcon :icon="faXmark" />
              </button>
            </div>
          </div>
        </div>
        <button
          class="h-9 cursor-pointer rounded-[10px] border-none bg-fant-emerald px-4 text-xs font-medium text-fant-on-accent shadow-[0_2px_10px_color-mix(in_srgb,var(--color-fant-emerald)_25%,transparent)] transition-all duration-200 hover:brightness-105 active:scale-[0.98]"
          @click="doSearch"
        >
          搜索
        </button>
      </div>
    </template>

    <div v-if="loading" class="grid grid-cols-[repeat(auto-fill,minmax(264px,1fr))] gap-4">
      <GlassCard v-for="i in 6" :key="i" :padding="'0'" :hover="false" class="overflow-hidden">
        <Skeleton width="100%" height="132px" rounded="0" />
        <div class="flex flex-col gap-2 p-3.5">
          <Skeleton width="60%" height="15px" rounded="6px" />
          <Skeleton width="45%" height="11px" rounded="5px" />
          <Skeleton width="100%" height="11px" rounded="5px" />
          <Skeleton width="80%" height="11px" rounded="5px" />
        </div>
      </GlassCard>
    </div>

    <EmptyState v-else-if="list.length === 0" :title="isSearchMode ? '没有找到相关服务，您可以等待缓存同步完成' : '没有可加入的租赁服'" />

    <motion.div v-else class="grid grid-cols-[repeat(auto-fill,minmax(264px,1fr))] gap-4" :initial="{ opacity: 0 }" :animate="{ opacity: 1 }">
      <motion.div
        v-for="(item, idx) in list"
        :key="item.entity_id"
        :initial="{ opacity: 0, y: 14 }"
        :animate="{ opacity: 1, y: 0 }"
        :transition="{ duration: 0.28, ease: 'easeOut', delay: Math.min(idx * 0.03, 0.24) }"
      >
        <GlassCard :padding="'0'" accent="emerald" class="rent-card flex h-full cursor-pointer flex-col overflow-hidden" @click="open(item)">
          <div class="relative h-[132px] overflow-hidden bg-fant-panel-2">
            <img v-if="item.image_url" :src="item.image_url" :alt="item.server_name" class="rent-thumb-img h-full w-full object-cover transition-transform duration-500" />
            <div v-else class="flex h-full w-full items-center justify-center text-fant-text-mute/50">
              <FontAwesomeIcon :icon="faServer" class="text-[28px]" />
            </div>
            <div v-if="item.has_pwd === '1'" class="fant-badge absolute top-2 left-2 border border-fant-border-soft bg-[var(--surface-glass-1)] text-fant-amber shadow-[0_1px_2px_rgba(0,0,0,0.08)] backdrop-blur-md">
              <FontAwesomeIcon :icon="faLock" />
              密码
            </div>
          </div>
          <div class="relative flex flex-1 flex-col p-3.5">
            <h3 class="m-0 mb-1 line-clamp-1 text-[14px] font-semibold tracking-tight text-fant-text">{{ item.server_name }}</h3>
            <p v-if="item.name" class="m-0 mb-1.5 truncate text-[11px] text-fant-text-mute">世界ID: {{ item.name }}</p>
            <div class="mb-2 flex items-center gap-3 text-[11px]">
              <span class="flex items-center gap-1 font-medium text-fant-emerald">
                <FontAwesomeIcon :icon="faCube" /> {{ item.mc_version }}
              </span>
              <span class="truncate text-fant-text-mute">{{ item.server_type }}</span>
            </div>
            <p class="m-0 mb-3 line-clamp-2 text-xs leading-relaxed text-fant-text-dim selectable">{{ item.brief_summary }}</p>
            <div class="rent-arrow absolute right-3.5 bottom-3.5 flex h-7 w-7 translate-x-1 items-center justify-center rounded-full bg-fant-emerald/10 text-[11px] text-fant-emerald opacity-0 transition-all duration-200">
              <FontAwesomeIcon :icon="faArrowRight" />
            </div>
          </div>
        </GlassCard>
      </motion.div>
    </motion.div>

    <!-- 固定悬浮在页面右下角（搜索结果不参与分页） -->
    <Teleport to="body">
      <div
        v-if="!loading && !isSearchMode && list.length > 0"
        class="fixed right-6 bottom-6 z-[80] flex items-center gap-1 rounded-[12px] border border-fant-border-soft bg-fant-panel p-1.5 shadow-[var(--shadow-float)] max-md:right-4 max-md:bottom-24"
      >
        <button
          class="flex h-7 w-7 cursor-pointer items-center justify-center rounded-[7px] border-none bg-transparent text-xs text-fant-text-dim transition-colors hover:bg-[var(--tint)] hover:text-fant-text disabled:cursor-not-allowed disabled:opacity-35"
          :disabled="page <= 1"
          aria-label="上一页"
          @click="goPage(page - 1)"
        >
          <FontAwesomeIcon :icon="faChevronLeft" />
        </button>
        <span class="min-w-14 text-center text-xs font-medium text-fant-text-dim">第 {{ page }} 页</span>
        <button
          class="flex h-7 w-7 cursor-pointer items-center justify-center rounded-[7px] border-none bg-transparent text-xs text-fant-text-dim transition-colors hover:bg-[var(--tint)] hover:text-fant-text disabled:cursor-not-allowed disabled:opacity-35"
          :disabled="noMore"
          aria-label="下一页"
          @click="goPage(page + 1)"
        >
          <FontAwesomeIcon :icon="faChevronRight" />
        </button>
      </div>
    </Teleport>
  </PageShell>
</template>

<style scoped>
.rent-card:hover .rent-thumb-img {
  transform: scale(1.045);
}
.rent-card:hover .rent-arrow {
  opacity: 1;
  transform: translateX(0);
}
</style>
