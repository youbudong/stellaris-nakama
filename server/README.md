# Nakama Server (Linux / Docker)

[中文](README.md) | [English](README.en.md)

面向长期开服 / 公网部署的 Linux 服务端镜像，包含：

- Nakama `3.16.0`
- PostgreSQL `12.2`
- Go match handler `stellaris.so`

服务器只做认证、房间和 match 数据转发，不计算游戏状态。

## 部署与使用

```bash
cd server
cp ../.env.example .env
# 编辑 .env，设置 POSTGRES_PASSWORD
docker compose up -d --build
```

启动后：

- `7350/tcp`：游戏 API / WebSocket，开放给玩家；
- `127.0.0.1:7351/tcp`：Console，仅本机；
- PostgreSQL 只在 Docker 内部网络，不暴露。

查看日志：

```bash
docker compose logs -f nakama
```

### 服务器密钥

默认使用 Nakama 的默认密钥 `defaultkey`，只适合测试。修改 `local.yml`：

```yaml
socket:
  server_key: "your-strong-random-key"
```

重启后，所有客户端启动游戏时必须使用相同的新密钥。

### 公网与 TLS

默认不包含 Traefik/Caddy 配置，避免和现有服务器冲突。公网部署请自行配置：

- TLS 反向代理；
- 游戏客户端使用 `-nakama_ssl=true`；
- 只开放必要端口；
- 不要把 7351 Console 或 PostgreSQL 暴露到公网。

完整步骤见 [docs/deployment.md](../docs/deployment.md)。

## 配置

- `local.yml`：Go 运行时配置
- `local.js.yml`：JS fallback 配置，供 All-in-One / 对照测试参考
- `Dockerfile`：构建 Go 插件 + Nakama 镜像
- `docker-compose.yml`：PostgreSQL + Nakama

## 从源码构建

Go 插件使用 `heroiclabs/nakama-pluginbuilder:3.16.0` 构建，随后复制到
`heroiclabs/nakama:3.16.0`。Go 版本和 `nakama-common` 版本必须保持匹配：

- Go `1.20.3`
- `nakama-common` `v1.27.0`

依赖只通过 `go.mod` / `go.sum` 管理，不使用 `vendor/`；构建镜像时由
`go mod download` 从 Go 模块代理下载依赖（`proxy.golang.org` 或 `GOPROXY` 指定的源），
因此构建环境需要能访问该代理。

升级 Nakama 前先确认插件接口和 Go 版本兼容。

## 注意点

- match 数据路由为主机星型：主机 → 所有客机，客机 → 主机；
- 转发时保留原始 sender 和 reliable 标志；
- socket 消息上限 4MB，避免大数据包触发 WebSocket 1009；
- match tickRate 10；
- `+connect_nakama` 不需要，房间通过游戏内列表加入；
- 主机和客机的游戏版本、DLC、mod 列表应保持一致。
