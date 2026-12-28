import useClipboard from 'vue-clipboard3'
import { api } from '@/api'
import { useToast } from '@/stores/app'

const { toClipboard } = useClipboard()
const toast = useToast()
let registered = false

function decodeSafe(value: string): string {
  try {
    return decodeURIComponent(value)
  } catch {
    return value
  }
}

/**
 * 解析 sms: 链接中的号码与短信内容
 */
function parseSmsHref(href: string): { number: string; body: string } | null {
  const match = /^sms:\/*([^?]+)(?:\?(.*))?$/i.exec(href.trim())
  if (!match) return null
  const number = decodeSafe(match[1] ?? '')
  let body = ''
  for (const pair of (match[2] ?? '').split('&')) {
    const [key, ...rest] = pair.split('=')
    if (decodeSafe(key ?? '').toLowerCase() === 'body') {
      body = decodeSafe(rest.join('='))
      break
    }
  }
  return { number, body }
}

async function copyText(text: string): Promise<boolean> {
  try {
    await toClipboard(text)
    return true
  } catch {
    return false
  }
}

/**
 * sms: 打开失败时，把短信接收号码和短信内容复制到剪贴板
 */
async function copySmsToClipboard(href: string): Promise<boolean> {
  const sms = parseSmsHref(href)
  if (!sms || (!sms.number && !sms.body)) return false
  const lines: string[] = []
  if (sms.number) lines.push(`号码：${sms.number}`)
  if (sms.body) lines.push(`短信内容：${sms.body}`)
  const copied = await copyText(lines.join('\n'))
  if (copied) {
    toast.success('已复制短信接收号码和短信内容，请手动发送', { manualClose: true })
  } else {
    toast.error('打开短信应用失败，且复制号码与短信内容失败，请手动复制', { manualClose: true })
  }
  return copied
}

/**
 * 处理 <ntsdk> 标签的 outlink 动作，自动打开对应链接
 */
async function handleOutlink(element: Element): Promise<void> {
  const action = (element.getAttribute('action') || 'outlink').toLowerCase()
  const href = element.getAttribute('href')?.trim()
  if (action !== 'outlink' || !href) return
  try {
    const response = await api.openHref(href)
    if (response.code === 1) return
    if (await copySmsToClipboard(href)) return
    toast.error(response.msg || '打开链接失败', { manualClose: true })
  } catch {
    if (await copySmsToClipboard(href)) return
    toast.error('打开链接失败', { manualClose: true })
  }
}

function decorateElement(element: Element): void {
  if (!element.hasAttribute('role')) {
    element.setAttribute('role', 'button')
  }
  if (!element.hasAttribute('tabindex')) {
    element.setAttribute('tabindex', '0')
  }
}

function decorate(root: ParentNode): void {
  root.querySelectorAll('ntsdk').forEach(decorateElement)
}

/**
 * 全局自动处理 <ntsdk> 标签：
 * 浏览器按原生 HTML 解析标签，样式由 main.css 控制，
 * 点击/键盘操作通过事件委托统一处理，无需修改或解析消息文本
 */
export function registerNtsdkHandler(): void {
  if (typeof window === 'undefined' || registered) return
  registered = true

  // 使用捕获阶段，避免弹窗内部 @click.stop 阻止事件冒泡到 document
  document.addEventListener(
    'click',
    (event) => {
      const target = event.target instanceof Element ? event.target.closest('ntsdk') : null
      if (!target) return
      event.preventDefault()
      event.stopPropagation()
      void handleOutlink(target)
    },
    true,
  )

  document.addEventListener(
    'keydown',
    (event) => {
      if (event.key !== 'Enter' && event.key !== ' ') return
      const target = event.target instanceof Element ? event.target.closest('ntsdk') : null
      if (!target) return
      event.preventDefault()
      void handleOutlink(target)
    },
    true,
  )

  decorate(document)
  const observer = new MutationObserver((mutations) => {
    for (const mutation of mutations) {
      mutation.addedNodes.forEach((node) => {
        if (!(node instanceof Element)) return
        if (node.matches('ntsdk')) {
          decorateElement(node)
        } else {
          decorate(node)
        }
      })
    }
  })
  observer.observe(document.documentElement, { childList: true, subtree: true })
}
