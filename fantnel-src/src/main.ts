import './assets/main.css'

import { createApp } from 'vue'
import { createHead } from '@vueuse/head'
import App from './App.vue'
import router from './router'
import { registerNtsdkHandler } from './plugins/ntsdk'
import { refreshNirvanaAccount } from './utils/api-helpers'

import { config } from '@fortawesome/fontawesome-svg-core'
import { FontAwesomeIcon, FontAwesomeLayers } from '@fortawesome/vue-fontawesome'

import '@fortawesome/fontawesome-svg-core/styles.css'

// 图标在各组件内按需 import（IconDefinition 对象），无需全量注册图标库
config.autoAddCss = false

registerNtsdkHandler()

const app = createApp(App)
const head = createHead()

// 启动时加载涅槃账号状态，不强制跳转登录页
void refreshNirvanaAccount()

app.use(head)
app.use(router)
app.component('FontAwesomeIcon', FontAwesomeIcon)
app.component('FontAwesomeLayers', FontAwesomeLayers)

app.mount('#app')
