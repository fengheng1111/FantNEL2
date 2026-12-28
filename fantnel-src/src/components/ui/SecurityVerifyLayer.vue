<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { AnimatePresence, motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faArrowUpRightFromSquare, faLock } from '@fortawesome/free-solid-svg-icons'
import QrcodeVue from 'qrcode.vue'
import { api } from '@/api'
import { useToast } from '@/stores/app'
import {
  cancelSecurityVerify,
  confirmSecurityVerify,
  securityVerifyChecking,
  securityVerifyState,
} from '@/composables/useSecurityVerify'

const toast = useToast()
const openingPage = ref(false)

/**
 * 从消息 HTML 中提取 <ntsdk> 的 sms: 链接，用于生成扫码短信二维码
 */
function extractSmsHref(message: string): string | null {
  if (!message.trim()) return null
  const template = document.createElement('template')
  template.innerHTML = message
  const href = template.content.querySelector('ntsdk[href]')?.getAttribute('href')?.trim()
  return href && /^sms:/i.test(href) ? href : null
}

const smsHref = computed(() => extractSmsHref(securityVerifyState.value?.message ?? ''))
const isMgb = computed(() => securityVerifyState.value?.kind === 'mgb')
const fallbackMessage = '网易 SDK 要求完成账号安全验证，请按提示完成操作后重新检查。'

async function openVerifyPage(): Promise<void> {
  const url = securityVerifyState.value?.url
  if (!url || openingPage.value) return
  openingPage.value = true
  try {
    const r = await api.openHref(url)
    if (r.code !== 1) {
      toast.error(r.msg || '打开验证页面失败', { manualClose: true })
    }
  } finally {
    openingPage.value = false
  }
}

function onKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape' && securityVerifyState.value) {
    void cancelSecurityVerify()
  }
}

onMounted(() => window.addEventListener('keydown', onKeydown))
onBeforeUnmount(() => window.removeEventListener('keydown', onKeydown))
</script>

<template>
  <Teleport to="body">
    <AnimatePresence>
      <motion.div
        v-if="securityVerifyState"
        key="security-verify"
        class="fant-overlay fixed inset-0 z-[1200] flex items-center justify-center p-6"
        :initial="{ opacity: 0 }"
        :animate="{ opacity: 1 }"
        :exit="{ opacity: 0 }"
        :transition="{ duration: 0.16 }"
      >
        <motion.div
          class="fant-modal max-h-[90vh] w-full max-w-[480px] overflow-y-auto p-6"
          :initial="{ opacity: 0, scale: 0.94, y: 18 }"
          :animate="{ opacity: 1, scale: 1, y: 0 }"
          :exit="{ opacity: 0, scale: 0.94, y: 18 }"
          :transition="{ type: 'spring', stiffness: 320, damping: 28 }"
          @click.stop
        >
          <div class="mb-4 flex items-center gap-3.5">
            <div
              class="flex h-11 w-11 shrink-0 items-center justify-center rounded-[12px] bg-fant-amber/10 text-[16px] text-fant-amber"
            >
              <FontAwesomeIcon :icon="faLock" />
            </div>
            <div class="min-w-0">
              <h3 class="m-0 text-[16px] font-semibold tracking-tight text-fant-text">网易账号安全验证</h3>
              <p class="m-0 mt-0.5 text-xs text-fant-text-mute">
                {{ isMgb ? '完成手机短信验证后，请回到此处重新检查' : '完成验证页面操作后，请回到此处重新检查' }}
              </p>
            </div>
          </div>

          <div
            v-if="isMgb"
            class="sv-message text-[13px] leading-relaxed text-fant-text-dim selectable"
            v-html="securityVerifyState.message?.trim() ? securityVerifyState.message : fallbackMessage"
          ></div>

          <div v-else class="flex flex-col gap-3">
            <p class="m-0 text-[13px] leading-relaxed text-fant-text-dim">
              {{ securityVerifyState.message?.trim() || fallbackMessage }}
            </p>
            <div
              v-if="securityVerifyState.url"
              class="flex flex-col gap-2.5 rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] p-3"
            >
              <div class="break-all font-mono text-[11px] leading-relaxed text-fant-text-mute selectable">
                {{ securityVerifyState.url }}
              </div>
              <button
                type="button"
                class="flex h-9 w-full cursor-pointer items-center justify-center gap-2 rounded-[10px] border border-fant-border-soft bg-fant-panel px-3 text-xs font-medium text-fant-text shadow-[0_1px_2px_rgba(0,0,0,0.04)] transition-colors hover:bg-[var(--tint)] disabled:cursor-not-allowed disabled:opacity-60"
                :disabled="openingPage"
                @click="openVerifyPage"
              >
                <FontAwesomeIcon :icon="faArrowUpRightFromSquare" />
                <span>{{ openingPage ? '正在打开…' : '打开验证页面' }}</span>
              </button>
            </div>
          </div>

          <div
            v-if="smsHref"
            class="mt-4 flex flex-col items-center gap-3 rounded-[12px] border border-fant-border-soft bg-[var(--tint-weak)] p-4 sm:flex-row sm:items-center"
          >
            <div class="flex-none rounded-[10px] border border-fant-border-soft bg-white p-2.5">
              <QrcodeVue
                :value="smsHref"
                :size="128"
                level="M"
                render-as="svg"
                foreground="#1d1d1f"
                background="#ffffff"
              />
            </div>
            <div class="min-w-0 text-center sm:text-left">
              <div class="text-[13px] font-medium text-fant-text">手机扫码发送短信</div>
              <p class="m-0 mt-1 text-xs leading-relaxed text-fant-text-mute">
                使用手机扫描二维码，会自动填入短信接收号码和内容，确认发送并完成验证后点击“我已完成，重新检查”。
              </p>
            </div>
          </div>

          <div class="mt-5 flex justify-end gap-2.5">
            <button
              type="button"
              class="h-9.5 cursor-pointer rounded-[10px] border border-fant-border-soft bg-fant-panel px-4 text-[13px] font-medium text-fant-text transition-colors hover:bg-[var(--tint)] active:scale-[0.98]"
              @click="cancelSecurityVerify()"
            >
              取消
            </button>
            <button
              type="button"
              class="h-9.5 cursor-pointer rounded-[10px] border border-transparent bg-fant-cyan px-4 text-[13px] font-medium text-fant-on-accent shadow-[0_2px_10px_color-mix(in_srgb,var(--color-fant-cyan)_26%,transparent)] transition-all hover:brightness-105 active:scale-[0.98] disabled:cursor-default disabled:opacity-60"
              :disabled="securityVerifyChecking"
              @click="confirmSecurityVerify()"
            >
              {{ securityVerifyChecking ? '正在检查…' : '我已完成，重新检查' }}
            </button>
          </div>
        </motion.div>
      </motion.div>
    </AnimatePresence>
  </Teleport>
</template>

<style scoped>
.sv-message :deep(ntsdk) {
  margin: 0 0.15rem;
}

.sv-message {
  white-space: pre-wrap;
  word-break: break-word;
}
</style>
