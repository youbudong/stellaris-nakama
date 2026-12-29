using System;
using System.Collections.Generic;
using System.Globalization;

namespace StellarisNakamaAllInOne
{
    /// <summary>
    /// UI text catalogs. To add another language, add its code to <see cref="languageOrder"/>,
    /// add its native name to <see cref="languageNames"/>, and add a dictionary with the
    /// same keys in <see cref="BuildCatalogs"/>.
    /// </summary>
    internal static class UiText
    {
        private static readonly string[] languageOrder = { "zh", "en" };
        private static readonly Dictionary<string, string> languageNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "zh", "中文" },
                { "en", "English" }
            };
        private static readonly Dictionary<string, Dictionary<string, string>> catalogs = BuildCatalogs();
        private static string currentLanguage = "zh";

        public static string[] Languages
        {
            get { return languageOrder; }
        }

        public static string Language
        {
            get { return currentLanguage; }
        }

        public static void Initialize(string requested)
        {
            string normalized = Normalize(requested);
            currentLanguage = normalized ?? Detect();
        }

        public static void SetLanguage(string code)
        {
            string normalized = Normalize(code);
            if (normalized != null)
            {
                currentLanguage = normalized;
            }
        }

        public static string Normalize(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return null;
            }
            string lower = code.Trim().ToLowerInvariant();
            foreach (string language in languageOrder)
            {
                if (lower == language ||
                    lower.StartsWith(language + "-", StringComparison.Ordinal))
                {
                    return language;
                }
            }
            return null;
        }

        public static string Detect()
        {
            return Normalize(CultureInfo.CurrentUICulture.Name) ?? "en";
        }

        public static string DisplayName(string code)
        {
            string name;
            if (code != null && languageNames.TryGetValue(code, out name))
            {
                return name;
            }
            return code ?? "";
        }

        public static string T(string key, params object[] args)
        {
            Dictionary<string, string> catalog;
            string text;
            if (!catalogs.TryGetValue(currentLanguage, out catalog) ||
                !catalog.TryGetValue(key, out text))
            {
                if (!catalogs["zh"].TryGetValue(key, out text))
                {
                    text = key;
                }
            }
            if (args != null && args.Length > 0)
            {
                return string.Format(CultureInfo.InvariantCulture, text, args);
            }
            return text;
        }

        private static Dictionary<string, Dictionary<string, string>> BuildCatalogs()
        {
            Dictionary<string, string> zh = new Dictionary<string, string>
            {
                { "appTitle", "Stellaris Nakama 全能版" },
                { "intro", "主机模式：启动本地服务器后开始游戏；客机模式：填写远程地址后开始游戏。" },
                { "hostLabel", "服务器 IP / 域名" },
                { "portLabel", "端口" },
                { "sslLabel", "使用 SSL（HTTPS / WSS）" },
                { "keyLabel", "服务器密钥" },
                { "keyHint", "默认 defaultkey；服务器改过密钥再填写。远程 443 端口通常要勾选 SSL。" },
                { "steamLabel", "Steam 路径（程序会自动查找）" },
                { "browseButton", "浏览..." },
                { "steamHint", "程序只在没有 Steam 时启动一个 Steam，等待它就绪后再用 Steam 启动游戏；请勿手动重复开 Steam。" },
                { "launchButton", "启动客机/远程游戏" },
                { "copyButton", "复制命令" },
                { "helpButton", "使用说明" },
                { "helpTitle", "使用说明" },
                { "statusReady", "先确认 Steam 已登录；启动器会自动启动/复用一个 Steam。" },
                { "footer", "All-in-One · 单文件便携版 · 未签名" },
                { "languageLabel", "语言" },
                { "serverGroup", "本地服务器（主机模式）" },
                { "startServerButton", "启动本地服务器" },
                { "stopServerButton", "停止服务器" },
                { "hostGameButton", "启动主机游戏" },
                { "serverStopped", "本地服务器未启动" },
                { "serverLocalIpLabel", "本机局域网 IP（发给客机）:" },
                { "serverLocalIpHint", "有多个网卡时，请选择与客机在同一局域网的那个 IP。" },
                { "serverStartingStatus", "正在启动本地服务器，首次运行需要解压和初始化数据库，请稍候..." },
                { "serverRunning", "本地服务器运行中（端口 7350）" },
                { "serverStartedDefaultKey", "本地服务器已启动。当前使用默认密钥 defaultkey，正式使用请修改。" },
                { "serverStarted", "本地服务器已启动。" },
                { "serverStartFailed", "本地服务器启动失败" },
                { "serverStartFailedMessage", "本地服务器启动失败：\r\n{0}" },
                { "serverStopError", "停止本地服务器时出错：{0}" },
                { "steamNotFoundMessage", "找不到 steam.exe。请填写 Steam 路径，或点“浏览...”选择 Steam 安装目录里的 steam.exe。" },
                { "steamNotFoundTitle", "未找到 Steam" },
                { "registryPermissionMessage", "当前启动器运行在低权限/沙箱环境，无法写入 Steam 注册表。\r\n\r\n这会让 Steam 报“Steam 注册表路径当前不可写”。请关闭当前 Steam（尤其是低权限启动的 Steam），把压缩包解压到桌面或下载目录，然后从文件资源管理器双击启动器。" },
                { "registryPermissionTitle", "权限不足" },
                { "launchRequested", "已请求 Steam 启动游戏。请等待 Steam/游戏窗口出现。" },
                { "steamStartFailed", "启动 Steam 失败：{0}" },
                { "launchFailedTitle", "启动失败" },
                { "steamStarting", "未检测到 Steam，正在启动 Steam..." },
                { "steamWaitTimeoutMessage", "等待 Steam 启动超时。请确认 Steam 已启动并登录，然后重试。" },
                { "steamWaitTimeoutTitle", "Steam 未就绪" },
                { "steamAlreadyRunning", "检测到 Steam 已在运行，正在通过 Steam 启动游戏..." },
                { "steamWaiting", "正在等待 Steam 启动并登录..." },
                { "multipleSteamMessage", "检测到多个 Steam 窗口。请只保留一个 Steam，关闭多余的窗口后重试。" },
                { "multipleSteamTitle", "多个 Steam 实例" },
                { "gameRunningMessage", "检测到 Stellaris 已经在运行。请先退出当前游戏，再点击启动。" },
                { "gameRunningTitle", "游戏正在运行" },
                { "staleGameProcessMessage", "检测到 stellaris.exe 正在运行，但没有发现游戏窗口，可能是上次卡住的旧进程。\r\n\r\n是否结束它并继续启动？" },
                { "staleGameProcessTitle", "发现旧的游戏进程" },
                { "errorHostEmpty", "请填写服务器 IP 或域名。" },
                { "errorHostFormat", "服务器地址格式不正确。" },
                { "errorHostPortFormat", "地址中的端口格式不正确。" },
                { "errorHostOnly", "服务器地址格式不正确，请只填写 IP 或域名。" },
                { "errorPortRange", "端口必须是 1 到 65535 之间的数字。" },
                { "errorKeyEmpty", "请填写服务器密钥（默认 defaultkey）。" },
                { "errorKeyInvalid", "服务器密钥不能包含空格或引号。" },
                { "inputErrorTitle", "输入有误" },
                { "commandCopied", "启动命令已复制到剪贴板。" },
                { "copyFailedMessage", "复制失败：{0}" },
                { "copyFailedTitle", "复制失败" },
                { "steamDialogTitle", "选择 Steam.exe" },
                { "steamDialogFilter", "Steam 程序 (steam.exe)|steam.exe|所有程序 (*.exe)|*.exe" },
                { "errorServerAlreadyRunning", "本地服务器已经在运行。" },
                { "errorServerPortInUse", "端口 {0} 已被占用，请先关闭占用该端口的程序。" },
                { "errorDbPortInUse", "数据库端口 {0} 已被占用，请先关闭旧的 PostgreSQL 进程。" },
                { "errorRuntimeZipMissing", "exe 内未找到 runtime.zip，且同目录没有 runtime 文件夹。" },
                { "errorRuntimeModuleMissing", "服务端运行时缺少 data/modules/stellaris/index.js。" },
                { "errorPostgresStartTimeout", "PostgreSQL 启动超时，请查看 logs/postgres.log。" },
                { "errorNakamaStartTimeout", "Nakama 启动超时，请查看 logs/allinone-server.log。" },
                { "errorProcessTimeout", "{0} 执行超时。" },
                { "errorProcessFailed", "{0} 执行失败，退出码 {1}：\r\n{2}" },
                { "helpText",
                    "使用步骤：\r\n" +
                    "1. 确认 Steam 路径正确（通常会自动找到）。程序会在 Steam 未运行时启动一个 Steam，并等待窗口。\r\n" +
                    "2. 客机模式：向房主询问服务器 IP/域名、端口、是否使用 SSL，以及服务器密钥（默认 defaultkey）。\r\n" +
                    "3. 输入地址和端口后点击“启动客机/远程游戏”。主机模式：点击“启动本地服务器”，再点击“启动主机游戏”。\r\n" +
                    "4. 进入游戏后点击“多人联机”。如果出现“关联账户”，可以点“跳过连接”；如果要求登录 Paradox，正常登录即可。\r\n" +
                    "5. 所有玩家必须使用同一台服务器的相同地址、端口、SSL 设置和密钥。\r\n\r\n" +
                    "注意：\r\n" +
                    "• 程序会复用已打开的 Steam（托盘/后台运行也可以，不要求 Steam 窗口在前台）；没有 Steam 时只启动一次，等待窗口出现后通过 Steam 启动游戏。\r\n" +
                    "• 如果已经打开了多个 Steam 窗口，请先关闭到只剩一个，避免注册表/启动冲突。\r\n" +
                    "• 本工具不直接运行 stellaris.exe，而是通过 Steam 的 -applaunch 启动游戏。\r\n" +
                    "• 如果游戏提示“注册表不一致”，通常是运行中的 Steam 与游戏目录里的 Steam 补丁/模拟器冲突；本工具不写注册表。\r\n" +
                    "• 如果 Steam 提示“注册表路径当前不可写”，通常是启动器在低权限环境中运行，Steam 继承了低权限。请把启动器复制或解压到桌面/下载目录，从文件资源管理器双击运行；并先关闭低权限的 Steam。\r\n" +
                    "• 远程地址示例：example.com，端口 443，勾选 SSL；本机地址示例：127.0.0.1，端口 7350，不勾 SSL。\r\n" +
                    "• 如果房主在另一台电脑上，朋友应填写房主的局域网 IP 或公网 IP/域名，而不是 127.0.0.1。\r\n" +
                    "• 界面会列出本机所有网卡（含 VPN/虚拟网卡）的 IP，请选择与客机在同一局域网的那个。" }
            };
            Dictionary<string, string> en = new Dictionary<string, string>
            {
                { "appTitle", "Stellaris Nakama All-in-One" },
                { "intro", "Host mode: start the local server, then launch the game. Guest mode: enter the remote address, then launch the game." },
                { "hostLabel", "Server IP / domain" },
                { "portLabel", "Port" },
                { "sslLabel", "Use SSL (HTTPS / WSS)" },
                { "keyLabel", "Server key" },
                { "keyHint", "Default is defaultkey; fill in the new key if the server uses one. For remote port 443, SSL is usually required." },
                { "steamLabel", "Steam path (detected automatically)" },
                { "browseButton", "Browse..." },
                { "steamHint", "The launcher starts Steam only when it is not running, waits for it to be ready, then launches the game through Steam. Do not start another Steam instance manually." },
                { "launchButton", "Launch Guest/Remote Game" },
                { "copyButton", "Copy Command" },
                { "helpButton", "Help" },
                { "helpTitle", "Help" },
                { "statusReady", "Make sure Steam is signed in; the launcher starts or reuses one Steam instance." },
                { "footer", "All-in-One · Single-file portable build · Unsigned" },
                { "languageLabel", "Language" },
                { "serverGroup", "Local server (host mode)" },
                { "startServerButton", "Start Local Server" },
                { "stopServerButton", "Stop Server" },
                { "hostGameButton", "Launch Host Game" },
                { "serverStopped", "Local server is not running" },
                { "serverLocalIpLabel", "Local LAN IP (share with guests):" },
                { "serverLocalIpHint", "With multiple adapters, choose the IP on the same LAN as the guests." },
                { "serverStartingStatus", "Starting the local server; the first run extracts files and initializes the database, please wait..." },
                { "serverRunning", "Local server running (port 7350)" },
                { "serverStartedDefaultKey", "Local server started. The default key defaultkey is in use; change it for real use." },
                { "serverStarted", "Local server started." },
                { "serverStartFailed", "Local server failed to start" },
                { "serverStartFailedMessage", "Failed to start the local server:\r\n{0}" },
                { "serverStopError", "Error stopping the local server: {0}" },
                { "steamNotFoundMessage", "steam.exe was not found. Enter the Steam path, or click “Browse...” to select steam.exe in your Steam installation folder." },
                { "steamNotFoundTitle", "Steam not found" },
                { "registryPermissionMessage", "This launcher is running in a low-privilege/sandboxed environment and cannot write to the Steam registry.\r\n\r\nThis can make Steam report “Steam registry path is not currently writable”. Close any running Steam (especially one started with low privileges), extract the package to the Desktop or Downloads folder, then open the launcher from File Explorer." },
                { "registryPermissionTitle", "Insufficient permissions" },
                { "launchRequested", "Asked Steam to launch the game. Wait for the Steam/game window to appear." },
                { "steamStartFailed", "Failed to start Steam: {0}" },
                { "launchFailedTitle", "Launch failed" },
                { "steamStarting", "Steam was not detected, starting Steam..." },
                { "steamWaitTimeoutMessage", "Timed out waiting for Steam to start. Make sure Steam is running and signed in, then try again." },
                { "steamWaitTimeoutTitle", "Steam not ready" },
                { "steamAlreadyRunning", "Steam is already running; launching the game through Steam..." },
                { "steamWaiting", "Waiting for Steam to start and sign in..." },
                { "multipleSteamMessage", "Multiple Steam windows were detected. Keep only one Steam instance, close the extra windows, and try again." },
                { "multipleSteamTitle", "Multiple Steam instances" },
                { "gameRunningMessage", "Stellaris is already running. Exit the current game, then click Launch Host Game or Launch Guest/Remote Game." },
                { "gameRunningTitle", "Game already running" },
                { "staleGameProcessMessage", "stellaris.exe is running but has no game window; it may be a stuck process from a previous run.\r\n\r\nTerminate it and continue launching?" },
                { "staleGameProcessTitle", "Stale game process found" },
                { "errorHostEmpty", "Enter the server IP or domain." },
                { "errorHostFormat", "The server address format is invalid." },
                { "errorHostPortFormat", "The port in the address is invalid." },
                { "errorHostOnly", "The server address format is invalid; enter only the IP or domain." },
                { "errorPortRange", "Port must be a number between 1 and 65535." },
                { "errorKeyEmpty", "Enter the server key (default defaultkey)." },
                { "errorKeyInvalid", "The server key cannot contain spaces or quotes." },
                { "inputErrorTitle", "Invalid input" },
                { "commandCopied", "Launch command copied to the clipboard." },
                { "copyFailedMessage", "Copy failed: {0}" },
                { "copyFailedTitle", "Copy failed" },
                { "steamDialogTitle", "Select steam.exe" },
                { "steamDialogFilter", "Steam executable (steam.exe)|steam.exe|All executables (*.exe)|*.exe" },
                { "errorServerAlreadyRunning", "The local server is already running." },
                { "errorServerPortInUse", "Port {0} is already in use; close the program using it first." },
                { "errorDbPortInUse", "Database port {0} is already in use; stop the old PostgreSQL process first." },
                { "errorRuntimeZipMissing", "runtime.zip was not found inside the exe, and there is no runtime folder next to it." },
                { "errorRuntimeModuleMissing", "The server runtime is missing data/modules/stellaris/index.js." },
                { "errorPostgresStartTimeout", "PostgreSQL startup timed out; see logs/postgres.log." },
                { "errorNakamaStartTimeout", "Nakama startup timed out; see logs/allinone-server.log." },
                { "errorProcessTimeout", "{0} timed out." },
                { "errorProcessFailed", "{0} failed with exit code {1}:\r\n{2}" },
                { "helpText",
                    "Steps:\r\n" +
                    "1. Make sure the Steam path is correct (it is usually found automatically). The launcher starts Steam if it is not running and waits for its window.\r\n" +
                    "2. Guest mode: ask the host for the server IP/domain, port, whether to use SSL, and the server key (default defaultkey).\r\n" +
                    "3. Enter the address and port, then click “Launch Guest/Remote Game”. Host mode: click “Start Local Server”, then “Launch Host Game”.\r\n" +
                    "4. In game, click “Multiplayer”. If a “Link Account” prompt appears, you can choose “Skip”; if Paradox login is required, sign in normally.\r\n" +
                    "5. All players must use the same server with the same address, port, SSL setting, and key.\r\n\r\n" +
                    "Notes:\r\n" +
                    "• The launcher reuses an already running Steam (tray/background is fine; the Steam window does not need to be in front). If Steam is not running, it starts it once, waits for the window, then launches the game through Steam.\r\n" +
                    "• If multiple Steam windows are open, close all but one to avoid registry/launch conflicts.\r\n" +
                    "• This tool does not run stellaris.exe directly; it launches the game through Steam's -applaunch.\r\n" +
                    "• If the game reports “registry mismatch”, it is usually a conflict between the running Steam and a Steam patch/emulator in the game folder; this tool does not write the registry.\r\n" +
                    "• If Steam reports “Steam registry path is not currently writable”, the launcher is usually running with low privileges and Steam inherited them. Copy or extract the launcher to the Desktop/Downloads folder, then double-click it from File Explorer; also close any low-privilege Steam first.\r\n" +
                    "• Remote example: example.com, port 443, SSL checked; local example: 127.0.0.1, port 7350, SSL unchecked.\r\n" +
                    "• If the host is on another computer, enter the host's LAN IP or public IP/domain, not 127.0.0.1.\r\n" +
                    "• The list shows IPs for every adapter (including VPN/virtual adapters); choose the one on the same LAN as the guests." }
            };

            Dictionary<string, Dictionary<string, string>> result =
                new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            result["zh"] = zh;
            result["en"] = en;
            return result;
        }
    }
}
