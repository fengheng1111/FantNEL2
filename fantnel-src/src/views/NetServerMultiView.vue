<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faArrowLeft,
  faLayerGroup,
  faShield,
  faUser,
} from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { NetServerDetail, NetServerMultiAccount, NetServerRoleItem } from '@/api/types'
import { rememberNetServerId, rememberNetServerLocation, useToast } from '@/stores/app'

const route = useRoute()
const router = useRouter()
const toast = useToast()

const id = computed(() => String(route.params.id))
const detail = ref<NetServerDetail | null>(null)
const accounts = ref<NetServerMultiAccount[]>([])
const loading = ref(true)
// 批量启动进行中，避免重复提交
const busy = ref(false)

// 每个角色独立的选择状态
const selected = reactive<Record<string, boolean>>({})

interface SelectedEntry {
  key: string
  account: NetServerMultiAccount
  role: NetServerRoleItem
}

function roleKey(account: NetServerMultiAccount, role: NetServerRoleItem): string {
  return `${account.account_id}:${role.entity_id}`
}

// 所有角色，用于全选与反选
const allEntries = computed<SelectedEntry[]>(() =>
  accounts.value.flatMap((account) =>
    account.characters.map((role) => ({ key: roleKey(account, role), account, role })),
  ),
)

const selectedEntries = computed(() => allEntries.value.filter((item) => selected[item.key]))

// 涅槃账号剩余天数：小于等于 0 时禁止多开
const nirvanaDays = ref<number | null>(null)
const nirvanaLoaded = ref(false)
const multiBlocked = computed(() => nirvanaLoaded.value && (nirvanaDays.value ?? 0) <= 0)

onMounted(async () => {
  rememberNetServerId(id.value)
  // 记住当前子页面，从其它页面点击「网络服」时恢复到这里
  rememberNetServerLocation({ name: 'netserver-multi', params: { id: id.value }, query: {} })
  void loadNirvanaDays()
  const [d, r] = await Promise.all([
    api.getNetServerDetail(id.value),
    api.getNetServerMultiRoles(id.value),
  ])
  if (d.code === 1) detail.value = d.data
  if (r.code === 1) {
    accounts.value = r.data ?? []
    for (const item of allEntries.value) {
      selected[item.key] = false
    }
  } else {
    toast.warning(r.msg, { manualClose: true })
  }
  loading.value = false
})

function selectAll() {
  for (const item of allEntries.value) {
    selected[item.key] = true
  }
}

function invertSelection() {
  for (const item of allEntries.value) {
    selected[item.key] = !selected[item.key]
  }
}

// 获取涅槃账号剩余天数，接口不可用（未登录、请求失败）时按 0 处理
async function loadNirvanaDays() {
  const r = await api.getNirvanaAccountInfo()
  nirvanaDays.value = r.code === 1 ? (r.data?.days ?? 0) : 0
  nirvanaLoaded.value = true
}

function goUserPage() {
  router.push({ name: 'user' })
}

async function startSelected() {
  const entries = selectedEntries.value
  if (!entries.length || busy.value || multiBlocked.value) return
  busy.value = true
  const characters = entries.map((item) => ({
    accountId: item.account.account_id,
    characterId: item.role.entity_id,
  }))
  const r = await api.launchNetServerMultiProxy(id.value, characters)
  busy.value = false
  if (r.code === 1) {
    toast.info(r.msg, { manualClose: true })
  } else {
    toast.warning(r.msg, { manualClose: true })
  }
}

function back() {
  router.push({ name: 'netserver-detail', params: { id: id.value } })
}
</script>

