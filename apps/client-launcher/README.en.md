# Client Launcher

English | [中文](README.md)

A Stellaris Nakama client launcher for Windows 10/11 x64. It only launches
Steam/Stellaris with Nakama connection parameters and does not include a server.

> The UI supports Chinese and English; switch languages with the selector in the
> top-right corner. On first run the UI picks Chinese or English from the system
> language (other languages default to English), and the choice is remembered.

## Features

- Enter server IP/domain, port, SSL, and server key;
- switch between Chinese and English from the top-right selector; the choice is remembered;
- find Steam automatically;
- launch Stellaris through `steam.exe -applaunch 281990`;
- pass Nakama parameters;
- optionally remember the last configuration.

## How to Use

1. Make sure Steam is signed in and owns Stellaris; the launcher starts/reuses Steam automatically.
2. Ask the host for the server address, port, SSL setting, and server key.
   - Local/LAN example: `127.0.0.1`, `7350`, SSL unchecked, `defaultkey`.
   - Remote example: `example.com`, `443`, SSL checked.
3. Enter the details in the launcher and click “Launch Game”.
4. In game, open "Multiplayer"; if an account-binding prompt appears, choose "Skip Binding", then select the host's room from the room list to join.
5. All players use the same server address, port, SSL setting, and server key, and keep the same game version, DLC, and mod list.

More detailed instructions ship with the release package; see [USAGE.en.txt](USAGE.en.txt).

### Field Reference

| Field | Description |
|---|---|
| Server IP / domain | Provided by the host; another computer must use the host's LAN IP or public address, not `127.0.0.1` |
| Port | Default `7350` |
| Use SSL (HTTPS / WSS) | Unchecked for local/LAN; checked for remote HTTPS/WSS |
| Server key | Default `defaultkey`; enter the new key if the host changed it |
| Steam path (detected automatically) | Usually found automatically; browse for `steam.exe` if not |

## Limitations and Notes

- Steam must be signed in and own Stellaris;
- no server is included; connect to a server started by Server or All-in-One;
- the default key `defaultkey` is only for development/LAN testing; change it on public servers and update clients to match;
- the in-game account-binding prompt can be skipped with "Skip Binding"; Steam must still be signed in and own Stellaris, and the launcher does not bypass Steam sign-in or ownership checks;
- configuration (including the selected UI language) is saved as `launcher-settings.ini` next to the launcher;
- if a windowless old `stellaris.exe` is detected, the program asks whether to terminate it;
- releases are unsigned, so SmartScreen/Smart App Control may warn or block; build from source or verify the release SHA-256.

## Building from Source

Requires the .NET Framework 4.x compiler bundled with Windows:

```bat
build.cmd
```

Or manually:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /codepage:65001 ^
  /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /win32icon:..\..\assets\StellarisNakama.ico ^
  /out:StellarisLanLauncher.exe StellarisLanLauncher.cs UiText.cs
```

The generated exe is unsigned. UI text lives in `UiText.cs`; to add a language, add its dictionary and display name in `UiText`.

## Actual Launch Arguments

```text
-applaunch 281990 -nolauncher -nakama -nakama_host=<host> -nakama_port=<port> -nakama_ssl=<true|false> -nakama_key=<key> -gdpr-compliant
```

Rooms are selected from the in-game room list.
