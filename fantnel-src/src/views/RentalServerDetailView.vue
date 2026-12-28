<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { motion, AnimatePresence } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faArrowLeft,
  faHeart,
  faUsers,
  faCalendar,
  faNetworkWired,
  faShield,
  faCube,
  faFingerprint,
  faLayerGroup,
  faLock,
  faUser,
  faClock,
  faPlus,
  faServer,
} from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { GameAccount, RentalServerAddress, RentalServerDetail, RentalServerPlayer } from '@/api/types'
import {
  useModal,
  useToast,
  rememberRentalServerId,
  rememberRentalServerLocation,
  clearRememberedRentalServerId,
} from '@/stores/app'
import randomNameData from '../../public/random.name.json'

const route = useRoute()
const router = useRouter()
const modal = useModal()
const toast = useToast()

// 游玩收藏状态
const favorited = ref(false)
const favoriting = ref(false)

const id = computed(() => String(route.params.id))
const detail = ref<RentalServerDetail | null>(null)
const players = ref<RentalServerPlayer[]>([])
const accounts = ref<GameAccount[]>([])
const loading = ref(true)

// 启动确认弹窗：选择账号与角色
const showLaunchModal = ref(false)
const selectedAccountId = ref('')
const selectedRoleId = ref('')
// 正在切换的优先账号：切换期间禁用交互，避免角色列表与账号不一致
const switchingAccountId = ref('')

// 服务器密码与线路
const pwd = ref('')
const address = ref<RentalServerAddress | null>(null)
const addressLoading = ref(false)
const addressError = ref('')
const selectedLine = ref('default')

const hasPwd = computed(() => detail.value?.has_pwd === '1')

onMounted(async () => {
  rememberRentalServerId(id.value)
  // 记住当前子页面，从其它页面点击「租赁服」时恢复到这里
  rememberRentalServerLocation({ name: 'rental-server-detail', params: { id: id.value }, query: {} })
  const d = await api.getRentalServerDetail(id.value)
  if (d.code !== 1) {
    // 记住的 ID 已失效时同步清除，避免再次点击「租赁服」进入无效详情
    clearRememberedRentalServerId()
    modal.showMessage(d.msg, { navigateTo: 'gameaccount' })
    loading.value = false
    return
  }
  detail.value = d.data

  const pa = await api.getPriorityAccount()
  if (pa.code === 1) accounts.value = pa.data ?? []

  await refreshPlayers()
  await loadFavoriteState()

  loading.value = false
})

// 读取收藏状态，保证与收藏页操作同步
async function loadFavoriteState() {
  if (!detail.value) return
  const r = await api.getFavorites()
  if (r.code === 1) {
    favorited.value = (r.data ?? []).some(
      (item) => item.type === 'rental' && item.server_id === detail.value?.entity_id,
    )
  }
}

// 收藏 / 取消收藏
async function toggleFavorite() {
  if (!detail.value || favoriting.value) return
  const serverId = detail.value.entity_id
  favoriting.value = true
  if (favorited.value) {
    const r = await api.removeFavorite('rental', serverId)
    if (r.code === 1) {
      favorited.value = false
      toast.info('已取消收藏')
    } else {
      toast.warning(r.msg, { manualClose: true })
    }
    favoriting.value = false
    return
  }
  const r = await api.addFavorite({
    type: 'rental',
    server_id: serverId,
    name: detail.value.server_name,
    subtitle: `世界ID: ${detail.value.name}`,
    description: detail.value.brief_summary,
    image_url: detail.value.image_url,
    version: detail.value.mc_version,
    extra: detail.value.owner_name || detail.value.server_type,
    favorited_at: Math.floor(Date.now() / 1000),
  })
  favoriting.value = false
  if (r.code === 1) {
    favorited.value = true
    toast.info('已收藏')
  } else {
    toast.warning(r.msg, { manualClose: true })
  }
}

async function refreshPlayers() {
  const rp = await api.getRentalServerPlayers(id.value)
  if (rp.code === 1) players.value = rp.data ?? []
}

