import { http } from './http'
import type {
  ApiResponse,
  FavoriteItem,
  FavoriteType,
  GameAccount,
  GameAccountPayload,
  HomeInfo,
  LoginGameAccountPayload,
  MainQueueTask,
  Nac4399ValidatePayload,
  NetServerDetail,
  NetServerMultiAccount,
  NetServerMultiCharacter,
  NetServerRoleItem,
  NetServerSummary,
  NirvanaAccountInfo,
  NirvanaLoginInfo,
  PluginInfo,
  PluginStatus,
  ProxyInstance,
  SecurityVerifyInfo,
  RentalServerAddress,
  RentalServerDetail,
  RentalServerMultiAccount,
  RentalServerMultiCharacter,
  RentalServerPlayer,
  RentalServerSummary,
  SystemConfig,
  VersionInfo,
} from './types'

export const homeApi = {
  getHomeInfo: () =>
    http.get<unknown, ApiResponse<HomeInfo>>('/v1/index/main').then((r) => r.data),

  openHref: (href: string) => http.post<unknown, ApiResponse>('/v1/open/href', { href }),
}

export const gameAccountApi = {
  getGameAccounts: () => http.get<unknown, ApiResponse<GameAccount[]>>('/v1/gameaccounts'),

  getLoggedInGameAccounts: () =>
    http.get<unknown, ApiResponse<GameAccount[]>>('/v1/gameaccounts'),

  // GET /v1/gameaccounts/login 经 EmbedIO 前缀匹配返回账号列表，优先账号取第一个
  getPriorityAccount: () =>
    http.get<unknown, ApiResponse<GameAccount[]>>('/v1/gameaccounts/login'),

  // GET /v1/gameaccounts/primary/{id} 将指定已登录账号设为优先账号（后端移到列表首位）
  setPrimaryAccount: (id: string) =>
    http.get<unknown, ApiResponse>(`/v1/gameaccounts/primary/${id}`),

  addGameAccount: (payload: GameAccountPayload) =>
    http.post<unknown, ApiResponse>('/v1/gameaccounts', payload),

  updateGameAccount: (payload: GameAccountPayload) =>
    http.put<unknown, ApiResponse>('/v1/gameaccounts', payload),

  deleteGameAccount: (id: string) =>
    http.delete<unknown, ApiResponse>(`/v1/gameaccounts/${id}`),

  // 网易账号可能触发安全验证，需等待用户在验证页完成验证，因此不设超时
  loginGameAccount: (payload: LoginGameAccountPayload) =>
    http.post<unknown, ApiResponse>('/v1/gameaccounts/login', payload, { timeout: 0 }),

  // POST /v1/gameaccounts/sms/{id} 发送网易手机号登录短信验证码
  sendGameAccountSmsCode: (id: string) =>
    http.post<unknown, ApiResponse>(`/v1/gameaccounts/sms/${id}`),

  // POST /v1/gameaccounts/hide/{id} 设置账号字段隐藏状态
  setGameAccountHide: (id: string, payload: { hide_user_id: boolean; hide_account: boolean }) =>
    http.post<unknown, ApiResponse>(`/v1/gameaccounts/hide/${id}`, payload),

  // POST /v1/gameaccounts/random 极验验证后从 Nac4399 账号池随机分配账号并登录
  randomLoginGameAccount: (payload: Nac4399ValidatePayload) =>
    http.post<unknown, ApiResponse<GameAccount>>('/v1/gameaccounts/random', payload),

  getCaptcha4399Id: () =>
    http.get<unknown, ApiResponse<string>>('/v1/captcha/c4399id'),

  getCaptcha4399Content: () =>
    http.get<unknown, ApiResponse<string>>('/v1/captcha/c4399content'),

  refreshCaptcha4399: () =>
    http.post<unknown, ApiResponse<string>>('/v1/captcha/c4399refresh'),
}

