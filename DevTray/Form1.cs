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
        Timer statusTimer;

        Icon iconGreen;
        Icon iconYellow;
        Icon iconRed;

        int activePhpPort = 9082;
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

            // Initialize status form first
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

            // PHP version selector
            ToolStripMenuItem phpMenu = new ToolStripMenuItem("Switch PHP");

            phpMenu.DropDownItems.Add(
                "PHP 8.4",
                null,
                (s, e) => SwitchPHP(@"C:\server\php\php84\php-cgi.exe", 9084)
            );

            phpMenu.DropDownItems.Add(
                "PHP 8.2",
                null,
                (s, e) => SwitchPHP(@"C:\server\php\php82\php-cgi.exe", 9082)
            );

            phpMenu.DropDownItems.Add(
                "PHP 7.3",
                null,
                (s, e) => SwitchPHP(@"C:\server\php\php73\php-cgi.exe", 9073)
            );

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

        private Icon LoadIcon(string path)
        {
            if (File.Exists(path))
            {
                return new Icon(path);
            }

            return SystemIcons.Application;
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
            string fullPath = System.IO.Path.Combine(
                @"C:\server\control", file);

            if (!System.IO.File.Exists(fullPath))
            {
                MessageBox.Show("File tidak ditemukan:\n" + fullPath);
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c \"" + fullPath + "\"",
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
            if (GetPidByPort(9082) != -1)
            {
                var v = GetPhpVersion(@"C:\server\php\php82\php-cgi.exe");
                if (v != null) return "PHP " + v;
                return "PHP 8.2";
            }

            if (GetPidByPort(9073) != -1)
            {
                var v = GetPhpVersion(@"C:\server\php\php73\php-cgi.exe");
                if (v != null) return "PHP " + v;
                return "PHP 7.3";
            }

            if (GetPidByPort(9084) != -1)
            {
                var v = GetPhpVersion(@"C:\server\php\php84\php-cgi.exe");
                if (v != null) return "PHP " + v;
                return "PHP 8.4";
            }

            return "OFF";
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
            foreach (Process p in Process.GetProcessesByName("php-cgi"))
                p.Kill();

            activePhpPort = port;

            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                Arguments = "-b 127.0.0.1:" + port,
                UseShellExecute = false,
                CreateNoWindow = true
            });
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
