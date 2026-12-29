# 排查与已知问题

[中文](troubleshooting.md) | [English](troubleshooting.en.md)

## 客机能看到房间但进入不了

检查服务器是否把原始 `sender` 传回给客户端。数据转发时丢 sender 会导致游戏网络
握手无法完成，客户端可能一直显示“正在连接”。

正确的转发调用必须保留：

- `sender`
- `reliable`
- 主客机星型路由

## WebSocket 1009 / message too big

群星游戏数据包可能达到几百 KB。Nakama 默认 4KB 消息上限会关闭连接：

```text
Socket onDisconnect ... Code: 1009
```

本项目将 `socket.max_message_size_bytes` 调到 4MB，`max_request_size_bytes` 调到 1MB。

## 客机日志出现非主机数据

```text
Unexpectedly received data from non-host user!
```

表示服务器把另一个客机的数据直接发给了客机。需要检查星型路由是否正确：

```text
主机 -> 所有客机
客机 -> 只发给主机
```

## 反复 `RANDOM_COUNT` OOS

在 Stellaris 4.6.2 上，`TrueMultiThreadingStellaris` 是已知诱因：

- 即使双方使用相同的版本校验码，只要启用了该 mod，也可能反复 OOS；
- 只关闭某个 MTS 子选项不一定解决；
- 建议在多人游戏前彻底禁用该 mod。

参考：

- https://github.com/tom63001/TrueMultiThreadingStellaris/issues/25

另外：

- 主机和客机的 mod/DLC 实际加载列表应一致；
- 只比较版本校验码无法排除 mod 差异；
- 热加入可能触发其他 4.6.2 OOS，尽量让客机在主机开始前进入大厅。

## 日志中的事件脚本错误

以下错误不一定是 OOS 根因，可能是游戏脚本噪音：

```text
Invalid context switch [event_target:refugee_pop]
Invalid context switch [owner]
```

如果 OOS 继续发生，应同时查看主机和客机同一时间的 `error.log`、`oos/` 目录和
存档，确定具体事件和触发时间，不要只根据一行 `Invalid context switch` 修改游戏文件。

## SmartScreen / Smart App Control

发布包未签名，Windows 可能提示“未知发布者”，Smart App Control 也可能直接拦截。

- 可以核对源码和 SHA-256；
- 可以从源码自行编译；
- 自行编译不会自动获得可信签名，SAC 仍可能检查；
- 不建议用户长期关闭安全功能。

后续可以在 CI 中接入 SignPath Foundation（开源）或商业 OV 证书；All-in-One
内嵌的 Nakama/PostgreSQL 子进程也需要考虑签名策略。

## 服务端日志级别

默认使用 `INFO`。`DEBUG` 会记录大量原始游戏数据，只适合短时间抓包诊断；诊断后要改回
`INFO`。