export const securityVerifyApi = {
  // GET /v1/security-verify/current 获取当前待处理的安全验证
  getSecurityVerify: () =>
    http.get<unknown, ApiResponse<SecurityVerifyInfo | null>>('/v1/security-verify/current'),

  // POST /v1/security-verify/{id}/confirm 确认已完成验证（后端复用同一份凭证重新检查）
  confirmSecurityVerify: (id: string) =>
    http.post<unknown, ApiResponse<boolean>>(`/v1/security-verify/${id}/confirm`),

  // POST /v1/security-verify/{id}/cancel 取消验证
  cancelSecurityVerify: (id: string) =>
    http.post<unknown, ApiResponse<boolean>>(`/v1/security-verify/${id}/cancel`),
}

export const netServerApi = {
  getNetServerList: (page: number = 1) =>
    http.get<unknown, ApiResponse<NetServerSummary[]>>(`/v1/netservers/${page}`),

  searchNetServer: (keyword: string) =>
    http.post<unknown, ApiResponse<NetServerSummary[]>>('/v1/netservers/search', { keyword }),

  getNetServerDetail: (id: string) =>
    http.get<unknown, ApiResponse<NetServerDetail>>(`/v1/netservers/detail/${id}`),

  addNetServerRole: (id: string, name: string) =>
    http.post<unknown, ApiResponse>(`/v1/netservers/role/${id}`, { name }),

  getNetServerRoles: (id: string) =>
    http.get<unknown, ApiResponse<NetServerRoleItem[]>>(`/v1/netservers/role/${id}`),

  launchNetServerProxy: (id: string, characterId: string) =>
    http.post<unknown, ApiResponse>(`/v1/netservers/proxy/${id}`, { characterId }),

  // 获取服务器下所有已登录账号的角色列表
  getNetServerMultiRoles: (id: string) =>
    http.get<unknown, ApiResponse<NetServerMultiAccount[]>>(`/v1/netservers/multi/roles/${id}`),

  // 批量启动代理
  launchNetServerMultiProxy: (id: string, characters: NetServerMultiCharacter[]) =>
    http.post<unknown, ApiResponse>(`/v1/netservers/multi/proxy/${id}`, { characters }),
}

export const rentalServerApi = {
  getRentalServerList: (page: number = 1) =>
    http.get<unknown, ApiResponse<RentalServerSummary[]>>(`/v1/rentalservers/${page}`),

  searchRentalServer: (keyword: string) =>
    http.post<unknown, ApiResponse<RentalServerSummary[]>>('/v1/rentalservers/search', { keyword }),

  getRentalServerDetail: (id: string) =>
    http.get<unknown, ApiResponse<RentalServerDetail>>(`/v1/rentalservers/detail/${id}`),

  // 预取租赁服地址与线路，供启动弹窗和多开页选择线路
  getRentalServerAddress: (id: string, pwd?: string) =>
    http.post<unknown, ApiResponse<RentalServerAddress>>(`/v1/rentalservers/address/${id}`, {
      pwd: pwd ?? '',
    }),

  getRentalServerPlayers: (id: string) =>
    http.get<unknown, ApiResponse<RentalServerPlayer[]>>(`/v1/rentalservers/role/${id}`),

  // 创建租赁服角色
  addRentalServerRole: (id: string, name: string) =>
    http.post<unknown, ApiResponse<RentalServerPlayer>>(`/v1/rentalservers/role/${id}`, { name }),

  launchRentalServerProxy: (id: string, characterId: string, pwd?: string, line?: string) =>
    http.post<unknown, ApiResponse>(`/v1/rentalservers/proxy/${id}`, {
      characterId,
      pwd: pwd ?? '',
      line: line ?? 'default',
    }),

  getRentalServerMultiRoles: (id: string) =>
    http.get<unknown, ApiResponse<RentalServerMultiAccount[]>>(
      `/v1/rentalservers/multi/roles/${id}`,
    ),

  // 批量启动代理
  launchRentalServerMultiProxy: (
    id: string,
    characters: RentalServerMultiCharacter[],
    pwd?: string,
    line?: string,
  ) =>
    http.post<unknown, ApiResponse>(`/v1/rentalservers/multi/proxy/${id}`, {
      characters,
      pwd: pwd ?? '',
      line: line ?? 'default',
    }),
}

