<script setup lang="ts">
import { ref } from 'vue'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faCartShopping } from '@fortawesome/free-solid-svg-icons'
import { api } from '@/api'
import { useToast } from '@/stores/app'

const toast = useToast()
const loading = ref(false)

async function goShop() {
  if (loading.value) return
  loading.value = true
  try {
    const info = await api.getHomeInfo()
    const links = (info?.to_shop ?? []).filter((item) => typeof item === 'string' && item.trim())
    if (!links.length) {
      toast.warning('暂无可用的购买地址', { manualClose: true })
      return
    }

    // 每次点击随机选择一个购买地址
    const href = links[Math.floor(Math.random() * links.length)]!
    const r = await api.openHref(href)
    if (r.code !== 1) toast.error(r.msg || '打开购买页面失败', { manualClose: true })
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <button
    class="flex h-10 w-full cursor-pointer items-center justify-center gap-2 rounded-[10px] border border-fant-border-soft bg-fant-panel px-3 text-[12px] font-medium text-fant-text shadow-[0_1px_2px_rgba(0,0,0,0.04)] transition-colors duration-200 hover:bg-[var(--tint)] disabled:cursor-not-allowed disabled:opacity-60"
    :disabled="loading" @click="goShop">
    <FontAwesomeIcon :icon="faCartShopping" class="text-fant-amber" />
    <span>{{ loading ? '正在获取…' : '去购买' }}</span>
  </button>
</template>
