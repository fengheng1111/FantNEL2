<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { onClickOutside } from '@vueuse/core'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import type { IconDefinition } from '@fortawesome/fontawesome-svg-core'
import {
  faBan,
  faBarsProgress,
  faCheck,
  faCircleExclamation,
  faCircleNotch,
  faHourglassHalf,
  faListUl,
  faPause,
  faPlay,
  faRocket,
  faRotate,
  faStop,
  faXmark,
} from '@fortawesome/free-solid-svg-icons'
import EmptyState from '@/components/ui/EmptyState.vue'
import { useModal, useToast } from '@/stores/app'
import { api } from '@/api'
import type { MainQueueTask, MainQueueTaskItem, MainQueueTaskStatus } from '@/api/types'

/** 弹窗打开时的轮询间隔 */
const POLL_OPEN_MS = 1200
/** 弹窗关闭时的轮询间隔（仅用于刷新悬浮球角标） */
const POLL_IDLE_MS = 6000

/** 悬浮球直径 */
const BALL_SIZE = 56
/** 悬浮球与视口边缘的最小间距 */
const BALL_EDGE = 8
/** 弹窗与悬浮球的间距 */
const PANEL_GAP = 12
/** 弹窗最大宽度 */
const PANEL_WIDTH = 382
/** 拖动判定阈值 */
const DRAG_THRESHOLD = 4

interface StatusMeta {
  label: string
  color: string
  icon: IconDefinition
  spin: boolean
}

const STATUS_META: Record<MainQueueTaskStatus, StatusMeta> = {
  0: { label: '待执行', color: 'var(--color-fant-text-mute)', icon: faHourglassHalf, spin: false },
  1: { label: '进行中', color: 'var(--color-fant-cyan)', icon: faCircleNotch, spin: true },
  2: { label: '已暂停', color: 'var(--color-fant-amber)', icon: faPause, spin: false },
  3: { label: '正在启动', color: 'var(--color-fant-violet)', icon: faRocket, spin: false },
  4: { label: '已完成', color: 'var(--color-fant-emerald)', icon: faCheck, spin: false },
  5: { label: '失败', color: 'var(--color-fant-rose)', icon: faCircleExclamation, spin: false },
  6: { label: '已取消', color: 'var(--color-fant-text-mute)', icon: faBan, spin: false },
}

const toast = useToast()
const modal = useModal()
const open = ref(false)
const loading = ref(true)
const refreshing = ref(false)
const error = ref('')
const tasks = ref<MainQueueTask[]>([])
const rootEl = ref<HTMLElement | null>(null)
/** 正在执行暂停/继续操作的任务ID */
const actingId = ref('')
/** 正在执行的操作类型 */
const actingAction = ref<'pause' | 'continue' | 'stop' | ''>('')

const viewport = ref({ w: window.innerWidth, h: window.innerHeight })
const dragging = ref(false)
const pos = ref(defaultPosition())

let dragMoved = false
let dragFrom = { x: 0, y: 0 }
let pointerFrom = { x: 0, y: 0 }

let pollTimer: ReturnType<typeof setTimeout> | undefined
let openRefreshTimer: ReturnType<typeof setTimeout> | undefined
let disposed = false

function clampPosition(x: number, y: number) {
  return {
    x: Math.min(Math.max(x, BALL_EDGE), viewport.value.w - BALL_SIZE - BALL_EDGE),
    y: Math.min(Math.max(y, BALL_EDGE), viewport.value.h - BALL_SIZE - BALL_EDGE),
  }
}

function defaultPosition() {
  const mobile = window.innerWidth <= 767
  return clampPosition(
    window.innerWidth - BALL_SIZE - (mobile ? 16 : 24),
    window.innerHeight - BALL_SIZE - (mobile ? 92 : 24),
  )
}

