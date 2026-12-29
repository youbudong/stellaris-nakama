# Release Notes

English | [中文](release.md)

## Current Policy

- release unsigned binaries;
- publish full source and build scripts alongside them;
- no code-signing certificate is provided;
- GitHub Actions builds and creates GitHub Releases on `v*` tags.

## Automated Builds

Workflow:

```text
.github/workflows/build.yml
```

Triggers:

- push to `main` / `master`;
- Pull Requests;
- manual `workflow_dispatch`;
- push of tag `v*` additionally creates a release.

CI builds the following and tests All-in-One and Server:

1. Client Launcher (Windows `csc.exe`);
2. All-in-One (downloads Nakama Windows 3.16.0 + PostgreSQL 12.2, builds, and runs a server smoke test);
3. Server (Docker Compose + Go plugin + Node three-client star-routing test).

Tag builds additionally:

- push the server image to GHCR;
- generate release assets and `SHA256SUMS.txt`;
- create the GitHub Release.

## Release Artifacts

```text
StellarisNakama-Client-<version>-win-x64.zip
  - StellarisLanLauncher.exe (unsigned)
  - README.md
  - README.en.md
  - 使用说明.txt
  - USAGE.en.txt
  - LICENSE / NOTICE / LICENSES

StellarisNakama-AllInOne-<version>-win-x64.exe
  - single-file unsigned portable exe
  - embeds Nakama Windows 3.16.0 (JS match handler) and PostgreSQL 12.2

Server:
  GHCR image
  ghcr.io/<github-owner>/stellaris-nakama-server:<tag>
  ghcr.io/<github-owner>/stellaris-nakama-server:latest

SHA256SUMS.txt
```

The Server image reference and digest are written into the GitHub Release notes.
GitHub provides source zip/tar automatically for the repository, so no extra upload
is needed.

## Creating a Release

```bash
git tag v0.1.0
git push origin v0.1.0
```

Tags must match `v*`; the script strips the leading `v` to obtain the version.

The first time a GHCR package is pushed, if the package is private, set
`stellaris-nakama-server` to public on the repository's Packages page so external
users can pull it anonymously.

## Workflow Permissions

- default `contents: read`;
- the server image publishing job uses `packages: write`;
- the release job uses `contents: write`;
- no extra custom secrets are needed; the built-in `GITHUB_TOKEN` is used.

Do not put the following into releases or the Git repository:

- personal VPS domain/IP, database passwords, SSH credentials;
- `.env`;
- the game, DLC, or mods;
- local game saves;
- large build caches.

## Third-Party Downloads and Cache

The All-in-One workflow downloads the following through
[`scripts/fetch-third-party.ps1`](../scripts/fetch-third-party.ps1):

- https://github.com/heroiclabs/nakama/releases/tag/v3.16.0
- PostgreSQL 12.2 EDB Windows binaries

The download directory is reused via Actions cache. The workflow verifies fixed
archive SHA-256 hashes:

```text
Nakama Windows 3.16.0 tar.gz:
3C637F8AE947A43230B47B536D55270F66F4F3C913C53BF87CBFFB6BBC7E9D76

PostgreSQL 12.2-1 Windows x64 binaries zip:
6000CB43E17BFCAEA4EC36DC115804285CD3A52D7D9BFF2F385DA3D43F385FDB
```

## Future Code Signing

Options to consider later:

1. Client Launcher: apply to SignPath Foundation as an open-source project;
2. All-in-One: because it embeds Nakama/PostgreSQL, confirm third-party signing and redistribution licenses;
3. use a consistent publisher identity with a stable certificate so SmartScreen reputation accumulates over time.

Never store certificate private keys, PFX passwords, or HSM credentials in the
repository or give them to automation agents.
