<script setup lang="ts">
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import type { IconDefinition } from '@fortawesome/fontawesome-svg-core'
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{
    variant?: 'primary' | 'ghost' | 'danger' | 'success'
    size?: 'sm' | 'md' | 'lg'
    icon?: IconDefinition
    block?: boolean
    disabled?: boolean
  }>(),
  { variant: 'primary', size: 'md', block: false, disabled: false },
)

const sizeClasses = computed(() => ({
  sm: 'h-8 px-3 text-xs rounded-[9px]',
  md: 'h-9.5 px-4 text-[13px] rounded-[10px]',
  lg: 'h-11 px-5 text-sm rounded-[11px]',
}[props.size]))

const variantClasses = computed(() => ({
  primary: 'border-transparent bg-fant-cyan text-fant-on-accent shadow-[0_1px_2px_rgba(0,0,0,0.12),0_4px_14px_color-mix(in_srgb,var(--color-fant-cyan)_26%,transparent)] hover:brightness-105',
  ghost: 'border-fant-border-soft bg-fant-panel text-fant-text shadow-[0_1px_2px_rgba(0,0,0,0.05)] hover:bg-[var(--tint)] hover:border-fant-border',
  danger: 'border-fant-rose/25 bg-fant-rose/10 text-fant-rose hover:bg-fant-rose/16',
  success: 'border-transparent bg-fant-emerald text-fant-on-accent shadow-[0_1px_2px_rgba(0,0,0,0.12),0_4px_14px_color-mix(in_srgb,var(--color-fant-emerald)_24%,transparent)] hover:brightness-105',
}[props.variant]))
</script>

<template>
  <motion.button
    :class="[
      'inline-flex cursor-pointer items-center justify-center gap-2 border font-medium whitespace-nowrap transition-[background-color,border-color,filter,box-shadow,opacity] duration-200',
      sizeClasses,
      variantClasses,
      block ? 'w-full' : '',
      disabled ? 'opacity-45 cursor-not-allowed shadow-none' : '',
    ]"
    :disabled="disabled"
    :whileHover="disabled ? undefined : { scale: 1.015 }"
    :whileTap="disabled ? undefined : { scale: 0.975 }"
    :transition="{ type: 'spring', stiffness: 400, damping: 26 }"
  >
    <FontAwesomeIcon v-if="icon" :icon="icon" class="text-[0.9em]" />
    <slot />
  </motion.button>
</template>
