using System;
using System.Diagnostics;
using System.Drawing;
using System.ServiceProcess;
using System.Windows.Forms;
using System.IO;

namespace DevTray
{

    public partial class Form1 : Form
    {
        private const string nameController = "Dev Server Controller";
        NotifyIcon tray;
        ContextMenuStrip menu;
        ToolStripMenuItem phpMenu;
        Timer statusTimer;

        Icon iconGreen;
        Icon iconYellow;
        Icon iconRed;

        int activePhpPort = 0;
        string activePhpPath = null;
        string cachedPhpStatus = "OFF";
        DateTime lastPhpCheck = DateTime.MinValue;
        static StatusForm statusForm;
        bool isExiting = false;
        public static Form1 Instance;

        public Form1()
        {
            Instance = this;
            InitializeComponent();
            InitTray();
            this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        public static void RunBatStatic(string file)
        {
            Instance.RunBat(file);
        }

        public static void SwitchPhpStatic(string path, int port)
        {
            Instance.SwitchPHP(path, port);
        }

        private void InitTray()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string iconDir = Path.Combine(baseDir, "icons");

            // Initialize status form
            statusForm = new StatusForm();

            // Load tray icons
            iconGreen = LoadIcon(Path.Combine(iconDir, "green.ico"));
            iconYellow = LoadIcon(Path.Combine(iconDir, "yellow.ico"));
            iconRed = LoadIcon(Path.Combine(iconDir, "red.ico"));

            tray = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Visible = true,
                Text = nameController.Length > 63
                    ? nameController.Substring(0, 63)
                    : nameController
            };

            menu = new ContextMenuStrip();

            menu.Items.Add(
                "Open Control Panel",
                null,
                (s, e) => ShowStatusForm()
            );

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(
                "▶ Start All",
                null,
                (s, e) => RunBat("start-all.bat")
            );

            menu.Items.Add(
                "⏹ Stop All",
                null,
                (s, e) => RunBat("stop-all.bat")
            );

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(
                "Start MySQL",
                null,
                (s, e) => StartService("MySQL-Dev")
            );

            menu.Items.Add(
                "Stop MySQL",
                null,
                (s, e) => StopService("MySQL-Dev")
            );

            menu.Items.Add(new ToolStripSeparator());

            // Automatically detect installed PHP versions
            phpMenu = CreatePhpMenu();
            menu.Items.Add(phpMenu);

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(
                "Exit",
                null,
                (s, e) => ExitApp()
            );

            tray.ContextMenuStrip = menu;

            tray.DoubleClick += (s, e) => ShowStatusForm();

            // Hide main window
            ShowInTaskbar = false;
            WindowState = FormWindowState.Minimized;

            // Monitor services
            statusTimer = new System.Windows.Forms.Timer
            {
                Interval = 2000
            };

            statusTimer.Tick += (s, e) => UpdateStatus();
            statusTimer.Start();
        }


        private ToolStripMenuItem CreatePhpMenu()
        {
            ToolStripMenuItem result =
                new ToolStripMenuItem("Switch PHP");

            PopulatePhpMenu(result);

            return result;
        }

        private void PopulatePhpMenu(ToolStripMenuItem phpMenu)
        {
            phpMenu.DropDownItems.Clear();

            string phpRoot = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "bin",
                "php"
            );

