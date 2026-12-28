<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faCircleInfo, faEye, faEyeSlash, faForward, faRightToBracket, faShieldHalved } from '@fortawesome/free-solid-svg-icons'
import GlassCard from '@/components/ui/GlassCard.vue'
import FantButton from '@/components/ui/FantButton.vue'
import ShopTag from '@/components/layout/ShopTag.vue'
import { api } from '@/api'
import { useNirvanaAccount, useToast } from '@/stores/app'
import { refreshNirvanaAccount } from '@/utils/api-helpers'
import { brand } from '@/utils/nav'

const router = useRouter()
const route = useRoute()
const toast = useToast()
const { state } = useNirvanaAccount()

const account = ref('')
const password = ref('')
const showPassword = ref(false)
const submitting = ref(false)
const error = ref('')

// 记住账号：仅本地保存账号用于登录页自动填充，不保存密码
const REMEMBERED_ACCOUNT_KEY = 'fantnel:login-remembered-account'
const rememberAccount = ref(false)

function readRememberedAccount(): string {
  try {
    return window.localStorage.getItem(REMEMBERED_ACCOUNT_KEY) ?? ''
  } catch {
    return ''
  }
}

function saveRememberedAccount(acc: string): void {
  try {
    window.localStorage.setItem(REMEMBERED_ACCOUNT_KEY, acc)
  } catch {
    // localStorage 不可用时忽略
  }
}

function clearRememberedAccount(): void {
  try {
    window.localStorage.removeItem(REMEMBERED_ACCOUNT_KEY)
  } catch {
    // ignored
  }
}

// 点击信息图标切换提示，桌面端与安卓等触屏设备交互一致
const showRememberTip = ref(false)
const rememberTipTrigger = ref<HTMLElement | null>(null)

function toggleRememberTip(): void {
  showRememberTip.value = !showRememberTip.value
}

function onDocumentPointerDown(e: PointerEvent): void {
  if (!showRememberTip.value) return
  const trigger = rememberTipTrigger.value
  if (trigger && !trigger.contains(e.target as Node)) {
    showRememberTip.value = false
  }
}

const redirectTarget = computed(() => {
  const r = route.query.redirect
  if (typeof r === 'string' && r && !r.startsWith('/login')) return r
  return null
})

onMounted(() => {
  document.addEventListener('pointerdown', onDocumentPointerDown)
  if (state.value.account) {
    router.replace(redirectTarget.value ?? { name: 'user' })
    return
  }
  const remembered = readRememberedAccount()
  if (remembered) {
    account.value = remembered
    rememberAccount.value = true
  }
})

onBeforeUnmount(() => {
  document.removeEventListener('pointerdown', onDocumentPointerDown)
})

async function submit() {
  if (submitting.value) return
  error.value = ''

  const acc = account.value.trim()
  if (!acc) {
    error.value = '请输入涅槃账号'
    return
  }
  if (!password.value) {
    error.value = '请输入密码'
    return
  }

  submitting.value = true
  try {
    const r = await api.loginNirvana({ account: acc, password: password.value })
    if (r.code !== 1) {
      error.value = r.msg || '登录失败，请检查账号与密码'
      return
    }
    const token = r.data?.token
    if (!token) {
      error.value = '登录响应缺少 token'
      return
    }

    // 后端登录信息从配置读取，登录成功后持久化账号与密钥
    const [saveAccount, saveToken] = await Promise.all([
      api.setConfig('nirvana_account', acc),
      api.setConfig('nirvana_token', token),
    ])
    if (saveAccount.code !== 1 || saveToken.code !== 1) {
      error.value = saveAccount.msg || saveToken.msg || '保存登录信息失败'
      return
    }

    if (rememberAccount.value) {
      saveRememberedAccount(acc)
    } else {
      clearRememberedAccount()
    }

    await refreshNirvanaAccount()
    toast.success(r.msg || '登录成功')
    router.replace(redirectTarget.value ?? { name: 'user' })
  } finally {
    submitting.value = false
  }
}

function skip() {
  router.replace(redirectTarget.value ?? { name: 'home' })
}
</script>

