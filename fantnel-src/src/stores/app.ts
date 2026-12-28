import { reactive, ref } from 'vue'

export type ToastKind = 'info' | 'success' | 'warning' | 'error'

export interface Toast {
  id: number
  kind: ToastKind
  message: string
  manualClose: boolean
  createdAt: number
}

const toasts = ref<Toast[]>([])
let toastIdSeq = 1

function pushToast(
  message: string,
  opts: { kind?: ToastKind; manualClose?: boolean; duration?: number } = {},
): number {
  const id = toastIdSeq++
  const toast: Toast = {
    id,
    kind: opts.kind ?? 'info',
    message,
    manualClose: opts.manualClose ?? false,
    createdAt: Date.now(),
  }
  toasts.value.push(toast)

  // 所有 toast 均定时，默认 4 秒后自动关闭（manualClose 仅控制是否显示关闭按钮）
  const duration = opts.duration ?? 4000
  setTimeout(() => dismissToast(id), duration)
  return id
}

function dismissToast(id: number): void {
  const idx = toasts.value.findIndex((t) => t.id === id)
  if (idx >= 0) toasts.value.splice(idx, 1)
}

export function useToast() {
  return {
    toasts,
    pushToast,
    dismissToast,
    success: (m: string, opts?: { manualClose?: boolean }) =>
      pushToast(m, { ...opts, kind: 'success' }),
    info: (m: string, opts?: { manualClose?: boolean }) =>
      pushToast(m, { ...opts, kind: 'info' }),
    warning: (m: string, opts?: { manualClose?: boolean }) =>
      pushToast(m, { ...opts, kind: 'warning' }),
    error: (m: string, opts?: { manualClose?: boolean }) =>
      pushToast(m, { ...opts, kind: 'error' }),
  }
}

export interface ModalButton {
  label: string
  variant?: 'primary' | 'ghost' | 'danger'
  action?: 'close' | 'navigate'
  navigateTo?: string
  onClick?: () => void
}

export interface ModalState {
  id: number
  title: string
  message: string
  buttons: ModalButton[]
  variant: 'message' | 'confirm' | 'error'
}

const modals = ref<ModalState[]>([])
let modalIdSeq = 1

function showMessage(
  message: string,
  opts: { title?: string; navigateTo?: string } = {},
): number {
  const id = modalIdSeq++
  modals.value.push({
    id,
    title: opts.title ?? '消息',
    message,
    variant: 'message',
    buttons: [
      {
        label: '确定',
        variant: 'primary',
        action: opts.navigateTo ? 'navigate' : 'close',
        navigateTo: opts.navigateTo,
      },
    ],
  })
  return id
}

function showConfirm(
  message: string,
  opts: { title?: string; confirmText?: string; cancelText?: string; singleButton?: boolean } = {},
): Promise<boolean> {
  return new Promise((resolve) => {
    const id = modalIdSeq++
    const handle = (result: boolean) => {
      const idx = modals.value.findIndex((m) => m.id === id)
      if (idx >= 0) modals.value.splice(idx, 1)
      resolve(result)
    }
    const buttons: ModalButton[] = []
    if (!opts.singleButton) {
      buttons.push({ label: opts.cancelText ?? '取消', variant: 'ghost', onClick: () => handle(false) })
    }
    buttons.push({ label: opts.confirmText ?? '确认', variant: 'primary', onClick: () => handle(true) })
    modals.value.push({
      id,
      title: opts.title ?? '确认操作',
      message,
      variant: 'confirm',
      buttons,
    })
  })
}

function showError(message: string, opts: { title?: string } = {}): number {
  const id = modalIdSeq++
  modals.value.push({
    id,
    title: opts.title ?? '错误',
    message,
    variant: 'error',
    buttons: [{ label: '关闭', variant: 'danger', action: 'close' }],
  })
  return id
}

function dismissModal(id: number): void {
  const idx = modals.value.findIndex((m) => m.id === id)
  if (idx >= 0) modals.value.splice(idx, 1)
}

export function useModal() {
  return { modals, showMessage, showConfirm, showError, dismissModal }
}

export const nirvanaAccountState = ref<{
  account: string | null
  days: number
  nac4399Free: number
  nac4399Count: number
  hideAccount: boolean
  loaded: boolean
}>({
  account: null,
  days: 0,
  nac4399Free: 0,
  nac4399Count: 0,
  hideAccount: false,
  loaded: false,
})

export function useNirvanaAccount() {
  return { state: nirvanaAccountState }
}

// 记住最近进入的网络服详情 ID：只有详情页点击「返回」才清除
const NET_SERVER_LAST_ID_KEY = 'fantnel:netserver-last-id'

function readRememberedNetServerId(): string {
  try {
    return window.localStorage.getItem(NET_SERVER_LAST_ID_KEY) ?? ''
  } catch {
    return ''
  }
}

export const lastNetServerId = ref(readRememberedNetServerId())

export function rememberNetServerId(id: string): void {
  lastNetServerId.value = id
  try {
    window.localStorage.setItem(NET_SERVER_LAST_ID_KEY, id)
  } catch {
    // localStorage 不可用时仅保留内存态
  }
}

export function clearRememberedNetServerId(): void {
  lastNetServerId.value = ''
  try {
    window.localStorage.removeItem(NET_SERVER_LAST_ID_KEY)
  } catch {
    // ignored
  }
  // 服务器 ID 清除后，子页面记录也一并清除，避免恢复到无效页面
  clearRememberedNetServerLocation()
}