            if (!Directory.Exists(phpRoot))
            {
                phpMenu.DropDownItems.Add(
                    "PHP directory not found"
                ).Enabled = false;
            }
            else
            {
                string[] directories =
                    Directory.GetDirectories(phpRoot);

                Array.Sort(directories, delegate (string a, string b)
                {
                    return String.Compare(
                        b,
                        a,
                        StringComparison.OrdinalIgnoreCase
                    );
                });

                int detected = 0;

                foreach (string directory in directories)
                {
                    string folderName = Path.GetFileName(directory);

                    if (!folderName.StartsWith(
                        "php",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string versionCode = folderName.Substring(3);

                    int versionNumber;

                    if (!int.TryParse(versionCode, out versionNumber))
                        continue;

                    string phpCgi = Path.Combine(
                        directory,
                        "php-cgi.exe"
                    );

                    if (!File.Exists(phpCgi))
                        continue;

                    int port = 9000 + versionNumber;

                    string version = versionCode.Length == 2
                        ? versionCode.Substring(0, 1) + "." +
                          versionCode.Substring(1, 1)
                        : versionCode;

                    ToolStripMenuItem item =
                        new ToolStripMenuItem("PHP " + version);

                    // Highlight active PHP
                    item.Checked = activePhpPath != null &&
                        String.Equals(
                            activePhpPath,
                            phpCgi,
                            StringComparison.OrdinalIgnoreCase
                        );

                    item.Click += delegate (object sender, EventArgs e)
                    {
                        SwitchPHP(phpCgi, port);

                        PopulatePhpMenu(phpMenu);
                    };

                    phpMenu.DropDownItems.Add(item);

                    detected++;
                }

                if (detected == 0)
                {
                    phpMenu.DropDownItems.Add(
                        "No PHP versions found"
                    ).Enabled = false;
                }
            }

            // Refresh option
            phpMenu.DropDownItems.Add(
                new ToolStripSeparator()
            );

            ToolStripMenuItem refreshItem =
                new ToolStripMenuItem("Refresh PHP Versions");

            refreshItem.Click += delegate (object sender, EventArgs e)
            {
                PopulatePhpMenu(phpMenu);
            };

            phpMenu.DropDownItems.Add(refreshItem);
        }

        private Icon LoadIcon(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    using (Icon original = new Icon(path))
                    {
                        return (Icon)original.Clone();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Cannot load icon:\n" + path +
                    "\n\n" + ex.Message,
                    "DevTray Icon Error"
                );
            }

            return (Icon)SystemIcons.Application.Clone();
        }

        void ShowStatusForm()
        {
            if (statusForm == null || statusForm.IsDisposed)
                statusForm = new StatusForm();

            statusForm.Show();
            statusForm.BringToFront();
        }

        void RunBat(string file)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;

            string fullPath = Path.Combine(
                baseDir,
                "scripts",
                file
            );

            if (!File.Exists(fullPath))
            {
                MessageBox.Show(
                    "File not found:\n" + fullPath,
                    "DevTray",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c \"" + fullPath + "\"",
                WorkingDirectory = Path.GetDirectoryName(fullPath),
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        void StartService(string name)
        {
            using (ServiceController sc = new ServiceController(name))
            {
                if (sc.Status != ServiceControllerStatus.Running)
                    sc.Start();
            }
        }

        void StopService(string name)
        {
            using (ServiceController sc = new ServiceController(name))
            {
                if (sc.Status != ServiceControllerStatus.Stopped)
                    sc.Stop();
            }
        }

        int GetNginxPid()
        {
            var ps = Process.GetProcessesByName("nginx");
            if (ps.Length > 0)
                return ps[0].Id;
            return -1;
        }

        int GetMySqlPid()
        {
            var ps = Process.GetProcessesByName("mysqld");
            if (ps.Length > 0)
                return ps[0].Id;
            return -1;
        }


        int GetPidByPort(int port)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "netstat",
                Arguments = "-ano",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (var p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                var lines = output.Split(
                    new[] { '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries
                );

                foreach (var line in lines)
                {
                    string cleanLine = line.Trim();

                    if (cleanLine.Contains("LISTENING") &&
                        cleanLine.Contains(":" + port))
                    {
                        var parts = cleanLine.Split(
                            new[] { ' ' },
                            StringSplitOptions.RemoveEmptyEntries
                        );

                        if (parts.Length > 0)
                        {
                            int pid;
                            if (int.TryParse(parts[parts.Length - 1], out pid))
                                return pid;
                        }
                    }
                }
            }
            return -1;
        }

        string GetPhpVersion(string phpCgiPath)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = phpCgiPath,
                    Arguments = "-v",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (var p = Process.Start(psi))
                {
                    string line = p.StandardOutput.ReadLine();
                    if (line != null && line.StartsWith("PHP"))
                    {
                        return line.Split(' ')[1];
                    }
                }
            }
            catch { }

            return null;
        }

        string GetActivePhpVersionCached()
        {
            if ((DateTime.Now - lastPhpCheck).TotalSeconds < 5)
                return cachedPhpStatus;

            cachedPhpStatus = GetActivePhpVersion();
            lastPhpCheck = DateTime.Now;
            return cachedPhpStatus;
        }

