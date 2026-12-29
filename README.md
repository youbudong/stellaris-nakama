# stellaris-nakama

[中文](README.md) | [English](README.en.md)

非官方的 Stellaris 多人联机 Nakama 兼容实现：用 Nakama 完成房间、认证和
实时数据转发，让 Stellaris 通过官方 Nakama 模式连到自建或局域网内的服务器。

> **状态：实验性项目，未签名发布。**
>
> 本项目与 Paradox Interactive、Heroic Labs 没有关联。玩家需要自行拥有正版
> Stellaris。项目不包含游戏本体、DLC 或未授权 mod。

## 1. 实现了什么

### 群星的两种联机模式

群星目前有两套多人联机后端：**Steam** 和 **Nakama**。两者的区别在游戏数据的网络
路径，不是游戏规则；它们都是游戏官方自带的模式。

| | Steam 模式 | Nakama 模式 |
|---|---|---|
| 网络路径 | 玩家之间通过 Steam 联机后端建立 P2P 连接，NAT 穿透/中继由 Steam 处理 | 每个玩家连接同一个 Nakama 服务器，由服务器在主机和客机之间转发 |
| P2P | 有（必要时经 Steam 中继） | **没有**，所有游戏数据都经过 Nakama 服务器，没有玩家到玩家的直连 |
| 流量负担 | 主要在游戏主机与玩家之间的连接上，游戏主机的上行带宽尤其重要 | 主要在 Nakama 服务器的入站/出站带宽和延迟上；游戏主机也只是服务器的一个客户端 |
| 对玩家的网络要求 | 需要 Steam 登录，并依赖 Steam 的 NAT 穿透/中继能够成功 | 每个玩家只要能出站访问服务器地址和端口即可；玩家之间不需要互相可达，客机也不需要为游戏端口做映射 |
| 本项目 | 不实现、不代理 Steam P2P | 本项目提供的能力 |

一句话：Steam 模式在玩家之间建立 P2P 连接（必要时经 Steam 中继）；Nakama 模式没有
P2P，所有流量都经过 Nakama 服务器。

几个容易混淆的点：

- **Steam 版本默认是 Steam 模式**：Stellaris 从 Steam 正常启动时默认使用 Steam
  后端；本项目通过启动参数 `-nakama` 强制它连接指定的 Nakama 服务器。手动启动
  游戏时也应带上同样的参数，否则默认不会连接这里填写的 Nakama 服务器。
- **Steam 只负责启动游戏**：启动器里的“Steam 路径”用于通过 Steam 启动 Stellaris、
  登录和校验游戏所有权。即使游戏是从 Steam 启动的，只要带了 `-nakama` 参数，
  游戏数据也不会走 Steam P2P。
- **游戏主机 ≠ 网络服务器**：这里的“主机”是游戏里的房主。Nakama 模式下，房主和
  客机一样都是 Nakama 服务器的客户端；需要被其他玩家访问的是运行 Nakama 的那台
  机器，而不一定是“开游戏”的那台机器（All-in-One 只是把两者放在同一台电脑上）。
- **服务器必须可达**：Nakama 模式下，所有玩家都要能访问运行 Nakama 的机器；跨网络
  使用需要可用的公网地址、端口映射或反向代理。
- **没有 P2P 回退**：Nakama 模式不会在服务器不可用时改用 Steam P2P 或玩家直连。
  服务器不可达、带宽不足或延迟高时，表现为无法连接或卡顿，需要修服务器或网络。
- **不能混用模式**：所有玩家应使用 Nakama 模式并连接同一个 Nakama 服务器；一部分
  人用默认 Steam 模式、一部分人用 Nakama 模式，不会进入同一个房间。

### 核心能力

- 群星使用官方 Nakama 模式，不修改游戏本体和 `nakama-sdk.dll`；
- 房间由游戏内房间列表选择；
- match handler 注册 `jomini` 房间，以及 `list_matches` / `create_jomini_match` 两个 RPC；
- 主机星型路由：主机 → 所有客机，客机 → 主机；
- 转发时保留原始发送者 `sender` 和 `reliable` 标志；
- socket 消息上限调到 4MB，避免群星大数据包触发 WebSocket 1009；
- match tickRate 默认 10；
- 服务端只处理房间、认证和数据转发，不计算也不保存 Stellaris 游戏状态。

### 三个发布产物

