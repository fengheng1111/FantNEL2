<script setup lang="ts">
import { onMounted, ref, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { motion, AnimatePresence } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faArrowLeft,
  faHeart,
  faUsers,
  faCalendar,
  faNetworkWired,
  faPlus,
  faShield,
  faCube,
  faDownload,
  faThumbsUp,
  faFingerprint,
  faLayerGroup,
} from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type {
  NetServerDetail,
  NetServerRoleItem,
  GameAccount,
} from '@/api/types'
import { useModal, useToast, rememberNetServerId, rememberNetServerLocation, clearRememberedNetServerId } from '@/stores/app'
import randomNameData from '../../public/random.name.json'

const route = useRoute()
const router = useRouter()
const modal = useModal()
const toast = useToast()

// 游玩收藏状态
const favorited = ref(false)
const favoriting = ref(false)

const id = computed(() => String(route.params.id))
const detail = ref<NetServerDetail | null>(null)
const roles = ref<NetServerRoleItem[]>([])
const accounts = ref<GameAccount[]>([])
const loading = ref(true)

const showAddRole = ref(false)
const newRoleName = ref('')

// 启动确认弹窗：选择账号与角色
const showLaunchModal = ref(false)
const selectedAccountId = ref('')
const selectedRoleName = ref('')
// 正在切换的优先账号：切换期间禁用交互，避免角色列表与账号不一致
const switchingAccountId = ref('')

onMounted(async () => {
  rememberNetServerId(id.value)
  // 记住当前子页面，从其它页面点击「网络服」时恢复到这里
  rememberNetServerLocation({ name: 'netserver-detail', params: { id: id.value }, query: {} })
  const d = await api.getNetServerDetail(id.value)
  if (d.code !== 1) {
    // 记住的 ID 已失效时同步清除，避免再次点击「网络服」进入无效详情
    clearRememberedNetServerId()
    modal.showMessage(d.msg, { navigateTo: 'gameaccount' })
    loading.value = false
    return
  }
  detail.value = d.data

  const pa = await api.getPriorityAccount()
  if (pa.code === 1) accounts.value = pa.data ?? []

  await refreshRoles()
  await loadFavoriteState()

  loading.value = false
})

// 读取收藏状态，保证与收藏页操作同步
async function loadFavoriteState() {
  if (!detail.value) return
  const r = await api.getFavorites()
  if (r.code === 1) {
    favorited.value = (r.data ?? []).some(
      (item) => item.type === 'netserver' && item.server_id === detail.value?.entity_id,
    )
  }
}

// 收藏 / 取消收藏
async function toggleFavorite() {
  if (!detail.value || favoriting.value) return
  const serverId = detail.value.entity_id
  favoriting.value = true
  if (favorited.value) {
    const r = await api.removeFavorite('netserver', serverId)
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
    type: 'netserver',
    server_id: serverId,
    name: detail.value.name,
    subtitle: '',
    description: detail.value.detail_description.replace(/<[^>]+>/g, '').replace(/\s+/g, ' ').trim(),
    image_url: '',
    version: detail.value.mc_version_list?.[0]?.name ?? '',
    extra: detail.value.developer_name,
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

async function refreshRoles() {
  const rr = await api.getNetServerRoles(id.value)
  if (rr.code === 1) roles.value = rr.data ?? []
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
  roles.value = []
  selectedRoleName.value = ''
  await refreshRoles()
  selectedRoleName.value = roles.value[0]?.name ?? ''
  switchingAccountId.value = ''
}

function openLaunch() {
  if (!accounts.value.length) {
    toast.warning('请先在「游戏账号」页添加账号', { manualClose: true })
    return
  }
  selectedAccountId.value = accounts.value[0]?.id ?? ''
  selectedRoleName.value = roles.value[0]?.name ?? ''
  showLaunchModal.value = true
}

async function confirmLaunch() {
  const roleName = selectedRoleName.value
  if (!roleName) {
    toast.warning('请选择角色')
    return
  }
  const role = roles.value.find((g) => g.name === roleName)
  if (!role) {
    toast.warning('请选择角色')
    return
  }
  showLaunchModal.value = false
  const r = await api.launchNetServerProxy(id.value, role.entity_id)
  modal.showMessage(r.msg)
}

// 进入多开管理页
function openMulti() {
  router.push({ name: 'netserver-multi', params: { id: id.value } })
}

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
  if (newRoleName.value.trim().length < 3) {
    toast.warning('角色名称长度必须大于 3 个字符')
    return
  }
  const existingNames = roles.value.map((g) => g.name)
  if (existingNames.includes(newRoleName.value)) {
    toast.warning('角色名已存在')
    return
  }
  const r = await api.addNetServerRole(id.value, newRoleName.value)
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) {
    selectedRoleName.value = newRoleName.value
    showAddRole.value = false
    newRoleName.value = ''
    await refreshRoles()
  }
}

function back() {
  clearRememberedNetServerId()
  router.push({ name: 'netserver' })
}

function formatDate(ts: number) {
  return new Date(ts * 1000).toLocaleDateString('zh-CN')
}
</script>