<template>
  <div class="relative flex h-full w-full items-center justify-center overflow-y-auto overflow-x-hidden px-5 py-10 max-md:py-16">
    <motion.div class="relative w-full max-w-[392px]"
      :initial="{ opacity: 0, y: 14, scale: 0.985 }" :animate="{ opacity: 1, y: 0, scale: 1 }"
      :transition="{ type: 'spring', stiffness: 260, damping: 28 }">
      <div class="mb-7 flex flex-col items-center gap-3.5 text-center">
        <div
          class="brand-mark flex h-14 w-14 items-center justify-center rounded-[17px] text-xl shadow-[0_8px_24px_rgba(10,132,255,0.3)]">
          <FontAwesomeIcon :icon="brand.icon" />
        </div>
        <div>
          <h1 class="m-0 text-[24px] font-bold tracking-tight text-fant-text">登录涅槃账号</h1>
          <p class="mt-1.5 text-[13px] text-fant-text-mute">登录后可查看订阅天数并管理账号</p>
        </div>
      </div>

      <GlassCard :hover="false" :padding="'26px'" accent="cyan">
        <div class="flex flex-col gap-4">
          <label class="flex flex-col gap-1.5 text-xs font-medium text-fant-text-dim">
            <span>涅槃账号</span>
            <input v-model="account" class="fant-input h-11" placeholder="请输入账号" autocomplete="username"
              :disabled="submitting" autofocus>
          </label>

          <label class="flex flex-col gap-1.5 text-xs font-medium text-fant-text-dim">
            <span>密码</span>
            <div class="relative">
              <input v-model="password" :type="showPassword ? 'text' : 'password'" class="fant-input h-11 pr-10"
                placeholder="请输入密码" autocomplete="current-password" :disabled="submitting"
                @keyup.enter="submit">
              <button type="button" class="login-eye" :aria-label="showPassword ? '隐藏密码' : '显示密码'"
                @click="showPassword = !showPassword">
                <FontAwesomeIcon :icon="showPassword ? faEyeSlash : faEye" />
              </button>
            </div>
          </label>

          <div class="flex flex-col gap-1.5">
            <div class="flex items-center gap-1.5">
              <label class="flex w-fit cursor-pointer select-none items-center gap-2 text-xs text-fant-text-dim">
                <input v-model="rememberAccount" type="checkbox" class="h-3.5 w-3.5 accent-fant-cyan" :disabled="submitting">
                <span>记住账号</span>
              </label>
              <button
                ref="rememberTipTrigger"
                type="button"
                class="inline-flex cursor-pointer items-center justify-center border-none bg-transparent p-1 text-xs text-fant-text-mute transition-colors duration-150 hover:text-fant-cyan"
                aria-label="记住账号说明"
                :aria-expanded="showRememberTip"
                @click="toggleRememberTip">
                <FontAwesomeIcon :icon="faCircleInfo" />
              </button>
            </div>
            <Transition name="tip">
              <p v-if="showRememberTip" role="tooltip" class="m-0 text-[11px] leading-relaxed text-fant-text-mute">
                该功能仅记录账号，下次登陆无需输入账号。
              </p>
            </Transition>
          </div>

          <motion.p v-if="error" class="m-0 flex items-start gap-2 rounded-[10px] border border-fant-rose/20 bg-fant-rose/10 px-3 py-2.5 text-xs leading-relaxed text-fant-rose"
            :initial="{ opacity: 0, y: -4 }" :animate="{ opacity: 1, y: 0 }">
            <FontAwesomeIcon :icon="faShieldHalved" class="mt-0.5 shrink-0" />
            <span>{{ error }}</span>
          </motion.p>

          <FantButton variant="primary" size="lg" block :icon="faRightToBracket" :disabled="submitting"
            @click="submit">
            {{ submitting ? '登录中…' : '登录' }}
          </FantButton>
        </div>
      </GlassCard>

      <ShopTag class="mt-3.5" />

      <div class="mt-6 flex items-center justify-between text-xs text-fant-text-mute">
        <button
          class="inline-flex cursor-pointer items-center gap-1.5 border-none bg-transparent p-0 font-inherit text-xs text-fant-text-dim transition-colors duration-150 hover:text-fant-text"
          @click="skip">
          <FontAwesomeIcon :icon="faForward" />
          <span>跳过登录</span>
        </button>
        <span>{{ brand.name }} · {{ brand.tagline }}</span>
      </div>
    </motion.div>
  </div>
</template>

<style scoped>
.login-eye {
  position: absolute;
  top: 50%;
  right: 10px;
  transform: translateY(-50%);
  display: flex;
  align-items: center;
  justify-content: center;
  width: 28px;
  height: 28px;
  padding: 0;
  border: none;
  border-radius: 8px;
  background: transparent;
  color: var(--color-fant-text-mute);
  cursor: pointer;
  transition: color 0.15s, background 0.15s;
}

.login-eye:hover {
  color: var(--color-fant-text);
  background: var(--tint);
}

.tip-enter-active,
.tip-leave-active {
  transition: opacity 0.15s, transform 0.15s;
}

.tip-enter-from,
.tip-leave-to {
  opacity: 0;
  transform: translateY(-2px);
}
</style>
