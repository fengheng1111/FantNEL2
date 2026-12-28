<script setup lang="ts">

import { onBeforeUnmount, onMounted, provide, ref, computed } from 'vue'
import { motion, AnimatePresence } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faPlus,
  faTrash,
  faPen,
  faWindowRestore,
  faGamepad,
  faEnvelope,
  faMobile,
  faKey,
  faRightToBracket,
  faShuffle,
  faChevronDown,
  faEye,
  faEyeSlash,
} from '@fortawesome/free-solid-svg-icons'
import { GeetestCaptcha } from 'vue3-geetest'
import type { CaptchaConfig } from 'vue3-geetest'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import { api } from '@/api'
import type { GameAccount, GameAccountMode, GameAccountType } from '@/api/types'
import { useNirvanaAccount, useToast, useModal } from '@/stores/app'
import { refreshNirvanaAccount } from '@/utils/api-helpers'
import { withSecurityVerify } from '@/composables/useSecurityVerify'

const toast = useToast()
const modal = useModal()
const { state: nirvana } = useNirvanaAccount()

const accounts = ref<GameAccount[]>([])
const loading = ref(true)
// 自动刷新间隔，后台刷新不显示骨架屏
const REFRESH_INTERVAL = 5000
let refreshTimer: number | undefined

const showForm = ref(false)
const editingId = ref<string | null>(null)
const form = ref<{ name: string; account: string; type: GameAccountType; password: string; sAuth: string }>({
  name: '',
  account: '',
  type: 'com4399',
  password: '',
  sAuth: '',
})
const accountTypes: { value: GameAccountType; label: string }[] = [
  // { value: 'wpf4399', label: 'WPF4399' },
  { value: 'com4399', label: 'Com4399 [4399]' },
  { value: 'email163', label: '163Email [网易邮箱]' },
  { value: 'phone163', label: '163Phone [网易手机号]' },
  { value: 'cookie', label: 'Cookie/SAuth [登录凭证]' },
]

// 后端按 mode 分流：cookie 类型对应 mode=cookie，其余对应 mode=accounts
const formMode = computed<GameAccountMode>(() => (form.value.type === 'cookie' ? 'cookie' : 'accounts'))

const showCookieHint = computed(() => formMode.value === 'cookie')

const passwordPlaceholder = computed(() =>
  showCookieHint.value ? '{"sauth_json":"..."}' : '••••••',
)

async function loadAccounts(silent = false) {
  if (!silent) loading.value = true
  const r = await api.getGameAccounts()
  if (r.code === 1) accounts.value = r.data ?? []
  if (!silent) loading.value = false
}

// Nac4399 可用额度：复用涅槃账号状态，随机登录会消耗额度，成功后需刷新
const quotaOpen = ref(false)

function formatQuota(n: number): string {
  return Number.isFinite(n) ? n.toLocaleString('zh-CN') : '0'
}

onMounted(async () => {
  // 页面加载即预生成一次 4399 验证码
  await Promise.all([loadAccounts(), refreshNirvanaAccount(), loadCaptcha(true)])
  // 页面可见时定时静默刷新账号列表与可用额度
  refreshTimer = window.setInterval(() => {
    if (document.visibilityState !== 'visible') return
    void Promise.all([loadAccounts(true), refreshNirvanaAccount()])
  }, REFRESH_INTERVAL)
})

onBeforeUnmount(() => {
  if (refreshTimer !== undefined) {
    window.clearInterval(refreshTimer)
    refreshTimer = undefined
  }
  if (smsTimer !== undefined) {
    window.clearInterval(smsTimer)
    smsTimer = undefined
  }
})

function openAdd() {
  editingId.value = null
  form.value = { name: '', account: '', type: 'com4399', password: '', sAuth: '' }
  showForm.value = true
}

function openEdit(acc: GameAccount) {
  editingId.value = acc.id
  form.value = {
    name: acc.name,
    account: acc.account ?? '',
    type: acc.type,
    password: acc.password ?? '',
    sAuth: acc.sAuth ?? '',
  }
  showForm.value = true
}

