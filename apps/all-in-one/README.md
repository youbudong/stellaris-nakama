# All-in-One (Windows)

[中文](README.md) | [English](README.en.md)

单个便携 Windows exe，面向不想单独部署服务端的玩家：本地启动 Nakama（Windows +
JS match handler）和 PostgreSQL，同时提供主机/客机启动游戏功能。

- 单文件：`StellarisNakamaAllInOne.exe`
- 运行时：Nakama Windows 3.16.0 + JS match handler + PostgreSQL 12.2
- match tickRate 10
- 不使用 Go 插件（Windows 不支持 Go `plugin`）
- 默认 key 为 `defaultkey`，界面会提示修改
- 界面支持中文 / English，可在右上角切换；首次运行会根据系统语言自动选择（其他语言默认英文），并记住选择
- 未签名发布

## 怎么使用

> 进入游戏后打开“多人游戏”；如出现账号绑定提示，选择“跳过绑定”即可，无需完成绑定。

### 当主机

1. 运行 `StellarisNakamaAllInOne.exe`。首次运行会把运行时解压到
   `%LOCALAPPDATA%\StellarisNakama\runtime\0.1.0\`，并初始化本地数据库；
   首次启动需要允许 Windows 防火墙放行 7350。
2. 在“本地服务器（主机模式）”区域点击“启动本地服务器”，等到状态显示
   “本地服务器运行中（端口 7350）”。
3. 在“本机局域网 IP”下拉列表中选择与客机在同一局域网的那个 IP（列表会显示所有网卡，包括虚拟网卡），然后点击“启动主机游戏”。
4. 把选中的局域网 IP、端口 7350、SSL 不勾选、服务器密钥告诉客机。
5. 客机在游戏内房间列表选择房主创建的房间。客机不能填 `127.0.0.1`。

### 当客机

1. 填写主机提供的服务器 IP/域名、端口、SSL 和密钥。
2. 点击“启动客机/远程游戏”。不会启动本地服务器。
3. 在游戏内“多人游戏”房间列表选择房主的房间。

### 运行流程

- 主机模式：启动 PostgreSQL，执行 `nakama migrate up`，启动 Nakama；主机游戏连接
  `127.0.0.1:7350`。
- 客机模式：不启动本地服务器，使用输入的远程主机连接。
- 程序退出时停止 Nakama 和 PostgreSQL，本地数据保留在运行时目录中。

## 注意点

- 首次运行会释放未签名的 `nakama.exe` / PostgreSQL 子进程；
- Smart App Control 可能拦截未签名子进程，SmartScreen 可能提示未知发布者；
- 不要把 Console 端口 7351 暴露到局域网或公网；
- 默认 key `defaultkey` 只适合开发/局域网测试，正式使用请修改；
- 局域网内另一台电脑不能填 `127.0.0.1`；
- 本地数据库目录会随版本运行时目录保留；
- 配置（包括界面语言）保存在 `%LOCALAPPDATA%\StellarisNakama\allinone-settings.ini`；
- 需要自行处理公网 IP、端口映射或反向代理，程序本身不提供 NAT 穿透；
- 主机模式不是 P2P：房主也连接本机 Nakama（`127.0.0.1`），客机连接同一个 Nakama 的局域网 IP，所有游戏数据都经服务器转发；
- 主机和客机应保持游戏版本、DLC 和 mod 一致。

## 从源码构建

运行时二进制不提交到仓库。构建前准备：

1. Nakama Windows 3.16.0 的 `nakama.exe`；
2. PostgreSQL Windows 12.2，目录中包含 `bin/`、`lib/`、`share/`；
3. 仓库中的 `server/fallback-js/stellaris/index.js`。

然后执行：

```powershell
.\build.ps1 `
  -NakamaExe "C:\path\to\nakama.exe" `
  -PgsqlDir "C:\path\to\pgsql" `
  -Output ".\StellarisNakamaAllInOne.exe"
```

`build.ps1` 会：

- 把 Nakama、PostgreSQL 最小运行文件、JS 模块放入临时 runtime 目录；
- 压缩为 `runtime.zip`；
- 将 zip 嵌入 exe 资源；
- 用 .NET Framework 4.x `csc.exe` 编译未签名 exe。

需要 .NET Framework 4.x 自带的编译器；Windows 10/11 通常已安装。
`build/` 目录和 exe 是构建产物，已在 `.gitignore` 中排除。
界面文案在 `UiText.cs` 中；新增语言时在 `UiText` 中加入对应字典和显示名即可。

### GitHub Actions

CI 使用 [`scripts/fetch-third-party.ps1`](../../scripts/fetch-third-party.ps1)
下载 Nakama Windows 3.16.0 和 PostgreSQL 12.2，再用 `build.ps1` 构建并做
`--server-selftest` 冒烟测试。下载的第三方二进制保存在 Actions cache 中，
不会提交到 Git。

## 测试模式

```powershell
StellarisNakamaAllInOne.exe --server-selftest C:\temp\selftest.txt
StellarisNakamaAllInOne.exe --server-serve C:\temp\ready.txt C:\temp\stop.txt
```

`--server-serve` 启动服务端后等待 `stop.txt` 出现，用于自动化测试。

开发测试可以用 `STELLARIS_NAKAMA_HOME` 把运行数据根目录改到工作区，
避免写入真实 AppData；正式运行不要设置这个变量。