// 添加角色弹窗
const showAddRole = ref(false)
const newRoleName = ref('')
const addingRole = ref(false)

// 生成 7-9 位的随机角色名：前缀 + 后缀，不足 7 位补随机数字，超过 9 位重新组合
function generateRandomRoleName() {
  const { prefixes, suffixes } = randomNameData
  let result = ''
  do {
    const baseName = `${prefixes[Math.floor(Math.random() * prefixes.length)]}${suffixes[Math.floor(Math.random() * suffixes.length)]}`
    if (baseName.length > 9) continue
    let randomNumber = ''
    if (baseName.length < 7) {
      const minNumbers = Math.max(0, 7 - baseName.length)
      const maxNumbers = Math.max(0, 9 - baseName.length)
      const numberLength = Math.floor(Math.random() * (maxNumbers - minNumbers + 1)) + minNumbers
      randomNumber = Math.floor(Math.random() * Math.pow(10, numberLength)).toString().padStart(numberLength, '0')
    }
    result = `${baseName}${randomNumber}`
  } while (result.length < 7 || result.length > 9)
  return result
}

function openAddRole() {
  newRoleName.value = generateRandomRoleName()
  showAddRole.value = true
}

async function addRole() {
  const name = newRoleName.value.trim()
  if (name.length < 3) {
    toast.warning('角色名称长度必须大于 3 个字符')
    return
  }
  if (players.value.some((player) => player.name === name)) {
    toast.warning('角色名已存在')
    return
  }
  addingRole.value = true
  const r = await api.addRentalServerRole(id.value, name)
  addingRole.value = false
  toast.info(r.msg, { manualClose: true })
  if (r.code !== 1) return
  showAddRole.value = false
  await refreshPlayers()
  selectedRoleId.value = r.data?.entity_id ?? players.value.find((p) => p.name === name)?.entity_id ?? ''
  newRoleName.value = ''
}

// 选择账号 = 将其设为优先账号，再重新拉取该账号下的角色列表
async function selectAccount(a: GameAccount) {
  if (switchingAccountId.value || selectedAccountId.value === a.id) return
  switchingAccountId.value = a.id
  const r = await api.setPrimaryAccount(a.id)
  if (r.code !== 1) {
    switchingAccountId.value = ''
    toast.warning(r.msg, { manualClose: true })
    return
  }
  // 后端会把优先账号移到已登录列表首位，前端同步该顺序
  selectedAccountId.value = a.id
  accounts.value = [a, ...accounts.value.filter((x) => x.id !== a.id)]
  players.value = []
  selectedRoleId.value = ''
  await refreshPlayers()
  selectedRoleId.value = players.value[0]?.entity_id ?? ''
  switchingAccountId.value = ''
}

// 预取地址与线路：有密码的服务器需要先输入正确密码
async function loadAddress() {
  addressLoading.value = true
  addressError.value = ''
  const r = await api.getRentalServerAddress(id.value, pwd.value)
  addressLoading.value = false
  if (r.code !== 1) {
    address.value = null
    addressError.value = r.msg
    return
  }
  address.value = r.data
  // 线路变化后回落到默认线路
  if (!r.data.lines.some((line) => line.key === selectedLine.value)) {
    selectedLine.value = 'default'
  }
}

function openLaunch() {
  if (!accounts.value.length) {
    toast.warning('请先在「游戏账号」页添加账号', { manualClose: true })
    return
  }
  selectedAccountId.value = accounts.value[0]?.id ?? ''
  selectedRoleId.value = players.value[0]?.entity_id ?? ''
  pwd.value = ''
  address.value = null
  addressError.value = ''
  selectedLine.value = 'default'
  showLaunchModal.value = true
  void loadAddress()
}

async function confirmLaunch() {
  const roleId = selectedRoleId.value
  if (!roleId) {
    toast.warning('请选择角色')
    return
  }
  const role = players.value.find((g) => g.entity_id === roleId)
  if (!role) {
    toast.warning('请选择角色')
    return
  }
  showLaunchModal.value = false
  const r = await api.launchRentalServerProxy(id.value, role.entity_id, pwd.value, selectedLine.value)
  modal.showMessage(r.msg)
}