const panelWidth = computed(() => Math.min(PANEL_WIDTH, viewport.value.w - 32))
const panelAlignRight = computed(() => pos.value.x + BALL_SIZE / 2 > viewport.value.w / 2)
const panelBelow = computed(() => {
  const spaceAbove = pos.value.y - PANEL_GAP
  const spaceBelow = viewport.value.h - (pos.value.y + BALL_SIZE) - PANEL_GAP
  return spaceBelow > spaceAbove
})
const panelLeft = computed(() => {
  const preferred = panelAlignRight.value ? BALL_SIZE - panelWidth.value : 0
  const minLeft = BALL_EDGE - pos.value.x
  const maxLeft = viewport.value.w - BALL_EDGE - pos.value.x - panelWidth.value
  return Math.min(Math.max(preferred, minLeft), maxLeft)
})
const panelBodyMaxHeight = computed(() => {
  const space = panelBelow.value
    ? viewport.value.h - (pos.value.y + BALL_SIZE) - PANEL_GAP
    : pos.value.y - PANEL_GAP
  // 60 约为弹窗头部高度
  return `${Math.max(120, Math.min(430, space - 60))}px`
})

const activeCount = computed(
  () =>
    tasks.value.filter(
      (task) => task.status === 0 || task.status === 1 || task.status === 2 || task.status === 3,
    ).length,
)
const runningCount = computed(
  () => tasks.value.filter((task) => task.status === 1 || task.status === 3).length,
)
const badgeText = computed(() => (activeCount.value > 99 ? '99+' : String(activeCount.value)))
const summary = computed(() =>
  tasks.value.length === 0
    ? '暂无任务'
    : `${activeCount.value} 个未完成 · 共 ${tasks.value.length} 个`,
)

function statusMeta(status: number): StatusMeta {
  return STATUS_META[status as MainQueueTaskStatus] ?? STATUS_META[0]
}

function clampProgress(progress: number): number {
  if (!Number.isFinite(progress)) return 0
  return Math.min(100, Math.max(0, Math.round(progress)))
}

function formatTime(value: string): string {
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return ''
  return date.toLocaleTimeString('zh-CN', { hour12: false })
}

interface FlatItem {
  item: MainQueueTaskItem
  depth: number
}

function flatten(
  items: MainQueueTaskItem[] | undefined,
  depth = 0,
  out: FlatItem[] = [],
): FlatItem[] {
  if (!Array.isArray(items)) return out
  for (const item of items) {
    out.push({ item, depth })
    flatten(item.items, depth + 1, out)
  }
  return out
}

async function fetchTasks(): Promise<void> {
  const res = await api.getMainQueueTasks()
  if (disposed) return
  if (Array.isArray(res)) {
    tasks.value = res
    error.value = ''
  } else if (res && res.code === 1 && Array.isArray(res.data)) {
    tasks.value = res.data
    error.value = ''
  } else {
    error.value = res?.msg || '任务队列加载失败'
  }
  if (tasks.value.length === 0) open.value = false
  loading.value = false
}

async function refresh(): Promise<void> {
  refreshing.value = true
  await fetchTasks()
  refreshing.value = false
}

async function toggleTask(task: MainQueueTask, action: 'pause' | 'continue'): Promise<void> {
  actingId.value = task.id
  actingAction.value = action
  const res =
    action === 'pause'
      ? await api.pauseMainQueueTask(task.id)
      : await api.continueMainQueueTask(task.id)
  actingId.value = ''
  actingAction.value = ''
  if (res.code !== 1) {
    toast.error(res.msg || (action === 'pause' ? '暂停任务失败' : '继续任务失败'), {
      manualClose: true,
    })
  }
  await fetchTasks()
}

async function stopTask(task: MainQueueTask): Promise<void> {
  const ok = await modal.showConfirm(`确定要取消任务「${task.name}」吗？`, { title: '取消任务' })
  if (!ok) return
  actingId.value = task.id
  actingAction.value = 'stop'
  const res = await api.stopMainQueueTask(task.id)
  actingId.value = ''
  actingAction.value = ''
  if (res.code !== 1) {
    toast.error(res.msg || '取消任务失败', { manualClose: true })
  }
  await fetchTasks()
}

