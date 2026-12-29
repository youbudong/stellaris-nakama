# Nakama Server (Linux / Docker)

English | [中文](README.md)

A Linux server image for long-running / public deployments, containing:

- Nakama `3.16.0`
- PostgreSQL `12.2`
- Go match handler `stellaris.so`

The server only handles authentication, rooms, and match data forwarding; it does
not compute game state.

## Deploy and Use

```bash
cd server
cp ../.env.example .env
# edit .env and set POSTGRES_PASSWORD
docker compose up -d --build
```

After startup:

- `7350/tcp`: game API / WebSocket, open to players;
- `127.0.0.1:7351/tcp`: Console, local only;
- PostgreSQL is only on the Docker internal network and is not exposed.

View logs:

```bash
docker compose logs -f nakama
```

### Server Key

The default is Nakama's default key `defaultkey`, which is only suitable for
testing. Edit `local.yml`:

```yaml
socket:
  server_key: "your-strong-random-key"
```

After restarting, all clients must launch the game with the same new key.

### Public Access and TLS

By default no Traefik/Caddy configuration is included, to avoid conflicts with
existing servers. For public deployments configure:

- a TLS reverse proxy;
- `-nakama_ssl=true` for game clients;
- only the necessary ports;
- never expose the 7351 Console or PostgreSQL to the public internet.

See [docs/deployment.en.md](../docs/deployment.en.md) for the full steps.

## Configuration

- `local.yml`: Go runtime configuration
- `local.js.yml`: JS fallback configuration, for All-in-One / comparison testing
- `Dockerfile`: builds the Go plugin + Nakama image
- `docker-compose.yml`: PostgreSQL + Nakama

## Building from Source

The Go plugin is built with `heroiclabs/nakama-pluginbuilder:3.16.0` and then
copied into `heroiclabs/nakama:3.16.0`. The Go and `nakama-common` versions must
stay matched:

- Go `1.20.3`
- `nakama-common` `v1.27.0`

Dependencies are managed only via `go.mod` / `go.sum` (no `vendor/`); during image
builds `go mod download` fetches them from the Go module proxy (`proxy.golang.org`
or the source specified by `GOPROXY`), so the build environment must be able to
reach that proxy.

Before upgrading Nakama, confirm that the plugin interface and Go version are
compatible.

## Notes

- match data routing is host-star: host → all guests, guest → host;
- forwarding preserves the original sender and reliable flag;
- the socket message limit is 4 MB to avoid WebSocket 1009 on large packets;
- match tickRate 10;
- `+connect_nakama` is not needed; rooms are joined via the in-game list;
- hosts and guests should have the same game version, DLC, and mod list.