// 进入多开管理页
function openMulti() {
  router.push({ name: 'rental-server-multi', params: { id: id.value } })
}

function back() {
  clearRememberedRentalServerId()
  router.push({ name: 'rental-server' })
}

function playerName(player: RentalServerPlayer) {
  return player.name || `未命名角色（${player.entity_id}）`
}

function formatDate(ts: number) {
  if (!ts) return '未知'
  return new Date(ts * 1000).toLocaleDateString('zh-CN')
}

function formatPlayTime(seconds: number) {
  if (!seconds) return '暂无记录'
  const hours = Math.floor(seconds / 3600)
  const minutes = Math.floor((seconds % 3600) / 60)
  if (hours > 0) return `${hours} 小时 ${minutes} 分钟`
  return `${Math.max(1, minutes)} 分钟`
}
</script>

<template>
  <PageShell :title="detail?.server_name ?? '租赁服详情'" subtitle="服务器详情 · 启动代理">
    <template #actions>
      <FantButton variant="ghost" size="sm" :icon="faHeart"
        :class="favorited ? 'text-fant-rose' : ''" :disabled="favoriting" @click="toggleFavorite">
        {{ favorited ? '已收藏' : '收藏' }}
      </FantButton>
      <FantButton variant="ghost" size="sm" :icon="faArrowLeft" @click="back">返回</FantButton>
    </template>

    <div v-if="loading" class="detail-grid grid grid-cols-[2fr_1fr] gap-4">
      <GlassCard :padding="'20px'">
        <Skeleton width="60%" height="20px" />
        <Skeleton width="80%" height="14px" />
      </GlassCard>
      <GlassCard :padding="'20px'">
        <Skeleton width="40%" height="20px" />
        <Skeleton width="70%" height="14px" />
      </GlassCard>
      <GlassCard :padding="'20px'">
        <Skeleton width="50%" height="20px" />
        <Skeleton width="80%" height="14px" />
      </GlassCard>
    </div>

    <template v-else-if="detail">
      <motion.div class="detail-grid grid grid-cols-[2fr_1fr] gap-4" :initial="{ opacity: 0, y: 10 }"
        :animate="{ opacity: 1, y: 0 }" :transition="{ duration: 0.24, ease: 'easeOut' }">
        <GlassCard :padding="'24px'" accent="emerald" class="info-card flex flex-col">
          <div class="mb-3.5 flex items-center gap-3.5">
            <div class="flex h-12 w-12 shrink-0 items-center justify-center overflow-hidden rounded-[13px] bg-fant-emerald/10 text-[19px] text-fant-emerald">
              <img v-if="detail.image_url" :src="detail.image_url" :alt="detail.server_name" class="h-full w-full object-cover" />
              <FontAwesomeIcon v-else :icon="faServer" />
            </div>
            <div class="min-w-0">
              <h3 class="m-0 line-clamp-1 text-[17px] font-semibold tracking-tight text-fant-text">{{ detail.server_name }}</h3>
              <p v-if="detail.name" class="mt-0.5 truncate text-[11px] text-fant-text-mute">世界ID: {{ detail.name }}</p>
              <p class="mt-1 flex items-center gap-1.5 text-xs text-fant-text-mute">
                <FontAwesomeIcon :icon="faUser" />
                房主：{{ detail.owner_name || '未知' }}
                <span v-if="hasPwd" class="ml-1 flex items-center gap-1 text-fant-amber">
                  <FontAwesomeIcon :icon="faLock" /> 密码
                </span>
              </p>
            </div>
          </div>
          <div class="mb-3.5 flex flex-wrap items-center gap-x-3.5 gap-y-2 rounded-[10px] border border-fant-border-soft bg-[var(--tint-weak)] px-3.5 py-3 text-xs text-fant-text-dim">
            <div class="flex items-center gap-1.5 selectable" title="服务器 ID">
              <FontAwesomeIcon :icon="faFingerprint" /> {{ detail.entity_id }}
            </div>
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faCube" /> {{ detail.mc_version }}
            </div>
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faNetworkWired" /> {{ detail.server_type }}
            </div>
            <div class="flex items-center gap-1.5 text-fant-emerald">
              <FontAwesomeIcon :icon="faUsers" /> {{ detail.player_count }} / {{ detail.capacity }}
            </div>
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faCalendar" /> {{ formatDate(detail.begin_time) }}
            </div>
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faClock" /> {{ formatPlayTime(detail.play_seconds) }}
            </div>
            <div v-if="detail.pvp" class="flex items-center gap-1.5 text-fant-rose">PVP</div>
            <div v-if="detail.min_level > 0" class="flex items-center gap-1.5">最低等级 {{ detail.min_level }}</div>
          </div>
          <div class="text-[13px] leading-relaxed text-fant-text-dim selectable">
            {{ detail.brief_summary || '暂无简介' }}
          </div>
        </GlassCard>

        <GlassCard :padding="'20px'" accent="violet" class="action-card flex flex-col">
          <h3 class="m-0 mb-1.5 text-[13px] font-semibold text-fant-text">快速操作</h3>
          <p class="m-0 mb-3.5 text-xs leading-relaxed text-fant-text-mute">启动代理适用于第三方客户端进入此服务器。<br/>--------------------------<br/>安装的插件仅适用于代理模式</p>
          <div class="flex flex-col gap-2.5">
            <FantButton variant="primary" size="lg" :icon="faShield" block @click="openLaunch()">启动代理</FantButton>
            <FantButton variant="ghost" size="lg" :icon="faLayerGroup" block @click="openMulti">多开管理</FantButton>
          </div>
        </GlassCard>
      </motion.div>

      <!-- Teleport 到 body：弹窗需覆盖底部导航栏 -->
      <Teleport to="body">
        <AnimatePresence>
          <motion.div v-if="showLaunchModal"
            class="fant-overlay fixed inset-0 z-[1000] flex items-center justify-center p-6"
            :initial="{ opacity: 0 }" :animate="{ opacity: 1 }" :exit="{ opacity: 0 }"
            :transition="{ duration: 0.12 }" @click="showLaunchModal = false">
            <motion.div
              class="fant-modal flex max-h-full w-full max-w-[480px] flex-col p-6"
              :initial="{ scale: 0.96, y: 12, opacity: 0 }" :animate="{ scale: 1, y: 0, opacity: 1 }"
              :exit="{ scale: 0.97, y: 6, opacity: 0 }" :transition="{ duration: 0.15, ease: 'easeOut' }"
              @click.stop>
              <h3 class="m-0 mb-1 shrink-0 text-[17px] font-semibold tracking-tight text-fant-text">
                选择账号与角色
              </h3>
              <p class="m-0 mb-4 shrink-0 text-xs text-fant-text-mute">
                为「{{ detail.server_name }}」启动代理
              </p>

              <div class="min-h-0 flex-1 overflow-y-auto">
                <div class="mb-1.5 flex items-center justify-between">
                  <span class="text-[11px] font-semibold tracking-wide text-fant-text-mute">游戏账号</span>
                  <span class="text-[11px] text-fant-text-mute">点击账号设为优先账号，角色列表随之刷新</span>
                </div>
                <div class="mb-4 flex flex-col gap-1.5">
                  <div v-for="a in accounts" :key="a.id"
                    class="flex items-center gap-2.5 rounded-[10px] border px-3 py-2.5 text-xs transition-colors"
                    :class="[
                      selectedAccountId === a.id
                        ? 'border-fant-cyan/50 bg-fant-cyan/10 text-fant-text'
                        : 'border-fant-border-soft bg-[var(--tint-weak)] text-fant-text-dim hover:border-fant-cyan/25 hover:bg-[var(--tint)]',
                      switchingAccountId ? 'cursor-wait opacity-60' : 'cursor-pointer',
                    ]"
                    @click="selectAccount(a)">
                    <span
                      class="flex h-4 w-4 shrink-0 items-center justify-center rounded-full border"
                      :class="selectedAccountId === a.id ? 'border-fant-cyan bg-fant-cyan' : 'border-fant-border'"
                    >
                      <span v-if="selectedAccountId === a.id" class="h-1.5 w-1.5 rounded-full bg-fant-on-accent" />
                    </span>
                    <span class="truncate font-medium">{{ a.name }}</span>
                    <span v-if="switchingAccountId === a.id" class="ml-auto shrink-0 text-[11px] text-fant-cyan">切换中…</span>
                    <span v-else class="ml-auto shrink-0 text-[11px] text-fant-text-mute">{{ a.type }}</span>
                  </div>
                </div>

                <div class="mb-1.5 flex items-center justify-between">
                  <span class="text-[11px] font-semibold tracking-wide text-fant-text-mute">角色列表</span>
                  <button class="flex items-center gap-1 text-[11px] text-fant-cyan transition-colors hover:text-fant-cyan/80"
                    :class="switchingAccountId ? 'pointer-events-none opacity-40' : ''"
                    @click="openAddRole">
                    <FontAwesomeIcon :icon="faPlus" /> 添加新角色
                  </button>
                </div>
                <div v-if="switchingAccountId"
                  class="mb-4 rounded-[10px] border border-dashed border-fant-cyan/25 bg-fant-cyan/10 p-3.5 text-center text-xs text-fant-cyan">
                  正在刷新角色列表…
                </div>
                <div v-else-if="players.length" class="mb-4 flex flex-col gap-1.5">
                  <div v-for="g in players" :key="g.entity_id"
                    class="flex cursor-pointer items-center gap-2.5 rounded-[10px] border px-3 py-2.5 text-xs transition-colors"
                    :class="selectedRoleId === g.entity_id
                      ? 'border-fant-violet/50 bg-fant-violet/10 text-fant-text'
                      : 'border-fant-border-soft bg-[var(--tint-weak)] text-fant-text-dim hover:border-fant-violet/25 hover:bg-[var(--tint)]'"
                    @click="selectedRoleId = g.entity_id">
                    <span
                      class="flex h-4 w-4 shrink-0 items-center justify-center rounded-full border"
                      :class="selectedRoleId === g.entity_id ? 'border-fant-violet bg-fant-violet' : 'border-fant-border'"
                    >
                      <span v-if="selectedRoleId === g.entity_id" class="h-1.5 w-1.5 rounded-full bg-fant-on-accent" />
                    </span>
                    <span class="truncate font-medium" :title="g.name || g.entity_id">{{ playerName(g) }}</span>
                    <span v-if="g.is_online" class="ml-auto shrink-0 text-[11px] text-fant-emerald">在线</span>
                  </div>
                </div>
                <div v-else
                  class="mb-4 rounded-[10px] border border-dashed border-fant-border-soft bg-[var(--tint-weak)] p-3.5 text-center text-xs text-fant-text-mute">
                  还没有角色，请先添加
                </div>

                <!-- 有密码的服务器需要输入密码，验证后加载线路 -->
                <div v-if="hasPwd" class="mb-4">
                  <div class="mb-1.5 text-[11px] font-semibold tracking-wide text-fant-text-mute">服务器密码</div>
                  <div class="flex gap-2">
                    <input v-model="pwd" type="password" class="fant-input min-w-0 flex-1" placeholder="请输入服务器密码"
                      @keyup.enter="loadAddress" />
                    <FantButton variant="ghost" size="md" :disabled="addressLoading" @click="loadAddress">
                      {{ addressLoading ? '验证中…' : '验证' }}
                    </FantButton>
                  </div>
                </div>

                <!-- 线路选择：仅 isp_enable 时显示 -->
                <div v-if="addressLoading" class="mb-4 rounded-[10px] border border-dashed border-fant-border-soft bg-[var(--tint-weak)] p-3 text-center text-xs text-fant-text-mute">
                  正在获取服务器线路…
                </div>
                <div v-else-if="addressError" class="mb-4 rounded-[10px] border border-dashed border-fant-rose/30 bg-fant-rose/10 p-3 text-center text-xs text-fant-rose">
                  {{ addressError }}
                </div>
                <div v-else-if="address && address.isp_enable && address.lines.length > 1" class="mb-4">
                  <div class="mb-1.5 text-[11px] font-semibold tracking-wide text-fant-text-mute">线路</div>
                  <div class="flex flex-wrap gap-1.5">
                    <button v-for="line in address.lines" :key="line.key" type="button"
                      class="rounded-[9px] border px-2.5 py-1.5 text-[11px] transition-colors"
                      :class="selectedLine === line.key
                        ? 'border-fant-emerald/50 bg-fant-emerald/10 text-fant-emerald'
                        : 'border-fant-border-soft bg-[var(--tint-weak)] text-fant-text-dim hover:border-fant-emerald/25 hover:bg-[var(--tint)]'"
                      :title="`${line.host}:${line.port}`" @click="selectedLine = line.key">
                      {{ line.label }}
                    </button>
                  </div>
                </div>

              </div>

              <div class="flex shrink-0 items-center justify-end gap-2.5 max-sm:flex-col max-sm:items-stretch">
                <FantButton variant="ghost" size="md" class="max-sm:w-full" @click="showLaunchModal = false">取消</FantButton>
                <FantButton variant="primary" size="md" :icon="faShield"
                  :disabled="!!switchingAccountId"
                  class="max-sm:w-full" @click="confirmLaunch">
                  启动代理
                </FantButton>
              </div>
            </motion.div>
          </motion.div>
        </AnimatePresence>
      </Teleport>

      <!-- 添加角色：租赁服通过 rental-server-player 创建角色 -->
      <Teleport to="body">
        <AnimatePresence>
          <motion.div v-if="showAddRole"
            class="fant-overlay fixed inset-0 z-[1000] flex items-center justify-center p-6"
            :initial="{ opacity: 0 }" :animate="{ opacity: 1 }" :exit="{ opacity: 0 }"
            :transition="{ duration: 0.12 }" @click="showAddRole = false">
            <motion.div
              class="fant-modal w-full max-w-[420px] p-6"
              :initial="{ scale: 0.96, y: 12, opacity: 0 }" :animate="{ scale: 1, y: 0, opacity: 1 }"
              :exit="{ scale: 0.97, y: 6, opacity: 0 }" :transition="{ duration: 0.15, ease: 'easeOut' }"
              @click.stop>
              <h3 class="m-0 mb-1 text-[17px] font-semibold tracking-tight text-fant-text">添加新角色</h3>
              <p class="m-0 mb-4 text-xs text-fant-text-mute">为「{{ detail.server_name }}」创建新角色</p>
              <input v-model="newRoleName" class="fant-input mb-4 w-full" placeholder="输入角色名称" @keyup.enter="addRole" />
              <div class="flex gap-2.5 justify-end">
                <FantButton variant="ghost" size="md" :disabled="addingRole" @click="showAddRole = false">取消</FantButton>
                <FantButton variant="primary" size="md" :icon="faPlus" :disabled="addingRole" @click="addRole">
                  {{ addingRole ? '添加中…' : '添加' }}
                </FantButton>
              </div>
            </motion.div>
          </motion.div>
        </AnimatePresence>
      </Teleport>

    </template>
  </PageShell>
</template>

<style scoped>
.detail-grid {
  grid-template-rows: auto auto;
}

.info-card {
  grid-row: 1 / 3;
}

.action-card {
  grid-column: 2;
  grid-row: 1;
}

@media (max-width: 768px) {
  .detail-grid {
    grid-template-columns: 1fr !important;
  }

  .info-card,
  .action-card {
    grid-row: auto !important;
    grid-column: auto !important;
  }
}
</style>
