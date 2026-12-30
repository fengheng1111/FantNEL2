export interface ApiResponse<T = unknown> {
  code: number
  msg: string
  data: T
}

export type GameAccountType = 'wpf4399' | 'com4399' | 'cookie' | 'email163' | 'phone163'
export type GameAccountMode = 'accounts' | 'cookie'


/**
 * 账号信息（对应后端 EntityAccountA / EntityAccountS）
 */
export interface GameAccount {
  id: string
  userId: string | null
  token: string | null
  name: string
  type: GameAccountType
  account?: string | null
  password?: string | null
  sAuth?: string | null
  /** 是否隐藏用户ID */
  hideUserId?: boolean
  /** 是否隐藏账号 */
  hideAccount?: boolean
}

/**
 * 当前待处理的安全验证信息（后端登录挂起时由轮询接口返回）
 */
export interface SecurityVerifyInfo {
  id: string
  /** mgb：网易 SDK 手机短信验证；risk：网页安全验证 */
  kind: 'mgb' | 'risk'
  /** 展示给用户的指引内容，可能包含 <ntsdk> 标签 */
  message: string
  /** 网页验证地址，仅 risk 类型存在 */
  url: string | null
}

/**
 * 保存账号请求体（对应后端 GameAccountVo，mode 决定后端创建哪种账号）
 */
export interface GameAccountPayload {
  /** 编辑时必传，新增时由后端自动生成 */
  id?: string
  name: string
  mode: GameAccountMode
  type: GameAccountType
  account?: string | null
  password?: string | null
  sAuth?: string | null
}

/**
 * 登录游戏账号请求体（对应后端 LoginGameAccountVo）
 * com4399 类型需要 session_id + captcha，phone163 类型需要 sms_code，其余类型直接传 id
 */
export interface LoginGameAccountPayload {
  id: string
  session_id?: string | null
  captcha?: string | null
  sms_code?: string | null
}

/**
 * Nac4399 随机登录请求体（对应后端 Nac4399ValidateVo，极验验证结果）
 */
export interface Nac4399ValidatePayload {
  lot_number: string
  captcha_output: string
  pass_token: string
  gen_time: string
}

/**
 * 网络服列表项（对应后端 EntityNetGameItem，GET /v1/netservers/{page}）
 */
export interface NetServerSummary {
  entity_id: string
  name: string
  developer_name: string
  brief_summary: string
  publish_time: number
  online_count: string
  title_image_url: string
}

/**
 * 网络服详情（对应 GET /v1/netservers/detail/{itemId}）
 */
export interface NetServerDetail {
  entity_id: string
  name: string
  developer_name: string
  /** 详情 HTML */
  detail_description: string
  brief_image_urls: string[]
  publish_time: number
  edit_time: number
  online_count: string
  download_num: number
  like_num: number
  network_tag: string
  mc_version_list: { mcversionid: number; name: string }[]
  tag_list: { tid: number; itype: number; name: string }[]
}

export interface NetServerRole {
  game_id: string
  game_type: number
  user_id: string
  name: string
  create_time: number
  expire_time: number
}

/**
 * 角色项（对应 GET/POST /v1/netservers/role/{itemId}）
 */
export interface NetServerRoleItem {
  entity_id: string
  name: string
  create_time: number
  expire_time: number
}

/**
 * 多开启动项（对应批量启动请求 characters 数组元素）
 */
export interface NetServerMultiCharacter {
  accountId: string
  characterId: string
}

/**
 * 多开账号角色（对应 GET /v1/netservers/multi/roles/{itemId}）
 */
export interface NetServerMultiAccount {
  account_id: string
  account_name: string
  characters: NetServerRoleItem[]
}

/**
 * 租赁服列表项（对应后端 EntityRentalServerItem）
 */
export interface RentalServerSummary {
  entity_id: string
  /** 世界名称 */
  name: string
  /** 服务器展示名称 */
  server_name: string
  owner_id: number | string
  visibility?: number
  status?: number
  icon_index?: number
  capacity: number
  mc_version: string
  player_count: number
  like_num?: number
  server_type: string
  /** "1" 表示需要密码 */
  has_pwd: string
  image_url: string
  world_id?: string
  min_level?: string | number
  pvp?: boolean
  brief_summary: string
}

/**
 * 租赁服详情（对应 GET /v1/rentalservers/detail/{serverId}）
 */
export interface RentalServerDetail {
  entity_id: string
  name: string
  server_name: string
  brief_summary: string
  image_url: string
  mc_version: string
  capacity: number
  player_count: number
  like_num: number
  server_type: string
  has_pwd: string
  min_level: number
  pvp: boolean
  begin_time: number
  status: number
  visibility: number
  world_id: string
  owner_id: string
  owner_name: string | null
  owner_avatar: string | null
  /** 累计游玩秒数 */
  play_seconds: number
  /** 最近游玩时间（秒级时间戳） */
  last_play_time: number
}

