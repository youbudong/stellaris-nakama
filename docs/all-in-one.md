# All-in-One：实现与注意点

[中文](all-in-one.md) | [English](all-in-one.en.md)

## 实现了什么

发布一个单 Windows 文件，让用户在一台 Windows 10/11 x64 机器上：

- 启动本地 Nakama 服务端；
- 启动本地 PostgreSQL；
- 作为主机启动 Stellaris；
- 作为客机连接远程 Nakama 服务器。

## 怎么使用

操作步骤见 [apps/all-in-one/README.md](../apps/all-in-one/README.md)，这里只列流程：

1. 运行 exe，首次运行解压运行时并初始化本地数据库；
2. 主机模式：点击“启动本地服务器”，再点击“启动主机游戏”；
3. 客机模式：填写远程地址后点击“启动客机/远程游戏”；
4. 退出程序时停止 Nakama 和 PostgreSQL。

## 实现原理

### 关键约束

All-in-One 必须原生运行 Windows，因此不能使用 Go 插件：

```text
Go plugin 机制不支持 Windows
```

服务端因此改为：

- Windows 版 Nakama 3.16.0
- `server/fallback-js/stellaris/index.js`
- 便携 PostgreSQL 12.2
- match tickRate 10

### 单文件方式

发布一个便携 exe，内部嵌入压缩后的服务端运行时。首次运行时解压到：

```text
%LOCALAPPDATA%\StellarisNakama\runtime\<version>\
```

启动流程：

1. 解出 Nakama、PostgreSQL、JS 模块和配置；
2. 首次建库（`initdb`）；
3. 启动 PostgreSQL（只监听本机数据库端口 55432）；
4. 执行 `nakama migrate up`；
5. 启动 Nakama（监听 0.0.0.0:7350，让局域网客机连接）；
6. 主机模式：Steam 启动 Stellaris 连接 `127.0.0.1`；
7. 客机模式：Steam 启动 Stellaris 连接用户填写的远程 host；
8. 退出程序时按顺序停止 Nakama 和 PostgreSQL。

### UI

- 界面语言切换（中文 / English，首次按系统语言自动选择，其他语言默认英文，选择会保存）；
- 主机模式 / 客机模式切换；
- 本地服务器启动、停止、状态；
- 本机局域网 IP 列表（显示所有网卡，包括虚拟网卡，可选择与客机同局域网的 IP）；
- 服务器密钥（默认 `defaultkey`，提示用户修改）；
- Steam 路径检测；
- 日志入口；
- 防火墙提示。

### 当前实现状态

已实现并验证：

- 单 exe 内嵌 Nakama Windows 3.16.0、PostgreSQL 12.2 最小文件和 JS 模块；
- 首次运行解压到 `%LOCALAPPDATA%\StellarisNakama\runtime\0.1.0`；
- PostgreSQL 初始化、Nakama 迁移和启动；
- 本地 3 客户端星型路由测试通过；
- 退出时停止子进程。

构建需要自行提供 Nakama Windows/PostgreSQL 二进制，命令见
[apps/all-in-one/README.md](../apps/all-in-one/README.md)。

## 注意点

- 单文件 exe 会释放 Nakama/PostgreSQL 未签名子进程；
- Smart App Control 可能拦截这些子进程；
- 首次启动需要防火墙放行 7350；
- 不要把 Console 端口 7351 暴露到局域网或公网；
- 本地数据库占磁盘，且保存在运行时版本目录下；
- 便携 exe 体积包含 Nakama 和 PostgreSQL，体积会明显大于纯启动器；
- 目前未做代码签名，也未将 Nakama/PostgreSQL 作为仓库源码分发。
