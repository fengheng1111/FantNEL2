<script setup lang="ts">
import { onMounted, ref, computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faArrowLeft, faDownload, faCalendar, faCodeBranch, faPuzzlePiece, faCheck, faBan, faChevronRight } from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import { api } from '@/api'
import type { PluginInfo, PluginStatus } from '@/api/types'
import { useToast, useModal, rememberPluginStoreId, clearRememberedPluginStoreId } from '@/stores/app'
import { formatCount } from '@/utils/api-helpers'

const route = useRoute()
const router = useRouter()
const toast = useToast()
const modal = useModal()

const id = computed(() => String(route.params.id))
const detail = ref<PluginStatus | null>(null)
const loading = ref(true)
const installing = ref(false)

const statusText = computed(() => {
  if (!detail.value) return ''
  if (detail.value.status === 1) return '已安装并启用'
  if (detail.value.status === 0) return '已安装未启用'
  if (detail.value.status === 3) return '禁止安装'
  return '未安装'
})

async function load() {
  const d = await api.getPluginInfo(id.value)
  if (d.code === 1) detail.value = d.data
}

onMounted(async () => {
  // 记住当前详情，从其它页面点击「插件商城」时恢复到该详情
  rememberPluginStoreId(id.value)
  await load()
  loading.value = false
})

// 同路由内跳转到其它插件时组件不会重新挂载，需要监听 id 变化重新加载
watch(id, async () => {
  loading.value = true
  await load()
  loading.value = false
})

function openDependency(dep: PluginInfo) {
  router.push({ name: 'plugin-store-detail', params: { id: String(dep.id) } })
}

async function install() {
  const plugin = detail.value?.plugin
  if (!plugin) return
  const dependencies = (plugin.dependencies ?? []).map((d) => d.name)
  const message = dependencies.length
    ? `您确认安装这个 "${plugin.name}"，并安装插件依赖 "${dependencies.join('、')}" 吗？`
    : `您确认安装这个 "${plugin.name}" 吗？`
  const ok = await modal.showConfirm(message, { title: '安装插件' })
  if (!ok) return

  installing.value = true
  const r = await api.installPlugin(id.value)
  installing.value = false
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) await load()
}

function back() {
  // 离开详情时清除记录，让「插件商城」入口回到列表
  clearRememberedPluginStoreId()
  router.push({ name: 'plugin-store' })
}
</script>

<template>
  <PageShell :title="detail?.plugin.name ?? '插件详情'" subtitle="查看插件详情 · 一键安装">
    <template #actions>
      <FantButton variant="ghost" size="sm" :icon="faArrowLeft" @click="back">返回</FantButton>
    </template>

    <div v-if="loading" class="plugin-layout grid grid-cols-[2fr_1fr] items-start gap-4">
      <GlassCard :padding="'24px'" :hover="false"><div class="flex flex-col gap-2.5"><Skeleton width="60%" height="20px" rounded="6px" /><Skeleton width="80%" height="13px" /></div></GlassCard>
      <GlassCard :padding="'20px'" :hover="false"><Skeleton width="40%" height="20px" rounded="6px" /></GlassCard>
    </div>

    <template v-else-if="detail">
      <motion.div
        class="plugin-layout grid grid-cols-[2fr_1fr] items-start gap-4"
        :initial="{ opacity: 0, y: 14 }"
        :animate="{ opacity: 1, y: 0 }"
        :transition="{ duration: 0.28, ease: 'easeOut' }"
      >
        <GlassCard :padding="'24px'" accent="cyan" class="flex flex-col">
          <div class="mb-4 flex items-center gap-4">
            <div class="flex h-16 w-16 shrink-0 items-center justify-center rounded-[16px] bg-fant-cyan/10 text-[26px] text-fant-cyan">
              <FontAwesomeIcon :icon="faPuzzlePiece" />
            </div>
            <div class="min-w-0">
              <h2 class="m-0 text-[20px] font-bold tracking-tight text-fant-text">{{ detail.plugin.name }}</h2>
              <p class="mt-1 text-xs text-fant-text-mute">作者 · {{ detail.plugin.authorName }}</p>
              <div class="mt-1.5 flex flex-wrap items-center gap-2">
                <span v-if="detail.plugin.isOfficial === 1" class="fant-badge bg-fant-cyan/10 text-fant-cyan">官方</span>
                <span v-else class="fant-badge bg-fant-violet/10 text-fant-violet">第三方插件</span>
                <span v-if="detail.plugin.tag" class="fant-badge break-all bg-fant-emerald/10 text-fant-emerald">{{ detail.plugin.tag }}</span>
              </div>
            </div>
          </div>
          <div class="flex flex-wrap gap-4 rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] p-3 text-xs text-fant-text-dim">
            <div class="flex items-center gap-1.5"><FontAwesomeIcon :icon="faCodeBranch" /> v{{ detail.plugin.version }}</div>
            <div class="flex items-center gap-1.5"><FontAwesomeIcon :icon="faCalendar" /> {{ detail.plugin.createdAt }}</div>
            <div class="flex items-center gap-1.5"><FontAwesomeIcon :icon="faDownload" /> {{ formatCount(detail.plugin.downloadCount) }}</div>
          </div>
          <div class="plugin-desc m-0 mt-4 text-[13px] leading-relaxed text-fant-text-dim selectable" v-html="detail.plugin.description" />
        </GlassCard>

        <div class="flex flex-col gap-4">
          <GlassCard :padding="'20px'" accent="emerald" class="flex flex-col">
            <h3 class="m-0 mb-1.5 text-[14px] font-semibold text-fant-text">安装此插件</h3>
            <p class="m-0 mb-4 text-xs leading-relaxed text-fant-text-mute">
              当前状态：{{ statusText }}。{{ detail.status === 3 ? '插件自身或其依赖已被禁用或删除，无法安装。' : '点击下方按钮将插件下载并安装到本地代理插件目录。' }}
            </p>
            <FantButton
              variant="success"
              size="lg"
              :icon="faDownload"
              block
              :disabled="installing || detail.status === 3"
              @click="install"
            >
              {{ installing ? '安装中…' : detail.status === 3 ? '禁止安装' : detail.status === -1 ? '一键安装' : '重新安装' }}
            </FantButton>
          </GlassCard>

          <GlassCard :padding="'20px'" class="flex flex-col">
            <h3 class="m-0 mb-3 text-[13px] font-semibold text-fant-text">依赖插件</h3>
            <div v-if="detail.plugin.dependencies?.length" class="flex flex-col gap-1.5">
              <div v-for="d in detail.plugin.dependencies" :key="d.id" class="flex cursor-pointer items-center gap-2 rounded-[10px] border border-fant-border-soft bg-[var(--tint-weak)] px-2.5 py-2 text-xs text-fant-text-dim transition-colors hover:border-fant-cyan/30 hover:bg-fant-cyan/10 hover:text-fant-text" @click="openDependency(d)">
                <FontAwesomeIcon :icon="d.status === 1 ? faCheck : faBan" :class="d.status === 1 ? 'text-fant-emerald' : 'text-fant-rose'" />
                <span class="truncate">{{ d.name }}</span>
                <span v-if="d.status !== 1" class="fant-badge bg-fant-rose/10 text-fant-rose">{{ d.status === 2 ? '已禁用' : '已删除' }}</span>
                <span class="ml-auto text-[11px] text-fant-text-mute">v{{ d.version }}</span>
                <FontAwesomeIcon :icon="faChevronRight" class="text-[10px] text-fant-text-mute" />
              </div>
            </div>
            <EmptyState v-else title="无依赖" description="此插件可独立运行" />
          </GlassCard>
        </div>
      </motion.div>
    </template>
  </PageShell>
