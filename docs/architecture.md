# 架构说明

[中文](architecture.md) | [English](architecture.en.md)

## 连接路径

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

服务器只负责房间、认证和实时数据转发，不计算 Stellaris 游戏状态。游戏状态由
Stellaris 客户端和主机游戏逻辑维护。

## Match Handler

match handler 名为 `jomini`，注册：

- RPC `list_matches`
- RPC `create_jomini_match`
- match handler `jomini`

房间列表的 label 包括：

- `game_name: "stellaris"`
- `host_user_id`
- `presence_count`
- `status`
- `custom_data.max_players`
- 版本、平台、mod 等字段

客户端在游戏内房间列表选择房间；不需要 `+connect_nakama` 或启动时传入 match ID。

## 数据转发

群星通过 match data 的 `opcode 8/255` 传输游戏网络数据。服务器必须把数据转发给
正确的发送者对象，否则客户端无法区分主机和客机。转发时保留：

- 原始 `sender`
- 原始 `reliable` 标志

路由为主星型：

```text
主机  -> 所有客机
客机  -> 只发给主机
```

如果服务器把客机 A 的数据直接发给客机 B，客户端会记录：

```text
Unexpectedly received data from non-host user!
```

并可能导致事件或状态 OOS。

## 运行时差异

- **Server（Linux/Docker）**：使用 Go 原生插件 `stellaris.so`。
- **All-in-One（Windows 单文件）**：使用 JavaScript match handler，因为 Go
  `plugin` 加载机制不支持 Windows。

两套 handler 的协议、RPC 名称、标签、星型路由和 tickRate 应保持一致。
All-in-One 需要额外监听本地 PostgreSQL 端口，并把 7350 暴露给局域网。

## 进程关系

All-in-One 虽然以单个 Windows 文件发布，但运行时会释放并启动：

```text
主 exe
├─ postgres.exe   （本地数据库）
└─ nakama.exe     （Windows 版 Nakama + JS match handler）
```

这不是单进程应用；首次运行和退出时需要管理这些子进程。
