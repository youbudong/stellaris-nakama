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
        private ComboBox languageBox;
        private string settingsPath;

        public MainForm()
        {
            settingsPath = GetSettingsPath();
            UiText.Initialize(ReadLanguageSetting());
            Text = UiText.T("appTitle");
            ClientSize = new Size(470, 540);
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
            FormClosing += delegate { SaveSettings(); };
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
            // Portable: keep the settings next to the launcher.
            return Path.Combine(Application.StartupPath, "launcher-settings.ini");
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
            SuspendLayout();
            Controls.Clear();
            Text = UiText.T("appTitle");
            BuildUi();
            hostBox.Text = host;
            portBox.Text = port;
            sslBox.Checked = ssl;
            keyBox.Text = key;
            steamBox.Text = steam;
            ResumeLayout(true);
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
            hostLabel.Location = new Point(20, 96);
            Controls.Add(hostLabel);

            hostBox = new TextBox();
            hostBox.Location = new Point(20, 118);
            hostBox.Width = 430;
            hostBox.Text = "127.0.0.1";
            hostBox.TabIndex = 0;
            Controls.Add(hostBox);

            Label portLabel = new Label();
            portLabel.Text = UiText.T("portLabel");
            portLabel.AutoSize = true;
            portLabel.Location = new Point(20, 152);
            Controls.Add(portLabel);

            portBox = new TextBox();
            portBox.Location = new Point(20, 174);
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
            sslBox.Location = new Point(140, 172);
            sslBox.TabIndex = 2;
            Controls.Add(sslBox);

            Label keyLabel = new Label();
            keyLabel.Text = UiText.T("keyLabel");
            keyLabel.AutoSize = true;
            keyLabel.Location = new Point(20, 208);
            Controls.Add(keyLabel);

            keyBox = new TextBox();
            keyBox.Location = new Point(20, 230);
            keyBox.Width = 430;
            keyBox.Text = "defaultkey";
            keyBox.TabIndex = 3;
            Controls.Add(keyBox);

            Label keyHint = new Label();
            keyHint.Text = UiText.T("keyHint");
            keyHint.AutoSize = false;
            keyHint.Size = new Size(430, 36);
            keyHint.ForeColor = Color.DimGray;
            keyHint.Location = new Point(20, 256);
            Controls.Add(keyHint);

            Label steamLabel = new Label();
            steamLabel.Text = UiText.T("steamLabel");
            steamLabel.AutoSize = true;
            steamLabel.Location = new Point(20, 300);
            Controls.Add(steamLabel);

            steamBox = new TextBox();
            steamBox.Location = new Point(20, 322);
            steamBox.Width = 350;
            steamBox.TabIndex = 4;
            Controls.Add(steamBox);

            browseButton = new Button();
            browseButton.Text = UiText.T("browseButton");
            browseButton.Size = new Size(70, 26);
            browseButton.Location = new Point(380, 320);
            browseButton.TabIndex = 5;
            browseButton.Click += delegate { BrowseSteam(); };
            Controls.Add(browseButton);

            Label steamHint = new Label();
            steamHint.Text = UiText.T("steamHint");
            steamHint.AutoSize = false;
            steamHint.Size = new Size(430, 54);
            steamHint.ForeColor = Color.DimGray;
            steamHint.Location = new Point(20, 350);
            Controls.Add(steamHint);

            launchButton = new Button();
            launchButton.Text = UiText.T("launchButton");
            launchButton.Size = new Size(140, 36);
            launchButton.Location = new Point(20, 410);
            launchButton.TabIndex = 6;
            launchButton.Click += delegate { LaunchGame(); };
            Controls.Add(launchButton);

            copyButton = new Button();
            copyButton.Text = UiText.T("copyButton");
            copyButton.Size = new Size(125, 36);
            copyButton.Location = new Point(170, 410);
            copyButton.TabIndex = 7;
            copyButton.Click += delegate { CopyCommand(); };
            Controls.Add(copyButton);

            helpButton = new Button();
            helpButton.Text = UiText.T("helpButton");
            helpButton.Size = new Size(100, 36);
            helpButton.Location = new Point(305, 410);
            helpButton.TabIndex = 8;
            helpButton.Click += delegate { ShowHelp(); };
            Controls.Add(helpButton);

            statusLabel = new Label();
            statusLabel.Text = UiText.T("statusReady");
            statusLabel.AutoSize = false;
            statusLabel.Size = new Size(430, 40);
            statusLabel.Location = new Point(20, 456);
            statusLabel.ForeColor = Color.FromArgb(0, 100, 0);
            Controls.Add(statusLabel);

            Label footer = new Label();
            footer.Text = UiText.T("footer");
            footer.AutoSize = true;
            footer.ForeColor = Color.Gray;
            footer.Location = new Point(20, 506);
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
