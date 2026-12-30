# FantNEL2

FantNEL2 是涅槃科技开发的完全脱离盒子项目，俗称脱盒，基于 **.NET 10 + Vue 3** 构建：后端以控制台宿主形式运行内置 Web 服务（EmbedIO），前端页面通过系统默认浏览器访问，统一管理网络服、租赁服、游戏账号、多开实例、插件与代理。

## ✨ 主要功能

- **登录与账号**：支持 邮箱/短信登录（含安全验证）、4399 账号登录、Cookie/sAuth
- 账号续期：避免因为关闭了 FantNEL2 导致下次启动时需要重新登陆账号
- **网络服**：浏览服务器列表与详情，支持多开管理
- **租赁服**：浏览租赁服列表与详情、支持多开管理
- **多开与代理**：启动代理服务、编排多开实例、管理主队列任务与代理状态
- **插件**：插件安装/自动更新、插件管理与插件商城
- **其他**：游玩收藏、主题切换、系统设置、运行日志查看

## 🧱 技术栈

| 层次   | 技术                                                    |
| ---- | ----------------------------------------------------- |
| 后端   | .NET 10、EmbedIO                                       |
| 前端   | Vue 3、TypeScript、Vite、Vue Router、Tailwind CSS 4、Axios |
| 运行形态 | 控制台宿主 + 本地 Web 服务（默认从端口 `13521` 起探测可用端口）+ 浏览器界面       |

## 📁 项目结构

```text
FantNEL2/
├── FantNEL2/                    # .NET 解决方案
│   ├── FantNEL2.Desktop/        # 控制台宿主入口，自动打开浏览器
│   ├── Nirvana.Services/        # 内置 Web 服务、控制器与路由注册
│   ├── Nirvana.Main/            # 核心业务：客户端、管理器、服务与实体
│   ├── Nirvana.Development/     # 游戏连接、数据包与插件相关实现
│   └── Nirvana.Common/          # 公共配置、模型与工具类
├── fantnel-src/                 # Vue 3 前端源码
├── update/                      # 增量更新文件输出目录
├── vue-build.command            # 前端构建脚本
├── update-check.command         # 增量更新文件比对（调用 update-check.py）
├── request_debug_server.py      # 调试辅助脚本
└── LICENSE.txt                  # GPL-3.0 许可证
```

## 🛠️ 环境要求

- **.NET SDK**：10.0 及以上（见 `FantNEL2/global.json`）
- **Node.js**：`^22.18.0` 或 `>=24.12.0`

## 🚀 本地开发

1. 安装前端依赖并启动 Vite 开发服务器：

```bash
cd fantnel-src
npm install
npm run dev
```

2. 启动后端（开发模式下关闭更新检查，并指定页面地址为 Vite 开发服务器）：

```bash
dotnet run --project FantNEL2/FantNEL2.Desktop -- --update_false --update_ui_false --splash_uri http://localhost:5173/
```

Vite 已将 `/api` 代理至 `http://localhost:13521`。若需调试构建后的前端页面，可执行 `./vue-build.command` 重新生成 `fantnel-src/dist`，并在启动时附带 `--update_static_false` 避免启动更新覆盖本地构建产物。

### 启动参数

| 参数                       | 说明                      |
| ------------------------ | ----------------------- |
| `--no-open`              | 启动后不自动打开系统默认浏览器         |
| `--splash_uri <url>`     | 指定打开的页面地址（如 Vite 开发服务器） |
| `--update_false`         | 关闭应用更新检查                |
| `--update_ui_false`      | 关闭 UI 资源更新检查            |
| `--update_static_false`  | 关闭静态资源更新检查              |
| `--update_updater_false` | 关闭更新器资源检查               |

## 📦 构建

以下命令在仓库根目录执行（Windows 下直接粘贴到 cmd / PowerShell 即可；请先安装 .NET SDK 10.0）。

构建前端（产物位于 `fantnel-src/dist`）：

```bash
cd fantnel-src && npm install && npm run build
```

发布后端（Portable / Release，产物位于 `FantNEL2/FantNEL2.Desktop/bin/Release/net10.0/publish`）：

```bash
dotnet publish FantNEL2/FantNEL2.Desktop/FantNEL2.Desktop.csproj -c Release -f net10.0 -o FantNEL2/FantNEL2.Desktop/bin/Release/net10.0/publish
```

增量更新文件比对：

```bash
python update-check.py
```

该脚本会将本地 publish 目录与远端更新清单中 SHA256 不一致的文件复制到 `update/` 目录，便于发布差异更新。

## 📄 许可证

本项目基于 [GNU General Public License v3.0](LICENSE.txt) 开源。

## 👥 开发团队

**涅槃科技**

- 开发者: 风横
- QQ: 3547694806
- 邮箱: <fengheng1111@126.com>

**涅槃频道**

- QQ 频道: 请前往官网来加入涅槃频道

## 🌐 官方资源

- **官方网站**: <https://npyyds.top/>
- **Gitea 主仓库**: <https://git.npyyds.top/nirvana/FantNEL2>
- **Gitee 镜像仓库**: <https://gitee.com/fengheng1111/FantNEL2>
- **GitHub 镜像仓库**: <https://github.com/fengheng1111/FantNEL2>

***

*最终解释权归于 涅槃科技 所有*
