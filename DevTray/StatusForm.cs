using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace DevTray
{
    public class StatusForm : Form
    {
        public Label lblMySQL, lblPHP, lblNginx, lblStatus;
        public Button btnPhp82;
        public Button btnPhp73;


        public StatusForm()
        {
            Text = "DevTray – Diagnostics";
            Width = 340;
            Height = 260;
            StartPosition = FormStartPosition.CenterScreen;

            lblMySQL = MakeLabel(20, 20);
            lblPHP = MakeLabel(20, 60);
            lblNginx = MakeLabel(20, 100);
            lblStatus = MakeLabel(20, 180);

            var btnStart = MakeButton("Start All", 20, 140,
                () => Form1.RunBatStatic("start-all.bat"));

            var btnStop = MakeButton("Stop All", 140, 140,
                () => Form1.RunBatStatic("stop-all.bat"));

            Controls.AddRange(new Control[]
            {
            lblMySQL, lblPHP, lblNginx, lblStatus,
            btnStart, btnStop
            });

            Button btnPhp82 = new Button
            {
                Text = "PHP 8.2",
                Left = 20,
                Top = 140,
                Width = 100
            };
            btnPhp82.Click += (s, e) =>
            {
                Form1.SwitchPhpStatic(@"C:\server\php\php82\php-cgi.exe", 9082);
            };

            Button btnPhp73 = new Button
            {
                Text = "PHP 7.3",
                Left = 140,
                Top = 140,
                Width = 100
            };
            btnPhp73.Click += (s, e) =>
            {
                Form1.SwitchPhpStatic(@"C:\server\php\php73\php-cgi.exe", 9073);
            };

            Controls.Add(btnPhp82);
            Controls.Add(btnPhp73);
        }

        Label MakeLabel(int x, int y)
        {
            return new Label { Left = x, Top = y, Width = 280 };
        }

        Button MakeButton(string text, int x, int y, Action act)
        {
            var b = new Button { Text = text, Left = x, Top = y, Width = 100 };
            b.Click += (s, e) => act();
            return b;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            e.Cancel = true;
            Hide();
        }
    }

}
