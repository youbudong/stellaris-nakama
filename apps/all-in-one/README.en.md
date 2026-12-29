# All-in-One (Windows)

English | [中文](README.md)

A single portable Windows exe for players who do not want to deploy a server
separately: it starts Nakama (Windows + JS match handler) and PostgreSQL locally
and also provides host/guest game launching.

- Single file: `StellarisNakamaAllInOne.exe`
- Runtime: Nakama Windows 3.16.0 + JS match handler + PostgreSQL 12.2
- match tickRate 10
- No Go plugin (Windows does not support Go `plugin`)
- Default key is `defaultkey`; the UI prompts you to change it
- UI supports Chinese and English; switch languages in the top-right corner. On first run the UI picks Chinese or English from the system language (other languages default to English), and the choice is remembered
- Unsigned release

## How to Use

> In game, open “Multiplayer”; if an account-binding prompt appears, choose “Skip Binding”; no binding is required.

### As Host

1. Run `StellarisNakamaAllInOne.exe`. On first run the runtime is extracted to `%LOCALAPPDATA%\StellarisNakama\runtime\0.1.0\` and the local database is initialized; allow Windows Firewall to pass 7350 on first start.
2. In the “Local server (host mode)” section click “Start Local Server” and wait for the status “Local server running (port 7350)”.
3. In the “Local LAN IP” list, choose the IP on the same LAN as the guests (all adapters, including virtual ones, are shown), then click “Launch Host Game”.
4. Tell guests the chosen LAN IP, port 7350, SSL unchecked, and the server key.
5. Guests select the room created by the host from the in-game room list. Guests must not enter `127.0.0.1`.

### As Guest

1. Enter the server IP/domain, port, SSL, and key provided by the host.
2. Click “Launch Guest/Remote Game”. No local server is started.
3. In game, open "Multiplayer" and select the host's room from the room list.

### Runtime Flow

- Host mode: start PostgreSQL, run `nakama migrate up`, start Nakama; the host game connects to `127.0.0.1:7350`.
- Guest mode: no local server; connect using the entered remote host.
- On exit, Nakama and PostgreSQL are stopped; local data stays in the runtime directory.

## Notes

- first run extracts unsigned `nakama.exe` / PostgreSQL child processes;
- Smart App Control may block unsigned child processes, and SmartScreen may warn of an unknown publisher;
- do not expose the Console port 7351 to the LAN or public internet;
- the default key `defaultkey` is only for development/LAN testing; change it for real use;
- another computer on the LAN must not enter `127.0.0.1`;
- the local database directory is kept under the versioned runtime directory;
- configuration (including the UI language) is saved in `%LOCALAPPDATA%\StellarisNakama\allinone-settings.ini`;
- public IPs, port mapping, or reverse proxies are up to you; the program provides no NAT traversal;
- host mode is not P2P: the host also connects to the local Nakama (`127.0.0.1`), guests connect to the same Nakama via its LAN IP, and all game data is forwarded by the server;
- hosts and guests should have matching game versions, DLC, and mods.

## Building from Source

Runtime binaries are not committed to the repository. Prepare:

1. `nakama.exe` from Nakama Windows 3.16.0;
2. PostgreSQL Windows 12.2 with `bin/`, `lib/`, and `share/` directories;
3. `server/fallback-js/stellaris/index.js` from the repository.

Then run:

```powershell
.\build.ps1 `
  -NakamaExe "C:\path\to\nakama.exe" `
  -PgsqlDir "C:\path\to\pgsql" `
  -Output ".\StellarisNakamaAllInOne.exe"
```

`build.ps1` will:

- place the minimal Nakama, PostgreSQL, and JS module files into a temporary runtime directory;
- compress it into `runtime.zip`;
- embed the zip as an exe resource;
- compile the unsigned exe with the .NET Framework 4.x `csc.exe`.

Requires the compiler bundled with .NET Framework 4.x; Windows 10/11 usually has it.
The `build/` directory and exe are build outputs and are excluded by `.gitignore`.
UI text lives in `UiText.cs`; to add a language, add its dictionary and display name in `UiText`.

### GitHub Actions

CI uses [`scripts/fetch-third-party.ps1`](../../scripts/fetch-third-party.ps1)
to download Nakama Windows 3.16.0 and PostgreSQL 12.2, then builds with
`build.ps1` and runs the `--server-selftest` smoke test. Downloaded third-party
binaries are kept in the Actions cache and are not committed to Git.

## Test Modes

```powershell
StellarisNakamaAllInOne.exe --server-selftest C:\temp\selftest.txt
StellarisNakamaAllInOne.exe --server-serve C:\temp\ready.txt C:\temp\stop.txt
```

`--server-serve` starts the server and waits for `stop.txt` to appear, for
automated testing.

For development testing, `STELLARIS_NAKAMA_HOME` can move the runtime data root to
the workspace to avoid writing to the real AppData; do not set this variable for
normal use.
