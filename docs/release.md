# 发布说明

[中文](release.md) | [English](release.en.md)

## 当前策略

- 发布未签名二进制；
- 同时发布完整源码和构建脚本；
- 不提供代码签名证书；
- 由 GitHub Actions 在 `v*` tag 上构建并创建 GitHub Release。

## 自动构建

工作流：

```text
.github/workflows/build.yml
```

触发方式：

- push 到 `main` / `master`；
- Pull Request；
- 手动 `workflow_dispatch`；
- push tag `v*` 时额外发布。

CI 会构建以下产物，并对 All-in-One 与 Server 做测试：

1. Client Launcher（Windows `csc.exe`）；
2. All-in-One（下载 Nakama Windows 3.16.0 + PostgreSQL 12.2，构建并做服务端冒烟测试）；
3. Server（Docker Compose + Go 插件 + Node 三客户端星型路由测试）。

tag 构建额外执行：

- 推送服务端镜像到 GHCR；
- 生成 Release 资产和 `SHA256SUMS.txt`；
- 创建 GitHub Release。

## Release 产物

```text
StellarisNakama-Client-<version>-win-x64.zip
  - StellarisLanLauncher.exe（未签名）
  - README.md
  - README.en.md
  - 使用说明.txt
  - USAGE.en.txt
  - LICENSE / NOTICE / LICENSES

StellarisNakama-AllInOne-<version>-win-x64.exe
  - 单文件未签名便携 exe
  - 内嵌 Nakama Windows 3.16.0（JS match handler）和 PostgreSQL 12.2

Server:
  GHCR 镜像
  ghcr.io/<github-owner>/stellaris-nakama-server:<tag>
  ghcr.io/<github-owner>/stellaris-nakama-server:latest

SHA256SUMS.txt
```

GitHub Release 的 Server 镜像引用和 digest 会写入 Release 说明。仓库源码由
GitHub 自动提供源码 zip/tar，不需要额外上传。

## 创建发布

```bash
git tag v0.1.0
git push origin v0.1.0
```

Tag 必须是 `v*` 格式；脚本从 tag 中去掉 `v` 作为版本号。

GHCR 包第一次推送后，如果包是私有的，需要到 GitHub 仓库的 Packages 页面把
`stellaris-nakama-server` 设置为 public，外部用户才能匿名拉取。

## 工作流权限

- 默认 `contents: read`；
- 服务端镜像发布任务使用 `packages: write`；
- Release 任务使用 `contents: write`；
- 不需要额外的自定义 secrets，使用内置 `GITHUB_TOKEN`。

不要把以下内容放进 release 或 Git 仓库：

- 个人 VPS 域名/IP、数据库密码、SSH 凭据；
- `.env`；
- 游戏本体、DLC、mod；
- 本地游戏存档；
- 大体积构建缓存。

## 第三方下载与缓存

All-in-One 工作流通过
[`scripts/fetch-third-party.ps1`](../scripts/fetch-third-party.ps1) 下载：

- https://github.com/heroiclabs/nakama/releases/tag/v3.16.0
- PostgreSQL 12.2 EDB Windows binaries

下载目录使用 Actions cache 复用。工作流会校验固定归档 SHA-256：

```text
Nakama Windows 3.16.0 tar.gz:
3C637F8AE947A43230B47B536D55270F66F4F3C913C53BF87CBFFB6BBC7E9D76

PostgreSQL 12.2-1 Windows x64 binaries zip:
6000CB43E17BFCAEA4EC36DC115804285CD3A52D7D9BFF2F385DA3D43F385FDB
```

## 后续代码签名

以后可以考虑：

1. Client Launcher：开源项目申请 SignPath Foundation；
2. All-in-One：由于内嵌 Nakama/PostgreSQL，需要确认第三方组件签名/再分发许可；
3. 统一发布者身份，使用稳定证书，让 SmartScreen reputation 逐步累积。

不要把证书私钥、PFX 密码或 HSM 凭据放进仓库或交给自动化代理。
