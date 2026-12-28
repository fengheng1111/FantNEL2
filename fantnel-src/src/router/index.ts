import { createRouter, createWebHashHistory } from 'vue-router'
import {
  lastNetServerId,
  lastNetServerLocation,
  lastPluginStoreId,
  lastRentalServerId,
  lastRentalServerLocation,
} from '@/stores/app'

const router = createRouter({
  history: createWebHashHistory(),
  routes: [
    {
      path: '/login',
      name: 'login',
      component: () => import('@/views/LoginView.vue'),
      meta: { title: '登录', bare: true },
    },
    {
      // 内嵌登录：复用 LoginView，但保留侧边栏，像普通页面一样展示
      path: '/login/embedded',
      name: 'login-embedded',
      component: () => import('@/views/LoginView.vue'),
      meta: { title: '登录' },
    },
    {
      path: '/',
      name: 'home',
      component: () => import('@/views/HomeView.vue'),
      meta: { title: '主页' },
    },
    {
      path: '/gameaccount',
      name: 'gameaccount',
      component: () => import('@/views/GameAccountView.vue'),
      meta: { title: '游戏账号' },
    },
    {
      path: '/netserver',
      name: 'netserver',
      component: () => import('@/views/NetServerView.vue'),
      meta: { title: '网络服' },
    },
    {
      path: '/netserver/:id',
      name: 'netserver-detail',
      component: () => import('@/views/NetServerDetailView.vue'),
      meta: { title: '网络服详情' },
    },
    {
      path: '/netserver/:id/multi',
      name: 'netserver-multi',
      component: () => import('@/views/NetServerMultiView.vue'),
      meta: { title: '多开管理' },
    },
    {
      path: '/rental-server',
      name: 'rental-server',
      component: () => import('@/views/RentalServerView.vue'),
      meta: { title: '租赁服' },
    },
    {
      path: '/rental-server/:id',
      name: 'rental-server-detail',
      component: () => import('@/views/RentalServerDetailView.vue'),
      meta: { title: '租赁服详情' },
    },
    {
      path: '/rental-server/:id/multi',
      name: 'rental-server-multi',
      component: () => import('@/views/RentalServerMultiView.vue'),
      meta: { title: '多开管理' },
    },
    {
      path: '/favorites',
      name: 'favorites',
      component: () => import('@/views/FavoriteView.vue'),
      meta: { title: '游玩收藏' },
    },
    {
      path: '/plugin-manage',
      name: 'plugin-manage',
      component: () => import('@/views/PluginManageView.vue'),
      meta: { title: '插件管理' },
    },
    {
      path: '/plugin-store',
      name: 'plugin-store',
      component: () => import('@/views/PluginStoreView.vue'),
      meta: { title: '插件商城' },
    },
    {
      path: '/plugin-store/:id',
      name: 'plugin-store-detail',
      component: () => import('@/views/PluginStoreDetailView.vue'),
      meta: { title: '插件详情' },
    },
    {
      path: '/proxy-manage',
      name: 'proxy-manage',
      component: () => import('@/views/ProxyManageView.vue'),
      meta: { title: '代理管理' },
    },
    {
      path: '/settings',
      name: 'settings',
      component: () => import('@/views/SettingsView.vue'),
      meta: { title: '系统设置' },
    },
    {
      path: '/user',
      name: 'user',
      component: () => import('@/views/UserView.vue'),
      meta: { title: '涅槃用户页' },
    },
    {
      path: '/logs',
      name: 'logs',
      component: () => import('@/views/LogsView.vue'),
      meta: { title: '日志信息' },
    },
  ],
})

// 存在记住的网络服时，点击「网络服」恢复上次访问的子页面（详情 / 多开管理 / 自定义管理）
router.beforeEach((to) => {
  if (to.name === 'netserver' && lastNetServerId.value) {
    const remembered = lastNetServerLocation.value
    // 子页面记录必须属于同一服务器，避免恢复到其它服务器的页面
    if (remembered && remembered.params.id === lastNetServerId.value) {
      return { name: remembered.name, params: remembered.params, query: remembered.query }
    }
    return { name: 'netserver-detail', params: { id: lastNetServerId.value } }
  }
  // 存在记住的租赁服时，点击「租赁服」恢复上次访问的子页面
  if (to.name === 'rental-server' && lastRentalServerId.value) {
    const remembered = lastRentalServerLocation.value
    if (remembered && remembered.params.id === lastRentalServerId.value) {
      return { name: remembered.name, params: remembered.params, query: remembered.query }
    }
    return { name: 'rental-server-detail', params: { id: lastRentalServerId.value } }
  }
  // 存在记住的插件详情时，点击「插件商城」直接进入该详情
  if (to.name === 'plugin-store' && lastPluginStoreId.value) {
    return { name: 'plugin-store-detail', params: { id: lastPluginStoreId.value } }
  }
})

router.afterEach((to) => {
  const title = (to.meta.title as string) ?? 'FantNEL2'
  document.title = `${title} · FantNEL2`
})

export default router
