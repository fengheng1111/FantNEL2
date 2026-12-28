<script setup lang="ts">
import { AnimatePresence, motion } from 'motion-v'
import { useRouter } from 'vue-router'
import { useModal, type ModalState } from '@/stores/app'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import { faCircleExclamation, faTriangleExclamation, faInfoCircle } from '@fortawesome/free-solid-svg-icons'

const modals = useModal().modals
const router = useRouter()

function onButton(modal: ModalState, idx: number) {
  const btn = modal.buttons[idx]
  if (!btn) return
  if (btn.onClick) btn.onClick()
  if (btn.action === 'navigate' && btn.navigateTo) {
    useModal().dismissModal(modal.id)
    router.push({ name: btn.navigateTo })
    return
  }
  useModal().dismissModal(modal.id)
}

function iconFor(modal: ModalState) {
  if (modal.variant === 'error') return faCircleExclamation
  if (modal.variant === 'confirm') return faTriangleExclamation
  return faInfoCircle
}

function colorFor(modal: ModalState) {
  if (modal.variant === 'error') return 'var(--color-fant-rose)'
  if (modal.variant === 'confirm') return 'var(--color-fant-amber)'
  return 'var(--color-fant-cyan)'
}
</script>

<template>
  <Teleport to="body">
    <div class="pointer-events-none fixed inset-0 z-[1000]">
      <AnimatePresence>
        <motion.div
          v-for="modal in modals"
          :key="modal.id"
          class="fant-overlay pointer-events-auto absolute inset-0 flex items-center justify-center p-6"
          :initial="{ opacity: 0 }"
          :animate="{ opacity: 1 }"
          :exit="{ opacity: 0 }"
          :transition="{ duration: 0.16 }"
        >
          <motion.div
            class="fant-modal w-full max-w-[400px] px-6 pb-5 pt-7 text-center"
            :initial="{ opacity: 0, scale: 0.94, y: 18 }"
            :animate="{ opacity: 1, scale: 1, y: 0 }"
            :exit="{ opacity: 0, scale: 0.94, y: 18 }"
            :transition="{ type: 'spring', stiffness: 320, damping: 28 }"
            @click.stop
          >
            <div class="mb-3.5 flex justify-center">
              <div
                class="flex h-13 w-13 items-center justify-center rounded-[15px] text-[22px]"
                :style="{
                  color: colorFor(modal),
                  background: `color-mix(in srgb, ${colorFor(modal)} 12%, transparent)`,
                }"
              >
                <FontAwesomeIcon :icon="iconFor(modal)" />
              </div>
            </div>

            <h3 class="m-0 mb-1.5 text-[17px] font-semibold tracking-tight text-fant-text">{{ modal.title }}</h3>
            <p class="m-0 mb-5 whitespace-pre-wrap break-words text-[13px] leading-relaxed text-fant-text-dim selectable">{{ modal.message }}</p>

            <div class="flex gap-2.5 justify-center">
              <button
                v-for="(btn, idx) in modal.buttons"
                :key="idx"
                :class="[
                  'h-9.5 max-w-[168px] flex-1 cursor-pointer rounded-[10px] border px-4 text-[13px] font-medium transition-all duration-200 active:scale-[0.98]',
                  (btn.variant ?? 'ghost') === 'primary' ? 'border-transparent bg-fant-cyan text-fant-on-accent shadow-[0_2px_10px_color-mix(in_srgb,var(--color-fant-cyan)_28%,transparent)] hover:brightness-105' : '',
                  (btn.variant ?? 'ghost') === 'ghost' ? 'border-fant-border-soft bg-fant-panel text-fant-text hover:bg-[var(--tint)]' : '',
                  btn.variant === 'danger' ? 'border-fant-rose/25 bg-fant-rose/10 text-fant-rose hover:bg-fant-rose/16' : '',
                ]"
                @click="onButton(modal, idx)"
              >
                {{ btn.label }}
              </button>
            </div>
          </motion.div>
        </motion.div>
      </AnimatePresence>
    </div>
  </Teleport>
</template>
