import type { Component } from 'vue'
import {
  faHouse,
  faUserSecret,
  faServer,
  faKey,
  faHeart,
  faPuzzlePiece,
  faStore,
  faNetworkWired,
  faScroll,
  faGear,
  faFire,
} from '@fortawesome/free-solid-svg-icons'

export interface NavItem {
  to: string
  label: string
  icon: Component
  accent: 'cyan' | 'violet' | 'emerald' | 'amber' | 'rose'
}

export interface NavGroup {
  group?: string
  items: NavItem[]
}

export const navGroups: NavGroup[] = [
  {
    group: '核心功能',
    items: [
      {
        to: 'home',
        label: '主页',
        icon: faHouse,
        accent: 'cyan',
      },
      {
        to: 'gameaccount',
        label: '游戏账号',
        icon: faUserSecret,
        accent: 'violet',
      },
      {
        to: 'netserver',
        label: '网络服',
        icon: faServer,
        accent: 'cyan',
      },
      {
        to: 'rental-server',
        label: '租赁服',
        icon: faKey,
        accent: 'emerald',
      },
      {
        to: 'favorites',
        label: '游玩收藏',
        icon: faHeart,
        accent: 'rose',
      },
    ],
  },
  {
    group: '代理插件',
    items: [
      {
        to: 'plugin-manage',
        label: '插件管理',
        icon: faPuzzlePiece,
        accent: 'violet',
      },
      {
        to: 'plugin-store',
        label: '插件商城',
        icon: faStore,
        accent: 'cyan',
      },
    ],
  },
  {
    group: '服务管理',
    items: [
      {
        to: 'proxy-manage',
        label: '代理管理',
        icon: faNetworkWired,
        accent: 'emerald',
      },
    ],
  },
  {
    group: '系统操作',
    items: [
      {
        to: 'logs',
        label: '日志信息',
        icon: faScroll,
        accent: 'amber',
      },
      {
        to: 'settings',
        label: '系统设置',
        icon: faGear,
        accent: 'cyan',
      },
    ],
  },
]

export const allNavItems: NavItem[] = navGroups.flatMap((g) => g.items)

function byName(name: string): NavItem {
  const item = allNavItems.find((entry) => entry.to === name)
  if (!item) throw new Error(`nav item ${name} not found`)
  return item
}

export const mobileNavItems: NavItem[] = [
  byName('home'),
  byName('gameaccount'),
  byName('favorites'),
  byName('netserver'),
  byName('proxy-manage'),
]

export const brand = {
  name: 'FantNEL2',
  tagline: '涅槃科技 · 跨平台脱盒',
  icon: faFire,
}
