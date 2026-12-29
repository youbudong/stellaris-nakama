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
                        "local_ips=" + LocalServerManager.GetLanAddressesText() + Environment.NewLine +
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
        private ComboBox localIpCombo;
        private LocalServerManager localServer;
        private ComboBox languageBox;
        private string settingsPath;

        public MainForm()
        {
            settingsPath = GetSettingsPath();
            UiText.Initialize(ReadLanguageSetting());
            Text = UiText.T("appTitle");
            ClientSize = new Size(470, 742);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Microsoft YaHei UI", 9F);
            BuildUi();
            ApplyAppIcon();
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

        private void ApplyAppIcon()
        {
            try
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }
        }

        private string GetSettingsPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "StellarisNakama");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "allinone-settings.ini");
        }

        private string ReadLanguageSetting()
        {
            try
            {
                if (File.Exists(settingsPath))
                {
                    foreach (string line in File.ReadAllLines(settingsPath, Encoding.UTF8))
                    {
                        int idx = line.IndexOf('=');
                        if (idx > 0 && line.Substring(0, idx) == "language")
                        {
                            return line.Substring(idx + 1).Trim();
                        }
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private void OnLanguageChanged()
        {
            if (languageBox == null || languageBox.SelectedIndex < 0)
            {
                return;
            }
            string requested = UiText.Languages[languageBox.SelectedIndex];
            if (requested == UiText.Language)
            {
                return;
            }
            UiText.SetLanguage(requested);
            SaveSettings();
            RebuildUi();
        }

        private void RebuildUi()
        {
            string host = hostBox.Text;
            string port = portBox.Text;
            bool ssl = sslBox.Checked;
            string key = keyBox.Text;
            string steam = steamBox.Text;
            string selectedLan = localIpCombo != null ? localIpCombo.SelectedItem as string : null;
            SuspendLayout();
            Controls.Clear();
            Text = UiText.T("appTitle");
            BuildUi();
            if (selectedLan != null)
            {
                int lanIndex = localIpCombo.Items.IndexOf(selectedLan);
                if (lanIndex >= 0)
                {
                    localIpCombo.SelectedIndex = lanIndex;
                }
            }
            hostBox.Text = host;
            portBox.Text = port;
            sslBox.Checked = ssl;
            keyBox.Text = key;
            steamBox.Text = steam;
            RefreshServerControls();
            ResumeLayout(true);
        }

        private void RefreshServerControls()
        {
            bool running = localServer != null && localServer.IsRunning;
            if (running)
            {
                startServerButton.Enabled = false;
                stopServerButton.Enabled = true;
                hostGameButton.Enabled = true;
                languageBox.Enabled = true;
                serverStateLabel.Text = UiText.T("serverRunning");
                statusLabel.Text = string.Equals(keyBox.Text.Trim(), "defaultkey", StringComparison.OrdinalIgnoreCase)
                    ? UiText.T("serverStartedDefaultKey")
                    : UiText.T("serverStarted");
            }
            else
            {
                startServerButton.Enabled = true;
                stopServerButton.Enabled = false;
                hostGameButton.Enabled = false;
                serverStateLabel.Text = UiText.T("serverStopped");
            }
        }

        private void RefreshLanAddresses()
        {
            if (localIpCombo == null)
            {
                return;
            }
            string previous = localIpCombo.SelectedItem as string;
            localIpCombo.Items.Clear();
            List<LanAddress> addresses = LocalServerManager.GetLanAddresses();
            for (int i = 0; i < addresses.Count; i++)
            {
                localIpCombo.Items.Add(addresses[i].Display);
            }
            if (localIpCombo.Items.Count == 0)
            {
                localIpCombo.Items.Add(LocalServerManager.GetLocalIPv4());
            }
            if (previous != null)
            {
                int index = localIpCombo.Items.IndexOf(previous);
                if (index >= 0)
                {
                    localIpCombo.SelectedIndex = index;
                    return;
                }
            }
            localIpCombo.SelectedIndex = 0;
        }

        private void BuildUi()
        {
            Label header = new Label();
            header.Text = UiText.T("appTitle");
            header.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            header.AutoSize = true;
            header.Location = new Point(20, 14);
            Controls.Add(header);

            languageBox = new ComboBox();
            languageBox.DropDownStyle = ComboBoxStyle.DropDownList;
            languageBox.Location = new Point(365, 14);
            languageBox.Width = 85;
            languageBox.TabIndex = 20;
            languageBox.AccessibleName = UiText.T("languageLabel");
            for (int i = 0; i < UiText.Languages.Length; i++)
            {
                languageBox.Items.Add(UiText.DisplayName(UiText.Languages[i]));
            }
            languageBox.SelectedIndex = Array.IndexOf(UiText.Languages, UiText.Language);
            languageBox.SelectedIndexChanged += delegate { OnLanguageChanged(); };
            Controls.Add(languageBox);

            Label intro = new Label();
            intro.Text = UiText.T("intro");
            intro.AutoSize = false;
            intro.Size = new Size(430, 36);
            intro.ForeColor = Color.DimGray;
            intro.Location = new Point(20, 46);
            Controls.Add(intro);

            Label hostLabel = new Label();
            hostLabel.Text = UiText.T("hostLabel");
            hostLabel.AutoSize = true;
            hostLabel.Location = new Point(20, 97);
            Controls.Add(hostLabel);

            hostBox = new TextBox();
            hostBox.Location = new Point(20, 119);
            hostBox.Width = 430;
            hostBox.Text = "127.0.0.1";
            hostBox.TabIndex = 0;
            Controls.Add(hostBox);

            Label portLabel = new Label();
            portLabel.Text = UiText.T("portLabel");
            portLabel.AutoSize = true;
            portLabel.Location = new Point(20, 153);
            Controls.Add(portLabel);

            portBox = new TextBox();
            portBox.Location = new Point(20, 175);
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
            sslBox.Text = UiText.T("sslLabel");
            sslBox.AutoSize = true;
            sslBox.Location = new Point(140, 173);
            sslBox.TabIndex = 2;
            Controls.Add(sslBox);

            Label keyLabel = new Label();
            keyLabel.Text = UiText.T("keyLabel");
            keyLabel.AutoSize = true;
            keyLabel.Location = new Point(20, 209);
            Controls.Add(keyLabel);

            keyBox = new TextBox();
            keyBox.Location = new Point(20, 231);
            keyBox.Width = 430;
            keyBox.Text = "defaultkey";
            keyBox.TabIndex = 3;
            Controls.Add(keyBox);

            Label keyHint = new Label();
            keyHint.Text = UiText.T("keyHint");
            keyHint.AutoSize = false;
            keyHint.Size = new Size(430, 36);
            keyHint.ForeColor = Color.DimGray;
            keyHint.Location = new Point(20, 257);
            Controls.Add(keyHint);

            Label steamLabel = new Label();
            steamLabel.Text = UiText.T("steamLabel");
            steamLabel.AutoSize = true;
            steamLabel.Location = new Point(20, 301);
            Controls.Add(steamLabel);

            steamBox = new TextBox();
            steamBox.Location = new Point(20, 323);
            steamBox.Width = 350;
            steamBox.TabIndex = 4;
            Controls.Add(steamBox);

            browseButton = new Button();
            browseButton.Text = UiText.T("browseButton");
            browseButton.Size = new Size(70, 26);
            browseButton.Location = new Point(380, 321);
            browseButton.TabIndex = 5;
            browseButton.Click += delegate { BrowseSteam(); };
            Controls.Add(browseButton);

            Label steamHint = new Label();
            steamHint.Text = UiText.T("steamHint");
            steamHint.AutoSize = false;
            steamHint.Size = new Size(430, 54);
            steamHint.ForeColor = Color.DimGray;
            steamHint.Location = new Point(20, 351);
            Controls.Add(steamHint);

            launchButton = new Button();
            launchButton.Text = UiText.T("launchButton");
            launchButton.Size = new Size(190, 36);
            launchButton.Location = new Point(20, 411);
            launchButton.TabIndex = 6;
            launchButton.Click += delegate { LaunchGame(); };
            Controls.Add(launchButton);

            copyButton = new Button();
            copyButton.Text = UiText.T("copyButton");
            copyButton.Size = new Size(120, 36);
            copyButton.Location = new Point(220, 411);
            copyButton.TabIndex = 7;
            copyButton.Click += delegate { CopyCommand(); };
            Controls.Add(copyButton);

            helpButton = new Button();
            helpButton.Text = UiText.T("helpButton");
            helpButton.Size = new Size(100, 36);
            helpButton.Location = new Point(350, 411);
            helpButton.TabIndex = 8;
            helpButton.Click += delegate { ShowHelp(); };
            Controls.Add(helpButton);

            statusLabel = new Label();
            statusLabel.Text = UiText.T("statusReady");
            statusLabel.AutoSize = false;
            statusLabel.Size = new Size(430, 40);
            statusLabel.Location = new Point(20, 457);
            statusLabel.ForeColor = Color.FromArgb(0, 100, 0);
            Controls.Add(statusLabel);

            GroupBox localGroup = new GroupBox();
            localGroup.Text = UiText.T("serverGroup");
            localGroup.Location = new Point(20, 511);
            localGroup.Size = new Size(430, 172);
            Controls.Add(localGroup);

            startServerButton = new Button();
            startServerButton.Text = UiText.T("startServerButton");
            startServerButton.Size = new Size(130, 32);
            startServerButton.Location = new Point(10, 24);
            startServerButton.Click += delegate { StartLocalServer(); };
            localGroup.Controls.Add(startServerButton);

            stopServerButton = new Button();
            stopServerButton.Text = UiText.T("stopServerButton");
            stopServerButton.Size = new Size(100, 32);
            stopServerButton.Location = new Point(150, 24);
            stopServerButton.Enabled = false;
            stopServerButton.Click += delegate { StopLocalServer(); };
            localGroup.Controls.Add(stopServerButton);

            hostGameButton = new Button();
            hostGameButton.Text = UiText.T("hostGameButton");
            hostGameButton.Size = new Size(150, 32);
            hostGameButton.Location = new Point(260, 24);
            hostGameButton.Enabled = false;
            hostGameButton.Click += delegate { LaunchHostGame(); };
            localGroup.Controls.Add(hostGameButton);

            serverStateLabel = new Label();
            serverStateLabel.Text = UiText.T("serverStopped");
            serverStateLabel.AutoSize = true;
            serverStateLabel.Location = new Point(10, 66);
            serverStateLabel.ForeColor = Color.DimGray;
            localGroup.Controls.Add(serverStateLabel);

            localIpLabel = new Label();
            localIpLabel.Text = UiText.T("serverLocalIpLabel");
            localIpLabel.AutoSize = true;
            localIpLabel.Location = new Point(10, 88);
            localIpLabel.ForeColor = Color.DimGray;
            localGroup.Controls.Add(localIpLabel);

            localIpCombo = new ComboBox();
            localIpCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            localIpCombo.Location = new Point(10, 108);
            localIpCombo.Width = 410;
            localIpCombo.TabIndex = 9;
            localIpCombo.IntegralHeight = false;
            localIpCombo.MaxDropDownItems = 8;
            localIpCombo.AccessibleName = UiText.T("serverLocalIpLabel");
            localGroup.Controls.Add(localIpCombo);

            Label localIpHint = new Label();
            localIpHint.Text = UiText.T("serverLocalIpHint");
            localIpHint.AutoSize = false;
            localIpHint.Location = new Point(10, 134);
            localIpHint.Size = new Size(410, 30);
            localIpHint.ForeColor = Color.DimGray;
            localGroup.Controls.Add(localIpHint);

            Label footer = new Label();
            footer.Text = UiText.T("footer");
            footer.AutoSize = true;
            footer.ForeColor = Color.Gray;
            footer.Location = new Point(20, 698);
            Controls.Add(footer);

            RefreshLanAddresses();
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
                sb.AppendLine("language=" + UiText.Language);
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
                    UiText.T("steamNotFoundMessage"),
                    UiText.T("steamNotFoundTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!CanWriteSteamRegistry())
            {
                MessageBox.Show(
                    this,
                    UiText.T("registryPermissionMessage"),
                    UiText.T("registryPermissionTitle"),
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
                statusLabel.Text = UiText.T("launchRequested");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    UiText.T("steamStartFailed", ex.Message),
                    UiText.T("launchFailedTitle"),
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
                statusLabel.Text = UiText.T("steamStarting");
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
                        UiText.T("steamStartFailed", ex.Message),
                        UiText.T("launchFailedTitle"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return false;
                }

                if (!WaitForSteamWindow(90))
                {
                    MessageBox.Show(
                        this,
                        UiText.T("steamWaitTimeoutMessage"),
                        UiText.T("steamWaitTimeoutTitle"),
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
            statusLabel.Text = UiText.T("steamAlreadyRunning");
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
                statusLabel.Text = UiText.T("steamWaiting");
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
                UiText.T("multipleSteamMessage"),
                UiText.T("multipleSteamTitle"),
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
                    UiText.T("gameRunningMessage"),
                    UiText.T("gameRunningTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return false;
            }

            DialogResult answer = MessageBox.Show(
                this,
                UiText.T("staleGameProcessMessage"),
                UiText.T("staleGameProcessTitle"),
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
                ShowInputError(UiText.T("errorHostEmpty"));
                return false;
            }

            if (host.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                host.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                Uri uri;
                if (!Uri.TryCreate(host, UriKind.Absolute, out uri) || string.IsNullOrEmpty(uri.Host))
                {
                    ShowInputError(UiText.T("errorHostFormat"));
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
                    ShowInputError(UiText.T("errorHostPortFormat"));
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
                ShowInputError(UiText.T("errorHostOnly"));
                return false;
            }

            if (!int.TryParse(portBox.Text.Trim(), out port) || port < 1 || port > 65535)
            {
                ShowInputError(UiText.T("errorPortRange"));
                return false;
            }

            if (key.Length == 0)
            {
                ShowInputError(UiText.T("errorKeyEmpty"));
                return false;
            }
            if (key.IndexOfAny(new char[] { ' ', '\t', '\r', '\n', '"' }) >= 0)
            {
                ShowInputError(UiText.T("errorKeyInvalid"));
                return false;
            }

            sslBox.Checked = ssl;
            return true;
        }

        private void ShowInputError(string message)
        {
            MessageBox.Show(this, message, UiText.T("inputErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                statusLabel.Text = UiText.T("commandCopied");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, UiText.T("copyFailedMessage", ex.Message), UiText.T("copyFailedTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BrowseSteam()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = UiText.T("steamDialogTitle");
                dialog.Filter = UiText.T("steamDialogFilter");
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
            string text = UiText.T("helpText");
            MessageBox.Show(this, text, UiText.T("helpTitle"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void StartLocalServer()
        {
            string key = keyBox.Text.Trim();
            if (key.Length == 0)
            {
                ShowInputError(UiText.T("errorKeyEmpty"));
                return;
            }
            if (key.IndexOfAny(new char[] { ' ', '\t', '\r', '\n', '"', '\'' }) >= 0)
            {
                ShowInputError(UiText.T("errorKeyInvalid"));
                return;
            }

            startServerButton.Enabled = false;
            stopServerButton.Enabled = false;
            hostGameButton.Enabled = false;
            languageBox.Enabled = false;
            statusLabel.Text = UiText.T("serverStartingStatus");
            Application.DoEvents();
            try
            {
                if (localServer == null)
                {
                    localServer = new LocalServerManager();
                }
                localServer.Start(key);
                serverStateLabel.Text = UiText.T("serverRunning");
                RefreshLanAddresses();
                statusLabel.Text = string.Equals(key, "defaultkey", StringComparison.OrdinalIgnoreCase)
                    ? UiText.T("serverStartedDefaultKey")
                    : UiText.T("serverStarted");
                stopServerButton.Enabled = true;
                hostGameButton.Enabled = true;
                languageBox.Enabled = true;
            }
            catch (Exception ex)
            {
                if (localServer != null)
                {
                    localServer.Stop();
                }
                serverStateLabel.Text = UiText.T("serverStartFailed");
                startServerButton.Enabled = true;
                languageBox.Enabled = true;
                MessageBox.Show(this, UiText.T("serverStartFailedMessage", ex.Message), UiText.T("launchFailedTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                statusLabel.Text = UiText.T("serverStopError", ex.Message);
            }
            startServerButton.Enabled = true;
            stopServerButton.Enabled = false;
            hostGameButton.Enabled = false;
            serverStateLabel.Text = UiText.T("serverStopped");
            RefreshLanAddresses();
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

    internal sealed class LanAddress
    {
        public string Ip;
        public string AdapterName;
        public NetworkInterfaceType InterfaceType;

        public string Display
        {
            get
            {
                if (string.IsNullOrEmpty(AdapterName))
                {
                    return Ip;
                }
                return Ip + " (" + AdapterName + ")";
            }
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
                throw new InvalidOperationException(UiText.T("errorServerAlreadyRunning"));
            }

            EnsureRuntime();
            OpenLog();
            try
            {
                if (IsPortOpen(GamePort))
                {
                    throw new InvalidOperationException(UiText.T("errorServerPortInUse", GamePort));
                }
                if (IsPortOpen(DbPort))
                {
                    throw new InvalidOperationException(UiText.T("errorDbPortInUse", DbPort));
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
                throw new InvalidOperationException(UiText.T("errorRuntimeZipMissing"));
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
                throw new InvalidOperationException(UiText.T("errorRuntimeModuleMissing"));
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
            EnsurePostgresLogFile(pgLog);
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
                throw new InvalidOperationException(UiText.T("errorPostgresStartTimeout"));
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
                throw new InvalidOperationException(UiText.T("errorNakamaStartTimeout"));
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
                    throw new InvalidOperationException(UiText.T("errorProcessTimeout", Path.GetFileName(fileName)));
                }
                // Do not call the parameterless WaitForExit() here: pg_ctl starts a
                // detached PostgreSQL process that can inherit the redirected handles,
                // and that overload would block until PostgreSQL exits.
                string combined = stdout.ToString() + stderr.ToString();
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        UiText.T("errorProcessFailed", Path.GetFileName(fileName), process.ExitCode, combined));
                }
                return combined;
            }
        }

        private void EnsurePostgresLogFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    using (File.Create(path))
                    {
                    }
                }
                // When the app runs elevated, pg_ctl creates the log file under the
                // Administrators owner; the restricted postgres process then cannot
                // append to it. Grant the current user explicit write access so both
                // tokens can use the same file.
                string sid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
                string icacls = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "icacls.exe");
                RunProcessSync(icacls, "\"" + path + "\" /grant *" + sid + ":F", 10000);
            }
            catch
            {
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
            List<LanAddress> addresses = GetLanAddresses();
            return addresses.Count > 0 ? addresses[0].Ip : "127.0.0.1";
        }

        public static string GetLanAddressesText()
        {
            List<LanAddress> addresses = GetLanAddresses();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < addresses.Count; i++)
            {
                if (sb.Length > 0)
                {
                    sb.Append("; ");
                }
                sb.Append(addresses[i].Display);
            }
            return sb.ToString();
        }

        public static List<LanAddress> GetLanAddresses()
        {
            List<LanAddress> result = new List<LanAddress>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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
                        if (address.Address.AddressFamily != AddressFamily.InterNetwork)
                        {
                            continue;
                        }
                        string ip = address.Address.ToString();
                        if (ip.StartsWith("127.", StringComparison.Ordinal) ||
                            ip.StartsWith("169.254.", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        if (!seen.Add(ip))
                        {
                            continue;
                        }
                        LanAddress item = new LanAddress();
                        item.Ip = ip;
                        item.AdapterName = adapter.Name;
                        item.InterfaceType = adapter.NetworkInterfaceType;
                        result.Add(item);
                    }
                }
            }
            catch
            {
            }
            result.Sort(CompareLanAddress);
            return result;
        }

        private static int CompareLanAddress(LanAddress left, LanAddress right)
        {
            int leftPriority = LanAddressPriority(left);
            int rightPriority = LanAddressPriority(right);
            if (leftPriority != rightPriority)
            {
                return leftPriority.CompareTo(rightPriority);
            }
            int byIp = string.Compare(left.Ip, right.Ip, StringComparison.OrdinalIgnoreCase);
            if (byIp != 0)
            {
                return byIp;
            }
            return string.Compare(left.AdapterName, right.AdapterName, StringComparison.OrdinalIgnoreCase);
        }

        private static int LanAddressPriority(LanAddress address)
        {
            int priority = 0;
            if (address.InterfaceType == NetworkInterfaceType.Ppp ||
                address.InterfaceType == NetworkInterfaceType.Tunnel)
            {
                priority += 50;
            }
            else if (address.InterfaceType != NetworkInterfaceType.Ethernet &&
                     address.InterfaceType != NetworkInterfaceType.Wireless80211)
            {
                priority += 20;
            }
            string name = (address.AdapterName ?? "").ToLowerInvariant();
            string[] virtualHints = new string[]
            {
                "vethernet", "hyper-v", "vmware", "virtualbox", "vbox",
                "radmin", "zerotier", "tailscale", "hamachi", "vpn",
                "wireguard", "wintun", "openvpn",
                "tap-", "tap ", "tun", "wsl", "docker", "loopback"
            };
            for (int i = 0; i < virtualHints.Length; i++)
            {
                if (name.Contains(virtualHints[i]))
                {
                    priority += 100;
                    break;
                }
            }
            return priority;
        }
    }
}