| 产物 | 适合谁 | 平台 | 说明 |
|---|---|---|---|
| **Client Launcher** | 只想加入别人房间的玩家 | Windows 10/11 x64 | 轻量启动器，填写房主提供的信息后启动 Steam/Stellaris |
| **All-in-One** | 想自己当主机、又不想装服务器的 Windows 玩家 | Windows 10/11 x64 | 单文件便携 exe，内置本地 Nakama（JS 运行时）和 PostgreSQL，也可以作为客机连接远程服务器 |
| **Server** | 想长期开服、公网开服的服主 | Linux / Docker | Nakama + PostgreSQL + Go match 插件 |

### 不包含

- 不实现或代理 Steam P2P 模式，也不提供 VPN / 虚拟局域网；只提供官方 Nakama 模式；
- 不包含游戏本体、DLC 或 mod，也不绕过 Steam 登录和游戏所有权校验；游戏内账号绑定提示可按说明选择“跳过绑定”；
- 不提供公共服务器，需要自己开房或自建服务器；
- 不修复游戏本身的问题：mod/DLC 差异、热加入等造成的 OOS 不在本项目处理范围内。

## 2. 怎么使用

> 启动器和 All-in-One 界面支持中文 / English，可在窗口右上角切换；首次运行会根据系统语言自动选择中文或英文（其他语言默认英文），之后记住选择。

### 2.1 先选对文件

