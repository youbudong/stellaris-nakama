# Client Launcher

[中文](README.md) | [English](README.en.md)

Windows 10/11 x64 的 Stellaris Nakama 客户端启动器。只负责启动 Steam/Stellaris
并传入 Nakama 连接参数，不包含服务器。

## 功能

- 输入服务器 IP/域名、端口、SSL 和服务器密钥；
- 界面支持中文 / English，可在右上角切换；首次运行会根据系统语言自动选择（其他语言默认英文），并记住选择；
- 自动查找 Steam；
- 通过 `steam.exe -applaunch 281990` 启动 Stellaris；
- 传入 Nakama 参数；
- 可记住上次配置。

## 使用方法

1. 确认 Steam 已登录并拥有 Stellaris；启动器会自动启动/复用 Steam。
2. 向房主询问服务器地址、端口、SSL 设置和服务器密钥。
   - 本机/局域网示例：`127.0.0.1`，`7350`，不勾选 SSL，`defaultkey`。
   - 远程示例：`example.com`，`443`，勾选 SSL。
3. 在启动器里填写信息，点击“启动游戏”。
4. 进入游戏后打开“多人游戏”；如出现账号绑定提示，选择“跳过绑定”，然后在房间列表选择房主的房间加入。
5. 所有玩家使用相同的服务器地址、端口、SSL 设置和服务器密钥，并保持游戏版本、
   DLC、mod 列表一致。

更详细的操作说明随发布包一起提供，见 [使用说明.txt](使用说明.txt)。

### 字段说明

| 字段 | 说明 |
|---|---|
| 服务器 IP / 域名 | 房主提供；另一台电脑要填房主的局域网 IP 或公网地址，不能填 `127.0.0.1` |
| 端口 | 默认 `7350` |
| 使用 SSL | 本机/局域网不勾选；远程 HTTPS/WSS 勾选 |
| 服务器密钥 | 默认 `defaultkey`；房主改过后填新密钥 |
| Steam 路径 | 通常自动找到，找不到时手动浏览选择 `steam.exe` |

## 限制与注意

- 需要 Steam 已登录并拥有 Stellaris；
- 不包含服务端；需要连接 Server 或 All-in-One 启动的服务器；
- 默认密钥 `defaultkey` 只适合开发/局域网测试，公开服务器应修改，修改后客户端要同步填写；
- 游戏内账号绑定提示可以选择“跳过绑定”；仍需要 Steam 已登录并拥有 Stellaris，启动器不绕过 Steam 登录和所有权校验；
- 配置（包括所选界面语言）保存在启动器同目录的 `launcher-settings.ini`；
- 如果检测到没有窗口的旧 `stellaris.exe`，程序会询问是否结束旧进程；
- 发布包未签名，SmartScreen/Smart App Control 可能提示或拦截；请从源码自行构建，
  或核对发布包 SHA-256。

## 从源码构建

需要 Windows 自带的 .NET Framework 4.x 编译器：

```bat
build.cmd
```

也可以手动执行：

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /codepage:65001 ^
  /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /win32icon:..\..\assets\StellarisNakama.ico ^
  /out:StellarisLanLauncher.exe StellarisLanLauncher.cs UiText.cs
```

生成的 exe 未签名。界面文案在 `UiText.cs` 中；新增语言时在 `UiText` 中加入对应字典和显示名即可。

## 实际启动参数

```text
-applaunch 281990 -nolauncher -nakama -nakama_host=<host> -nakama_port=<port> -nakama_ssl=<true|false> -nakama_key=<key> -gdpr-compliant
```

房间通过游戏内房间列表选择。
