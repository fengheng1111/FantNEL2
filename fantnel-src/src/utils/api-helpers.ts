import { useModal, useToast } from '@/stores/app'
import { api } from '@/api'
import router from '@/router'

export interface ApiResult<T = unknown> {
  code: number
  msg: string
  data?: T
}

export async function runApi<T = unknown>(
  call: Promise<ApiResult<T>>,
  opts: {
    mode: 'list' | 'detail' | 'op'
    successToast?: string
    manualClose?: boolean
  },
): Promise<ApiResult<T> | null> {
  const modal = useModal()
  const toast = useToast()

  let result: ApiResult<T>
  try {
    result = (await call) as ApiResult<T>
  } catch (e) {
    const msg = e instanceof Error ? e.message : '请求失败'
    if (opts.mode === 'op') {
      toast.error(msg, { manualClose: true })
    } else {
      modal.showMessage(msg, { navigateTo: 'gameaccount' })
    }
    return null
  }

  if (result.code === 1) {
    if (opts.successToast) {
      toast.success(opts.successToast, { manualClose: opts.manualClose })
    }
    return result
  }

  if (opts.mode === 'op') {
    toast.error(result.msg, { manualClose: true })
  } else {
    modal.showMessage(result.msg, { navigateTo: 'gameaccount' })
  }
  return null
}

export function goGameAccount(): void {
  router.push({ name: 'gameaccount' })
}

import { useNirvanaAccount } from '@/stores/app'

export async function refreshNirvanaAccount(): Promise<void> {
  const config = await api.getConfig()
  const account = config.code === 1 ? (config.data?.nirvana_account ?? '') : ''
  const hideAccount = config.code === 1 ? !!config.data?.hide_account : false

  // 配置中存在密钥时，再向后端确认登录状态并获取账号信息
  let loggedIn = false
  let days = 0
  let nac4399Free = 0
  let nac4399Count = 0
  if (config.code === 1 && config.data?.nirvana_token) {
    const info = await api.getNirvanaAccountInfo()
    loggedIn = info.code === 1 && !!info.data
    days = info.data?.days ?? 0
    nac4399Free = info.data?.nac4399Free ?? 0
    nac4399Count = info.data?.nac4399Count ?? 0
  }

  useNirvanaAccount().state.value = {
    account: loggedIn ? account || null : null,
    days,
    nac4399Free,
    nac4399Count,
    hideAccount,
    loaded: true,
  }
}

export function formatDate(ts: number | string): string {
  if (typeof ts === 'string') return ts
  if (!ts) return '—'
  return new Date(ts * 1000).toLocaleDateString('zh-CN', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  })
}

export function formatCount(n: number): string {
  if (n >= 10000) return `${(n / 10000).toFixed(1)}w`
  if (n >= 1000) return `${(n / 1000).toFixed(1)}k`
  return String(n)
}