到本仓库的 [**Releases**](https://github.com/youbudong/stellaris-nakama/releases/latest) 页面下载：

- 只当客机加入别人的房间 → `StellarisNakama-Client-<版本>-win-x64.zip`
- 在 Windows 上当主机 → `StellarisNakama-AllInOne-<版本>-win-x64.exe`
- 自建服务器 → 使用 GHCR 镜像 `ghcr.io/<github-owner>/stellaris-nakama-server:<tag>`，或从源码构建

发布包未签名，SmartScreen / Smart App Control 可能提示或拦截；校验方法和安全说明见
[3.4 注意点](#34-注意点)。

### 2.2 作为客机：加入别人的房间

1. 解压下载的 Client Launcher，确认电脑上的 Steam 已登录并拥有 Stellaris。
2. 向房主确认四项信息：服务器地址、端口、是否使用 SSL、服务器密钥。
3. 打开启动器，填写信息后点击“启动游戏”。启动器会自动查找并复用 Steam，
   再通过 Steam 启动 Stellaris。
4. 进入游戏后打开“多人游戏”；如出现账号绑定提示，选择“跳过绑定”，然后在房间列表中选择房主的房间加入。
5. 所有玩家的游戏版本、DLC 和 mod 列表应保持一致。

| 字段 | 说明 |
|---|---|
| 服务器 IP / 域名 | 房主提供的地址；局域网内另一台电脑要填房主的局域网 IP，不能填 `127.0.0.1` |
| 端口 | 默认 `7350`；走 443 TLS 反向代理时填 `443` |
| 使用 SSL | 本机/局域网直连不勾选；远程 HTTPS/WSS 勾选 |
| 服务器密钥 | 默认 `defaultkey`；房主改过后要填新密钥 |
| Steam 路径 | 通常会自动找到，找不到时可以手动浏览选择 `steam.exe` |

- 本机示例：`127.0.0.1`、`7350`、不勾选 SSL、`defaultkey`。
- 远程示例：`example.com`、`443`、勾选 SSL。

> 表中的“Steam 路径”只用于启动游戏；使用本项目时，联机模式由 Nakama 参数决定，
> 不是 Steam P2P。

使用 **All-in-One** 的玩家同样可以加入远程/局域网房间：打开 exe，填写相同的
四项信息，然后点击“启动客机/远程游戏”即可，不需要启动本地服务器。

### 2.3 作为主机开房（Windows，All-in-One）

1. 下载并运行 `StellarisNakamaAllInOne.exe`。首次运行会把服务端运行时解压到
   `%LOCALAPPDATA%\StellarisNakama`，并初始化本地数据库，需要稍等片刻。
2. Windows 防火墙提示时允许游戏端口 `7350`。
3. 点击“启动本地服务器”，等待状态显示“本地服务器运行中（端口 7350）”，然后在
   “本机局域网 IP”下拉列表中选择与客机在同一局域网的那个 IP（列表会显示所有网卡，
   包括 VPN、Radmin、Hyper-V 等虚拟网卡）。
4. 点击“启动主机游戏”。
5. 把服务器地址（你的局域网 IP）、端口 `7350`、SSL 不勾选、服务器密钥告诉客机。
6. 在游戏内打开“多人游戏”；如出现账号绑定提示，选择“跳过绑定”，然后创建房间；客机在房间列表中选择它。
7. 退出程序时会停止本地 Nakama 和 PostgreSQL；本地数据会保留在运行时目录中。

注意：

- 客机若在另一台电脑上，必须填你的局域网 IP（或公网地址），不能填 `127.0.0.1`；
- 电脑有多个网卡（VPN、Radmin、Hyper-V 等虚拟网卡也算）时，请选择与客机处于同一局域网的那个 IP；
- 局域网模式下建议把服务器密钥从 `defaultkey` 改成自定义值，并同步告诉所有客机；
- 不要把 Console 端口 `7351` 暴露到局域网或公网。

### 2.4 部署服务器（Linux / Docker）

```bash
cd server
cp ../.env.example .env
# 编辑 .env，设置 POSTGRES_PASSWORD
docker compose up -d --build
```

启动后：

- `0.0.0.0:7350`：游戏 API / WebSocket，开放给玩家；
- `127.0.0.1:7351`：Nakama Console，仅本机访问；
- PostgreSQL 只在 Docker 内部网络，不暴露。

修改服务器密钥：编辑 [server/local.yml](server/local.yml) 中的
`socket.server_key`，重建并重启服务，然后让所有客户端填写同样的新密钥。

公网部署请自行配置 TLS 反向代理、防火墙和非默认密钥；游戏客户端使用
`-nakama_ssl=true`。完整步骤见 [docs/deployment.md](docs/deployment.md)。

### 2.5 遇到问题

常见现象与处理方式见 [docs/troubleshooting.md](docs/troubleshooting.md)，例如：

- 客机能看到房间但进不去：检查服务器是否保留原始 `sender` 和星型路由；
- 连接被关闭并报 `1009` / message too big：检查 4MB socket 上限配置；
- 反复 `RANDOM_COUNT` OOS：`TrueMultiThreadingStellaris` 目前存在已知兼容问题；这只是当前问题，不代表一直不能用，如果遇到可先暂时禁用该 mod 排查，等 mod 修复后再重新启用；
- SmartScreen / Smart App Control 拦截：发布包未签名，见 [3.4 注意点](#34-注意点)。

## 3. 原理、源码与注意点

> 普通玩家看到这里就够了，下面主要给服务器管理员和维护者看。

### 3.1 工作原理

```text
Stellaris 客户端
   │  -nakama -nakama_host=... -nakama_port=... -nakama_ssl=... -nakama_key=...
   │  WebSocket / HTTP
   ▼
Nakama
   │  match handler "jomini"
   │  RPC list_matches / create_jomini_match
   ▼
PostgreSQL
```

- 服务器只负责房间、认证和实时数据转发；
- 游戏通过 match data 的 `opcode 8/255` 传输网络数据，服务器需把数据转发给正确的
  发送者对象；
- 主机 → 所有客机，客机 → 主机；如果客机 A 的数据直接发给客机 B，客户端会报
  `Unexpectedly received data from non-host user!`，可能导致 OOS；
- 房间 label 包含 `game_name: "stellaris"`、`host_user_id`、`presence_count`、
  `status`、`custom_data.max_players`、版本、平台、mod 等字段，供游戏内房间列表使用；
- 两种运行时实现：Linux 服务器用 Go 原生插件 `stellaris.so`；All-in-One 用
  JavaScript match handler（Go `plugin` 机制不支持 Windows）。

更详细的设计见 [docs/architecture.md](docs/architecture.md) 和
[docs/all-in-one.md](docs/all-in-one.md)。

### 3.2 源码结构

```text
.github/workflows/build.yml  CI 与 tag 发布流程
apps/
  client-launcher/    Windows 客户端启动器（C#/.NET Framework）
  all-in-one/         单文件 Windows 本地服务端 + 启动器
assets/
  StellarisNakama.ico  应用图标（两个 Windows 应用共用）
  StellarisNakama.png  图标预览
docs/
  architecture.md     架构与数据转发原理
  all-in-one.md       All-in-One 实现与注意点
  deployment.md       服务端部署
  troubleshooting.md  排查与已知问题
  release.md          发布与 CI 说明
scripts/
  fetch-third-party.ps1  下载构建 All-in-One 所需的第三方二进制
  generate-app-icon.ps1  生成应用图标（assets/）
server/
  go-plugin/          Go match handler（Linux Nakama 插件）
  fallback-js/        JavaScript match handler（All-in-One 使用）
  local.yml           Go 服务端配置
  local.js.yml        JS 服务端配置
  Dockerfile
  docker-compose.yml
tests/                星型路由集成测试
```

### 3.3 从源码构建与测试

- **Client Launcher**（需要 Windows 自带的 .NET Framework 4.x 编译器）：

  ```bat
  apps\client-launcher\build.cmd
  ```

- **All-in-One**：先准备 Nakama Windows 3.16.0 和 PostgreSQL Windows 12.2 二进制，
  再执行 `apps/all-in-one/build.ps1`；CI 用
  [scripts/fetch-third-party.ps1](scripts/fetch-third-party.ps1) 下载并校验第三方归档。
  详见 [apps/all-in-one/README.md](apps/all-in-one/README.md)。

- **Server**：`cd server && docker compose up -d --build`。Go 插件使用
  `heroiclabs/nakama-pluginbuilder:3.16.0` 构建，依赖通过 `go.mod` / `go.sum` 从
  Go 模块代理下载（不使用 `vendor/`），构建环境需要能访问 `proxy.golang.org` 或
  设置 `GOPROXY`。需保持这些版本匹配：

  - Nakama `3.16.0`
  - `nakama-common` `v1.27.0`
  - Go `1.20.3`

- **测试**：

  ```bash
  cd tests
  npm ci --ignore-scripts
  NAKAMA_HOST=127.0.0.1 NAKAMA_PORT=7350 NAKAMA_KEY=defaultkey npm run test:routing
  ```

  三客户端星型路由测试要求 Node.js 22+ 和本机已有运行中的 Nakama 服务端；
  All-in-One 自检使用 `StellarisNakamaAllInOne.exe --server-selftest <输出文件>`。

- **CI 与发布**：见 [.github/workflows/build.yml](.github/workflows/build.yml) 和
  [docs/release.md](docs/release.md)。Release 产出客户端压缩包、All-in-One 单文件 exe、
  `SHA256SUMS.txt`，服务端镜像发布到 GHCR。

### 3.4 注意点

- **默认密钥**：`defaultkey` 只适合开发/局域网测试，公开服务器必须修改；修改后所有
  客户端的 `-nakama_key` 或启动器里的密钥必须同步修改；
- **未签名发布**：Windows SmartScreen / Smart App Control 可能提示或拦截；请从源码
  构建或核对发布包 SHA-256，不建议长期关闭系统安全功能；
- **端口与暴露面**：不要公开暴露 PostgreSQL；Console 端口 7351 建议只绑定本机；
  公网游戏端口建议用 TLS 反向代理，不要让长期 `nakama_ssl=false` 的端口暴露在公网；
- **防火墙**：All-in-One 作为局域网主机时，首次启动需要允许 Windows 防火墙放行 7350；
- **游戏一致性**：主机和客机的游戏版本、DLC 和 mod 实际加载列表应保持一致，只比较
  版本校验码不足以排除 mod 差异；
- **已知兼容性问题**：`TrueMultiThreadingStellaris` 目前在 Stellaris 4.6.2 上存在已知
  问题，启用后可能反复 `RANDOM_COUNT` OOS；这只是目前存在的问题，不代表它一直不能
  用，遇到时可暂时禁用排查，等 mod 修复后再重新启用；客机中途重进会变成 hot-join，
  可能出现不同步，建议所有玩家先在大厅就位再由主机开始游戏；日志里的
  `Invalid context switch` 很多是游戏脚本的常规噪音；
- **第三方下载**：All-in-One 构建依赖 Nakama Windows 3.16.0 和 EDB PostgreSQL
  Windows 12.2 的下载地址，如上游变化需要更新
  [scripts/fetch-third-party.ps1](scripts/fetch-third-party.ps1)；
- **许可与归属**：本项目采用 MIT License，见 [LICENSE](LICENSE)；Nakama / nakama-common
  （Apache 2.0）、PostgreSQL（PostgreSQL License）等第三方组件及归属见 [NOTICE](NOTICE)
  和 [LICENSES/](LICENSES/)；初始 match/RPC 接口参考自
  [Puyodead1/nakama-stellaris](https://github.com/Puyodead1/nakama-stellaris)（MIT）。
  Stellaris 是 Paradox Interactive 的商标。
