# Troubleshooting and Known Issues

English | [中文](troubleshooting.md)

## Guests Can See the Room but Cannot Join

Check whether the server passes the original `sender` back to clients. Losing the
sender during forwarding prevents the game network handshake from completing, and
the client may keep showing "Connecting".

The correct forwarding call must preserve:

- `sender`
- `reliable`
- host/guest star routing

## WebSocket 1009 / message too big

Stellaris game packets can reach hundreds of KB. Nakama's default 4 KB message
limit closes the connection:

```text
Socket onDisconnect ... Code: 1009
```

This project raises `socket.max_message_size_bytes` to 4 MB and
`max_request_size_bytes` to 1 MB.

## Non-Host Data in Guest Logs

```text
Unexpectedly received data from non-host user!
```

This means the server sent another guest's data directly to a guest. Check that
star routing is correct:

```text
host -> all guests
guest -> host only
```

## Repeated `RANDOM_COUNT` OOS

On Stellaris 4.6.2, `TrueMultiThreadingStellaris` is a known cause:

- even if both sides share the same version checksum, OOS may still repeat while the mod is enabled;
- turning off just one MTS sub-option may not help;
- it is recommended to fully disable the mod before multiplayer games.

Reference:

- https://github.com/tom63001/TrueMultiThreadingStellaris/issues/25

Also:

- hosts and guests should have identical actually loaded mod/DLC lists;
- comparing version checksums alone cannot rule out mod differences;
- hot-join may trigger other 4.6.2 OOS; have guests join the lobby before the host starts.

## Event-Script Errors in Logs

The following errors are not necessarily the OOS root cause; they may be game-script noise:

```text
Invalid context switch [event_target:refugee_pop]
Invalid context switch [owner]
```

If OOS continues, inspect the host's and guest's `error.log`, `oos/` directory, and
save files from the same time to identify the exact event and timing, rather than
editing game files based on a single `Invalid context switch` line.

## SmartScreen / Smart App Control

Release packages are unsigned, so Windows may show "Unknown publisher", and Smart
App Control may block them outright.

- verify the source and SHA-256;
- build from source yourself;
- self-built binaries do not automatically get a trusted signature, and SAC may still check them;
- users should not permanently disable security features.

In the future, CI could integrate SignPath Foundation (open source) or a commercial
OV certificate; embedded Nakama/PostgreSQL child processes in All-in-One also need
a signing strategy.

## Server Log Level

The default is `INFO`. `DEBUG` logs large amounts of raw game data and is only
suitable for short packet-capture diagnostics; switch back to `INFO` afterwards.
