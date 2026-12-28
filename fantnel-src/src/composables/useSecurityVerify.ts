import { ref } from 'vue'
import { api } from '@/api'
import type { SecurityVerifyInfo } from '@/api/types'

/** 轮询间隔（毫秒） */
const POLL_INTERVAL = 800

export const securityVerifyState = ref<SecurityVerifyInfo | null>(null)
export const securityVerifyChecking = ref(false)

let pollTimer: number | undefined
let polling = false
let pollingRequest = false
let sessionCount = 0
// 用户已取消的验证 ID，避免取消后到登录请求结束之间再次弹出同一验证
let dismissedId = ''

async function poll(): Promise<void> {
  if (pollingRequest) return
  pollingRequest = true
  try {
    const r = await api.getSecurityVerify()
    if (r.code === 1 && r.data) {
      const next = r.data
      if (next.id === dismissedId) return
      if (securityVerifyState.value?.id !== next.id) {
        securityVerifyState.value = next
        securityVerifyChecking.value = false
      }
    }
  } catch {
    // 忽略单次轮询失败，下一轮继续
  } finally {
    pollingRequest = false
  }
}

function startPolling(): void {
  if (polling) return
  polling = true
  void poll()
  pollTimer = window.setInterval(() => void poll(), POLL_INTERVAL)
}

function stopPolling(): void {
  polling = false
  if (pollTimer !== undefined) {
    window.clearInterval(pollTimer)
    pollTimer = undefined
  }
}

/**
 * 登录请求期间开启安全验证轮询，请求结束后自动停止并关闭弹层
 * @param task 触发登录的异步任务
 * @return 登录任务结果
 */
export async function withSecurityVerify<T>(task: () => Promise<T>): Promise<T> {
  if (sessionCount === 0) {
    dismissedId = ''
  }
  sessionCount++
  startPolling()
  try {
    return await task()
  } finally {
    sessionCount = Math.max(0, sessionCount - 1)
    if (sessionCount === 0) {
      stopPolling()
      securityVerifyState.value = null
      securityVerifyChecking.value = false
      dismissedId = ''
    }
  }
}

/**
 * 用户确认已完成验证，通知后端复用同一份凭证重新检查
 */
export async function confirmSecurityVerify(): Promise<void> {
  const state = securityVerifyState.value
  if (!state || securityVerifyChecking.value) return
  securityVerifyChecking.value = true
  try {
    const r = await api.confirmSecurityVerify(state.id)
    if (r.code !== 1 || !r.data) {
      // 当前验证已失效，恢复按钮等待重新检查或登录请求结束自动关闭
      securityVerifyChecking.value = false
    }
  } catch {
    securityVerifyChecking.value = false
  }
}

/**
 * 用户取消验证，通知后端结束等待（登录请求会返回失败信息）
 */
export async function cancelSecurityVerify(): Promise<void> {
  const state = securityVerifyState.value
  if (!state) return
  dismissedId = state.id
  securityVerifyState.value = null
  securityVerifyChecking.value = false
  try {
    await api.cancelSecurityVerify(state.id)
  } catch {
    // 后端超时或已清理时忽略
  }
}
