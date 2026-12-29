using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.IO.Compression;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using Microsoft.Win32;

namespace StellarisNakamaAllInOne
{
    internal static class SteamCommand
    {
        public const string AppId = "281990";

        public static string BuildArguments(string host, int port, bool ssl, string key)
        {
            return string.Format(
                "-applaunch {0} -nolauncher -nakama -nakama_host={1} -nakama_port={2} -nakama_ssl={3} -nakama_key={4} -gdpr-compliant",
                AppId, host, port, ssl ? "true" : "false", key);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length >= 2 && (args[0] == "--server-selftest" || args[0] == "--server-serve"))
            {
                string output = args[1];
                LocalServerManager server = new LocalServerManager();
                try
                {
                    server.Start("defaultkey");
                    string state = "SMOKE_OK" + Environment.NewLine +
                        "game_port=" + LocalServerManager.IsPortOpen(7350) + Environment.NewLine +
                        "db_port=" + LocalServerManager.IsPortOpen(55432) + Environment.NewLine +
                        "local_ip=" + LocalServerManager.GetLocalIPv4() + Environment.NewLine +
                        "runtime=" + server.RuntimeDirectory + Environment.NewLine;
                    File.WriteAllText(output, state, Encoding.UTF8);
                    if (args[0] == "--server-serve")
                    {
                        string stopFile = args.Length >= 3 ? args[2] : "";
                        while (true)
                        {
                            if (!string.IsNullOrEmpty(stopFile) && File.Exists(stopFile))
                            {
                                break;
                            }
                            Thread.Sleep(500);
                        }
                    }
                }
                catch (Exception ex)
                {
                    File.WriteAllText(output, "SMOKE_FAIL" + Environment.NewLine + ex.ToString(), Encoding.UTF8);
                }
                finally
                {
                    server.Stop();
                }
                return;
            }

