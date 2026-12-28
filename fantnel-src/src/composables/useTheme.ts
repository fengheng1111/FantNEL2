import { ref } from 'vue'
import { api } from '@/api'

export interface ThemeOption {
  name: string
  label: string
}

export const themeOptions: ThemeOption[] = [
  { name: 'default', label: '原生' },
  { name: 'midnight', label: '午夜' },
  { name: 'aurora', label: '极光' },
  { name: 'light', label: '暖光' },
]

export const themeName = ref('default')

export function applyThemeToDom(name: string): void {
  document.documentElement.setAttribute('data-theme', name)
}

/**
 * 当前可用的主题列表
 */
export function availableThemeNames(): string[] {
  return themeOptions.map((option) => option.name)
}

/**
 * 启动时从后端读取当前主题并应用到页面
 */
export async function loadTheme(): Promise<void> {
  try {
    const r = await api.getTheme()
    if (r.code === 1 && r.data) {
      themeName.value = r.data
      applyThemeToDom(r.data)
      return
    }
  } catch {
    // 后端尚未就绪时回退默认主题
  }
  applyThemeToDom('default')
}

/**
 * 切换到指定主题：先更新本地状态与页面样式，再持久化到后端
 */
export async function setTheme(name: string): Promise<boolean> {
  if (!availableThemeNames().includes(name)) return false
  themeName.value = name
  applyThemeToDom(name)
  try {
    await api.setTheme(name)
  } catch {
    // 持久化失败时仍保留本地主题效果
  }
  return true
}

/**
 * 按可用主题列表循环切换（侧边栏 / 移动端底部导航的主题按钮）
 */
export async function cycleTheme(): Promise<void> {
  const list = availableThemeNames()
  const idx = list.indexOf(themeName.value)
  const next = list[(idx + 1) % list.length] ?? 'default'
  await setTheme(next)
}
