# stellaris-nakama

An unofficial Nakama-compatible multiplayer implementation for Stellaris: rooms,
authentication, and real-time data forwarding are handled by Nakama, so Stellaris
can use its official Nakama mode to connect to a self-hosted server or one on your
local network.

English | [中文](README.md)

> **Status: experimental project, unsigned releases.**
>
> This project is not affiliated with Paradox Interactive or Heroic Labs. Players
> must own a legitimate copy of Stellaris. The project does not include the game,
> DLC, or unauthorized mods.

## 1. What It Implements

### Stellaris' Two Multiplayer Modes

Stellaris has two multiplayer backends: **Steam** and **Nakama**. They differ in how
game data travels, not in game rules; both are official game modes.

| | Steam mode | Nakama mode |
|---|---|---|
| Network path | Players connect peer-to-peer through Steam's multiplayer backend; Steam handles NAT traversal/relay | Every player connects to the same Nakama server, which forwards data between the host and guests |
| P2P | Yes (through Steam relay when needed) | **No.** All game data goes through the Nakama server; there is no direct player-to-player connection |
| Traffic load | Mostly on the connections between the game host and players; the host's upload bandwidth matters most | Mostly on the Nakama server's inbound/outbound bandwidth and latency; the game host is just another server client |
| Player network requirements | Steam sign-in, plus whatever Steam's NAT traversal/relay can achieve | Each player only needs outbound access to the server address and port; players do not need to reach each other, and guests do not need to forward game ports |
| This project | Does not implement or proxy Steam P2P | What this project provides |

In short: Steam mode is peer-to-peer between players (with Steam relay when needed);
Nakama mode has no P2P: all traffic goes through the Nakama server.

Common points of confusion:

- **The Steam version defaults to Steam mode**: Stellaris normally uses the Steam
  backend when launched from Steam; this project passes `-nakama` to force it to
  connect to the given Nakama server. Manual launches should use the same arguments
  too, otherwise they will not connect to the Nakama server entered here by default.
- **Steam only launches the game**: the launcher's “Steam path” starts Stellaris
  through Steam, signs in, and verifies ownership. Even when the game is launched
  from Steam, gameplay data does not use Steam P2P as long as the `-nakama`
  arguments are present.
- **Game host ≠ network server**: the “host” is the player who owns the game
  session. In Nakama mode, the host and guests are both clients of the Nakama
  server; the machine other players must reach is the one running Nakama, not
  necessarily the one running the game (All-in-One simply puts both on the same
  computer).
- **The server must be reachable**: in Nakama mode, every player must be able to
  reach the machine running Nakama; using it across networks requires a usable
  public address, port mapping, or reverse proxy.
- **No P2P fallback**: if the server is unreachable, Nakama mode does not switch to
  Steam P2P or direct player connections. Low bandwidth or high latency means
  failed connections or lag; fix the server or network.
- **Don't mix modes**: all players should use Nakama mode and connect to the same
  Nakama server; a mix of default Steam mode and Nakama mode will not form one
  room.

### Core Features

- Stellaris uses its official Nakama mode; neither the game nor `nakama-sdk.dll` is modified;
- rooms are selected from the in-game room list;
- the match handler registers the `jomini` room and two RPCs: `list_matches` / `create_jomini_match`;
- host-star routing: host → all guests, guest → host;
- forwarding preserves the original `sender` and `reliable` flags;
- the socket message limit is raised to 4 MB to avoid WebSocket 1009 on large Stellaris packets;
- match tickRate defaults to 10;
- the server only handles rooms, authentication, and data forwarding; it neither computes nor stores Stellaris game state.

### Three Release Artifacts

| Artifact | Intended for | Platform | Notes |
|---|---|---|---|
| **Client Launcher** | Players who only want to join someone else's room | Windows 10/11 x64 | Lightweight launcher that starts Steam/Stellaris after the host's connection details are entered |
| **All-in-One** | Windows players who want to host without installing a server | Windows 10/11 x64 | Single-file portable exe with embedded local Nakama (JS runtime) and PostgreSQL; can also join a remote server as a guest |
| **Server** | Admins who want long-running or public servers | Linux / Docker | Nakama + PostgreSQL + Go match plugin |