<template>
  <PageShell :title="detail?.name ?? '网络服详情'" subtitle="服务器详情 · 启动代理">
    <template #actions>
      <FantButton variant="ghost" size="sm" :icon="faHeart"
        :class="favorited ? 'text-fant-rose' : ''" :disabled="favoriting" @click="toggleFavorite">
        {{ favorited ? '已收藏' : '收藏' }}
      </FantButton>
      <FantButton variant="ghost" size="sm" :icon="faArrowLeft" @click="back">返回</FantButton>
    </template>

    <div v-if="loading" class="detail-grid grid grid-cols-[2fr_1fr] gap-3.5">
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
      <motion.div class="detail-grid grid grid-cols-[2fr_1fr] gap-3.5" :initial="{ opacity: 0, y: 12 }"
        :animate="{ opacity: 1, y: 0 }" :transition="{ type: 'spring', stiffness: 260, damping: 26 }">
        <GlassCard :padding="'24px'" accent="cyan" class="info-card flex flex-col">
          <div class="mb-4 flex items-center gap-3.5">
            <div class="flex h-12 w-12 shrink-0 items-center justify-center rounded-[14px] bg-fant-cyan/10 text-lg text-fant-cyan">
              <FontAwesomeIcon :icon="faNetworkWired" />
            </div>
            <div class="min-w-0">
              <h3 class="m-0 truncate text-[18px] font-semibold tracking-tight text-fant-text">{{ detail.name }}</h3>
              <p class="mt-1 text-xs text-fant-text-mute">开发者：{{ detail.developer_name }}</p>
            </div>
          </div>
          <div class="mb-3.5 flex flex-wrap items-center gap-x-3.5 gap-y-2 rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] p-3 text-xs text-fant-text-dim">
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faNetworkWired" class="text-fant-text-mute" /> {{ detail.network_tag }}
            </div>
            <div class="flex items-center gap-1.5 selectable" title="服务器 ID">
              <FontAwesomeIcon :icon="faFingerprint" class="text-fant-text-mute" /> {{ detail.entity_id }}
            </div>
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faCube" class="text-fant-text-mute" /> {{ (detail.mc_version_list ?? []).map((v) => v.name).join(' / ') || '未知版本' }}
            </div>
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faCalendar" class="text-fant-text-mute" /> {{ formatDate(detail.publish_time) }}
            </div>
            <div class="flex items-center gap-1.5 font-medium text-fant-emerald">
              <FontAwesomeIcon :icon="faUsers" /> {{ detail.online_count }} 在线
            </div>
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faDownload" class="text-fant-text-mute" /> {{ detail.download_num }}
            </div>
            <div class="flex items-center gap-1.5">
              <FontAwesomeIcon :icon="faThumbsUp" class="text-fant-text-mute" /> {{ detail.like_num }}
            </div>
          </div>
          <div v-if="(detail.tag_list ?? []).length" class="mb-3.5 flex flex-wrap gap-1.5">
            <span v-for="t in detail.tag_list" :key="t.tid"
              class="fant-badge border border-fant-cyan/20 bg-fant-cyan/10 text-fant-cyan">{{ t.name }}</span>
          </div>
          <div class="text-[13px] leading-relaxed text-fant-text-dim selectable" v-html="detail.detail_description" />
          <div v-if="detail.brief_image_urls?.length"
            class="mt-4 grid grid-cols-[repeat(auto-fill,minmax(160px,1fr))] gap-2">
            <img v-for="(u, i) in detail.brief_image_urls" :key="i" :src="u" :alt="`截图 ${i + 1}`"
              class="h-[100px] w-full rounded-[10px] border border-fant-border-soft object-cover" />
          </div>
        </GlassCard>

        <GlassCard :padding="'20px'" accent="violet" class="action-card flex flex-col">
          <h3 class="m-0 mb-1.5 text-[13px] font-semibold text-fant-text">快速操作</h3>
          <p class="m-0 mb-4 text-xs leading-relaxed text-fant-text-mute">启动代理适用于第三方客户端进入此服务器。<br/>--------------------------<br/>安装的插件仅适用于代理模式</p>
          <div class="flex flex-col gap-2.5">
            <FantButton variant="primary" size="lg" :icon="faShield" block @click="openLaunch()">启动代理</FantButton>
            <FantButton variant="ghost" size="lg" :icon="faLayerGroup" block @click="openMulti">多开管理</FantButton>
          </div>
        </GlassCard>
      </motion.div>

      <!-- Teleport 到 body：弹窗需覆盖底部导航栏（导航栏 z-50 高于 main 内的任何层级） -->
      <Teleport to="body">
        <AnimatePresence>
          <motion.div v-if="showLaunchModal"
            class="fant-overlay fixed inset-0 z-[1000] flex items-center justify-center p-6"
            :initial="{ opacity: 0 }" :animate="{ opacity: 1 }" :exit="{ opacity: 0 }"
            :transition="{ duration: 0.12 }" @click="showLaunchModal = false">
            <motion.div
              class="fant-modal flex max-h-full w-full max-w-[480px] flex-col p-6"
              :initial="{ scale: 0.96, y: 12, opacity: 0 }" :animate="{ scale: 1, y: 0, opacity: 1 }"
              :exit="{ scale: 0.97, opacity: 0 }" :transition="{ duration: 0.15, ease: 'easeOut' }"
              @click.stop>
              <h3 class="m-0 mb-1 shrink-0 text-[16px] font-semibold tracking-tight text-fant-text">
                选择账号与角色
              </h3>
              <p class="m-0 mb-4 shrink-0 text-xs text-fant-text-mute">
                为「{{ detail.name }}」启动代理
              </p>

              <div class="min-h-0 flex-1 overflow-y-auto">
                <div class="mb-1.5 flex items-center justify-between gap-2">
                  <span class="text-[11px] font-semibold tracking-wide text-fant-text-mute">游戏账号</span>
                  <span class="text-[11px] text-fant-text-mute">点击账号设为优先账号，角色列表随之刷新</span>
                </div>
                <div class="mb-4 flex flex-col gap-1.5">
                  <div v-for="a in accounts" :key="a.id"
                    class="flex items-center gap-2.5 rounded-[10px] border p-2.5 text-xs transition-colors"
                    :class="[
                      selectedAccountId === a.id
                        ? 'border-fant-cyan/50 bg-fant-cyan/10 text-fant-text'
                        : 'border-fant-border-soft bg-[var(--tint-weak)] text-fant-text-dim hover:border-fant-cyan/40',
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

                <div class="mb-1.5 flex items-center justify-between gap-2">
                  <span class="text-[11px] font-semibold tracking-wide text-fant-text-mute">角色列表</span>
                  <button type="button"
                    class="flex items-center gap-1 rounded-[6px] text-[11px] font-medium text-fant-cyan transition-colors hover:text-fant-cyan-soft"
                    :class="switchingAccountId ? 'pointer-events-none opacity-40' : ''"
                    @click="openAddRole">
                    <FontAwesomeIcon :icon="faPlus" /> 添加新角色
                  </button>
                </div>
                <div v-if="switchingAccountId"
                  class="mb-4 rounded-[10px] border border-dashed border-fant-cyan/30 bg-fant-cyan/5 p-3.5 text-center text-xs text-fant-cyan">
                  正在刷新角色列表…
                </div>
                <div v-else-if="roles.length" class="mb-4 flex flex-col gap-1.5">
                  <div v-for="g in roles" :key="g.entity_id"
                    class="flex cursor-pointer items-center gap-2.5 rounded-[10px] border p-2.5 text-xs transition-colors"
                    :class="selectedRoleName === g.name
                      ? 'border-fant-violet/50 bg-fant-violet/10 text-fant-text'
                      : 'border-fant-border-soft bg-[var(--tint-weak)] text-fant-text-dim hover:border-fant-violet/40'"
                    @click="selectedRoleName = g.name">
                    <span
                      class="flex h-4 w-4 shrink-0 items-center justify-center rounded-full border"
                      :class="selectedRoleName === g.name ? 'border-fant-violet bg-fant-violet' : 'border-fant-border'"
                    >
                      <span v-if="selectedRoleName === g.name" class="h-1.5 w-1.5 rounded-full bg-fant-on-accent" />
                    </span>
                    <span class="truncate font-medium">{{ g.name }}</span>
                  </div>
                </div>
                <div v-else
                  class="mb-4 rounded-[10px] border border-dashed border-fant-border p-3.5 text-center text-xs text-fant-text-mute">
                  还没有角色，请先添加
                </div>

              </div>

              <div class="mt-1 flex shrink-0 items-center justify-end gap-2.5 max-sm:flex-col max-sm:items-stretch">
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

      <Teleport to="body">
        <AnimatePresence>
          <motion.div v-if="showAddRole"
            class="fant-overlay fixed inset-0 z-[1000] flex items-center justify-center p-6"
            :initial="{ opacity: 0 }" :animate="{ opacity: 1 }" :exit="{ opacity: 0 }"
            :transition="{ duration: 0.12 }" @click="showAddRole = false">
            <motion.div
              class="fant-modal w-full max-w-[420px] p-6"
              :initial="{ scale: 0.96, y: 12, opacity: 0 }" :animate="{ scale: 1, y: 0, opacity: 1 }"
              :exit="{ scale: 0.97, opacity: 0 }" :transition="{ duration: 0.15, ease: 'easeOut' }"
              @click.stop>
              <h3 class="m-0 mb-1 text-[16px] font-semibold tracking-tight text-fant-text">添加新角色</h3>
              <p class="m-0 mb-4 text-xs text-fant-text-mute">为「{{ detail.name }}」创建新角色</p>
              <input v-model="newRoleName" class="fant-input mb-4 w-full" placeholder="输入角色名称" @keyup.enter="addRole" />
              <div class="flex justify-end gap-2.5">
                <FantButton variant="ghost" size="md" @click="showAddRole = false">取消</FantButton>
                <FantButton variant="primary" size="md" :icon="faPlus" @click="addRole">添加</FantButton>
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
