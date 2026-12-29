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

Clients select rooms from the in-game room list; no `+connect_nakama` or match ID
at launch is required.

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