</template>

<style scoped>
/* 详情页富文本描述排版（Tailwind preflight 重置了默认样式，这里补回） */
.plugin-desc {
  word-break: break-word;
}
.plugin-desc :deep(p) {
  margin: 0 0 0.65em;
}
.plugin-desc :deep(p:last-child) {
  margin-bottom: 0;
}
.plugin-desc :deep(h1),
.plugin-desc :deep(h2),
.plugin-desc :deep(h3),
.plugin-desc :deep(h4),
.plugin-desc :deep(h5),
.plugin-desc :deep(h6) {
  margin: 1em 0 0.5em;
  font-weight: 600;
  line-height: 1.4;
  color: var(--color-fant-text);
}
.plugin-desc :deep(h1) {
  font-size: 1.5em;
}
.plugin-desc :deep(h2) {
  font-size: 1.3em;
}
.plugin-desc :deep(h3) {
  font-size: 1.15em;
}
.plugin-desc :deep(h4),
.plugin-desc :deep(h5),
.plugin-desc :deep(h6) {
  font-size: 1em;
}
.plugin-desc :deep(h1:first-child),
.plugin-desc :deep(h2:first-child),
.plugin-desc :deep(h3:first-child) {
  margin-top: 0;
}
.plugin-desc :deep(ul),
.plugin-desc :deep(ol) {
  margin: 0 0 0.65em;
  padding-left: 1.4em;
}
.plugin-desc :deep(ul) {
  list-style: disc;
}
.plugin-desc :deep(ol) {
  list-style: decimal;
}
.plugin-desc :deep(li) {
  margin: 0.25em 0;
}
.plugin-desc :deep(a) {
  color: var(--color-fant-cyan);
  text-decoration: underline;
  text-underline-offset: 2px;
}
.plugin-desc :deep(strong),
.plugin-desc :deep(b) {
  font-weight: 600;
  color: var(--color-fant-text);
}
.plugin-desc :deep(em) {
  font-style: italic;
}
.plugin-desc :deep(code) {
  padding: 0.1em 0.35em;
  border-radius: 4px;
  background: var(--tint-weak);
  font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
  font-size: 0.92em;
}
.plugin-desc :deep(pre) {
  margin: 0 0 0.65em;
  padding: 10px 12px;
  overflow-x: auto;
  border: 1px solid var(--color-fant-border-soft);
  border-radius: 8px;
  background: var(--tint-weak);
}
.plugin-desc :deep(pre code) {
  padding: 0;
  background: none;
}
.plugin-desc :deep(blockquote) {
  margin: 0 0 0.65em;
  padding-left: 10px;
  border-left: 3px solid var(--color-fant-border);
  color: var(--color-fant-text-mute);
}
.plugin-desc :deep(img) {
  max-width: 100%;
  height: auto;
  margin: 0.5em 0;
  border-radius: 8px;
}
.plugin-desc :deep(hr) {
  margin: 1em 0;
  border: 0;
  border-top: 1px solid var(--color-fant-border-soft);
}
.plugin-desc :deep(table) {
  width: 100%;
  margin: 0 0 0.65em;
  border-collapse: collapse;
}
.plugin-desc :deep(th),
.plugin-desc :deep(td) {
  padding: 5px 8px;
  border: 1px solid var(--color-fant-border-soft);
  text-align: left;
}
.plugin-desc :deep(th) {
  background: var(--tint-weak);
  font-weight: 600;
  color: var(--color-fant-text);
}

@media (max-width: 768px) {
  .plugin-layout {
    grid-template-columns: 1fr !important;
  }
}
</style>
