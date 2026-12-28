<script setup lang="ts">
import { motion } from 'motion-v'

defineProps<{
  title?: string
  subtitle?: string
  icon?: string[]
}>()
</script>

<template>
  <motion.div class="flex h-full min-h-0 flex-col" :initial="{ opacity: 0, y: 8 }" :animate="{ opacity: 1, y: 0 }"
    :exit="{ opacity: 0, y: -4, transition: { duration: 0.1, ease: 'easeIn' } }"
    :transition="{ duration: 0.18, ease: 'easeOut' }">
    <header v-if="title || $slots.header" class="page-header flex shrink-0 flex-col gap-4 md:flex-row md:items-end md:justify-between">
      <slot name="header">
        <div class="min-w-0 flex-1">
          <h1 class="page-title m-0 truncate font-bold tracking-tight text-fant-text">
            <slot name="title">{{ title }}</slot>
          </h1>
          <p v-if="subtitle" class="mt-1 truncate text-[13px] text-fant-text-mute" :title="subtitle">{{ subtitle }}</p>
        </div>
        <div v-if="$slots.actions" class="flex shrink-0 flex-wrap items-center gap-2 max-md:w-full">
          <slot name="actions" />
        </div>
      </slot>
    </header>
    <div class="page-body min-h-0 flex-1 overflow-y-auto">
      <slot />
    </div>
  </motion.div>
</template>

<style scoped>
.page-header {
  padding: 28px 36px 20px;
}

.page-title {
  font-size: 28px;
  line-height: 1.2;
  letter-spacing: -0.022em;
  font-weight: 700;
}

.page-body {
  padding: 0 36px 36px;
}

@media (max-width: 767px) {
  .page-header {
    padding: 20px 16px 14px;
    gap: 12px;
  }

  .page-title {
    font-size: 22px;
  }

  .page-body {
    padding: 0 16px 104px;
  }
}
</style>
