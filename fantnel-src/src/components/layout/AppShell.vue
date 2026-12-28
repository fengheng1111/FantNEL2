<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { RouterView, useRoute } from 'vue-router'
import Sidebar from './Sidebar.vue'
import BottomNav from './BottomNav.vue'
import ModalLayer from '@/components/ui/ModalLayer.vue'
import ToastLayer from '@/components/ui/ToastLayer.vue'
import SecurityVerifyLayer from '@/components/ui/SecurityVerifyLayer.vue'
import TaskQueueWidget from '@/components/widgets/TaskQueueWidget.vue'
import { bootState } from '@/stores/app'
import { themeName, loadTheme, cycleTheme } from '@/composables/useTheme'

const route = useRoute()
const bareLayout = computed(() => route.meta.bare === true)

onMounted(async () => {
  await loadTheme()
  bootState.themeLoaded = true
  bootState.windowModeReady = true
})
</script>

<template>
  <div class="app-shell bg-aurora relative flex h-screen w-screen overflow-hidden bg-fant-bg text-fant-text">
    <Sidebar v-if="!bareLayout" :theme-name="themeName" @switch-theme="cycleTheme" />

    <main class="relative z-1 min-w-0 flex-1 overflow-hidden">
      <RouterView v-slot="{ Component, route }">
        <component :is="Component" :key="route.path" />
      </RouterView>
    </main>

    <BottomNav v-if="!bareLayout" :theme-name="themeName" @switch-theme="cycleTheme" />

    <TaskQueueWidget v-if="!bareLayout" />

    <ModalLayer />
    <ToastLayer />
    <SecurityVerifyLayer />
  </div>
</template>

<style scoped>
@media (max-width: 767px) {
  .app-shell {
    flex-direction: column;
  }
}
</style>
