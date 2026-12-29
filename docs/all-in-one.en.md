# All-in-One: Implementation and Notes

English | [中文](all-in-one.md)

## What It Implements

Publishes a single Windows file that lets a user on a Windows 10/11 x64 machine:

- start a local Nakama server;
- start local PostgreSQL;
- launch Stellaris as the host;
- connect to a remote Nakama server as a guest.

## How to Use

See [apps/all-in-one/README.en.md](../apps/all-in-one/README.en.md) for step-by-step
instructions; the flow is summarized here:

1. Run the exe; on first run the runtime is extracted and the local database is initialized;
2. Host mode: click “Start Local Server”, then “Launch Host Game”;
3. Guest mode: enter the remote address and click “Launch Guest/Remote Game”;
4. On exit, Nakama and PostgreSQL are stopped.

## Implementation

### Key Constraint

All-in-One must run natively on Windows, so it cannot use a Go plugin:

```text
Go's plugin mechanism does not support Windows
```

The server therefore uses:

- Nakama for Windows 3.16.0
- `server/fallback-js/stellaris/index.js`
- portable PostgreSQL 12.2
- match tickRate 10

### Single-File Approach

It publishes a portable exe with the compressed server runtime embedded inside. On
first run it is extracted to:

```text
%LOCALAPPDATA%\StellarisNakama\runtime\<version>\
```

Startup flow:

1. Extract Nakama, PostgreSQL, the JS module, and configuration;
2. Create the database on first run (`initdb`);
3. Start PostgreSQL (listens only on the local database port 55432);
4. Run `nakama migrate up`;
5. Start Nakama (listens on 0.0.0.0:7350 so LAN guests can connect);
6. Host mode: launch Stellaris through Steam connecting to `127.0.0.1`;
7. Guest mode: launch Stellaris through Steam connecting to the remote host entered by the user;
8. On exit, stop Nakama and PostgreSQL in order.

### UI

- UI language selector (Chinese / English; on first use Chinese or English is picked from the system language, other languages default to English, and the choice is saved);
- Host / guest mode switch;
- Start, stop, and status of the local server;
- List of the machine's LAN IPs (all adapters, including virtual ones, selectable for the guests' LAN);
- Server key (defaults to `defaultkey`, prompts the user to change it);
- Steam path detection;
- Log access;
- Firewall prompt.

### Current Implementation Status

Implemented and verified:

- single exe embedding Nakama Windows 3.16.0, a minimal PostgreSQL 12.2, and the JS module;
- first run extracts to `%LOCALAPPDATA%\StellarisNakama\runtime\0.1.0`;
- PostgreSQL initialization, Nakama migration, and startup;
- local 3-client star-routing test passes;
- child processes are stopped on exit.

Building requires providing the Nakama Windows/PostgreSQL binaries yourself; see
[apps/all-in-one/README.en.md](../apps/all-in-one/README.en.md).

## Notes

- the single-file exe extracts unsigned Nakama/PostgreSQL child processes;
- Smart App Control may block these child processes;
- first start requires a firewall rule to allow 7350;
- do not expose the Console port 7351 to the LAN or public internet;
- the local database uses disk space and is stored under the runtime version directory;
- the portable exe includes Nakama and PostgreSQL, so it is much larger than the launcher alone;
- no code signing has been done, and Nakama/PostgreSQL are not distributed as repository source.