async function submitForm() {
  const isCookie = formMode.value === 'cookie'
  // phone163 使用短信验证码登录，无需密码
  const isSms = form.value.type === 'phone163'
  if (isCookie && !form.value.sAuth) {
    toast.warning('请填写 Cookie 凭证')
    return
  }
  if (!isCookie && !isSms && !form.value.password) {
    toast.warning('请填写密码')
    return
  }
  if (!isCookie && !form.value.account) {
    toast.warning('请填写账号')
    return
  }

  const payload = {
    name: form.value.name.trim() || `F${Date.now()}`,
    mode: formMode.value,
    type: form.value.type,
    account: isCookie ? null : form.value.account,
    password: isCookie || isSms ? null : form.value.password,
    sAuth: isCookie ? form.value.sAuth : null,
  }

  const r = editingId.value !== null
    ? await api.updateGameAccount({ ...payload, id: editingId.value })
    : await api.addGameAccount(payload)
  toast.info(r.msg, { manualClose: true })

  if (r.code === 1) {
    showForm.value = false
    await loadAccounts()
  }
}

async function deleteAccount(acc: GameAccount) {
  const ok = await modal.showConfirm(`确定要删除账号「${acc.name}」吗？`, {
    title: '删除游戏账号',
  })
  if (!ok) return
  const r = await api.deleteGameAccount(acc.id)
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) await loadAccounts()
}

// ---------- 登录 ----------
// com4399 登录需要验证码：先取 session_id（c4399id），弹窗展示验证码图片（c4399），提交时一起上传
const showLogin = ref(false)
const loginAccount = ref<GameAccount | null>(null)
const loginCaptcha = ref('')
const loginSubmitting = ref(false)
const captchaSessionId = ref('')
const captchaImgUrl = ref('')
const captchaLoading = ref(false)

async function loadCaptcha(refresh = false) {
  captchaLoading.value = true
  // refresh=false 取当前验证码；refresh=true 调刷新接口生成新验证码
  const r = refresh ? await api.refreshCaptcha4399() : await api.getCaptcha4399Id()
  if (r.code !== 1) {
    captchaLoading.value = false
    toast.warning(r.msg, { manualClose: true })
    return
  }
  captchaSessionId.value = r.data
  captchaImgUrl.value = `/api/v1/captcha/c4399?t=${Date.now()}`

  // 自动识别验证码内容并填入输入框，失败不打扰用户（可手动输入）
  const c = await api.getCaptcha4399Content()
  if (c.code === 1 && c.data) {
    loginCaptcha.value = c.data
  }
}

async function openLogin(acc: GameAccount) {
  // phone163 需要先发送短信验证码，再输入验证码登录
  if (acc.type === 'phone163') {
    await openSmsLogin(acc)
    return
  }
  if (acc.type !== 'com4399') {
    if (acc.type === 'email163') {
      const ok = await modal.showConfirm(`确定要登录网易邮箱账号「${acc.name}」吗？`, {
        title: '确认登录',
      })
      if (!ok) return
    }
    // 非 com4399 无需验证码，直接登录
    const r = await withSecurityVerify(() =>
      api.loginGameAccount({ id: acc.id, session_id: null, captcha: null }),
    )
    toast.info(r.msg, { manualClose: true })
    if (r.code === 1) await loadAccounts()
    return
  }
  loginAccount.value = acc
  loginCaptcha.value = ''
  showLogin.value = true
  await loadCaptcha(true)
}

async function submitLogin() {
  const acc = loginAccount.value
  if (!acc) return
  if (!loginCaptcha.value.trim()) {
    toast.warning('请输入验证码')
    return
  }
  if (!captchaSessionId.value) {
    toast.warning('验证码未加载，请重试')
    return
  }
  loginSubmitting.value = true
  const r = await withSecurityVerify(() =>
    api.loginGameAccount({
      id: acc.id,
      session_id: captchaSessionId.value,
      captcha: loginCaptcha.value.trim(),
    }),
  )
  loginSubmitting.value = false
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) {
    showLogin.value = false
    await loadAccounts()
  } else {
    // 登录失败：清空输入并刷新验证码，方便重试
    loginCaptcha.value = ''
    await loadCaptcha(true)
  }
}

// ---------- 短信登录（phone163） ----------
// 打开弹窗后由用户点击「发送验证码」，再输入验证码完成登录
const showSmsLogin = ref(false)
const smsAccount = ref<GameAccount | null>(null)
const smsCode = ref('')
const smsSubmitting = ref(false)
const smsSending = ref(false)
const smsCountdown = ref(0)
let smsTimer: number | undefined