// 记住最近访问的网络服子页面：从其他页面点击「网络服」时恢复到该页面
const NET_SERVER_LAST_LOCATION_KEY = 'fantnel:netserver-last-location'

export interface NetServerLocation {
  name: string
  params: Record<string, string>
  query: Record<string, string>
}

function readRememberedNetServerLocation(): NetServerLocation | null {
  try {
    const raw = window.localStorage.getItem(NET_SERVER_LAST_LOCATION_KEY)
    if (!raw) return null
    const parsed = JSON.parse(raw) as Partial<NetServerLocation> | null
    if (
      !parsed ||
      typeof parsed.name !== 'string' ||
      typeof parsed.params !== 'object' ||
      parsed.params === null ||
      typeof parsed.query !== 'object' ||
      parsed.query === null
    ) {
      return null
    }
    return {
      name: parsed.name,
      params: parsed.params as Record<string, string>,
      query: parsed.query as Record<string, string>,
    }
  } catch {
    return null
  }
}

export const lastNetServerLocation = ref<NetServerLocation | null>(readRememberedNetServerLocation())

export function rememberNetServerLocation(location: NetServerLocation): void {
  lastNetServerLocation.value = location
  try {
    window.localStorage.setItem(NET_SERVER_LAST_LOCATION_KEY, JSON.stringify(location))
  } catch {
    // localStorage 不可用时仅保留内存态
  }
}

export function clearRememberedNetServerLocation(): void {
  lastNetServerLocation.value = null
  try {
    window.localStorage.removeItem(NET_SERVER_LAST_LOCATION_KEY)
  } catch {
    // ignored
  }
}

// 记住最近进入的租赁服详情 ID：只有详情页点击「返回」才清除
const RENTAL_SERVER_LAST_ID_KEY = 'fantnel:rentalserver-last-id'

function readRememberedRentalServerId(): string {
  try {
    return window.localStorage.getItem(RENTAL_SERVER_LAST_ID_KEY) ?? ''
  } catch {
    return ''
  }
}

export const lastRentalServerId = ref(readRememberedRentalServerId())

export function rememberRentalServerId(id: string): void {
  lastRentalServerId.value = id
  try {
    window.localStorage.setItem(RENTAL_SERVER_LAST_ID_KEY, id)
  } catch {
    // localStorage 不可用时仅保留内存态
  }
}

export function clearRememberedRentalServerId(): void {
  lastRentalServerId.value = ''
  try {
    window.localStorage.removeItem(RENTAL_SERVER_LAST_ID_KEY)
  } catch {
    // ignored
  }
  // 服务器 ID 清除后，子页面记录也一并清除，避免恢复到无效页面
  clearRememberedRentalServerLocation()
}

// 记住最近访问的租赁服子页面：从其他页面点击「租赁服」时恢复到该页面
const RENTAL_SERVER_LAST_LOCATION_KEY = 'fantnel:rentalserver-last-location'

function readRememberedRentalServerLocation(): NetServerLocation | null {
  try {
    const raw = window.localStorage.getItem(RENTAL_SERVER_LAST_LOCATION_KEY)
    if (!raw) return null
    const parsed = JSON.parse(raw) as Partial<NetServerLocation> | null
    if (
      !parsed ||
      typeof parsed.name !== 'string' ||
      typeof parsed.params !== 'object' ||
      parsed.params === null ||
      typeof parsed.query !== 'object' ||
      parsed.query === null
    ) {
      return null
    }
    return {
      name: parsed.name,
      params: parsed.params as Record<string, string>,
      query: parsed.query as Record<string, string>,
    }
  } catch {
    return null
  }
}

export const lastRentalServerLocation = ref<NetServerLocation | null>(
  readRememberedRentalServerLocation(),
)

export function rememberRentalServerLocation(location: NetServerLocation): void {
  lastRentalServerLocation.value = location
  try {
    window.localStorage.setItem(RENTAL_SERVER_LAST_LOCATION_KEY, JSON.stringify(location))
  } catch {
    // localStorage 不可用时仅保留内存态
  }
}

export function clearRememberedRentalServerLocation(): void {
  lastRentalServerLocation.value = null
  try {
    window.localStorage.removeItem(RENTAL_SERVER_LAST_LOCATION_KEY)
  } catch {
    // ignored
  }
}

// 记住最近进入的插件商城详情 ID：从其它页面点击「插件商城」时恢复到该详情
const PLUGIN_STORE_LAST_ID_KEY = 'fantnel:plugin-store-last-id'

function readRememberedPluginStoreId(): string {
  try {
    return window.localStorage.getItem(PLUGIN_STORE_LAST_ID_KEY) ?? ''
  } catch {
    return ''
  }
}

export const lastPluginStoreId = ref(readRememberedPluginStoreId())

export function rememberPluginStoreId(id: string): void {
  lastPluginStoreId.value = id
  try {
    window.localStorage.setItem(PLUGIN_STORE_LAST_ID_KEY, id)
  } catch {
    // localStorage 不可用时仅保留内存态
  }
}

export function clearRememberedPluginStoreId(): void {
  lastPluginStoreId.value = ''
  try {
    window.localStorage.removeItem(PLUGIN_STORE_LAST_ID_KEY)
  } catch {
    // ignored
  }
}

export const bootState = reactive({
  themeLoaded: false,
  windowModeReady: false,
})

export const sidebarOpen = ref(false)
