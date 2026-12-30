<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faStore, faDownload, faPuzzlePiece } from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { PluginInfo } from '@/api/types'
import { formatCount } from '@/utils/api-helpers'

const router = useRouter()
const list = ref<PluginInfo[]>([])
const loading = ref(true)

async function load() {
  loading.value = true
  const r = await api.getAvailablePlugins()
  if (r.code === 1) list.value = r.data ?? []
  loading.value = false
}

onMounted(load)

function open(item: PluginInfo) {
  router.push({ name: 'plugin-store-detail', params: { id: String(item.id) } })
}
</script>

<template>
  <PageShell title="插件商城" subtitle="浏览可下载的代理插件">
    <div v-if="loading" class="grid grid-cols-[repeat(auto-fill,minmax(296px,1fr))] gap-4">
      <GlassCard v-for="i in 6" :key="i" :padding="'20px'" :hover="false">
        <div class="flex flex-col gap-2.5">
          <Skeleton width="40px" height="40px" rounded="11px" />
          <Skeleton width="60%" height="16px" rounded="6px" />
          <Skeleton width="100%" height="12px" />
          <Skeleton width="40%" height="11px" />
        </div>
      </GlassCard>
    </div>

    <EmptyState v-else-if="list.length === 0" :icon="faStore" title="商城暂无插件" />

    <motion.div v-else class="grid grid-cols-[repeat(auto-fill,minmax(296px,1fr))] gap-4" :initial="{ opacity: 0 }" :animate="{ opacity: 1 }">
      <motion.div
        v-for="(p, idx) in list"
        :key="p.id"
        :initial="{ opacity: 0, y: 14 }"
        :animate="{ opacity: 1, y: 0 }"
        :transition="{ duration: 0.28, ease: 'easeOut', delay: Math.min(idx * 0.025, 0.2) }"
      >
        <GlassCard :padding="'20px'" accent="cyan" class="flex h-full cursor-pointer flex-col" @click="open(p)">
          <div class="mb-3 flex items-start gap-3">
            <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-[11px] bg-fant-cyan/10 text-[15px] text-fant-cyan">
              <FontAwesomeIcon :icon="faPuzzlePiece" />
            </div>
            <div class="min-w-0 flex-1">
              <div class="truncate text-[14px] font-semibold tracking-tight text-fant-text">{{ p.name }}</div>
              <div class="mt-1 flex items-center gap-1.5">
                <span v-if="p.isOfficial === 1" class="fant-badge shrink-0 bg-fant-cyan/10 text-fant-cyan">官方</span>
                <span v-else class="fant-badge shrink-0 bg-fant-violet/10 text-fant-violet">第三方插件</span>
                <span v-if="p.tag" class="fant-badge shrink-0 bg-fant-cyan/10 text-fant-cyan">{{ p.tag.slice(0, 4) }}</span>
              </div>
              <div class="mt-0.5 truncate text-[11px] text-fant-text-mute">作者 · {{ p.authorName }}</div>
            </div>
            <div class="fant-badge shrink-0 bg-fant-amber/10 text-fant-amber">
              <FontAwesomeIcon :icon="faDownload" />
              {{ formatCount(p.downloadCount) }}
            </div>
          </div>
          <div class="plugin-desc m-0 line-clamp-2 text-xs leading-relaxed text-fant-text-dim selectable" v-html="p.description" />
        </GlassCard>
      </motion.div>
    </motion.div>
  </PageShell>
</template>

<style scoped>
/* 卡片中的富文本描述行内化，避免块级标签破坏两行截断 */
.plugin-desc :deep(p),
.plugin-desc :deep(div),
.plugin-desc :deep(h1),
.plugin-desc :deep(h2),
.plugin-desc :deep(h3),
.plugin-desc :deep(h4),
.plugin-desc :deep(h5),
.plugin-desc :deep(h6),
.plugin-desc :deep(li),
.plugin-desc :deep(blockquote) {
  display: inline;
  margin: 0;
  font-size: inherit;
  font-weight: inherit;
  line-height: inherit;
  color: inherit;
}
.plugin-desc :deep(p)::after,
.plugin-desc :deep(div)::after,
.plugin-desc :deep(li)::after,
.plugin-desc :deep(blockquote)::after {
  content: ' ';
}
.plugin-desc :deep(ul),
.plugin-desc :deep(ol) {
  display: inline;
  margin: 0;
  padding: 0;
  list-style: none;
}
.plugin-desc :deep(br),
.plugin-desc :deep(img) {
  display: none;
}
</style>
