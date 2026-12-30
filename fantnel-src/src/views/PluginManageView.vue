<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faPuzzlePiece, faTrash, faToggleOn, faToggleOff, faCircle, faRotate,
} from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { PluginStatus } from '@/api/types'
import { useToast, useModal } from '@/stores/app'

const toast = useToast()
const modal = useModal()

const plugins = ref<PluginStatus[]>([])
const loading = ref(true)
const refreshing = ref(false)

async function load() {
  loading.value = true
  const r = await api.getInstalledPlugins()
  if (r.code === 1) plugins.value = r.data ?? []
  loading.value = false
}

// 手动刷新，不显示骨架屏
async function refresh() {
  if (refreshing.value) return
  refreshing.value = true
  const r = await api.getInstalledPlugins()
  if (r.code === 1) {
    plugins.value = r.data ?? []
  } else {
    toast.warning(r.msg, { manualClose: true })
  }
  refreshing.value = false
}

onMounted(load)

async function toggle(p: PluginStatus) {
  const r = p.status === 1
    ? await api.disablePlugin(String(p.plugin.id))
    : await api.enablePlugin(String(p.plugin.id))
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) {
    p.status = p.status === 1 ? 0 : 1
  }
}

async function del(p: PluginStatus) {
  const ok = await modal.showConfirm(`确定要卸载插件「${p.plugin.name}」吗？`, { title: '卸载插件' })
  if (!ok) return
  const r = await api.uninstallPlugin(String(p.plugin.id))
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) await load()
}
</script>

<template>
  <PageShell title="插件管理" subtitle="已安装代理插件 · 启用 / 禁用 / 卸载">
    <template #actions>
      <FantButton variant="ghost" size="sm" :icon="faRotate" :disabled="loading || refreshing" @click="refresh">
        {{ refreshing ? '刷新中…' : '刷新' }}
      </FantButton>
    </template>

    <div v-if="loading" class="grid grid-cols-[repeat(auto-fill,minmax(320px,1fr))] gap-3.5">
      <GlassCard v-for="i in 4" :key="i" :padding="'20px'">
        <div class="flex items-start gap-3">
          <Skeleton width="40px" height="40px" rounded="11px" />
          <div class="flex flex-1 flex-col gap-2">
            <Skeleton width="60%" height="16px" rounded="6px" />
            <Skeleton width="40%" height="11px" rounded="6px" />
          </div>
        </div>
        <Skeleton class="mt-3.5" width="100%" height="48px" rounded="10px" />
      </GlassCard>
    </div>

    <EmptyState v-else-if="plugins.length === 0" :icon="faPuzzlePiece" title="尚未安装任何插件" description="前往插件商城浏览可下载的插件" />

    <motion.div v-else class="grid grid-cols-[repeat(auto-fill,minmax(320px,1fr))] gap-3.5" :initial="{ opacity: 0 }" :animate="{ opacity: 1 }">
      <motion.div
        v-for="(p, idx) in plugins"
        :key="p.plugin.id"
        class="h-full"
        :initial="{ opacity: 0, y: 16 }"
        :animate="{ opacity: 1, y: 0 }"
        :transition="{ type: 'spring', stiffness: 240, damping: 22, delay: idx * 0.04 }"
      >
        <GlassCard :padding="'20px'" :accent="p.status === 1 ? 'emerald' : 'none'" class="flex h-full flex-col gap-3">
          <div class="flex items-start gap-3">
            <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-[11px] bg-fant-violet/10 text-fant-violet">
              <FontAwesomeIcon :icon="faPuzzlePiece" />
            </div>
            <div class="min-w-0 flex-1">
              <div class="flex items-center gap-2 text-[13px] font-semibold text-fant-text">
                <span class="truncate">{{ p.plugin.name }}</span>
                <span class="shrink-0 rounded-[6px] bg-[var(--tint-strong)] px-1.5 py-0.5 text-[10px] font-medium text-fant-text-mute">v{{ p.plugin.version }}</span>
              </div>
              <div class="mt-1 text-[11px] text-fant-text-mute">作者 · {{ p.plugin.authorName }}</div>
            </div>
            <span class="fant-badge shrink-0" :class="p.status === 1 ? 'bg-fant-emerald/12 text-fant-emerald' : 'bg-[var(--tint-strong)] text-fant-text-mute'">
              <FontAwesomeIcon :icon="faCircle" class="text-[6px]" />
              {{ p.status === 1 ? '已启用' : '已禁用' }}
            </span>
          </div>
          <div class="plugin-desc m-0 line-clamp-2 text-xs leading-relaxed text-fant-text-dim selectable" v-html="p.plugin.description" />
          <div class="mt-auto flex gap-2">
            <FantButton
              :variant="p.status === 1 ? 'danger' : 'success'"
              size="sm"
              :icon="p.status === 1 ? faToggleOn : faToggleOff"
              @click="toggle(p)"
            >
              {{ p.status === 1 ? '禁用' : '启用' }}
            </FantButton>
            <FantButton variant="ghost" size="sm" :icon="faTrash" @click="del(p)">卸载</FantButton>
          </div>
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