export const favoritesApi = {
  getFavorites: () => http.get<unknown, ApiResponse<FavoriteItem[]>>('/v1/favorites'),

  // 添加或更新收藏，相同 type + server_id 会覆盖
  addFavorite: (item: FavoriteItem) =>
    http.post<unknown, ApiResponse<FavoriteItem>>('/v1/favorites', item),

  removeFavorite: (type: FavoriteType, serverId: string) =>
    http.delete<unknown, ApiResponse>(`/v1/favorites/${type}/${serverId}`),
}

export const proxyApi = {
  getRunningProxies: () =>
    http.get<unknown, ApiResponse<ProxyInstance[]>>('/v1/netservers/proxy'),

  closeProxy: (id: string) =>
    http.get<unknown, ApiResponse>(`/v1/netservers/close/${id}`),
}

export const pluginApi = {
  getInstalledPlugins: () =>
    http.get<unknown, ApiResponse<PluginStatus[]>>('/v1/system/plugins'),

  getAvailablePlugins: () =>
    http.get<unknown, ApiResponse<PluginInfo[]>>('/v1/system/plugins/available'),

  getPluginInfo: (id: string) =>
    http.get<unknown, ApiResponse<PluginStatus>>(`/v1/system/plugins/${id}`),

  installPlugin: (id: string) =>
    http.get<unknown, ApiResponse>(`/v1/system/plugins/${id}/install`, { timeout: 0 }),

  uninstallPlugin: (id: string) =>
    http.get<unknown, ApiResponse>(`/v1/system/plugins/${id}/uninstall`),

  enablePlugin: (id: string) =>
    http.get<unknown, ApiResponse>(`/v1/system/plugins/${id}/enable`),

  disablePlugin: (id: string) =>
    http.get<unknown, ApiResponse>(`/v1/system/plugins/${id}/disable`),
}

export const themeApi = {
  getTheme: () => http.get<unknown, ApiResponse<string>>('/v1/system/theme'),

  setTheme: (name: string) =>
    http.post<unknown, ApiResponse>('/v1/system/config', { name: 'theme', value: name }),

  switchTheme: (themeContent: string) =>
    http.post<unknown, ApiResponse>('/theme/switch', themeContent, {
      headers: { 'Content-Type': 'text/plain' },
    }),
}

export const nirvanaApi = {
  // POST /v1/nirvana 登录涅槃账号，返回登录密钥
  loginNirvana: (payload: { account: string; password: string }) =>
    http.post<unknown, ApiResponse<NirvanaLoginInfo>>('/v1/nirvana', payload),

  // GET /v1/nirvana 获取涅槃账号登录信息
  getNirvanaAccountInfo: () =>
    http.get<unknown, ApiResponse<NirvanaAccountInfo>>('/v1/nirvana'),

  setConfig: (name: string, value: string | number | boolean) =>
    http.post<unknown, ApiResponse>('/v1/system/config', { name, value }),
}

export const systemApi = {
  getConfig: () => http.get<unknown, ApiResponse<SystemConfig>>('/v1/system/config'),

  getSystemVersion: () => http.get<unknown, ApiResponse<VersionInfo>>('/version'),

  getLogs: () => http.get<unknown, ApiResponse<string[]>>('/v1/system/logs'),

  clearLogs: () => http.delete<unknown, ApiResponse>('/v1/system/logs'),

  // GET /v1/system/mainqueue 兼容裸数组与统一包装两种形态
  getMainQueueTasks: () =>
    http.get<unknown, MainQueueTask[] | ApiResponse<MainQueueTask[]>>('/v1/system/mainqueue'),

  pauseMainQueueTask: (id: string) =>
    http.post<unknown, ApiResponse>(`/v1/system/mainqueue/${id}/pause`),

  continueMainQueueTask: (id: string) =>
    http.post<unknown, ApiResponse>(`/v1/system/mainqueue/${id}/continue`),

  stopMainQueueTask: (id: string) =>
    http.post<unknown, ApiResponse>(`/v1/system/mainqueue/${id}/stop`),
}

export const api = {
  ...homeApi,
  ...gameAccountApi,
  ...securityVerifyApi,
  ...netServerApi,
  ...rentalServerApi,
  ...favoritesApi,
  ...proxyApi,
  ...pluginApi,
  ...themeApi,
  ...nirvanaApi,
  ...systemApi,
}

export type Api = typeof api
