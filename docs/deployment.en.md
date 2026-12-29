# Server Deployment

English | [中文](deployment.md)

## Prerequisites

- a Linux server or an environment supporting Docker Compose;
- Docker / Docker Compose;
- ability to pull `heroiclabs/nakama`, `heroiclabs/nakama-pluginbuilder`, and PostgreSQL images;
- while building the Go plugin, access to the Go module proxy (default `proxy.golang.org`, overridable via `GOPROXY`); dependencies are downloaded via `go.mod` / `go.sum` with no `vendor/`;
- for public use: a domain, TLS, and firewall configuration.

## Start

```bash
cd server
cp ../.env.example .env
# edit POSTGRES_PASSWORD in .env
docker compose up -d --build
```

After startup:

- `0.0.0.0:7350`: game API / WebSocket;
- `127.0.0.1:7351`: Nakama Console, local access only;
- PostgreSQL is only on the Docker internal network and is not exposed.

View logs:

```bash
docker compose logs -f nakama
```

## Server Key

The default configuration uses Nakama's default key `defaultkey`. This is only
suitable for testing.

Edit `server/local.yml`:

```yaml
socket:
  server_key: "your-strong-random-key"
```

After restarting, all clients must launch the game with the same `-nakama_key`.

## Public Access and TLS

By default no Traefik/Caddy configuration is included, to avoid conflicts with
existing servers. For public deployments:

- provide TLS via a dedicated reverse proxy or Traefik;
- have game clients use `-nakama_ssl=true`;
- open only necessary ports;
- do not expose the 7351 Console to the public internet;
- do not expose PostgreSQL to the public internet.

## Upgrading

Nakama, the Go plugin, and `nakama-common` must stay version-compatible:

- Nakama `3.16.0`
- `nakama-common` `v1.27.0`
- Go build toolchain `1.20.3`

Before upgrading Nakama, confirm that the plugin interface and Go version are
compatible.