/**
 * 租赁服线路
 */
export interface RentalServerLine {
  key: string
  label: string
  host: string
  port: number
}

/**
 * 租赁服地址与线路（对应 POST /v1/rentalservers/address/{serverId}）
 */
export interface RentalServerAddress {
  isp_enable: boolean
  state: number
  async_progress: number
  total_progress: number
  lines: RentalServerLine[]
}

/**
 * 租赁服角色（对应 GET /v1/rentalservers/role/{serverId}）
 */
export interface RentalServerPlayer {
  entity_id: string
  name: string
  is_online: boolean
  head_image: string | null
  status: number
  create_time: number
}

/**
 * 租赁服多开账号角色（对应 GET /v1/rentalservers/multi/roles/{serverId}）
 */
export interface RentalServerMultiAccount {
  account_id: string
  account_name: string
  characters: RentalServerPlayer[]
}

/**
 * 租赁服多开启动项
 */
export interface RentalServerMultiCharacter {
  accountId: string
  characterId: string
  /** 线路 key：default / cmcc / ctcc / cucc */
  line?: string
}

/**
 * 游玩收藏的服务器类型
 */
export type FavoriteType = 'netserver' | 'rental'

/**
 * 游玩收藏项（对应后端 EntityFavoriteItem）
 */
export interface FavoriteItem {
  type: FavoriteType
  server_id: string
  name: string
  subtitle: string
  description: string
  image_url: string
  version: string
  extra: string
  favorited_at: number
}

export interface ProxyInstance {
  id: string
  interceptor_service: {
    server_port: number
    server_ip: string
  }
  game_status: number
  launcher: {
    start_name: string
    game_version: string
    server_name: string
    server_id: string
    character_id: string
    character_name: string
    game_type: number
    user_id: string
    server_ip: string
    server_port: number
  }
}

/**
 * 插件信息（对应后端 EntityPlugin）
 */
export interface PluginInfo {
  id: number
  name: string
  version: string
  description: string
  /** 插件标签 */
  tag: string
  /** 插件状态：1 已启用 / 2 已禁用 / 3 已删除 */
  status: number
  /** 是否官方插件 */
  isOfficial: number
  downloadCount: number
  authorName: string
  downloadUrl: string
  downloadSha256: string
  fileSize: number
  createdAt: string
  updatedAt: string
  /** 依赖插件 */
  dependencies: PluginInfo[]
}

/**
 * 插件状态（对应后端 EntityPluginStatus）
 * status: -1 未安装 / 0 未启用 / 1 已启用 / 3 插件自身或依赖已禁用或已删除（禁止安装）
 */
export interface PluginStatus {
  status: -1 | 0 | 1 | 3
  plugin: PluginInfo
}

/**
 * 涅槃账号登录结果（对应后端 LoginNirvana）
 */
export interface NirvanaLoginInfo {
  token: string
}

/**
 * 涅槃账号信息（对应后端 NirvanaAccountInfo）
 */
export interface NirvanaAccountInfo {
  days: number
  nac4399Free: number
  nac4399Count: number
}

export interface SystemConfig {
  hide_account: boolean
  auto_login_game: boolean
  auto_login_game_cookie: boolean
  auto_update_plugin: boolean
  nirvana_account: string
  nirvana_token: string
  netease_device: unknown
  netease_unique: string
  theme: string
  packet_exception_enable: boolean
}

export interface VersionInfo {
  version: string
  id: number
  mode: string
  arch: string
}

export interface HomeAd {
  name: string
  description: string
}

export interface HomeInfo {
  to_shop: string[]
  advertisement: HomeAd[]
  announcement: HomeAd[]
}

export interface PageQuery {
  offset?: number
  pageSize?: number
  name?: string
  version?: string
}

/**
 * 主队列任务状态（对应后端 MainQueueTaskStatusEnum）
 */
export type MainQueueTaskStatus = 0 | 1 | 2 | 3 | 4 | 5 | 6

/**
 * 主队列任务项（对应后端 EntityMainQueueTaskItem）
 */
export interface MainQueueTaskItem {
  name: string
  /** 进度百分比 0-100 */
  progress: number
  items: MainQueueTaskItem[]
}

/**
 * 主队列任务（对应后端 EntityMainQueueTask）
 */
export interface MainQueueTask extends MainQueueTaskItem {
  id: string
  status: MainQueueTaskStatus
  createdAt: string
}

