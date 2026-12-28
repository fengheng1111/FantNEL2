<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faRightToBracket, faCrown, faHourglassHalf } from '@fortawesome/free-solid-svg-icons'
import { useNirvanaAccount } from '@/stores/app'

const router = useRouter()
const route = useRoute()
const { state } = useNirvanaAccount()

const isLoggedIn = computed(() => !!state.value.account)
const displayName = computed(() => {
  if (!isLoggedIn.value) return '登录涅槃账号'
  if (state.value.hideAccount) {
    const a = state.value.account ?? ''
    return a.length > 2 ? `${a[0]}${'*'.repeat(Math.max(0, a.length - 2))}${a[a.length - 1]}` : a
  }
  return state.value.account
})

function onClick() {
  if (isLoggedIn.value) {
    router.push({ name: 'user' })
    return
  }
  router.push({ name: 'login-embedded', query: { redirect: route.fullPath } })
}
</script>

<template>
  <button
    class="flex w-full cursor-pointer items-center gap-2.5 rounded-[12px] border px-3 py-2.5 text-left font-inherit transition-all duration-200 active:scale-[0.985]"
    :class="isLoggedIn
      ? 'border-fant-border-soft bg-fant-panel shadow-[0_1px_2px_rgba(0,0,0,0.04)] hover:border-fant-border hover:shadow-[var(--shadow-card)]'
      : 'border-dashed border-fant-border bg-[var(--tint-weak)] hover:bg-[var(--tint)]'"
    @click="onClick">
    <div
      class="flex h-8 w-8 shrink-0 items-center justify-center rounded-full text-[13px]"
      :style="isLoggedIn
        ? { color: 'var(--color-fant-violet)', background: 'color-mix(in srgb, var(--color-fant-violet) 12%, transparent)' }
        : { color: 'var(--color-fant-cyan)', background: 'color-mix(in srgb, var(--color-fant-cyan) 10%, transparent)' }">
      <FontAwesomeIcon :icon="isLoggedIn ? faCrown : faRightToBracket" />
    </div>
    <div class="flex min-w-0 flex-col gap-0.5">
      <span class="truncate text-[13px] font-medium text-fant-text">{{ displayName }}</span>
      <span v-if="isLoggedIn" class="inline-flex items-center gap-1 text-[11px] text-fant-amber">
        <FontAwesomeIcon :icon="faHourglassHalf" />
        剩余 {{ state.days }} 天
      </span>
      <span v-else class="text-[11px] text-fant-text-mute">点击前往登录</span>
    </div>
  </button>
</template>