function onPointerDown(event: PointerEvent): void {
  if (event.button !== 0) return
  dragging.value = true
  dragMoved = false
  dragFrom = { x: pos.value.x, y: pos.value.y }
  pointerFrom = { x: event.clientX, y: event.clientY }
  window.addEventListener('pointermove', onPointerMove)
  window.addEventListener('pointerup', onPointerUp)
  window.addEventListener('pointercancel', onPointerUp)
}

function onPointerMove(event: PointerEvent): void {
  const dx = event.clientX - pointerFrom.x
  const dy = event.clientY - pointerFrom.y
  if (!dragMoved && Math.hypot(dx, dy) > DRAG_THRESHOLD) dragMoved = true
  if (!dragMoved) return
  pos.value = clampPosition(dragFrom.x + dx, dragFrom.y + dy)
}

function onPointerUp(): void {
  dragging.value = false
  window.removeEventListener('pointermove', onPointerMove)
  window.removeEventListener('pointerup', onPointerUp)
  window.removeEventListener('pointercancel', onPointerUp)
  // click 在 pointerup 之后同步派发，延后重置以避免拖动结束后误触展开
  setTimeout(() => {
    dragMoved = false
  }, 0)
}

function onBallClick(): void {
  if (dragMoved) return
  open.value = !open.value
}

function updateViewport(): void {
  viewport.value = { w: window.innerWidth, h: window.innerHeight }
  pos.value = clampPosition(pos.value.x, pos.value.y)
}

function schedulePoll(): void {
  if (pollTimer) clearTimeout(pollTimer)
  pollTimer = setTimeout(poll, open.value ? POLL_OPEN_MS : POLL_IDLE_MS)
}

async function poll(): Promise<void> {
  await fetchTasks()
  if (disposed) return
  schedulePoll()
}

function onKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape') open.value = false
}

onClickOutside(rootEl, () => {
  if (dragMoved) return
  open.value = false
})

watch(open, (value) => {
  if (!value) return
  schedulePoll()
  // 入场过渡结束后再刷新，避免列表重渲染与过渡动画争帧
  if (openRefreshTimer) window.clearTimeout(openRefreshTimer)
  openRefreshTimer = window.setTimeout(() => {
    if (open.value) void fetchTasks()
  }, 180)
})

onMounted(() => {
  window.addEventListener('keydown', onKeydown)
  window.addEventListener('resize', updateViewport)
  void poll()
})

onBeforeUnmount(() => {
  disposed = true
  window.removeEventListener('keydown', onKeydown)
  window.removeEventListener('resize', updateViewport)
  window.removeEventListener('pointermove', onPointerMove)
  window.removeEventListener('pointerup', onPointerUp)
  window.removeEventListener('pointercancel', onPointerUp)
  if (pollTimer) clearTimeout(pollTimer)
  if (openRefreshTimer) clearTimeout(openRefreshTimer)
})
</script>

