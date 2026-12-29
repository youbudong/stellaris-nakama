# 服务端部署

[中文](deployment.md) | [English](deployment.en.md)

## 前提

- 一台 Linux 服务器，或支持 Docker Compose 的环境；
- Docker / Docker Compose；
- 能够拉取 `heroiclabs/nakama`、`heroiclabs/nakama-pluginbuilder` 和 PostgreSQL 镜像；
- 构建 Go 插件时能够访问 Go 模块代理（默认 `proxy.golang.org`，可用 `GOPROXY` 覆盖），
  依赖通过 `go.mod` / `go.sum` 下载，不使用 `vendor/`；
- 如果要公网使用，需要域名、TLS 和防火墙配置。

## 启动

```bash
cd server
cp ../.env.example .env
# 修改 .env 中的 POSTGRES_PASSWORD
docker compose up -d --build
```

启动后：

- `0.0.0.0:7350`：游戏 API / WebSocket；
- `127.0.0.1:7351`：Nakama Console，仅本机访问；
- PostgreSQL 只在 Docker 内部网络，不暴露。

查看日志：

```bash
docker compose logs -f nakama
```

## 服务器密钥

默认配置使用 Nakama 的默认密钥 `defaultkey`。这只适合测试。

修改 `server/local.yml`：

```yaml
socket:
  server_key: "your-strong-random-key"
```

重启后，所有客户端启动游戏时必须使用相同的 `-nakama_key`。

## 公网与 TLS

默认不包含 Traefik/Caddy 配置，避免和现有服务器冲突。公网部署时请：

- 使用独立反向代理或 Traefik 提供 TLS；
- 让游戏客户端使用 `-nakama_ssl=true`；
- 只开放必要端口；
- 不要把 7351 Console 暴露到公网；
- 不要把 PostgreSQL 暴露到公网。

## 升级

Nakama、Go 插件和 `nakama-common` 需要保持版本对应：

- Nakama `3.16.0`
- `nakama-common` `v1.27.0`
- Go 构建工具链 `1.20.3`

升级 Nakama 前先确认插件接口和 Go 版本兼容。
