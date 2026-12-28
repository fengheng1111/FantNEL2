<script setup lang="ts">
import { onMounted, onUnmounted, ref, computed } from 'vue'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faScroll,
  faRefresh,
  faTrash,
  faCopy,
  faPlay,
  faPause,
} from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import { useToast, useModal } from '@/stores/app'

const toast = useToast()
const modal = useModal()

const AUTO_REFRESH_INTERVAL = 3000

const rawLogs = ref<string[]>([])
const loading = ref(true)
const clearing = ref(false)
const refreshing = ref(false)
const autoRefresh = ref(false)
let autoTimer: number | null = null

interface ParsedLog {
  level: string
  message: string
  color: string
}

const parsed = computed<ParsedLog[]>(() =>
  rawLogs.value.map((line) => {
    const m = /^\[([^\]]+)\]\s*(.*)$/.exec(line)
    const level = m?.[1] ?? 'Info'
    const message = m?.[2] ?? line
    const colorMap: Record<string, string> = {
      Information: 'var(--log-info)',
      Warning: 'var(--log-warning)',
      Error: 'var(--log-error)',
      Fatal: 'var(--log-fatal)',
      Debug: 'var(--log-debug)',
    }
    return { level, message, color: colorMap[level] ?? '#98a2b8' }
  }),
)

const selectedText = ref('')

async function load(options: { silent?: boolean } = {}) {
  if (options.silent) {
    if (refreshing.value) return
    refreshing.value = true
  } else {
    loading.value = true
  }

  const r = await api.getLogs()
  if (r.code === 1) {
    const next = r.data ?? []
    // 内容未变化时跳过更新，避免打断选中与滚动位置
    const changed =
      next.length !== rawLogs.value.length || next.some((v, i) => v !== rawLogs.value[i])
    if (!options.silent || changed) {
      rawLogs.value = next
      selectedText.value = ''
    }
  }

  if (options.silent) refreshing.value = false
  else loading.value = false
}

function stopAutoRefresh() {
  if (autoTimer !== null) {
    window.clearInterval(autoTimer)
    autoTimer = null
  }
}

function startAutoRefresh() {
  stopAutoRefresh()
  autoTimer = window.setInterval(() => {
    // 页面不可见或用户正在选中文本时暂停刷新，避免打断操作
    if (document.visibilityState !== 'visible' || selectedText.value) return
    void load({ silent: true })
  }, AUTO_REFRESH_INTERVAL)
}

function toggleAutoRefresh() {
  autoRefresh.value = !autoRefresh.value
  if (autoRefresh.value) {
    startAutoRefresh()
    toast.info(`已开启自动刷新（每 ${AUTO_REFRESH_INTERVAL / 1000} 秒）`)
  } else {
    stopAutoRefresh()
    toast.info('已关闭自动刷新')
  }
}

function onVisibilityChange() {
  if (autoRefresh.value && document.visibilityState === 'visible') void load({ silent: true })
}

// 只记录落在日志区域内的选区文本，供「复制选中」使用
function syncSelection() {
  const sel = window.getSelection()
  const text = sel && !sel.isCollapsed ? sel.toString() : ''
  const inside = [sel?.anchorNode, sel?.focusNode].some((node) => {
    const el = node instanceof Element ? node : (node?.parentElement ?? null)
    return !!el?.closest('.log-lines')
  })
  selectedText.value = inside && text.trim() ? text : ''
}

async function copyText(text: string, okMsg: string) {
  try {
    await navigator.clipboard.writeText(text)
    toast.success(okMsg)
  } catch {
    toast.error('复制失败，请手动选择文本')
  }
}

function copyLogs() {
  return copyText(rawLogs.value.join('\n'), '日志已复制')
}

function copySelected() {
  return copyText(selectedText.value, '选中日志已复制')
}

function copyLine(idx: number) {
  return copyText(rawLogs.value[idx] ?? '', '该行日志已复制')
}

async function clearLogs() {
  const ok = await modal.showConfirm('确定要清空所有日志吗？此操作不可恢复。', {
    title: '清空日志',
  })
  if (!ok) return

  clearing.value = true
  const r = await api.clearLogs()
  clearing.value = false
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) await load()
}

onMounted(() => {
  load()
  document.addEventListener('selectionchange', syncSelection)
  document.addEventListener('visibilitychange', onVisibilityChange)
})

onUnmounted(() => {
  document.removeEventListener('selectionchange', syncSelection)
  document.removeEventListener('visibilitychange', onVisibilityChange)
  stopAutoRefresh()
})
</script>

<template>
  <PageShell title="日志信息" subtitle="运行日志 · 按级别着色 · 可自由选中复制">
    <template #actions>
      <FantButton variant="ghost" size="sm" :icon="faRefresh" @click="load">刷新</FantButton>
      <FantButton
        variant="ghost"
        size="sm"
        :icon="autoRefresh ? faPause : faPlay"
        @click="toggleAutoRefresh"
      >
        {{ autoRefresh ? '停止刷新' : '自动刷新' }}
      </FantButton>
      <FantButton
        v-if="selectedText"
        variant="ghost"
        size="sm"
        :icon="faCopy"
        @mousedown.prevent
        @click="copySelected"
      >
        复制选中
      </FantButton>
      <FantButton
        variant="ghost"
        size="sm"
        :icon="faCopy"
        :disabled="loading || rawLogs.length === 0"
        @click="copyLogs"
      >
        复制
      </FantButton>
      <FantButton
        variant="danger"
        size="sm"
        :icon="faTrash"
        :disabled="loading || clearing || rawLogs.length === 0"
        @click="clearLogs"
      >
        清空
      </FantButton>
    </template>

    <GlassCard :padding="'0'" class="overflow-hidden">
      <div v-if="loading" class="flex flex-col gap-2.5 p-4">
        <Skeleton v-for="i in 8" :key="i" width="100%" height="12px" rounded="4px" />
      </div>

      <EmptyState v-else-if="parsed.length === 0" :icon="faScroll" title="没有日志" />

      <motion.div
        v-else
        class="log-lines selectable flex max-h-[calc(100vh-220px)] flex-col gap-px overflow-y-auto p-4 font-mono text-xs leading-relaxed max-md:max-h-[calc(100vh-200px)] max-md:p-3"
        :initial="{ opacity: 0 }"
        :animate="{ opacity: 1 }"
      >
        <motion.div
          v-for="(line, idx) in parsed"
          :key="idx"
          class="group flex items-start gap-2 rounded-[6px] px-2 py-1 transition-colors duration-150 hover:bg-[var(--tint)]"
          :initial="{ opacity: 0 }"
          :animate="{ opacity: 1 }"
          :transition="{ duration: 0.16, delay: Math.min(idx * 0.008, 0.24) }"
        >
          <span class="shrink-0 font-semibold" :style="{ color: line.color }">[{{ line.level }}]</span>
          <span class="flex-1 break-words whitespace-pre-wrap text-fant-text">{{ line.message }}</span>
          <button
            type="button"
            class="shrink-0 rounded-[6px] px-1.5 py-0.5 text-[11px] text-fant-text-mute opacity-0 transition-[opacity,color,background-color] duration-150 hover:bg-fant-cyan/10 hover:text-fant-cyan group-hover:opacity-100 max-md:opacity-100"
            title="复制此行"
            @click.stop="copyLine(idx)"
          >
            <FontAwesomeIcon :icon="faCopy" />
          </button>
        </motion.div>
      </motion.div>
    </GlassCard>
  </PageShell>
</template>
