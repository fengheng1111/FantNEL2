<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faHeart, faServer, faCube } from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { FavoriteItem, FavoriteType } from '@/api/types'
import { useToast } from '@/stores/app'

const router = useRouter()
const toast = useToast()

const favorites = ref<FavoriteItem[]>([])
const loading = ref(true)
const filter = ref<'all' | FavoriteType>('all')
// 正在取消收藏的项，避免重复点击
const removing = reactive<Record<string, boolean>>({})

const filters: { key: 'all' | FavoriteType; label: string }[] = [
  { key: 'all', label: '全部' },
  { key: 'netserver', label: '网络服' },
  { key: 'rental', label: '租赁服' },
]

const filtered = computed(() =>
  filter.value === 'all' ? favorites.value : favorites.value.filter((item) => item.type === filter.value),
)

function keyOf(item: FavoriteItem) {
  return `${item.type}:${item.server_id}`
}

function typeLabel(item: FavoriteItem) {
  return item.type === 'rental' ? '租赁服' : '网络服'
}

async function load() {
  loading.value = true
  const r = await api.getFavorites()
  loading.value = false
  if (r.code !== 1) {
    toast.warning(r.msg, { manualClose: true })
    favorites.value = []
    return
  }
  favorites.value = r.data ?? []
}

onMounted(load)

function open(item: FavoriteItem) {
  if (item.type === 'rental') {
    router.push({ name: 'rental-server-detail', params: { id: item.server_id } })
    return
  }
  router.push({ name: 'netserver-detail', params: { id: item.server_id } })
}

async function remove(item: FavoriteItem) {
  const key = keyOf(item)
  if (removing[key]) return
  removing[key] = true
  const r = await api.removeFavorite(item.type, item.server_id)
  removing[key] = false
  if (r.code !== 1) {
    toast.warning(r.msg, { manualClose: true })
    return
  }
  favorites.value = favorites.value.filter((x) => keyOf(x) !== key)
  toast.info('已取消收藏')
}
</script>

<template>
  <PageShell title="游玩收藏" subtitle="收藏的网络服与租赁服，点击卡片进入详情">
    <template #actions>
      <div class="flex items-center gap-1 rounded-[10px] border border-fant-border-soft bg-fant-panel p-1 shadow-[0_1px_2px_rgba(0,0,0,0.04)]">
        <button
          v-for="f in filters"
          :key="f.key"
          class="cursor-pointer rounded-[7px] border-none px-3 py-1.5 text-xs font-medium transition-colors"
          :class="filter === f.key
            ? 'bg-fant-rose/12 text-fant-rose'
            : 'bg-transparent text-fant-text-dim hover:bg-[var(--tint)] hover:text-fant-text'"
          @click="filter = f.key"
        >
          {{ f.label }}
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

    <EmptyState v-else-if="favorites.length === 0" :icon="faHeart"
      title="还没有收藏" description="在服务器详情页点击「收藏」后，会出现在这里" />

    <EmptyState v-else-if="filtered.length === 0" :icon="faHeart"
      title="该分类下暂无收藏" description="切换到其它分类看看" />

    <motion.div v-else class="grid grid-cols-[repeat(auto-fill,minmax(264px,1fr))] gap-4"
      :initial="{ opacity: 0 }" :animate="{ opacity: 1 }">
      <motion.div
        v-for="(item, idx) in filtered"
        :key="keyOf(item)"
        :initial="{ opacity: 0, y: 14 }"
        :animate="{ opacity: 1, y: 0 }"
        :transition="{ duration: 0.28, ease: 'easeOut', delay: Math.min(idx * 0.03, 0.24) }"
      >
        <GlassCard :padding="'0'"
          :accent="item.type === 'rental' ? 'emerald' : 'cyan'"
          class="fav-card flex h-full cursor-pointer flex-col overflow-hidden" @click="open(item)">
          <div class="relative h-[132px] overflow-hidden bg-fant-panel-2">
            <img v-if="item.image_url"
              :src="item.image_url" :alt="item.name"
              class="fav-thumb-img h-full w-full object-cover transition-transform duration-500" />
            <div v-else class="flex h-full w-full items-center justify-center text-fant-text-mute/50">
              <FontAwesomeIcon :icon="faServer" class="text-[28px]" />
            </div>
            <div class="fant-badge absolute top-2 left-2 border border-fant-border-soft bg-[var(--surface-glass-1)] shadow-[0_1px_2px_rgba(0,0,0,0.08)] backdrop-blur-md"
              :class="item.type === 'rental' ? 'text-fant-emerald' : 'text-fant-cyan'">
              {{ typeLabel(item) }}
            </div>
          </div>
          <div class="relative flex flex-1 flex-col p-3.5">
            <h3 class="m-0 mb-1 line-clamp-1 text-[14px] font-semibold tracking-tight text-fant-text">{{ item.name }}</h3>
            <p v-if="item.type === 'rental' && item.subtitle"
              class="m-0 mb-1.5 truncate text-[11px] text-fant-text-mute">{{ item.subtitle }}</p>
            <div class="mb-2 flex items-center gap-3 text-[11px]">
              <span class="flex items-center gap-1 font-medium"
                :class="item.type === 'rental' ? 'text-fant-emerald' : 'text-fant-cyan'">
                <FontAwesomeIcon :icon="faCube" /> {{ item.version || '未知版本' }}
              </span>
              <span v-if="item.type === 'netserver' && item.subtitle"
                class="truncate text-fant-text-mute">{{ item.subtitle }}</span>
              <span v-else-if="item.extra && !item.extra.endsWith('在线')"
                class="truncate text-fant-text-mute">{{ item.extra }}</span>
            </div>
            <p class="m-0 line-clamp-2 pr-9 text-xs leading-relaxed text-fant-text-dim selectable">{{ item.description }}</p>
            <button type="button"
              class="absolute right-3 bottom-3 flex h-7 w-7 cursor-pointer items-center justify-center rounded-full border-none bg-transparent text-[12px] text-fant-rose transition-colors duration-200 hover:bg-fant-rose/10 disabled:opacity-40"
              :disabled="removing[keyOf(item)]" title="取消收藏" aria-label="取消收藏"
              @click.stop="remove(item)">
              <FontAwesomeIcon :icon="faHeart" />
            </button>
          </div>
        </GlassCard>
      </motion.div>
    </motion.div>
  </PageShell>
</template>

<style scoped>
.fav-card:hover .fav-thumb-img {
  transform: scale(1.045);
}
</style>
