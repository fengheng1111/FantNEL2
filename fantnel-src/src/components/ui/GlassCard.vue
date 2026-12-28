<script setup lang="ts">
import { motion } from 'motion-v'
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{
    hover?: boolean
    accent?: 'cyan' | 'violet' | 'emerald' | 'amber' | 'rose' | 'none'
    padding?: string
    contentClass?: string
  }>(),
  { hover: true, accent: 'none', padding: '20px', contentClass: '' },
)

const cardStyle = computed(() => ({
  '--card-pad': props.padding,
  '--card-accent': props.accent === 'none' ? 'transparent' : `var(--color-fant-${props.accent})`,
}))
</script>

<template>
  <motion.div
    class="glass-card relative rounded-[16px] border border-fant-border-soft bg-fant-panel shadow-[var(--shadow-card)] transition-[border-color,box-shadow,background-color] duration-200"
    :class="{
      'glass-card--accent': accent !== 'none',
      'glass-card--hover': hover,
    }"
    :style="cardStyle"
    :whileHover="hover ? { y: -2 } : undefined"
    :transition="{ type: 'spring', stiffness: 320, damping: 26 }"
  >
    <div class="relative" :class="contentClass" :style="{ padding: 'var(--card-pad, 20px)' }">
      <slot />
    </div>
  </motion.div>
</template>

<style scoped>
.glass-card--accent:hover {
  border-color: color-mix(in srgb, var(--card-accent) 34%, transparent);
}

.glass-card--hover:hover {
  box-shadow: var(--shadow-card-hover);
}
</style>
