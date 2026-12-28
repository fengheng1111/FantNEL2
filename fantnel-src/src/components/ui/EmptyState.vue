<script setup lang="ts">
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import type { IconDefinition } from '@fortawesome/fontawesome-svg-core'
import { faInbox } from '@fortawesome/free-solid-svg-icons'

const props = defineProps<{
  title?: string
  description?: string
  icon?: IconDefinition
}>()

const iconToRender = (): IconDefinition => props.icon ?? faInbox
const titleText = (): string => props.title ?? '暂无数据'
const descText = (): string => props.description ?? '稍后重试或检查后端服务'
</script>

<template>
  <motion.div class="flex flex-col items-center justify-center px-6 py-16 text-center text-fant-text-mute"
    :initial="{ opacity: 0, y: 8 }" :animate="{ opacity: 1, y: 0 }"
    :transition="{ duration: 0.22, ease: 'easeOut' }">
    <div
      class="mb-4 flex h-16 w-16 items-center justify-center rounded-[18px] border border-fant-border-soft bg-fant-panel shadow-[var(--shadow-card)]">
      <FontAwesomeIcon :icon="iconToRender()" class="text-[26px] text-fant-text-mute" />
    </div>
    <p class="m-0 mb-1 text-[14px] font-medium text-fant-text-dim">{{ titleText() }}</p>
    <p class="m-0 max-w-[280px] text-xs leading-relaxed text-fant-text-mute">{{ descText() }}</p>
    <slot />
  </motion.div>
</template>