### Not Included

- no Steam P2P backend, proxy, or VPN/virtual LAN; only the official Nakama mode is provided;
- no game, DLC, or mod, and no bypass of Steam sign-in or game ownership checks; the in-game account-binding prompt can be skipped;
- no public server; host your own or set up a server yourself;
- no fixes for game issues: OOS caused by mod/DLC differences, hot-join, etc. are out of scope.

## 2. How to Use

> The launcher and All-in-One UI support Chinese and English; use the selector in
> the top-right corner. On first run the UI picks Chinese or English from the
> system language (other languages default to English), and the choice is remembered.

### 2.1 Pick the Right File

Download from the repository's [**Releases**](https://github.com/youbudong/stellaris-nakama/releases/latest) page:

- Joining someone else's room as a guest → `StellarisNakama-Client-<version>-win-x64.zip`
- Hosting on Windows → `StellarisNakama-AllInOne-<version>-win-x64.exe`
- Self-hosted server → use the GHCR image `ghcr.io/<github-owner>/stellaris-nakama-server:<tag>` or build from source

Release packages are unsigned, so SmartScreen / Smart App Control may warn or block
them; see [3.4 Notes](#34-notes) for verification and security notes.

### 2.2 As a Guest: Join Someone Else's Room

1. Extract the downloaded Client Launcher and make sure Steam is signed in and owns Stellaris.
2. Ask the host for four pieces of information: server address, port, whether SSL is used, and server key.
3. Open the launcher, fill in the details, and click “Launch Game”. The launcher finds and reuses Steam automatically, then starts Stellaris through Steam.
4. In game, open "Multiplayer"; if an account-binding prompt appears, choose "Skip Binding", then select the host's room from the room list to join.
5. All players should have the same game version, DLC, and mod list.

| Field | Description |
|---|---|
| Server IP / domain | Address provided by the host; on another computer on the LAN, enter the host's LAN IP, not `127.0.0.1` |
| Port | Default `7350`; use `443` when going through a 443 TLS reverse proxy |
| Use SSL | Unchecked for direct local/LAN connections; checked for remote HTTPS/WSS |
| Server key | Default `defaultkey`; enter the new key if the host changed it |
| Steam path | Usually found automatically; if not, browse and select `steam.exe` manually |

- Local example: `127.0.0.1`, `7350`, SSL unchecked, `defaultkey`.
- Remote example: `example.com`, `443`, SSL checked.

> The “Steam path” field only launches the game; with this project, the multiplayer
> backend is determined by the Nakama arguments, not Steam P2P.

Players using **All-in-One** can also join remote/LAN rooms: open the exe, fill in
the same four pieces of information, and click “Launch Guest/Remote Game”; no local
server needs to be started.

### 2.3 Hosting a Room (Windows, All-in-One)

1. Download and run `StellarisNakamaAllInOne.exe`. On first run it extracts the server runtime to `%LOCALAPPDATA%\StellarisNakama` and initializes the local database, so wait a moment.
2. Allow game port `7350` when Windows Firewall prompts.
3. Click “Start Local Server” and wait for the status to show “Local server running (port 7350)”; then choose the IP on the same LAN as the guests from the “Local LAN IP” list (all adapters, including virtual adapters such as VPN, Radmin, or Hyper-V, are shown).
4. Click “Launch Host Game”.
5. Tell guests the server address (your LAN IP), port `7350`, SSL unchecked, and the server key.
6. In game, open "Multiplayer"; if an account-binding prompt appears, choose "Skip Binding", then create a room; guests select it from the room list.
7. Closing the program stops local Nakama and PostgreSQL; local data is kept in the runtime directory.

Notes:

- If guests are on another computer, they must enter your LAN IP (or public address), not `127.0.0.1`;
- With multiple adapters (including virtual ones such as VPN, Radmin, or Hyper-V), choose the IP on the same LAN as the guests;
- in LAN mode, it is recommended to change the server key from `defaultkey` to a custom value and tell all guests;
- do not expose the Console port `7351` to the LAN or the public internet.

### 2.4 Deploying the Server (Linux / Docker)

```bash
cd server
cp ../.env.example .env
# edit .env and set POSTGRES_PASSWORD
docker compose up -d --build
```

After startup:

- `0.0.0.0:7350`: game API / WebSocket, open to players;
- `127.0.0.1:7351`: Nakama Console, local access only;
- PostgreSQL is only on the Docker internal network and is not exposed.

To change the server key, edit `socket.server_key` in [server/local.yml](server/local.yml),
rebuild and restart the service, then have all clients enter the same new key.

For public deployments, configure a TLS reverse proxy, firewall, and a non-default
key yourself; game clients use `-nakama_ssl=true`. See
[docs/deployment.en.md](docs/deployment.en.md) for the full steps.

### 2.5 Troubleshooting

Common symptoms and fixes are in [docs/troubleshooting.en.md](docs/troubleshooting.en.md), for example:

- guests can see the room but cannot join: check that the server preserves the original `sender` and star routing;
- connection closes with `1009` / message too big: check the 4 MB socket limit configuration;
- repeated `RANDOM_COUNT` OOS: `TrueMultiThreadingStellaris` currently has a known compatibility issue; this is a current problem, not a statement that the mod can never be used; if you encounter it, temporarily disable the mod to diagnose, and re-enable it after the mod is fixed;
- SmartScreen / Smart App Control blocks the app: releases are unsigned, see [3.4 Notes](#34-notes).

## 3. How It Works, Source, and Notes

> Casual players can stop here; the rest is mainly for server administrators and maintainers.

### 3.1 How It Works

```text
Stellaris client
   │  -nakama -nakama_host=... -nakama_port=... -nakama_ssl=... -nakama_key=...
   │  WebSocket / HTTP
   ▼
Nakama
   │  match handler "jomini"
   │  RPC list_matches / create_jomini_match
   ▼
PostgreSQL
```

- the server only handles rooms, authentication, and real-time data forwarding;
- the game sends network data through match data `opcode 8/255`, and the server must forward it to the correct sender object;
- host → all guests, guest → host; if guest A's data is sent directly to guest B, the client logs `Unexpectedly received data from non-host user!`, which may cause OOS;
- the room label contains `game_name: "stellaris"`, `host_user_id`, `presence_count`, `status`, `custom_data.max_players`, version, platform, mod, and other fields for the in-game room list;
- two runtime implementations: Linux servers use the native Go plugin `stellaris.so`; All-in-One uses a JavaScript match handler (Go's `plugin` mechanism does not support Windows).

For more design details see [docs/architecture.en.md](docs/architecture.en.md) and
[docs/all-in-one.en.md](docs/all-in-one.en.md).

### 3.2 Source Layout

```text
.github/workflows/build.yml  CI and tag release pipeline
apps/
  client-launcher/    Windows client launcher (C#/.NET Framework)
  all-in-one/         Single-file Windows local server + launcher
assets/
  StellarisNakama.ico  Application icon (shared by both Windows apps)
  StellarisNakama.png  Icon preview
docs/
  architecture.en.md  Architecture and data forwarding
  all-in-one.en.md    All-in-One implementation and notes
  deployment.en.md    Server deployment
  troubleshooting.en.md  Troubleshooting and known issues
  release.en.md       Release and CI notes
scripts/
  fetch-third-party.ps1  Downloads third-party binaries needed to build All-in-One
  generate-app-icon.ps1  Generates the application icon (assets/)
server/
  go-plugin/          Go match handler (Linux Nakama plugin)
  fallback-js/        JavaScript match handler (used by All-in-One)
  local.yml           Go server configuration
  local.js.yml        JS server configuration
  Dockerfile
  docker-compose.yml
tests/                Star-routing integration tests
```

### 3.3 Building and Testing from Source

- **Client Launcher** (requires the .NET Framework 4.x compiler bundled with Windows):

  ```bat
  apps\client-launcher\build.cmd
  ```

- **All-in-One**: prepare the Nakama Windows 3.16.0 and PostgreSQL Windows 12.2 binaries first, then run `apps/all-in-one/build.ps1`; CI uses [scripts/fetch-third-party.ps1](scripts/fetch-third-party.ps1) to download and verify the third-party archives. See [apps/all-in-one/README.en.md](apps/all-in-one/README.en.md) for details.

- **Server**: `cd server && docker compose up -d --build`. The Go plugin is built with `heroiclabs/nakama-pluginbuilder:3.16.0`, and dependencies are downloaded from the Go module proxy via `go.mod` / `go.sum` (no `vendor/`), so the build environment must be able to reach `proxy.golang.org` or use a configured `GOPROXY`. Keep these versions matched:

  - Nakama `3.16.0`
  - `nakama-common` `v1.27.0`
  - Go `1.20.3`

- **Tests**:

  ```bash
  cd tests
  npm ci --ignore-scripts
  NAKAMA_HOST=127.0.0.1 NAKAMA_PORT=7350 NAKAMA_KEY=defaultkey npm run test:routing
  ```

  The three-client star-routing test requires Node.js 22+ and a running local
  Nakama server; the All-in-One self-test uses
  `StellarisNakamaAllInOne.exe --server-selftest <output-file>`.

- **CI and releases**: see [.github/workflows/build.yml](.github/workflows/build.yml) and [docs/release.en.md](docs/release.en.md). Releases publish a client zip, an All-in-One single-file exe, `SHA256SUMS.txt`, and the server image on GHCR.

### 3.4 Notes

- **Default key**: `defaultkey` is only for development/LAN testing; public servers must change it, and after changing it all clients' `-nakama_key` or launcher key must be updated to match;
- **Unsigned releases**: Windows SmartScreen / Smart App Control may warn or block; build from source or verify the release SHA-256; do not disable system security features permanently;
- **Ports and exposure**: never expose PostgreSQL publicly; bind the Console port 7351 to localhost; for public game traffic use a TLS reverse proxy rather than exposing a long-running `nakama_ssl=false` port;
- **Firewall**: when All-in-One acts as a LAN host, allow Windows Firewall to pass 7350 on first start;
- **Game consistency**: hosts and guests should have the same game version, DLC, and actually loaded mod list; comparing version checksums alone is not enough to rule out mod differences;
- **Known compatibility issues**: `TrueMultiThreadingStellaris` currently has a known issue on Stellaris 4.6.2 and may cause repeated `RANDOM_COUNT` OOS when enabled; this is a current problem, not a statement that the mod can never be used; if you encounter it, temporarily disable it for diagnosis and re-enable it after the mod is fixed; guests rejoining mid-game become hot-join and may desync, so have all players ready in the lobby before the host starts; `Invalid context switch` in logs is often normal game-script noise;
- **Third-party downloads**: the All-in-One build depends on download URLs for Nakama Windows 3.16.0 and EDB PostgreSQL Windows 12.2; update [scripts/fetch-third-party.ps1](scripts/fetch-third-party.ps1) if upstream changes;
- **Licensing and attribution**: this project is MIT-licensed, see [LICENSE](LICENSE); third-party components and attribution such as Nakama / nakama-common (Apache 2.0) and PostgreSQL (PostgreSQL License) are listed in [NOTICE](NOTICE) and [LICENSES/](LICENSES/); the initial match/RPC interface was inspired by [Puyodead1/nakama-stellaris](https://github.com/Puyodead1/nakama-stellaris) (MIT). Stellaris is a trademark of Paradox Interactive.
