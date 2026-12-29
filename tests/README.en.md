# Tests

English | [中文](README.md)

## Star Routing

Requires Node.js 22+ (`@heroiclabs/nakama-js` uses the global WebSocket API, which
Node.js 20 lacks).

Install dependencies and start a test server (local All-in-One, Linux Server, or a remote test server):

```bash
cd tests
npm ci --ignore-scripts
NAKAMA_HOST=127.0.0.1 NAKAMA_PORT=7350 NAKAMA_KEY=defaultkey npm run test:routing
```

If the test server uses HTTPS/WSS, also set `NAKAMA_SSL=true`.

What the test covers:

- opcode 201 sent by the host reaches both guests;
- opcode 202 sent by guest1 reaches only the host;
- guest2 does not receive guest1's data.

Expected output:

```text
STAR_ROUTING_OK
```

## All-in-One Smoke Test

```powershell
StellarisNakamaAllInOne.exe --server-selftest C:\temp\selftest.txt
```

The output file should contain `SMOKE_OK`, `game_port=True`, and `db_port=True`.

Test connection addresses should be configured via environment variables; do not
commit real domains, keys, or server addresses.
