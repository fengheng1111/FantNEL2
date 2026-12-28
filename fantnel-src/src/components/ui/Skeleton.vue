<script setup lang="ts">
withDefaults(
  defineProps<{
    width?: string
    height?: string
    rounded?: string
  }>(),
  { width: '100%', height: '14px', rounded: '8px' },
)
</script>

<template>
  <div
    class="skeleton-shimmer"
    :style="{ width, height, borderRadius: rounded }"
    aria-hidden="true"
  />
</template>

<style scoped>
.skeleton-shimmer {
  background: linear-gradient(
    90deg,
    var(--tint) 25%,
    var(--tint-strong) 50%,
    var(--tint) 75%
  );
  background-size: 200% 100%;
  animation: skeleton-shimmer 1.5s infinite ease-in-out;
}
@keyframes skeleton-shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}
</style>
