<script setup lang="ts">
import { AnimatePresence, motion } from 'motion-v'
import { useToast, type Toast } from '@/stores/app'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faCheckCircle,
  faInfoCircle,
  faTriangleExclamation,
  faCircleExclamation,
  faXmark,
} from '@fortawesome/free-solid-svg-icons'

const { toasts, dismissToast } = useToast()

function iconFor(kind: Toast['kind']) {
  return {
    success: faCheckCircle,
    info: faInfoCircle,
    warning: faTriangleExclamation,
    error: faCircleExclamation,
  }[kind]
}

function colorFor(kind: Toast['kind']) {
  return {
    success: 'var(--color-fant-emerald)',
    info: 'var(--color-fant-cyan)',
    warning: 'var(--color-fant-amber)',
    error: 'var(--color-fant-rose)',
  }[kind]
}
</script>

<template>
  <Teleport to="body">
    <div class="pointer-events-none fixed right-5 top-5 z-[1100] flex max-w-[calc(100vw-40px)] flex-col gap-2.5 max-sm:left-3 max-sm:right-3 max-sm:top-3 max-sm:items-stretch">
      <AnimatePresence>
        <motion.div
          v-for="toast in toasts"
          :key="toast.id"
          class="pointer-events-auto flex min-w-[280px] max-w-[380px] items-center gap-3 rounded-[14px] border border-fant-border-soft bg-[var(--surface-modal-1)] px-3.5 py-3 shadow-[var(--shadow-float)] backdrop-blur-2xl max-sm:w-full max-sm:min-w-0 max-sm:max-w-full"
          layout
          :initial="{ opacity: 0, x: 40, scale: 0.96 }"
          :animate="{ opacity: 1, x: 0, scale: 1 }"
          :exit="{ opacity: 0, x: 40, scale: 0.96 }"
          :transition="{ type: 'spring', stiffness: 380, damping: 30 }"
        >
          <div
            class="flex h-8 w-8 shrink-0 items-center justify-center rounded-[9px] text-[15px]"
            :style="{
              color: colorFor(toast.kind),
              background: `color-mix(in srgb, ${colorFor(toast.kind)} 12%, transparent)`,
            }"
          >
            <FontAwesomeIcon :icon="iconFor(toast.kind)" />
          </div>
          <div class="flex-1 break-words text-[13px] leading-relaxed text-fant-text selectable">{{ toast.message }}</div>
          <button v-if="toast.manualClose" class="flex h-6 w-6 shrink-0 cursor-pointer items-center justify-center rounded-[6px] border-none bg-transparent text-fant-text-mute transition-colors duration-150 hover:bg-[var(--tint)] hover:text-fant-text" @click="dismissToast(toast.id)">
            <FontAwesomeIcon :icon="faXmark" />
          </button>
        </motion.div>
      </AnimatePresence>
    </div>
  </Teleport>
</template>