function stopSmsCountdown() {
  if (smsTimer !== undefined) {
    window.clearInterval(smsTimer)
    smsTimer = undefined
  }
  smsCountdown.value = 0
}

function startSmsCountdown() {
  stopSmsCountdown()
  smsCountdown.value = 60
  smsTimer = window.setInterval(() => {
    smsCountdown.value -= 1
    if (smsCountdown.value <= 0) stopSmsCountdown()
  }, 1000)
}

function openSmsLogin(acc: GameAccount) {
  smsAccount.value = acc
  smsCode.value = ''
  stopSmsCountdown()
  showSmsLogin.value = true
}

async function sendSmsCode() {
  const acc = smsAccount.value
  if (!acc || smsSending.value || smsCountdown.value > 0) return
  smsSending.value = true
  const r = await api.sendGameAccountSmsCode(acc.id)
  smsSending.value = false
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) startSmsCountdown()
}

async function submitSmsLogin() {
  const acc = smsAccount.value
  if (!acc) return
  if (!smsCode.value.trim()) {
    toast.warning('请输入短信验证码')
    return
  }
  smsSubmitting.value = true
  const r = await withSecurityVerify(() =>
    api.loginGameAccount({
      id: acc.id,
      session_id: null,
      captcha: null,
      sms_code: smsCode.value.trim(),
    }),
  )
  smsSubmitting.value = false
  toast.info(r.msg, { manualClose: true })
  if (r.code === 1) {
    showSmsLogin.value = false
    stopSmsCountdown()
    await loadAccounts()
  }
}

// ---------- UID / 账号脱敏 ----------
// 保留前 2 位与后 4 位，其余用 *** 代替，如 15685985449 → 15***5449
function maskValue(value: string): string {
  if (value.length <= 4) return '***'
  return `${value.slice(0, 2)}***${value.slice(-4)}`
}

// 分别切换 UID 与账号的隐藏状态，保存到后端账号配置
async function toggleHide(acc: GameAccount, field: 'userId' | 'account') {
  const payload = {
    hide_user_id: field === 'userId' ? !acc.hideUserId : !!acc.hideUserId,
    hide_account: field === 'account' ? !acc.hideAccount : !!acc.hideAccount,
  }
  const r = await api.setGameAccountHide(acc.id, payload)
  if (r.code !== 1) {
    toast.warning(r.msg, { manualClose: true })
    return
  }
  acc.hideUserId = payload.hide_user_id
  acc.hideAccount = payload.hide_account
}

function typeColor(t: GameAccountType): string {
  return {
    'wpf4399': 'var(--color-fant-cyan)',
    'com4399': 'var(--color-fant-violet)',
    'email163': 'var(--color-fant-emerald)',
    'phone163': 'var(--color-fant-rose)',
    'cookie': 'var(--color-fant-amber)',
  }[t]
}

function typeIcon(t: GameAccountType) {
  return {
    'wpf4399': faWindowRestore,
    'com4399': faGamepad,
    'email163': faEnvelope,
    'phone163': faMobile,
    'cookie': faKey,
  }[t]
}

function typeLabel(t: GameAccountType): string {
  return accountTypes.find((item) => item.value === t)?.label ?? t
}

// ---------- 随机登录（Nac4399 账号池） ----------
// 参考 Nac4399：先完成极验验证，再调用后端从账号池分配账号并自动登录
// 宿主页面是 http://localhost，不指定 protocol 时极验会继承 http://，在 macOS WKWebView 下会被 ATS 拦截
const captchaConfig: CaptchaConfig = {
  captchaId: 'b2c6bd2d5f630c3ebacd2e955011ca83',
  product: 'bind',
  protocol: 'https://',
}
// GeetestCaptcha 内部会 inject('geetest-config')，本页通过 prop 传入配置；提供空对象避免 inject 警告
provide('geetest-config', {})
let captchaObj: any = null
const randomLoading = ref(false)

function onCaptchaInitialized(obj: any) {
  captchaObj = obj
  obj.onSuccess(() => {
    randomLogin()
    obj.reset()
  })
}

function openRandomLogin() {
  if (randomLoading.value) return
  if (!captchaObj) {
    toast.warning('验证组件未就绪，请稍后重试')
    return
  }
  captchaObj.showCaptcha()
}

