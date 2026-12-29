# Architecture

English | [中文](architecture.md)

## Connection Path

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

The server only handles rooms, authentication, and real-time data forwarding; it
does not compute Stellaris game state. Game state is maintained by the Stellaris
clients and the host's game logic.

## Difference from Steam P2P Mode

Stellaris' official Steam and Nakama modes use different multiplayer backends. In
Steam mode, players connect peer-to-peer through Steam (with Steam relay when
needed):

```text
Stellaris host  <── Steam P2P (NAT traversal / relay) ──>  Stellaris guest
```

In Nakama mode there is no player-to-player P2P connection; all game data goes
through the server:

```text
Stellaris host   ──>  Nakama server  ──>  Stellaris guest
Stellaris guest  ──>  Nakama server  ──>  Stellaris host
```

- this project implements only the Nakama backend; it does not implement or proxy
  Steam P2P, and does not provide a VPN or virtual LAN;
- game logic and authoritative state are still maintained by the host client;
  Nakama only handles authentication, rooms, and forwarding, and does not compute
  game state;
- the machine running Nakama must be reachable by all players and carries all game
  traffic; player clients only need to reach it, players do not need to reach each
  other, and guests do not need port forwarding;
- although All-in-One's host mode puts Nakama and the game on the same computer,
  data still enters the local Nakama first and is then forwarded to guests; it is
  neither P2P nor a direct connection between the two game processes.

## Match Handler

The match handler is named `jomini` and registers:

- RPC `list_matches`
- RPC `create_jomini_match`
- match handler `jomini`

The room list label includes:

- `game_name: "stellaris"`
- `host_user_id`
- `presence_count`
- `status`
- `custom_data.max_players`
- version, platform, mod, and other fields

Clients select rooms from the in-game room list.

## Data Forwarding

Stellaris sends game network data through match data `opcode 8/255`. The server
must forward it to the correct sender object, otherwise clients cannot distinguish
the host from guests. Forwarding preserves:

- the original `sender`
- the original `reliable` flag

Routing is a host star:

```text
host  -> all guests
guest -> host only
```

If the server sends guest A's data directly to guest B, the client logs:

```text
Unexpectedly received data from non-host user!
```

and may cause event or state OOS.

## Runtime Differences

- **Server (Linux/Docker)**: uses the native Go plugin `stellaris.so`.
- **All-in-One (single-file Windows)**: uses a JavaScript match handler because Go's `plugin` loading mechanism does not support Windows.

Both handlers should keep the same protocol, RPC names, labels, star routing, and
tickRate. All-in-One additionally listens on a local PostgreSQL port and exposes
7350 to the LAN.

## Process Relationship

Although All-in-One ships as a single Windows file, at runtime it extracts and
starts:

```text
main exe
├─ postgres.exe   (local database)
└─ nakama.exe     (Windows Nakama + JS match handler)
```

This is not a single-process application; these child processes must be managed on
first run and shutdown.