<template>
  <PageShell title="多开管理"
    :subtitle="detail ? `${detail.name} · 已登录账号的角色` : '当前服务器下已登录账号的角色'">
    <template #actions>
      <FantButton variant="ghost" size="sm" :icon="faArrowLeft" @click="back">返回</FantButton>
    </template>

    <div v-if="loading" class="flex flex-col gap-3.5">
      <GlassCard v-for="i in 2" :key="i" :padding="'20px'">
        <Skeleton width="30%" height="16px" />
        <Skeleton width="70%" height="14px" />
      </GlassCard>
    </div>

    <EmptyState v-else-if="!accounts.length" title="没有可用的账号角色"
      description="请先在「游戏账号」页登录账号，并确认账号在该服务器下已创建角色" :icon="faLayerGroup" />

    <div v-else class="flex flex-col gap-3.5">
      <div class="flex flex-wrap items-center justify-between gap-2">
        <p class="m-0 text-[13px] leading-relaxed text-fant-text-dim">
          已选择 {{ selectedEntries.length }} / {{ allEntries.length }} 个角色；启动时会自动把对应账号切换为优先账号。
        </p>
        <div class="flex items-center gap-2">
          <FantButton variant="ghost" size="sm" @click="selectAll">全选</FantButton>
          <FantButton variant="ghost" size="sm" @click="invertSelection">反选</FantButton>
        </div>
      </div>

      <div v-if="multiBlocked"
        class="flex flex-wrap items-center justify-between gap-2 rounded-[12px] border border-fant-rose/25 bg-fant-rose/10 px-4 py-3 text-[13px] leading-relaxed text-fant-rose">
        <span>当前涅槃账号剩余天数为 {{ nirvanaDays ?? 0 }} 天，无法进行多开任务。</span>
        <button type="button"
          class="shrink-0 rounded-[9px] border border-fant-rose/30 bg-fant-panel px-2.5 py-1 text-[11px] font-medium text-fant-rose transition-colors hover:bg-fant-rose/15"
          @click="goUserPage">
          前往用户页
        </button>
      </div>

      <motion.div v-for="account in accounts" :key="account.account_id" :initial="{ opacity: 0, y: 12 }"
        :animate="{ opacity: 1, y: 0 }" :transition="{ type: 'spring', stiffness: 260, damping: 26 }">
        <GlassCard :padding="'20px'" accent="violet">
          <div class="mb-3 flex items-center gap-2.5">
            <div class="flex h-9 w-9 shrink-0 items-center justify-center rounded-[10px] bg-fant-violet/10 text-[13px] text-fant-violet">
              <FontAwesomeIcon :icon="faUser" />
            </div>
            <div class="min-w-0">
              <p class="m-0 break-words text-[13px] font-semibold text-fant-text">{{ account.account_name }}</p>
              <p class="m-0 mt-0.5 text-[11px] text-fant-text-mute">{{ account.characters.length }} 个角色</p>
            </div>
          </div>

          <div v-if="!account.characters.length"
            class="rounded-[10px] border border-fant-border-soft bg-[var(--tint-weak)] p-3 text-xs text-fant-text-mute">
            该账号在此服务器下没有角色
          </div>

          <div v-else class="flex flex-col gap-2">
            <div v-for="role in account.characters" :key="role.entity_id"
              class="flex flex-wrap items-center gap-x-3 gap-y-2 rounded-[10px] border p-3 transition-colors"
              :class="selected[roleKey(account, role)]
                ? 'border-fant-cyan/50 bg-fant-cyan/10'
                : 'border-fant-border-soft bg-[var(--tint-weak)] hover:border-fant-border'">
              <input v-model="selected[roleKey(account, role)]" type="checkbox"
                class="h-4 w-4 shrink-0 cursor-pointer accent-fant-cyan" />
              <span class="min-w-0 flex-1 break-words text-[13px] font-medium text-fant-text">{{ role.name }}</span>
            </div>
          </div>
        </GlassCard>
      </motion.div>

      <div
        class="sticky bottom-0 z-10 flex flex-wrap items-center justify-between gap-3 rounded-[14px] border border-fant-border-soft bg-[var(--surface-glass-1)] p-3 backdrop-blur-xl shadow-[var(--shadow-float)]">
        <span class="text-[13px] text-fant-text-dim">已选择 <span class="font-semibold text-fant-text">{{ selectedEntries.length }}</span> 个角色</span>
        <div class="flex items-center gap-2">
          <FantButton variant="primary" :icon="faShield" :disabled="!selectedEntries.length || busy || multiBlocked"
            @click="startSelected()">启动代理</FantButton>
        </div>
      </div>
    </div>
  </PageShell>
</template>