async function randomLogin() {
  const validate = captchaObj?.getValidate?.()
  if (!validate) {
    toast.warning('验证未完成，请重试')
    return
  }
  randomLoading.value = true
  const r = await api.randomLoginGameAccount(validate)
  randomLoading.value = false
  toast.info(r.msg, { manualClose: true })
  // 无论成功与否都刷新账号列表与额度
  await Promise.all([loadAccounts(), refreshNirvanaAccount()])
  // 随机分配成功：自动打开新账号的登录弹窗，待验证码自动识别完成后自动点击登录
  if (r.code !== 1 || !r.data) return
  await openLogin(r.data)
  if (showLogin.value && captchaSessionId.value && loginCaptcha.value.trim()) {
    await submitLogin()
  }
}
</script>

<template>
  <PageShell title="游戏账号" subtitle="管理本地游戏账号 · 添加 / 编辑 / 删除">
    <template #actions>
      <FantButton variant="ghost" size="sm" :icon="faShuffle" :disabled="randomLoading" @click="openRandomLogin">
        {{ randomLoading ? '登录中…' : '随机登录' }}
      </FantButton>
      <FantButton variant="primary" size="sm" :icon="faPlus" @click="openAdd">添加账号</FantButton>
    </template>

    <GlassCard v-if="nirvana.account" :hover="false" :padding="'0'" class="mb-4 overflow-hidden">
      <button type="button"
        class="flex w-full cursor-pointer flex-wrap items-center gap-2.5 border-none bg-transparent px-5 py-3.5 text-left transition-colors hover:bg-[var(--tint-weak)]"
        @click="quotaOpen = !quotaOpen">
        <FontAwesomeIcon :icon="faShuffle" class="text-fant-cyan" />
        <span class="text-[13px] font-semibold text-fant-text">Nac4399 可用额度</span>
        <span class="text-[11px] text-fant-text-mute">免费 {{ formatQuota(nirvana.nac4399Free) }} 次</span>
        <span class="text-[11px] text-fant-text-mute">剩余 {{ formatQuota(nirvana.nac4399Count) }} 次</span>
        <FontAwesomeIcon :icon="faChevronDown"
          class="ml-auto text-[10px] text-fant-text-mute transition-transform duration-200"
          :class="{ 'rotate-180': quotaOpen }" />
      </button>

      <AnimatePresence>
        <motion.div v-if="quotaOpen" class="overflow-hidden border-t border-fant-border-soft px-5 py-4"
          :initial="{ height: 0, opacity: 0 }" :animate="{ height: 'auto', opacity: 1 }"
          :exit="{ height: 0, opacity: 0 }" :transition="{ duration: 0.2 }">
          <div class="grid grid-cols-2 gap-3">
            <div class="rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] px-4 py-3">
              <div class="text-[11px] text-fant-text-mute">免费额度</div>
              <div class="mt-1 text-[18px] font-semibold text-fant-text">
                {{ formatQuota(nirvana.nac4399Free) }}<span class="ml-1 text-xs font-normal text-fant-text-mute">次</span>
              </div>
            </div>
            <div class="rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] px-4 py-3">
              <div class="text-[11px] text-fant-text-mute">剩余额度</div>
              <div class="mt-1 text-[18px] font-semibold text-fant-text">
                {{ formatQuota(nirvana.nac4399Count) }}<span class="ml-1 text-xs font-normal text-fant-text-mute">次</span>
              </div>
            </div>
          </div>
        </motion.div>
      </AnimatePresence>
    </GlassCard>

    <div v-if="loading" class="grid grid-cols-[repeat(auto-fill,minmax(280px,1fr))] gap-4">
      <GlassCard v-for="i in 3" :key="i" :padding="'20px'">
        <Skeleton width="40%" height="18px" />
        <Skeleton width="80%" height="12px" />
        <Skeleton width="60%" height="12px" />
      </GlassCard>
    </div>

    <EmptyState v-else-if="accounts.length === 0" title="还没有游戏账号" description="点击右上角「添加账号」开始" />

    <motion.div v-else class="grid grid-cols-[repeat(auto-fill,minmax(280px,1fr))] gap-4" :initial="{ opacity: 0 }"
      :animate="{ opacity: 1 }">
      <motion.div v-for="(acc, idx) in accounts" :key="acc.id" :initial="{ opacity: 0, y: 10 }"
        :animate="{ opacity: 1, y: 0 }"
        :transition="{ duration: 0.24, ease: 'easeOut', delay: idx * 0.04 }">
        <GlassCard :padding="'18px'" :accent="acc.token && acc.userId ? 'emerald' : 'none'" class="h-full"
          content-class="flex h-full flex-col">
          <div class="flex items-start gap-3">
            <div class="relative shrink-0">
              <div class="flex h-10 w-10 items-center justify-center rounded-[12px] border"
                :style="{
                  color: typeColor(acc.type),
                  borderColor: `color-mix(in srgb, ${typeColor(acc.type)} 22%, transparent)`,
                  background: `color-mix(in srgb, ${typeColor(acc.type)} 10%, transparent)`,
                }">
                <FontAwesomeIcon :icon="typeIcon(acc.type)" class="text-[15px]" />
              </div>
              <span v-if="acc.token && acc.userId"
                class="absolute -right-0.5 -top-0.5 h-2.5 w-2.5 rounded-full border-2 border-fant-panel bg-fant-emerald" />
            </div>
            <div class="min-w-0 flex-1 pt-0.5">
              <div class="truncate text-[14px] font-semibold tracking-tight text-fant-text" :title="acc.name">{{ acc.name }}</div>
              <div class="mt-1.5 flex items-center gap-2">
                <span class="rounded-[6px] px-1.5 py-0.5 text-[10px] font-medium leading-[14px]"
                  :style="{
                    color: typeColor(acc.type),
                    background: `color-mix(in srgb, ${typeColor(acc.type)} 12%, transparent)`,
                  }">{{ typeLabel(acc.type) }}</span>
                <span v-if="acc.token && acc.userId" class="flex items-center gap-1 text-[11px] font-medium text-fant-emerald">
                  <span class="h-1 w-1 rounded-full bg-fant-emerald" />已登录
                </span>
                <span v-else class="flex items-center gap-1 text-[11px] font-medium text-fant-text-mute">
                  <span class="h-1 w-1 rounded-full bg-fant-text-mute/50" />未登录
                </span>
              </div>
            </div>
          </div>
          <div v-if="acc.userId || acc.account" class="mb-3.5 mt-2.5 flex flex-wrap items-center gap-x-1.5 text-[11px] text-fant-text-mute">
            <span v-if="acc.userId" class="inline-flex items-center gap-1 font-mono">
              UID {{ acc.hideUserId ? maskValue(acc.userId) : acc.userId }}
              <button type="button" class="hide-toggle"
                :title="acc.hideUserId ? '显示 UID' : '隐藏 UID'"
                @click.stop="toggleHide(acc, 'userId')">
                <FontAwesomeIcon :icon="acc.hideUserId ? faEyeSlash : faEye" class="text-[10px]" />
              </button>
            </span>
            <span v-if="acc.userId && acc.account" class="opacity-40">·</span>
            <span v-if="acc.account" class="inline-flex items-center gap-1 font-mono">
              {{ acc.hideAccount ? maskValue(acc.account) : acc.account }}
              <button type="button" class="hide-toggle"
                :title="acc.hideAccount ? '显示账号' : '隐藏账号'"
                @click.stop="toggleHide(acc, 'account')">
                <FontAwesomeIcon :icon="acc.hideAccount ? faEyeSlash : faEye" class="text-[10px]" />
              </button>
            </span>
          </div>
          <div class="mt-auto flex items-center justify-end gap-2 border-t border-fant-border-soft pt-3">
            <FantButton variant="ghost" size="sm" :icon="faRightToBracket"
              :class="acc.token && acc.userId ? '' : 'fant-login-btn-glow'"
              @click.stop="openLogin(acc)">{{ acc.token && acc.userId ? '重新登录' : '登录' }}</FantButton>
            <FantButton variant="ghost" size="sm" :icon="faPen" @click.stop="openEdit(acc)">编辑</FantButton>
            <FantButton variant="danger" size="sm" :icon="faTrash" @click.stop="deleteAccount(acc)">删除</FantButton>
          </div>
        </GlassCard>
      </motion.div>
    </motion.div>

    <AnimatePresence>
      <motion.div v-if="showForm"
        class="fant-overlay absolute inset-0 z-[900] flex items-center justify-center p-6"
        :initial="{ opacity: 0 }" :animate="{ opacity: 1 }" :exit="{ opacity: 0, transition: { duration: 0.15, ease: 'easeIn' } }"
        @click="showForm = false">
        <motion.div
          class="fant-modal w-full max-w-[480px] p-6"
          :initial="{ scale: 0.96, opacity: 0, y: 12 }" :animate="{ scale: 1, opacity: 1, y: 0 }"
          :exit="{ scale: 0.97, opacity: 0, y: 8, transition: { duration: 0.15, ease: 'easeIn' } }"
          :transition="{ type: 'spring', stiffness: 320, damping: 26 }"
          @click.stop>
          <h3 class="m-0 mb-1.5 text-[17px] font-semibold tracking-tight text-fant-text">{{ editingId === null ? '添加账号' : '编辑账号' }}</h3>
          <div class="grid grid-cols-2 gap-3 mb-3.5">
            <label class="flex flex-col gap-1.5 text-xs font-medium text-fant-text-dim">
              <span>账号别名</span>
              <input v-model="form.name" placeholder="如：我的小号（留空自动生成）" class="fant-input" />
            </label>
            <label class="flex flex-col gap-1.5 text-xs font-medium text-fant-text-dim">
              <span>账号类型</span>
              <select v-model="form.type" class="fant-input">
                <option v-for="t in accountTypes" :key="t.value" :value="t.value">{{ t.label }}</option>
              </select>
            </label>
            <label v-if="showCookieHint" class="col-span-full flex flex-col gap-1.5 text-xs font-medium text-fant-text-dim">
              <span>Cookie 凭证（JSON 字符串）</span>
              <textarea v-model="form.sAuth" rows="3" :placeholder="passwordPlaceholder"
                class="fant-input resize-y font-mono text-xs" />
            </label>
            <label v-else class="col-span-full flex flex-col gap-1.5 text-xs font-medium text-fant-text-dim">
              <span v-if="form.type === 'com4399'">手机号 / 用户名</span>
              <input v-if="form.type === 'com4399'" v-model="form.account" placeholder="手机号 / 用户名" class="fant-input" />
              <span v-if="form.type === 'email163'">邮箱</span>
              <input v-if="form.type === 'email163'" v-model="form.account" placeholder="xxx@xx.com" class="fant-input" />
              <span v-if="form.type === 'phone163'">手机号</span>
              <input v-if="form.type === 'phone163'" v-model="form.account" placeholder="1xxxxxxxxxx" class="fant-input" />
            </label>
            <label v-if="!showCookieHint && form.type !== 'phone163'" class="col-span-full flex flex-col gap-1.5 text-xs font-medium text-fant-text-dim">
              <span>密码</span>
              <input v-model="form.password" rows="3" :placeholder="passwordPlaceholder"
                class="fant-input resize-y font-mono text-xs" />
            </label>
          </div>
          <div class="flex gap-2.5 justify-end">
            <FantButton variant="ghost" size="md" @click="showForm = false">取消</FantButton>
            <FantButton variant="primary" size="md" @click="submitForm">保存</FantButton>
          </div>
        </motion.div>
      </motion.div>
    </AnimatePresence>
    <AnimatePresence>
      <motion.div v-if="showLogin"
        class="fant-overlay absolute inset-0 z-[900] flex items-center justify-center p-6"
        :initial="{ opacity: 0 }" :animate="{ opacity: 1 }" :exit="{ opacity: 0, transition: { duration: 0.15, ease: 'easeIn' } }"
        @click="showLogin = false">
        <motion.div
          class="fant-modal w-full max-w-[380px] p-6"
          :initial="{ scale: 0.96, opacity: 0, y: 12 }" :animate="{ scale: 1, opacity: 1, y: 0 }"
          :exit="{ scale: 0.97, opacity: 0, y: 8, transition: { duration: 0.15, ease: 'easeIn' } }"
          :transition="{ type: 'spring', stiffness: 320, damping: 26 }"
          @click.stop>
          <h3 class="m-0 mb-1.5 text-[17px] font-semibold tracking-tight text-fant-text">登录账号</h3>
          <p class="m-0 mb-4 text-xs text-fant-text-mute">{{ loginAccount?.name }}</p>

          <label class="flex flex-col gap-2 text-xs font-medium text-fant-text-dim">
            <span>验证码</span>
            <div
              class="relative flex h-[50px] w-[100px] cursor-pointer items-center justify-center overflow-hidden rounded-[10px] border border-fant-border-soft bg-[var(--tint-weak)] transition-colors hover:border-fant-border"
              title="点击刷新验证码" @click="loadCaptcha(true)">
              <img v-if="captchaImgUrl" :src="captchaImgUrl" alt="验证码"
                class="h-full w-full object-contain" @load="captchaLoading = false"
                @error="captchaImgUrl = ''; captchaLoading = false" />
              <Skeleton v-else-if="captchaLoading" width="100%" height="100%" />
              <span v-else class="text-[10px] text-fant-text-mute">加载失败 · 点击重试</span>
            </div>
            <input v-model="loginCaptcha" placeholder="请输入验证码" maxlength="10"
              class="fant-input w-full" @keyup.enter="submitLogin" />
          </label>

          <div class="mt-4 flex gap-2.5 justify-end">
            <FantButton variant="ghost" size="md" @click="showLogin = false">取消</FantButton>
            <FantButton variant="primary" size="md" :disabled="loginSubmitting" @click="submitLogin">登录</FantButton>
          </div>
        </motion.div>
      </motion.div>
    </AnimatePresence>

    <AnimatePresence>
      <motion.div v-if="showSmsLogin"
        class="fant-overlay absolute inset-0 z-[900] flex items-center justify-center p-6"
        :initial="{ opacity: 0 }" :animate="{ opacity: 1 }" :exit="{ opacity: 0, transition: { duration: 0.15, ease: 'easeIn' } }"
        @click="showSmsLogin = false">
        <motion.div
          class="fant-modal w-full max-w-[380px] p-6"
          :initial="{ scale: 0.96, opacity: 0, y: 12 }" :animate="{ scale: 1, opacity: 1, y: 0 }"
          :exit="{ scale: 0.97, opacity: 0, y: 8, transition: { duration: 0.15, ease: 'easeIn' } }"
          :transition="{ type: 'spring', stiffness: 320, damping: 26 }"
          @click.stop>
          <h3 class="m-0 mb-1.5 text-[17px] font-semibold tracking-tight text-fant-text">短信验证登录</h3>
          <p class="m-0 mb-4 text-xs text-fant-text-mute">{{ smsAccount?.name }}</p>

          <label class="flex flex-col gap-2 text-xs font-medium text-fant-text-dim">
            <span>短信验证码</span>
            <div class="flex gap-2">
              <input v-model="smsCode" placeholder="请输入短信验证码" maxlength="6"
                class="fant-input w-full" @keyup.enter="submitSmsLogin" />
              <FantButton variant="ghost" size="md" class="shrink-0"
                :disabled="smsSending || smsCountdown > 0" @click="sendSmsCode">
                {{ smsCountdown > 0 ? smsCountdown + 's' : (smsSending ? '发送中…' : '发送验证码') }}
              </FantButton>
            </div>
            <span class="text-[11px] text-fant-text-mute">点击「发送验证码」获取账号绑定手机号的短信验证码</span>
          </label>

          <div class="mt-4 flex gap-2.5 justify-end">
            <FantButton variant="ghost" size="md" @click="showSmsLogin = false">取消</FantButton>
            <FantButton variant="primary" size="md" :disabled="smsSubmitting" @click="submitSmsLogin">登录</FantButton>
          </div>
        </motion.div>
      </motion.div>
    </AnimatePresence>

    <GeetestCaptcha :config="captchaConfig" @initialized="onCaptchaInitialized" />
  </PageShell>
</template>

<style scoped>
/* UID / 账号脱敏切换按钮 */
.hide-toggle {
  display: inline-flex;
  align-items: center;
  border: none;
  background: transparent;
  padding: 0;
  cursor: pointer;
  color: var(--color-fant-text-mute);
  transition: color 0.18s;
}

.hide-toggle:hover {
  color: var(--color-fant-cyan);
}

/* 未登录账号的登录按钮高亮：柔和青色 tint */
.fant-login-btn-glow {
  color: var(--color-fant-cyan);
  border-color: color-mix(in srgb, var(--color-fant-cyan) 28%, transparent);
  background: color-mix(in srgb, var(--color-fant-cyan) 10%, transparent);
}

.fant-login-btn-glow:hover {
  border-color: color-mix(in srgb, var(--color-fant-cyan) 40%, transparent);
  background: color-mix(in srgb, var(--color-fant-cyan) 15%, transparent);
}
</style>
