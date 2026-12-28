<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faCrown, faHourglassHalf, faRightFromBracket, faRightToBracket, faEye, faEyeSlash, faExternalLink } from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import { api } from '@/api'
import { useNirvanaAccount, useToast, useModal } from '@/stores/app'
import { refreshNirvanaAccount } from '@/utils/api-helpers'

const router = useRouter()
const toast = useToast()
const modal = useModal()
const { state } = useNirvanaAccount()

const loading = ref(true)

async function load() {
  loading.value = true
  await refreshNirvanaAccount()
  loading.value = false
}

onMounted(load)

async function logout() {
  const ok = await modal.showConfirm('确定要登出涅槃账号吗？', { title: '登出账号' })
  if (!ok) return
  // 后端无独立登出接口，清空配置中的账号与密钥即可
  const [clearAccount, clearToken] = await Promise.all([
    api.setConfig('nirvana_account', ''),
    api.setConfig('nirvana_token', ''),
  ])
  if (clearAccount.code === 1 && clearToken.code === 1) {
    await refreshNirvanaAccount()
    toast.success('已登出涅槃账号')
    router.push({ name: 'home' })
  } else {
    toast.error(clearAccount.msg || clearToken.msg || '登出失败', { manualClose: true })
  }
}

async function toggleHide() {
  if (!state.value.account) return
  const next = !state.value.hideAccount
  const r = await api.setConfig('hide_account', next)
  if (r.code === 1) {
    await refreshNirvanaAccount()
    toast.success('已保存')
  } else {
    toast.error(r.msg, { manualClose: true })
  }
}

function openLogin() {
  router.push({ name: 'login-embedded', query: { redirect: '/user' } })
}

function formatNumber(n: number): string {
  return Number.isFinite(n) ? n.toLocaleString('zh-CN') : '0'
}
</script>

<template>
  <PageShell title="涅槃用户页" subtitle="账号信息 · 登出 · 隐藏账号">
    <div v-if="loading">
      <GlassCard :padding="'32px'">
        <div class="flex flex-col gap-3">
          <Skeleton width="40%" height="24px" rounded="8px" />
          <Skeleton width="60%" height="14px" rounded="6px" />
        </div>
      </GlassCard>
    </div>

    <EmptyState
      v-else-if="!state.account"
      :icon="faCrown"
      title="尚未登录涅槃账号"
      description="登录后可查看订阅天数并管理账号"
    >
      <FantButton class="mt-4" size="md" :icon="faRightToBracket" @click="openLogin">
        前往登录
      </FantButton>
    </EmptyState>

    <motion.div
      v-else
      :initial="{ opacity: 0, y: 16 }"
      :animate="{ opacity: 1, y: 0 }"
      :transition="{ type: 'spring', stiffness: 240, damping: 24 }"
      class="user-layout grid grid-cols-[1.5fr_1fr] items-start gap-6"
    >
      <GlassCard :padding="'32px'" accent="violet" class="flex flex-col gap-7">
        <div class="flex items-center gap-5">
          <div class="flex h-[68px] w-[68px] shrink-0 items-center justify-center rounded-[18px] border border-fant-violet/15 bg-gradient-to-br from-fant-violet/15 to-fant-cyan/10 text-fant-violet">
            <FontAwesomeIcon :icon="faCrown" size="2x" />
          </div>
          <div class="min-w-0">
            <h2 class="m-0 truncate text-[24px] font-bold tracking-tight text-fant-text" :title="state.account">{{ state.account }}</h2>
            <span class="fant-badge mt-2 gap-1.5 bg-fant-amber/12 px-2.5 py-1 text-fant-amber">
              <FontAwesomeIcon :icon="faHourglassHalf" />
              剩余 {{ state.days }} 天
            </span>
          </div>
        </div>

        <div class="grid grid-cols-2 gap-3.5 max-md:gap-2">
          <div class="rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] p-4 max-md:p-2.5">
            <div class="text-[11px] text-fant-text-mute max-md:text-[10px]">Nac4399 免费次数</div>
            <div class="mt-2 text-[22px] font-bold leading-none text-fant-violet max-md:text-lg">{{ formatNumber(state.nac4399Free) }}</div>
          </div>
          <div class="rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] p-4 max-md:p-2.5">
            <div class="text-[11px] text-fant-text-mute max-md:text-[10px]">Nac4399 剩余次数</div>
            <div class="mt-2 text-[22px] font-bold leading-none text-fant-amber max-md:text-lg">{{ formatNumber(state.nac4399Count) }}</div>
          </div>
        </div>

        <div class="flex flex-col gap-3">
          <button class="action-row flex w-full cursor-pointer items-center gap-4 rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] p-4 text-left font-inherit transition-[background-color,border-color] duration-200 hover:border-fant-border hover:bg-[var(--tint)]" @click="toggleHide">
            <div class="flex h-10 w-10 shrink-0 items-center justify-center rounded-[10px] bg-fant-cyan/10 text-fant-cyan">
              <FontAwesomeIcon :icon="state.hideAccount ? faEyeSlash : faEye" />
            </div>
            <div class="min-w-0 flex-1">
              <div class="text-[13px] font-medium text-fant-text">{{ state.hideAccount ? '已隐藏账号' : '显示账号' }}</div>
              <div class="mt-1 text-[11px] text-fant-text-mute">控制账号名是否在导航栏脱敏显示</div>
            </div>
            <span class="fant-badge px-2 text-[10px] font-semibold" :class="state.hideAccount ? 'bg-fant-emerald/12 text-fant-emerald' : 'bg-[var(--tint-strong)] text-fant-text-mute'">
              {{ state.hideAccount ? 'ON' : 'OFF' }}
            </span>
          </button>

          <FantButton variant="danger" size="md" :icon="faRightFromBracket" block @click="logout">
            登出涅槃账号
          </FantButton>
        </div>
      </GlassCard>

      <GlassCard :padding="'28px'" class="flex flex-col gap-3">
        <h3 class="m-0 text-[13px] font-semibold text-fant-text">购买更多天数</h3>
        <p class="m-0 text-[13px] leading-relaxed text-fant-text-dim">购买更多天数请前往
          <a fu_href="https://npyyds.top/shop/" class="inline-flex items-center gap-1 font-medium text-fant-cyan no-underline hover:underline">
            涅槃科技 <FontAwesomeIcon :icon="faExternalLink" class="text-[11px]" />
          </a>
          进行购买
        </p>
      </GlassCard>
    </motion.div>
  </PageShell>
</template>

<style scoped>
@media (max-width: 768px) {
  .user-layout {
    grid-template-columns: 1fr !important;
  }
}
</style>