        string GetActivePhpVersion()
        {
            if (activePhpPath == null)
                return "OFF";

            int pid = GetPidByPort(activePhpPort);

            if (pid == -1)
                return "OFF";

            string version = GetPhpVersion(activePhpPath);

            if (version != null)
                return "PHP " + version;

            return "PHP Running";
        }

        string GetGlobalStatus(bool mysql, bool php, bool nginx)
        {
            if (!mysql && !php && !nginx)
                return "Stopped";

            if (mysql && php && nginx)
                return "Running";

            if (mysql || php || nginx)
                return "Partial";

            return "Error";
        }

        void UpdateStatus()
        {
            if (isExiting || tray == null)
                return;

            bool mysql = IsServiceRunning("MySQL-Dev");
            bool nginx = IsProcessRunning("nginx");

            string phpStatus = GetActivePhpVersionCached();
            bool phpRunning = phpStatus != "OFF";

            int running = (mysql ? 1 : 0) + (phpRunning ? 1 : 0) + (nginx ? 1 : 0);

            tray.Icon = running == 3 ? iconGreen : (running > 0 ? iconYellow : iconRed);

            int mysqlPid = GetMySqlPid();
            int phpPid = GetPidByPort(activePhpPort);
            int nginxPid = GetNginxPid();

            if (statusForm != null && !statusForm.IsDisposed)
            {
                statusForm.lblMySQL.Text =
                    mysqlPid > 0 ? $"MySQL : ON (PID {mysqlPid})" : "MySQL : OFF";

                statusForm.lblPHP.Text =
                    phpPid > 0 ? $"PHP   : {phpStatus} (PID {phpPid}) Port {activePhpPort}" : "PHP   : OFF";

                statusForm.lblNginx.Text =
                    nginxPid > 0 ? $"Nginx : ON (PID {nginxPid})" : "Nginx : OFF";

                string globalStatus = GetGlobalStatus(mysql, phpRunning, nginx);
                statusForm.lblStatus.Text = "Status : " + globalStatus;
            }

            tray.Text = BuildStatusText(mysql, phpStatus, nginx);
        }

        bool IsProcessRunning(string name)
        {
            return Process.GetProcessesByName(name).Length > 0;
        }

        bool IsServiceRunning(string name)
        {
            try
            {
                using (ServiceController sc = new ServiceController(name))
                {
                    return sc.Status == ServiceControllerStatus.Running;
                }
            }
            catch
            {
                return false;
            }
        }

        string BuildStatusText(bool mysql, string php, bool nginx)
        {
            return
                $"MySQL:{(mysql ? "ON" : "OFF")} " +
                $"PHP:{php} " +
                $"Nginx:{(nginx ? "ON" : "OFF")}";
        }

        void SwitchPHP(string path, int port)
        {
            if (!File.Exists(path))
            {
                MessageBox.Show(
                    "PHP executable not found:\n" + path,
                    "DevTray"
                );
                return;
            }

            try
            {
                // Stop existing PHP-CGI processes
                foreach (Process p in Process.GetProcessesByName("php-cgi"))
                {
                    p.Kill();
                    p.WaitForExit(3000);
                    p.Dispose();
                }

                // Start selected PHP version
                Process phpProcess = Process.Start(
                    new ProcessStartInfo
                    {
                        FileName = path,
                        Arguments = "-b 127.0.0.1:" + port,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WorkingDirectory = Path.GetDirectoryName(path)
                    }
                );

                activePhpPath = path;
                activePhpPort = port;

                cachedPhpStatus = "OFF";
                lastPhpCheck = DateTime.MinValue;

                MessageBox.Show(
                    "PHP switched successfully.\n\n" +
                    "Executable: " + path +
                    "\nPort: " + port +
                    "\nPID: " + phpProcess.Id,
                    "DevTray"
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Failed to switch PHP:\n" + ex.Message,
                    "DevTray"
                );
            }
        }

        private void ExitApp()
        {
            statusTimer?.Stop();
            statusTimer?.Dispose();

            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
                tray = null;
            }

            menu?.Dispose();
            menu = null;

            statusForm?.Close();
            statusForm?.Dispose();
            statusForm = null;

            iconGreen?.Dispose();
            iconYellow?.Dispose();
            iconRed?.Dispose();

            Application.Exit();
        }
    }
}