<template>
  <Teleport to="body">
    <div
      v-if="tasks.length > 0"
      ref="rootEl"
      class="fixed z-[70]"
      :style="{ left: `${pos.x}px`, top: `${pos.y}px` }"
    >
      <section
        aria-label="任务队列"
        :inert="!open"
        class="fant-modal absolute flex flex-col overflow-hidden transition-[opacity,translate] duration-150 ease-out"
        :class="[
          panelBelow ? 'top-[68px]' : 'bottom-[68px]',
          open ? 'translate-y-0 opacity-100' : 'pointer-events-none translate-y-2 opacity-0',
        ]"
        :style="{
          left: `${panelLeft}px`,
          width: `${panelWidth}px`,
          willChange: 'opacity, translate',
        }"
      >
        <header class="flex items-center gap-2.5 border-b border-fant-border-soft px-4 py-3">
          <div
            class="flex h-8 w-8 shrink-0 items-center justify-center rounded-[10px] bg-fant-cyan/10 text-[13px] text-fant-cyan"
          >
            <FontAwesomeIcon :icon="faBarsProgress" />
          </div>
          <div class="min-w-0 flex-1 leading-tight">
            <div class="text-[13px] font-semibold tracking-tight text-fant-text">任务队列</div>
            <div class="mt-0.5 text-[11px] text-fant-text-mute">{{ summary }}</div>
          </div>
          <button
            type="button"
            class="flex h-7 w-7 shrink-0 cursor-pointer items-center justify-center rounded-[8px] border border-transparent bg-transparent text-fant-text-mute transition-colors duration-150 hover:bg-[var(--tint)] hover:text-fant-text disabled:cursor-default"
            :disabled="refreshing"
            title="刷新"
            @click="refresh"
          >
            <FontAwesomeIcon :icon="faRotate" :spin="refreshing" />
          </button>
          <button
            type="button"
            class="flex h-7 w-7 shrink-0 cursor-pointer items-center justify-center rounded-[8px] border border-transparent bg-transparent text-fant-text-mute transition-colors duration-150 hover:bg-[var(--tint)] hover:text-fant-text"
            title="关闭"
            @click="open = false"
          >
            <FontAwesomeIcon :icon="faXmark" />
          </button>
        </header>

        <div
          class="overflow-y-auto overscroll-contain px-3 py-3"
          :style="{ maxHeight: panelBodyMaxHeight }"
        >
          <div
            v-if="error"
            class="mb-2 flex items-start gap-2 rounded-[10px] border border-fant-rose/25 bg-fant-rose/10 px-3 py-2 text-[11px] leading-relaxed text-fant-rose"
          >
            <FontAwesomeIcon :icon="faCircleExclamation" class="mt-0.5" />
            <span class="flex-1 break-words">{{ error }}</span>
          </div>

          <div
            v-if="loading && tasks.length === 0"
            class="flex flex-col items-center gap-3 py-12 text-fant-text-mute"
          >
            <FontAwesomeIcon :icon="faCircleNotch" spin size="lg" />
            <span class="text-xs">正在加载任务…</span>
          </div>

          <EmptyState
            v-else-if="tasks.length === 0"
            :icon="faListUl"
            title="暂无任务"
            description="启动代理或下载资源后，任务会显示在这里"
          />

          <div v-else class="flex flex-col gap-2">
            <article
              v-for="task in tasks"
              :key="task.id"
              class="rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] px-3 py-2.5"
            >
              <div class="flex items-start gap-2">
                <FontAwesomeIcon
                  :icon="statusMeta(task.status).icon"
                  :spin="statusMeta(task.status).spin"
                  class="mt-0.5 shrink-0 text-[13px]"
                  :style="{ color: statusMeta(task.status).color }"
                />
                <div class="min-w-0 flex-1">
                  <div
                    class="selectable break-words text-xs font-medium leading-snug text-fant-text"
                  >
                    {{ task.name }}
                  </div>
                  <div class="mt-1 flex items-center gap-2 text-[10px] text-fant-text-mute">
                    <span :style="{ color: statusMeta(task.status).color }">{{
                      statusMeta(task.status).label
                    }}</span>
                    <span v-if="task.createdAt">{{ formatTime(task.createdAt) }}</span>
                  </div>
                </div>
                <div class="flex shrink-0 items-center gap-1">
                  <span
                    v-if="task.progress > 0"
                    class="tabular-nums text-[10px] text-fant-text-mute"
                  >
                    {{ clampProgress(task.progress) }}%
                  </span>
                  <button
                    v-if="task.status === 1 || task.status === 3"
                    type="button"
                    class="flex h-6 w-6 items-center justify-center rounded-1.5 border border-transparent bg-transparent text-[11px] text-fant-text-mute cursor-pointer transition-colors duration-150 hover:bg-[var(--tint-strong)] hover:text-fant-text disabled:cursor-default disabled:opacity-60"
                    :disabled="actingId === task.id"
                    title="暂停任务"
                    @click.stop="toggleTask(task, 'pause')"
                  >
                    <FontAwesomeIcon
                      :icon="
                        actingId === task.id && actingAction === 'pause' ? faCircleNotch : faPause
                      "
                      :spin="actingId === task.id && actingAction === 'pause'"
                    />
                  </button>
                  <button
                    v-else-if="task.status === 2"
                    type="button"
                    class="flex h-6 w-6 items-center justify-center rounded-1.5 border border-transparent bg-transparent text-[11px] text-fant-text-mute cursor-pointer transition-colors duration-150 hover:bg-[var(--tint-strong)] hover:text-fant-text disabled:cursor-default disabled:opacity-60"
                    :disabled="actingId === task.id"
                    title="继续任务"
                    @click.stop="toggleTask(task, 'continue')"
                  >
                    <FontAwesomeIcon
                      :icon="
                        actingId === task.id && actingAction === 'continue' ? faCircleNotch : faPlay
                      "
                      :spin="actingId === task.id && actingAction === 'continue'"
                    />
                  </button>
                  <button
                    v-if="task.status >= 0 && task.status <= 3"
                    type="button"
                    class="flex h-6 w-6 items-center justify-center rounded-1.5 border border-transparent bg-transparent text-[11px] text-fant-text-mute cursor-pointer transition-colors duration-150 hover:bg-[var(--tint-strong)] hover:text-fant-rose disabled:cursor-default disabled:opacity-60"
                    :disabled="actingId === task.id"
                    title="取消任务"
                    @click.stop="stopTask(task)"
                  >
                    <FontAwesomeIcon
                      :icon="
                        actingId === task.id && actingAction === 'stop' ? faCircleNotch : faStop
                      "
                      :spin="actingId === task.id && actingAction === 'stop'"
                    />
                  </button>
                </div>
              </div>

              <div
                v-if="task.progress > 0"
                class="mt-2 h-1 overflow-hidden rounded-full bg-[var(--tint-strong)]"
              >
                <div
                  class="h-full rounded-full transition-[width] duration-300"
                  :style="{
                    width: `${clampProgress(task.progress)}%`,
                    background: 'var(--color-fant-cyan)',
                  }"
                />
              </div>

              <div
                v-if="task.items?.length"
                class="mt-2.5 flex flex-col gap-1.5 border-l border-fant-border-soft pl-2.5"
              >
                <div
                  v-for="(row, idx) in flatten(task.items)"
                  :key="idx"
                  :style="{ paddingLeft: `${row.depth * 10}px` }"
                >
                  <div class="flex items-center gap-2 text-[10px] text-fant-text-dim">
                    <span class="min-w-0 flex-1 selectable truncate">{{ row.item.name }}</span>
                    <span class="shrink-0 tabular-nums text-fant-text-mute"
                      >{{ clampProgress(row.item.progress) }}%</span
                    >
                  </div>
                  <div
                    v-if="row.item.progress > 0"
                    class="mt-1 h-0.75 overflow-hidden rounded-full bg-[var(--tint-strong)]"
                  >
                    <div
                      class="h-full rounded-full transition-[width] duration-300"
                      :style="{
                        width: `${clampProgress(row.item.progress)}%`,
                        background: 'color-mix(in srgb, var(--color-fant-cyan) 65%, transparent)',
                      }"
                    />
                  </div>
                </div>
              </div>
            </article>
          </div>
        </div>
      </section>

      <button
        type="button"
        class="relative flex h-14 w-14 shrink-0 cursor-grab touch-none select-none items-center justify-center rounded-full border border-fant-border-soft bg-fant-panel text-fant-cyan shadow-[var(--shadow-float)] transition-[scale,color,box-shadow] duration-150 ease-out hover:scale-105 hover:text-fant-cyan-soft active:scale-95"
        :class="{ 'cursor-grabbing': dragging }"
        aria-label="任务队列"
        :title="open ? '收起任务队列' : '打开任务队列'"
        @pointerdown="onPointerDown"
        @click="onBallClick"
      >
        <span
          v-if="runningCount > 0 && !open"
          class="pointer-events-none absolute inset-0 animate-ping rounded-full border border-fant-cyan/60"
        />
        <FontAwesomeIcon :icon="open ? faXmark : faBarsProgress" size="lg" />
        <span
          v-if="activeCount > 0 && !open"
          class="absolute -right-0.5 -top-0.5 flex h-5 min-w-5 items-center justify-center rounded-full bg-fant-rose px-1 text-[10px] font-bold text-fant-on-accent shadow-md"
        >
          {{ badgeText }}
        </span>
      </button>
    </div>
  </Teleport>
</template>
