using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StellarisLanLauncher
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
        private string settingsPath;

        public MainForm()
        {
            Text = "Stellaris 多人联机启动器";
            ClientSize = new Size(470, 480);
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
            FormClosing += delegate { SaveSettings(); };
        }

        private string GetSettingsPath()
        {
            // Portable: keep the settings next to the launcher.
            return Path.Combine(Application.StartupPath, "launcher-settings.ini");
        }

        private void BuildUi()
        {
            Label header = new Label();
            header.Text = "Stellaris 多人联机启动器";
            header.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            header.AutoSize = true;
            header.Location = new Point(20, 14);
            Controls.Add(header);

            Label intro = new Label();
            intro.Text = "输入房主提供的服务器地址。程序会自动启动/复用 Steam，再通过 Steam 启动游戏。";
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
            launchButton.Text = "启动游戏";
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

            Label footer = new Label();
            footer.Text = "v1.5 · 自动管理一个 Steam 并通过 Steam 启动游戏。";
            footer.AutoSize = true;
            footer.ForeColor = Color.Gray;
            footer.Location = new Point(20, 448);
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
}