            if (args.Length >= 2 && args[0] == "--selftest")
            {
                File.WriteAllText(
                    args[1],
                    "args: " + SteamCommand.BuildArguments("example.com", 443, true, "defaultkey") + Environment.NewLine +
                    "steamExe: " + (MainForm.FindSteamExecutable() ?? "") + Environment.NewLine,
                    Encoding.UTF8);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private TextBox hostBox;
        private TextBox portBox;
        private TextBox keyBox;
        private TextBox steamBox;
        private CheckBox sslBox;
        private Button launchButton;
        private Button copyButton;
        private Button helpButton;
        private Button browseButton;
        private Label statusLabel;
        private Button startServerButton;
        private Button stopServerButton;
        private Button hostGameButton;
        private Label serverStateLabel;
        private Label localIpLabel;
        private LocalServerManager localServer;
        private string settingsPath;

        public MainForm()
        {
            Text = "Stellaris Nakama 全能版";
            ClientSize = new Size(470, 650);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Microsoft YaHei UI", 9F);
            settingsPath = GetSettingsPath();
            BuildUi();
            LoadSettings();
            if (string.IsNullOrEmpty(steamBox.Text) || !File.Exists(steamBox.Text))
            {
                string detected = FindSteamExecutable();
                if (!string.IsNullOrEmpty(detected))
                {
                    steamBox.Text = detected;
                }
            }
            FormClosing += delegate
            {
                SaveSettings();
                if (localServer != null)
                {
                    localServer.Stop();
                }
            };
        }

        private string GetSettingsPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "StellarisNakama");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "allinone-settings.ini");
        }

        private void BuildUi()
        {
            Label header = new Label();
            header.Text = "Stellaris Nakama 全能版";
            header.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            header.AutoSize = true;
            header.Location = new Point(20, 14);
            Controls.Add(header);

            Label intro = new Label();
            intro.Text = "主机模式：启动本地服务器后开始游戏；客机模式：填写远程地址后开始游戏。";
            intro.AutoSize = true;
            intro.ForeColor = Color.DimGray;
            intro.Location = new Point(20, 46);
            Controls.Add(intro);

            Label hostLabel = new Label();
            hostLabel.Text = "服务器 IP / 域名";
            hostLabel.AutoSize = true;
            hostLabel.Location = new Point(20, 78);
            Controls.Add(hostLabel);

            hostBox = new TextBox();
            hostBox.Location = new Point(20, 100);
            hostBox.Width = 430;
            hostBox.Text = "127.0.0.1";
            hostBox.TabIndex = 0;
            Controls.Add(hostBox);

            Label portLabel = new Label();
            portLabel.Text = "端口";
            portLabel.AutoSize = true;
            portLabel.Location = new Point(20, 134);
            Controls.Add(portLabel);

            portBox = new TextBox();
            portBox.Location = new Point(20, 156);
            portBox.Width = 100;
            portBox.Text = "7350";
            portBox.TabIndex = 1;
            portBox.Leave += delegate
            {
                if (portBox.Text.Trim() == "443")
                {
                    sslBox.Checked = true;
                }
            };
            Controls.Add(portBox);

            sslBox = new CheckBox();
            sslBox.Text = "使用 SSL（HTTPS / WSS）";
            sslBox.AutoSize = true;
            sslBox.Location = new Point(140, 154);
            sslBox.TabIndex = 2;
            Controls.Add(sslBox);

            Label keyLabel = new Label();
            keyLabel.Text = "服务器密钥";
            keyLabel.AutoSize = true;
            keyLabel.Location = new Point(20, 190);
            Controls.Add(keyLabel);

            keyBox = new TextBox();
            keyBox.Location = new Point(20, 212);
            keyBox.Width = 430;
            keyBox.Text = "defaultkey";
            keyBox.TabIndex = 3;
            Controls.Add(keyBox);

            Label keyHint = new Label();
            keyHint.Text = "默认 defaultkey；服务器改过密钥再填写。远程 443 端口通常要勾选 SSL。";
            keyHint.AutoSize = false;
            keyHint.Size = new Size(430, 30);
            keyHint.ForeColor = Color.DimGray;
            keyHint.Location = new Point(20, 238);
            Controls.Add(keyHint);

            Label steamLabel = new Label();
            steamLabel.Text = "Steam 路径（程序会自动查找）";
            steamLabel.AutoSize = true;
            steamLabel.Location = new Point(20, 276);
            Controls.Add(steamLabel);

            steamBox = new TextBox();
            steamBox.Location = new Point(20, 298);
            steamBox.Width = 350;
            steamBox.TabIndex = 4;
            Controls.Add(steamBox);

            browseButton = new Button();
            browseButton.Text = "浏览...";
            browseButton.Size = new Size(70, 26);
            browseButton.Location = new Point(380, 296);
            browseButton.TabIndex = 5;
            browseButton.Click += delegate { BrowseSteam(); };
            Controls.Add(browseButton);

            Label steamHint = new Label();
            steamHint.Text = "程序只在没有 Steam 时启动一个 Steam，等待它就绪后再用 Steam 启动游戏；请勿手动重复开 Steam。";
            steamHint.AutoSize = false;
            steamHint.Size = new Size(430, 20);
            steamHint.ForeColor = Color.DimGray;
            steamHint.Location = new Point(20, 326);
            Controls.Add(steamHint);

            launchButton = new Button();
            launchButton.Text = "启动客机/远程游戏";
            launchButton.Size = new Size(140, 36);
            launchButton.Location = new Point(20, 352);
            launchButton.TabIndex = 6;
            launchButton.Click += delegate { LaunchGame(); };
            Controls.Add(launchButton);

            copyButton = new Button();
            copyButton.Text = "复制命令";
            copyButton.Size = new Size(110, 36);
            copyButton.Location = new Point(170, 352);
            copyButton.TabIndex = 7;
            copyButton.Click += delegate { CopyCommand(); };
            Controls.Add(copyButton);

            helpButton = new Button();
            helpButton.Text = "使用说明";
            helpButton.Size = new Size(100, 36);
            helpButton.Location = new Point(290, 352);
            helpButton.TabIndex = 8;
            helpButton.Click += delegate { ShowHelp(); };
            Controls.Add(helpButton);

            statusLabel = new Label();
            statusLabel.Text = "先确认 Steam 已登录；启动器会自动启动/复用一个 Steam。";
            statusLabel.AutoSize = false;
            statusLabel.Size = new Size(430, 40);
            statusLabel.Location = new Point(20, 398);
            statusLabel.ForeColor = Color.FromArgb(0, 100, 0);
            Controls.Add(statusLabel);

            GroupBox localGroup = new GroupBox();
            localGroup.Text = "本地服务器（主机模式）";
            localGroup.Location = new Point(20, 452);
            localGroup.Size = new Size(430, 135);
            Controls.Add(localGroup);

            startServerButton = new Button();
            startServerButton.Text = "启动本地服务器";
            startServerButton.Size = new Size(120, 32);
            startServerButton.Location = new Point(10, 24);
            startServerButton.Click += delegate { StartLocalServer(); };
            localGroup.Controls.Add(startServerButton);

            stopServerButton = new Button();
            stopServerButton.Text = "停止服务器";
            stopServerButton.Size = new Size(100, 32);
            stopServerButton.Location = new Point(140, 24);
            stopServerButton.Enabled = false;
            stopServerButton.Click += delegate { StopLocalServer(); };
            localGroup.Controls.Add(stopServerButton);

            hostGameButton = new Button();
            hostGameButton.Text = "启动主机游戏";
            hostGameButton.Size = new Size(140, 32);
            hostGameButton.Location = new Point(250, 24);
            hostGameButton.Enabled = false;
            hostGameButton.Click += delegate { LaunchHostGame(); };
            localGroup.Controls.Add(hostGameButton);

            serverStateLabel = new Label();
            serverStateLabel.Text = "本地服务器未启动";
            serverStateLabel.AutoSize = true;
            serverStateLabel.Location = new Point(10, 66);
            serverStateLabel.ForeColor = Color.DimGray;
            localGroup.Controls.Add(serverStateLabel);

            localIpLabel = new Label();
            localIpLabel.Text = "本机局域网 IP: -";
            localIpLabel.AutoSize = true;
            localIpLabel.Location = new Point(10, 90);
            localIpLabel.ForeColor = Color.DimGray;
            localGroup.Controls.Add(localIpLabel);

            Label footer = new Label();
            footer.Text = "All-in-One · 单文件便携版 · 未签名";
            footer.AutoSize = true;
            footer.ForeColor = Color.Gray;
            footer.Location = new Point(20, 610);
            Controls.Add(footer);

            AcceptButton = launchButton;
        }

        private void LoadSettings()
        {
            try
            {
                if (File.Exists(settingsPath))
                {
                    foreach (string line in File.ReadAllLines(settingsPath, Encoding.UTF8))
                    {
                        int idx = line.IndexOf('=');
                        if (idx <= 0)
                        {
                            continue;
                        }
                        string name = line.Substring(0, idx);
                        string value = line.Substring(idx + 1);
                        if (name == "host" && value.Length > 0)
                        {
                            hostBox.Text = value;
                        }
                        else if (name == "port" && value.Length > 0)
                        {
                            portBox.Text = value;
                        }
                        else if (name == "ssl")
                        {
                            sslBox.Checked = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
                        }
                        else if (name == "key" && value.Length > 0)
                        {
                            keyBox.Text = value;
                        }
                        else if (name == "steam" && value.Length > 0)
                        {
                            steamBox.Text = value;
                        }
                    }
                }
            }
            catch
            {
                // Ignore a broken settings file; defaults remain usable.
            }
        }

        private void SaveSettings()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("host=" + hostBox.Text.Trim());
                sb.AppendLine("port=" + portBox.Text.Trim());
                sb.AppendLine("ssl=" + (sslBox.Checked ? "true" : "false"));
                sb.AppendLine("key=" + keyBox.Text.Trim());
                sb.AppendLine("steam=" + steamBox.Text.Trim());
                File.WriteAllText(settingsPath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Saving preferences is best-effort only.
            }
        }

        private void LaunchGame()
        {
            string host;
            int port;
            bool ssl;
            string key;
            if (!TryGetConnection(out host, out port, out ssl, out key))
            {
                return;
            }

            string steam = steamBox.Text.Trim();
            if (string.IsNullOrEmpty(steam) || !File.Exists(steam))
            {
                MessageBox.Show(
                    this,
                    "找不到 steam.exe。请填写 Steam 路径，或点“浏览...”选择 Steam 安装目录里的 steam.exe。",
                    "未找到 Steam",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!CanWriteSteamRegistry())
            {
                MessageBox.Show(
                    this,
                    "当前启动器运行在低权限/沙箱环境，无法写入 Steam 注册表。\r\n\r\n这会让 Steam 报“Steam 注册表路径当前不可写”。请关闭当前 Steam（尤其是低权限启动的 Steam），把压缩包解压到桌面或下载目录，然后从文件资源管理器双击启动器。",
                    "权限不足",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!PrepareForLaunch())
            {
                return;
            }

            launchButton.Enabled = false;
            try
            {
                if (!EnsureSteamReady(steam))
                {
                    return;
                }
                if (IsDisposed)
                {
                    return;
                }

                string arguments = SteamCommand.BuildArguments(host, port, ssl, key);
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = steam;
                psi.Arguments = arguments;
                psi.UseShellExecute = false;
                psi.WorkingDirectory = Path.GetDirectoryName(steam);
                Process.Start(psi);
                SaveSettings();
                statusLabel.Text = "已请求 Steam 启动游戏。请等待 Steam/游戏窗口出现。";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "启动 Steam 失败：" + ex.Message,
                    "启动失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed)
                {
                    launchButton.Enabled = true;
                }
            }
        }

        private static bool CanWriteSteamRegistry()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam", true))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private bool EnsureSteamReady(string steamExe)
        {
            Process[] processes = Process.GetProcessesByName("steam");
            int windows = CountSteamWindows(processes);
            if (windows > 1)
            {
                ShowMultipleSteam();
                return false;
            }

            if (processes.Length == 0)
            {
                statusLabel.Text = "未检测到 Steam，正在启动 Steam...";
                Application.DoEvents();
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = steamExe;
                    psi.UseShellExecute = true;
                    psi.WorkingDirectory = Path.GetDirectoryName(steamExe);
                    Process.Start(psi);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        this,
                        "启动 Steam 失败：" + ex.Message,
                        "启动失败",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return false;
                }

                if (!WaitForSteamWindow(90))
                {
                    MessageBox.Show(
                        this,
                        "等待 Steam 启动超时。请确认 Steam 已启动并登录，然后重试。",
                        "Steam 未就绪",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return false;
                }

                processes = Process.GetProcessesByName("steam");
                if (CountSteamWindows(processes) > 1)
                {
                    ShowMultipleSteam();
                    return false;
                }
            }

            // Steam 已经在运行时，不要求它必须有前台窗口；托盘/后台运行也能直接通过 Steam 启动。
            statusLabel.Text = "检测到 Steam 已在运行，正在通过 Steam 启动游戏...";
            Application.DoEvents();
            return true;
        }

        private bool WaitForSteamWindow(int seconds)
        {
            DateTime deadline = DateTime.Now.AddSeconds(seconds);
            while (DateTime.Now < deadline)
            {
                if (IsDisposed)
                {
                    return false;
                }
                Process[] processes = Process.GetProcessesByName("steam");
                if (CountSteamWindows(processes) >= 1)
                {
                    return true;
                }
                statusLabel.Text = "正在等待 Steam 启动并登录...";
                Application.DoEvents();
                Thread.Sleep(500);
            }
            return false;
        }

        private static int CountSteamWindows(Process[] processes)
        {
            int count = 0;
            foreach (Process process in processes)
            {
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        count++;
                    }
                }
                catch
                {
                    // Ignore a process that has exited.
                }
            }
            return count;
        }

        private void ShowMultipleSteam()
        {
            MessageBox.Show(
                this,
                "检测到多个 Steam 窗口。请只保留一个 Steam，关闭多余的窗口后重试。",
                "多个 Steam 实例",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private bool PrepareForLaunch()
        {
            Process[] processes = Process.GetProcessesByName("stellaris");
            if (processes.Length == 0)
            {
                return true;
            }

            bool hasWindow = false;
            foreach (Process process in processes)
            {
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero || !string.IsNullOrEmpty(process.MainWindowTitle))
                    {
                        hasWindow = true;
                    }
                }
                catch
                {
                    // Ignore a process that has exited.
                }
            }

            if (hasWindow)
            {
                MessageBox.Show(
                    this,
                    "检测到 Stellaris 已经在运行。请先退出当前游戏，再点击启动。",
                    "游戏正在运行",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return false;
            }

            DialogResult answer = MessageBox.Show(
                this,
                "检测到 stellaris.exe 正在运行，但没有发现游戏窗口，可能是上次卡住的旧进程。\r\n\r\n是否结束它并继续启动？",
                "发现旧的游戏进程",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
            {
                return false;
            }

            foreach (Process process in processes)
            {
                try
                {
                    process.Kill();
                    process.WaitForExit(5000);
                }
                catch
                {
                    // Ignore processes that have already exited.
                }
            }
            return true;
        }

        private bool TryGetConnection(out string host, out int port, out bool ssl, out string key)
        {
            host = hostBox.Text.Trim();
            port = 0;
            ssl = sslBox.Checked;
            key = keyBox.Text.Trim();

            if (host.Length == 0)
            {
                ShowInputError("请填写服务器 IP 或域名。");
                return false;
            }

            if (host.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                host.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                Uri uri;
                if (!Uri.TryCreate(host, UriKind.Absolute, out uri) || string.IsNullOrEmpty(uri.Host))
                {
                    ShowInputError("服务器地址格式不正确。");
                    return false;
                }
                ssl = string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase);
                host = uri.Host;
                portBox.Text = uri.Port.ToString();
            }

            int firstColon = host.IndexOf(':');
            int lastColon = host.LastIndexOf(':');
            if (firstColon > 0 && firstColon == lastColon)
            {
                string portText = host.Substring(firstColon + 1);
                int parsedPort;
                if (!int.TryParse(portText, out parsedPort) || parsedPort < 1 || parsedPort > 65535)
                {
                    ShowInputError("地址中的端口格式不正确。");
                    return false;
                }
                host = host.Substring(0, firstColon);
                portBox.Text = parsedPort.ToString();
                if (parsedPort == 443)
                {
                    ssl = true;
                }
            }

            if (host.StartsWith("[") && host.EndsWith("]") && host.Length > 2)
            {
                host = host.Substring(1, host.Length - 2);
            }

            if (host.Length == 0 ||
                host.IndexOfAny(new char[] { ' ', '\t', '\r', '\n', '/' }) >= 0 ||
                host.IndexOf("://", StringComparison.Ordinal) >= 0)
            {
                ShowInputError("服务器地址格式不正确，请只填写 IP 或域名。");
                return false;
            }

            if (!int.TryParse(portBox.Text.Trim(), out port) || port < 1 || port > 65535)
            {
                ShowInputError("端口必须是 1 到 65535 之间的数字。");
                return false;
            }

            if (key.Length == 0)
            {
                ShowInputError("请填写服务器密钥（默认 defaultkey）。");
                return false;
            }
            if (key.IndexOfAny(new char[] { ' ', '\t', '\r', '\n', '"' }) >= 0)
            {
                ShowInputError("服务器密钥不能包含空格或引号。");
                return false;
            }

            sslBox.Checked = ssl;
            return true;
        }

        private void ShowInputError(string message)
        {
            MessageBox.Show(this, message, "输入有误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void CopyCommand()
        {
            string host;
            int port;
            bool ssl;
            string key;
            if (!TryGetConnection(out host, out port, out ssl, out key))
            {
                return;
            }

            string target = steamBox.Text.Trim();
            if (string.IsNullOrEmpty(target))
            {
                target = "steam.exe";
            }
            string command = "\"" + target + "\" " + SteamCommand.BuildArguments(host, port, ssl, key);
            try
            {
                Clipboard.SetText(command);
                statusLabel.Text = "启动命令已复制到剪贴板。";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "复制失败：" + ex.Message, "复制失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BrowseSteam()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 Steam.exe";
                dialog.Filter = "Steam 程序 (steam.exe)|steam.exe|所有程序 (*.exe)|*.exe";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    steamBox.Text = dialog.FileName;
                    SaveSettings();
                }
            }
        }

        private void ShowHelp()
        {
            string text =
                "使用步骤：\r\n" +
                "1. 确认 Steam 路径正确（通常会自动找到）。程序会在 Steam 未运行时启动一个 Steam，并等待窗口。\r\n" +
                "2. 房主运行 Nakama 服务器，并告诉你服务器 IP/域名、端口、是否使用 SSL，以及服务器密钥（默认 defaultkey）。\r\n" +
                "3. 输入地址和端口后点击“启动游戏”。\r\n" +
                "4. 进入游戏后点击“多人联机”。如果出现“关联账户”，可以点“跳过连接”；如果要求登录 Paradox，正常登录即可。\r\n" +
                "5. 所有玩家必须使用同一台服务器的相同地址、端口、SSL 设置和密钥。\r\n\r\n" +
                "注意：\r\n" +
                "• 程序会复用已打开的 Steam（托盘/后台运行也可以，不要求 Steam 窗口在前台）；没有 Steam 时只启动一次，等待窗口出现后通过 Steam 启动游戏。\r\n" +
                "• 如果已经打开了多个 Steam 窗口，请先关闭到只剩一个，避免注册表/启动冲突。\r\n" +
                "• 本工具不直接运行 stellaris.exe，而是通过 Steam 的 -applaunch 启动游戏。\r\n" +
                "• 如果游戏提示“注册表不一致”，通常是运行中的 Steam 与游戏目录里的 Steam 补丁/模拟器冲突；本工具不写注册表。\r\n" +
                "• 如果 Steam 提示“注册表路径当前不可写”，通常是启动器在低权限环境中运行，Steam 继承了低权限。请把启动器复制或解压到桌面/下载目录，从文件资源管理器双击运行；并先关闭低权限的 Steam。\r\n" +
                "• 远程地址示例：example.com，端口 443，勾选 SSL；本机地址示例：127.0.0.1，端口 7350，不勾 SSL。\r\n" +
                "• 如果房主在另一台电脑上，朋友应填写房主的局域网 IP 或公网 IP/域名，而不是 127.0.0.1。";
            MessageBox.Show(this, text, "使用说明", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void StartLocalServer()
        {
            string key = keyBox.Text.Trim();
            if (key.Length == 0)
            {
                ShowInputError("请填写服务器密钥（默认 defaultkey）。");
                return;
            }
            if (key.IndexOfAny(new char[] { ' ', '\t', '\r', '\n', '"', '\'' }) >= 0)
            {
                ShowInputError("服务器密钥不能包含空格或引号。");
                return;
            }

            startServerButton.Enabled = false;
            stopServerButton.Enabled = false;
            hostGameButton.Enabled = false;
            statusLabel.Text = "正在启动本地服务器，首次运行需要解压和初始化数据库，请稍候...";
            Application.DoEvents();
            try
            {
                if (localServer == null)
                {
                    localServer = new LocalServerManager();
                }
                localServer.Start(key);
                serverStateLabel.Text = "本地服务器运行中（端口 7350）";
                localIpLabel.Text = "本机局域网 IP: " + LocalServerManager.GetLocalIPv4();
                statusLabel.Text = string.Equals(key, "defaultkey", StringComparison.OrdinalIgnoreCase)
                    ? "本地服务器已启动。当前使用默认密钥 defaultkey，正式使用请修改。"
                    : "本地服务器已启动。";
                stopServerButton.Enabled = true;
                hostGameButton.Enabled = true;
            }
            catch (Exception ex)
            {
                if (localServer != null)
                {
                    localServer.Stop();
                }
                serverStateLabel.Text = "本地服务器启动失败";
                startServerButton.Enabled = true;
                MessageBox.Show(this, "本地服务器启动失败：\r\n" + ex.Message, "启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StopLocalServer()
        {
            try
            {
                if (localServer != null)
                {
                    localServer.Stop();
                }
            }
            catch (Exception ex)
            {
                statusLabel.Text = "停止本地服务器时出错：" + ex.Message;
            }
            startServerButton.Enabled = true;
            stopServerButton.Enabled = false;
            hostGameButton.Enabled = false;
            serverStateLabel.Text = "本地服务器未启动";
            localIpLabel.Text = "本机局域网 IP: -";
        }

        private void LaunchHostGame()
        {
            if (localServer == null || !localServer.IsRunning)
            {
                StartLocalServer();
                if (localServer == null || !localServer.IsRunning)
                {
                    return;
                }
            }

            hostBox.Text = "127.0.0.1";
            portBox.Text = "7350";
            sslBox.Checked = false;
            LaunchGame();
        }

        internal static string FindSteamExecutable()
        {
            try
            {
                string[] keys =
                {
                    @"Software\Valve\Steam",
                    @"SOFTWARE\WOW6432Node\Valve\Steam",
                    @"SOFTWARE\Valve\Steam"
                };
                RegistryKey[] roots = { Registry.CurrentUser, Registry.LocalMachine, Registry.LocalMachine };
                for (int i = 0; i < keys.Length; i++)
                {
                    using (RegistryKey key = roots[i].OpenSubKey(keys[i]))
                    {
                        if (key == null)
                        {
                            continue;
                        }
                        string path = key.GetValue("SteamPath") as string;
                        if (!string.IsNullOrEmpty(path))
                        {
                            path = path.Replace('/', '\\');
                            string exe = Path.Combine(path, "steam.exe");
                            if (File.Exists(exe))
                            {
                                return exe;
                            }
                        }
                    }
                }
            }
            catch
            {
                // Fall through to the filesystem candidates.
            }

            List<string> candidates = new List<string>();
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrEmpty(pf86))
            {
                candidates.Add(Path.Combine(pf86, "Steam", "steam.exe"));
            }
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrEmpty(pf))
            {
                candidates.Add(Path.Combine(pf, "Steam", "steam.exe"));
            }
            candidates.Add(@"C:\Steam\steam.exe");
            candidates.Add(@"D:\Steam\steam.exe");
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            try
            {
                foreach (Process process in Process.GetProcessesByName("steam"))
                {
                    try
                    {
                        string exe = process.MainModule.FileName;
                        if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
                        {
                            return exe;
                        }
                    }
                    catch
                    {
                        // Continue searching.
                    }
                }
            }
            catch
            {
                // No Steam process is running.
            }

            return null;
        }
    }

    internal sealed class LocalServerManager
    {
        private const int GamePort = 7350;
        private const int DbPort = 55432;
        private const string RuntimeVersion = "0.1.0";

        private readonly string rootDir;
        private readonly string logDir;
        private string runtimeDir;
        private string dataDir;
        private string pgDataDir;

        private Process nakamaProcess;
        private StreamWriter logWriter;
        private readonly object logLock = new object();

        public string RuntimeDirectory
        {
            get { return runtimeDir; }
        }

        public bool IsRunning
        {
            get { return nakamaProcess != null && !nakamaProcess.HasExited; }
        }

        public LocalServerManager()
        {
            rootDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "StellarisNakama");
            string overrideRoot = Environment.GetEnvironmentVariable("STELLARIS_NAKAMA_HOME");
            if (!string.IsNullOrWhiteSpace(overrideRoot))
            {
                rootDir = overrideRoot;
            }
            logDir = Path.Combine(rootDir, "logs");
            runtimeDir = Path.Combine(rootDir, "runtime", RuntimeVersion);
            dataDir = Path.Combine(runtimeDir, "data");
            pgDataDir = Path.Combine(dataDir, "pg");
        }

        public void Start(string key)
        {
            if (IsRunning)
            {
                throw new InvalidOperationException("本地服务器已经在运行。");
            }

            EnsureRuntime();
            OpenLog();
            try
            {
                if (IsPortOpen(GamePort))
                {
                    throw new InvalidOperationException("端口 7350 已被占用，请先关闭占用该端口的程序。");
                }
                if (IsPortOpen(DbPort))
                {
                    throw new InvalidOperationException("数据库端口 55432 已被占用，请先关闭旧的 PostgreSQL 进程。");
                }

                EnsureDataDirs();
                WriteConfig(key);
                EnsureDatabase();
                StartPostgres();
                RunMigrate();
                StartNakama();
            }
            catch
            {
                Stop();
                throw;
            }
        }

        public void Stop()
        {
            try
            {
                if (nakamaProcess != null)
                {
                    try
                    {
                        if (!nakamaProcess.HasExited)
                        {
                            nakamaProcess.Kill();
                            nakamaProcess.WaitForExit(5000);
                        }
                    }
                    catch
                    {
                    }
                    nakamaProcess.Dispose();
                    nakamaProcess = null;
                }

                string pgCtl = Path.Combine(runtimeDir, "pgsql", "bin", "pg_ctl.exe");
                if (File.Exists(pgCtl) && File.Exists(Path.Combine(pgDataDir, "postmaster.pid")))
                {
                    try
                    {
                        RunProcessSync(pgCtl, "-D \"" + pgDataDir + "\" -m fast stop", 15000);
                    }
                    catch
                    {
                    }
                }
            }
            finally
            {
                lock (logLock)
                {
                    if (logWriter != null)
                    {
                        logWriter.Dispose();
                        logWriter = null;
                    }
                }
            }
        }

        private void EnsureRuntime()
        {
            string devRuntime = Environment.GetEnvironmentVariable("STELLARIS_NAKAMA_RUNTIME");
            if (!string.IsNullOrEmpty(devRuntime) && File.Exists(Path.Combine(devRuntime, "nakama.exe")))
            {
                runtimeDir = devRuntime;
                dataDir = Path.Combine(runtimeDir, "data");
                pgDataDir = Path.Combine(dataDir, "pg");
                EnsureModule();
                return;
            }

            if (File.Exists(Path.Combine(runtimeDir, "nakama.exe")) &&
                File.Exists(Path.Combine(runtimeDir, "pgsql", "bin", "postgres.exe")) &&
                File.Exists(Path.Combine(dataDir, "modules", "stellaris", "index.js")))
            {
                return;
            }

            Assembly assembly = Assembly.GetExecutingAssembly();
            Stream resource = null;
            foreach (string name in assembly.GetManifestResourceNames())
            {
                if (name.EndsWith("runtime.zip", StringComparison.OrdinalIgnoreCase))
                {
                    resource = assembly.GetManifestResourceStream(name);
                    break;
                }
            }
            if (resource == null)
            {
                string adjacent = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime");
                if (File.Exists(Path.Combine(adjacent, "nakama.exe")))
                {
                    runtimeDir = adjacent;
                    dataDir = Path.Combine(runtimeDir, "data");
                    pgDataDir = Path.Combine(dataDir, "pg");
                    EnsureModule();
                    return;
                }
                throw new InvalidOperationException("exe 内未找到 runtime.zip，且同目录没有 runtime 文件夹。");
            }

            Directory.CreateDirectory(rootDir);
            string tempZip = Path.Combine(rootDir, ".runtime-" + Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using (FileStream file = File.Create(tempZip))
                {
                    resource.CopyTo(file);
                }
                if (Directory.Exists(runtimeDir))
                {
                    Directory.Delete(runtimeDir, true);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(runtimeDir));
                ZipFile.ExtractToDirectory(tempZip, runtimeDir);
            }
            catch
            {
                try
                {
                    if (Directory.Exists(runtimeDir))
                    {
                        Directory.Delete(runtimeDir, true);
                    }
                }
                catch
                {
                }
                throw;
            }
            finally
            {
                resource.Dispose();
                try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
            }

            dataDir = Path.Combine(runtimeDir, "data");
            pgDataDir = Path.Combine(dataDir, "pg");
            EnsureModule();
        }

        private void EnsureModule()
        {
            string module = Path.Combine(dataDir, "modules", "stellaris", "index.js");
            if (!File.Exists(module))
            {
                throw new InvalidOperationException("服务端运行时缺少 data/modules/stellaris/index.js。");
            }
        }

        private void OpenLog()
        {
            Directory.CreateDirectory(logDir);
            lock (logLock)
            {
                if (logWriter != null)
                {
                    logWriter.Dispose();
                }
                logWriter = new StreamWriter(
                    Path.Combine(logDir, "allinone-server.log"), true, new UTF8Encoding(false));
                logWriter.AutoFlush = true;
            }
        }

        private void EnsureDataDirs()
        {
            Directory.CreateDirectory(dataDir);
        }

        private void WriteConfig(string key)
        {
            string normalizedData = dataDir.Replace('\\', '/');
            string yaml =
                "name: nakama-1\n" +
                "data_dir: \"" + normalizedData + "\"\n" +
                "logger:\n" +
                "  level: \"INFO\"\n" +
                "runtime:\n" +
                "  js_entrypoint: \"stellaris/index.js\"\n" +
                "session:\n" +
                "  token_expiry_sec: 7200\n" +
                "socket:\n" +
                "  server_key: \"" + key + "\"\n" +
                "  max_message_size_bytes: 4194304\n" +
                "  max_request_size_bytes: 1048576\n";
            File.WriteAllText(Path.Combine(runtimeDir, "local.yml"), yaml, new UTF8Encoding(false));
        }

        private void EnsureDatabase()
        {
            if (File.Exists(Path.Combine(pgDataDir, "PG_VERSION")))
            {
                return;
            }

            string initdb = Path.Combine(runtimeDir, "pgsql", "bin", "initdb.exe");
            string output = RunProcessSync(
                initdb,
                "-D \"" + pgDataDir + "\" -U postgres --auth=trust --encoding=UTF8 --locale=C",
                120000);
            AppendLog("initdb: " + output);
        }

        private void StartPostgres()
        {
            // Start through pg_ctl so PostgreSQL can drop to a restricted token on
            // Windows. postgres.exe refuses to run when the caller is an elevated
            // administrator (for example, a GitHub Actions runner or "Run as admin").
            // Keep the PostgreSQL log inside the data directory: it is created by
            // initdb under the same restricted token, while the app's logs directory
            // may be writable only by the elevated parent process.
            string pgCtl = Path.Combine(runtimeDir, "pgsql", "bin", "pg_ctl.exe");
            string pgLog = Path.Combine(pgDataDir, "postgres.log");
            try
            {
                string output = RunProcessSync(
                    pgCtl,
                    "start -D \"" + pgDataDir + "\" -l \"" + pgLog + "\" -o \"-p " + DbPort + " -c listen_addresses=127.0.0.1\" -w",
                    60000);
                AppendLog("pg_ctl start: " + output);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(ex.Message + "\r\n" + ReadLogTail(pgLog, 20), ex);
            }
            if (!WaitForPort(DbPort, 30000))
            {
                throw new InvalidOperationException("PostgreSQL 启动超时，请查看 " + pgLog + "。");
            }
        }

        private void RunMigrate()
        {
            string nakama = Path.Combine(runtimeDir, "nakama.exe");
            string output = RunProcessSync(
                nakama,
                "migrate up --database.address \"" + DatabaseUrl() + "\"",
                120000);
            AppendLog("migrate: " + output);
        }

        private void StartNakama()
        {
            string nakama = Path.Combine(runtimeDir, "nakama.exe");
            string config = Path.Combine(runtimeDir, "local.yml");
            nakamaProcess = StartLoggedProcess(
                nakama,
                "--config \"" + config + "\" --database.address \"" + DatabaseUrl() + "\"",
                "nakama");
            if (!WaitForPort(GamePort, 30000))
            {
                throw new InvalidOperationException("Nakama 启动超时，请查看 logs/allinone-server.log。");
            }
        }

        private static string DatabaseUrl()
        {
            return "postgres://postgres@127.0.0.1:" + DbPort + "/postgres?sslmode=disable";
        }

        private Process StartLoggedProcess(string fileName, string arguments, string prefix)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = fileName;
            psi.Arguments = arguments;
            psi.WorkingDirectory = runtimeDir;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            Process process = new Process();
            process.StartInfo = psi;
            process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data != null) AppendLog(prefix + ": " + e.Data);
            };
            process.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data != null) AppendLog(prefix + ": " + e.Data);
            };
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }

        private string RunProcessSync(string fileName, string arguments, int timeoutMs)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = fileName;
            psi.Arguments = arguments;
            psi.WorkingDirectory = runtimeDir;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            StringBuilder stdout = new StringBuilder();
            StringBuilder stderr = new StringBuilder();
            using (Process process = new Process())
            {
                process.StartInfo = psi;
                process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data != null) stdout.AppendLine(e.Data);
                };
                process.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data != null) stderr.AppendLine(e.Data);
                };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(timeoutMs))
                {
                    try { process.Kill(); } catch { }
                    throw new InvalidOperationException(Path.GetFileName(fileName) + " 执行超时。");
                }
                // Do not call the parameterless WaitForExit() here: pg_ctl starts a
                // detached PostgreSQL process that can inherit the redirected handles,
                // and that overload would block until PostgreSQL exits.
                string combined = stdout.ToString() + stderr.ToString();
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        Path.GetFileName(fileName) + " 执行失败，退出码 " + process.ExitCode + "：\r\n" + combined);
                }
                return combined;
            }
        }

        private static string ReadLogTail(string path, int maxLines)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return "";
                }
                string[] lines = File.ReadAllLines(path);
                int start = Math.Max(0, lines.Length - maxLines);
                return string.Join(Environment.NewLine, lines, start, lines.Length - start);
            }
            catch
            {
                return "";
            }
        }

        private void AppendLog(string line)
        {
            lock (logLock)
            {
                if (logWriter != null)
                {
                    logWriter.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + line);
                }
            }
        }

        public static bool IsPortOpen(int port)
        {
            try
            {
                using (TcpClient client = new TcpClient())
                {
                    IAsyncResult result = client.BeginConnect("127.0.0.1", port, null, null);
                    if (result.AsyncWaitHandle.WaitOne(300))
                    {
                        client.EndConnect(result);
                        return true;
                    }
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool WaitForPort(int port, int timeoutMs)
        {
            DateTime deadline = DateTime.Now.AddMilliseconds(timeoutMs);
            while (DateTime.Now < deadline)
            {
                if (IsPortOpen(port))
                {
                    return true;
                }
                Thread.Sleep(250);
            }
            return false;
        }

        public static string GetLocalIPv4()
        {
            try
            {
                foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    {
                        continue;
                    }
                    foreach (UnicastIPAddressInformation address in adapter.GetIPProperties().UnicastAddresses)
                    {
                        if (address.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            string ip = address.Address.ToString();
                            if (!ip.StartsWith("169.254.", StringComparison.Ordinal))
                            {
                                return ip;
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            return "127.0.0.1";
        }
    }
}
