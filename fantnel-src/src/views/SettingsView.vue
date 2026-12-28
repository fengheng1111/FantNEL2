<script setup lang="ts">
import { onMounted, ref, reactive } from 'vue'
import { motion } from 'motion-v'
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome'
import {
  faGear,
  faRightToBracket,
  faWandMagicSparkles,
  faRotate,
} from '@fortawesome/free-solid-svg-icons'
import PageShell from '@/components/ui/PageShell.vue'
import GlassCard from '@/components/ui/GlassCard.vue'
import Skeleton from '@/components/ui/Skeleton.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import FantButton from '@/components/ui/FantButton.vue'
import { api } from '@/api'
import type { SystemConfig } from '@/api/types'
import { useToast } from '@/stores/app'

type ConfigMode = keyof SystemConfig

type FieldDef = {
  mode: ConfigMode
  label: string
  desc: string
}

type GroupDef = {
  title: string
  subtitle: string
  icon: typeof faGear
  accent: 'cyan' | 'violet' | 'emerald' | 'amber'
  fields: FieldDef[]
}

const toast = useToast()
const config = ref<SystemConfig | null>(null)
const loading = ref(true)
const saving = ref<Set<ConfigMode>>(new Set())

const form = reactive<Partial<SystemConfig>>({})

async function load() {
  loading.value = true
  const r = await api.getConfig()
  if (r.code === 1 && r.data) {
    config.value = r.data
    Object.assign(form, r.data)
  } else {
    config.value = null
  }
  loading.value = false
}

onMounted(load)

async function saveBool(mode: ConfigMode, value: boolean) {
  saving.value.add(mode)
  const r = await api.setConfig(mode, value)
  saving.value.delete(mode)
  if (r.code === 1) {
    ; (form as Record<string, unknown>)[mode] = value
    toast.success('已保存')
  } else {
    toast.error(r.msg, { manualClose: true })
  }
}

const groups: GroupDef[] = [
  {
    title: '主动登录',
    subtitle: '自动登录游戏账号策略',
    icon: faRightToBracket,
    accent: 'cyan',
    fields: [
      { mode: 'auto_login_game', label: '主动登录游戏账号', desc: '启动时自动登录 type=4399 / 4399com 的账号' },
      { mode: 'auto_login_game_cookie', label: '主动登录 Cookie 游戏账号', desc: '启动时自动登录 type=cookie 的账号' },
    ],
  },
  {
    title: '其它配置',
    subtitle: '附加选项',
    icon: faWandMagicSparkles,
    accent: 'amber',
    fields: [
      { mode: 'auto_update_plugin', label: '自动更新插件', desc: '有新版本时自动更新已安装的代理插件' },
      { mode: 'packet_exception_enable', label: '启用数据包异常记录', desc: '记录游戏过程中发生的异常数据包' },
    ],
  },
]

const boolValue = (mode: ConfigMode) => !!form[mode]
</script>

<template>
  <PageShell title="系统设置" subtitle="客户端配置项，按分组管理">
    <template #actions>
      <FantButton variant="ghost" size="sm" :icon="faRotate" :disabled="loading" @click="load">
        重新加载
      </FantButton>
    </template>

    <div class="mx-auto flex max-w-[840px] flex-col gap-4">
      <template v-if="loading">
        <GlassCard v-for="i in 2" :key="i" :padding="'22px'" class="flex flex-col gap-4">
          <div class="flex items-center gap-3 border-b border-fant-border-soft pb-4">
            <Skeleton width="34px" height="34px" rounded="10px" />
            <div class="flex flex-1 flex-col gap-1.5">
              <Skeleton width="120px" height="15px" rounded="6px" />
              <Skeleton width="180px" height="11px" rounded="6px" />
            </div>
          </div>
          <div class="flex flex-col gap-4">
            <div v-for="j in 2" :key="j" class="flex items-center justify-between gap-4">
              <div class="flex flex-1 flex-col gap-1.5">
                <Skeleton width="45%" height="13px" rounded="6px" />
                <Skeleton width="60%" height="11px" rounded="6px" />
              </div>
              <Skeleton width="44px" height="26px" rounded="13px" />
            </div>
          </div>
        </GlassCard>
      </template>

      <EmptyState v-else-if="!config" :icon="faGear" title="配置加载失败" />

      <motion.div v-else class="flex flex-col gap-4" :initial="{ opacity: 0 }" :animate="{ opacity: 1 }"
        :transition="{ duration: 0.25 }">
        <motion.div v-for="(group, gi) in groups" :key="group.title" :initial="{ opacity: 0, y: 16 }"
          :animate="{ opacity: 1, y: 0 }"
          :transition="{ type: 'spring', stiffness: 240, damping: 22, delay: gi * 0.05 }">
          <GlassCard :accent="group.accent" :padding="'22px'" class="flex flex-col gap-4">
            <div class="flex items-center gap-3 border-b border-fant-border-soft pb-4">
              <div
                class="flex h-[34px] w-[34px] shrink-0 items-center justify-center rounded-[10px] text-sm"
                :style="{
                  color: `var(--color-fant-${group.accent})`,
                  background: `color-mix(in srgb, var(--color-fant-${group.accent}) 11%, transparent)`,
                }">
                <FontAwesomeIcon :icon="group.icon" />
              </div>
              <div class="flex min-w-0 flex-col gap-0.5">
                <h3 class="m-0 text-[13px] font-semibold text-fant-text">{{ group.title }}</h3>
                <p class="m-0 text-[11px] text-fant-text-mute">{{ group.subtitle }}</p>
              </div>
            </div>

            <div class="flex flex-col">
              <div v-for="(f, fi) in group.fields" :key="f.mode"
                class="field-row flex items-center justify-between gap-4 py-3 max-md:flex-col max-md:items-start max-md:gap-2.5"
                :class="{ 'border-t border-fant-border-soft': fi > 0 }">
                <div class="flex min-w-0 flex-col gap-1">
                  <strong class="text-[13px] font-medium text-fant-text">{{ f.label }}</strong>
                  <span class="text-[12px] leading-relaxed text-fant-text-dim">{{ f.desc }}</span>
                </div>

                <button
                  class="toggle relative h-6 w-11 shrink-0 cursor-pointer rounded-full border border-transparent bg-[var(--tint-stronger)] p-0.5 transition-[background-color,border-color] duration-200"
                  :data-on="boolValue(f.mode) ? '' : null" :disabled="saving.has(f.mode)"
                  @click="saveBool(f.mode, !boolValue(f.mode))">
                  <span
                    class="toggle-knob block h-5 w-5 rounded-full bg-white shadow-[0_1px_2px_rgba(0,0,0,0.2),0_1px_3px_rgba(0,0,0,0.12)] transition-transform duration-200" />
                </button>
              </div>
            </div>
          </GlassCard>
        </motion.div>
      </motion.div>
    </div>
  </PageShell>
</template>

<style scoped>
.toggle[data-on=''] {
  background: var(--color-fant-cyan);
  border-color: transparent;
}

.toggle:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.toggle[data-on=''] .toggle-knob {
  transform: translateX(20px);
}
</style>
