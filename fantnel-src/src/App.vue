<script setup lang="ts">
import AppShell from '@/components/layout/AppShell.vue'
import { api } from '@/api'
import { useToast } from '@/stores/app'
import { useHead } from '@vueuse/head'

useHead({
  title: 'FantNEL2 · 涅槃科技开端工具',
  meta: [
    { name: 'description', content: 'FantNEL2 — 涅槃科技旗下的代理工具，支持游戏账号、网络服务器、插件管理。' },
  ],
})

const toast = useToast()

document.addEventListener('click', async (e) => {
  // vue-router 已在链接自身的点击处理器里 preventDefault，内部跳转不应再交给系统浏览器
  if (e.defaultPrevented) return
  const target = (e.target as Element | null)?.closest('[fu_href]')
  if (!target) return
  e.preventDefault()
  const href = target.getAttribute('fu_href')?.trim()
  // 后端 openHref 只接受绝对地址，相对/锚点链接不交给系统浏览器
  if (!href || !/^https?:\/\//i.test(href)) return
  const r = await api.openHref(href)
  if (r.code !== 1) toast.error(r.msg || '打开网页失败', { manualClose: true })
})
</script>

<template>
  <AppShell />
</template>
