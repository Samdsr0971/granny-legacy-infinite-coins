using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace GrannyLegacyTrainer
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrainerForm());
        }
    }

    internal sealed class TrainerForm : Form
    {
        private readonly TextBox _folderBox;
        private readonly Label _status;
        private readonly Button _installButton;
        private readonly Button _launchButton;

        public TrainerForm()
        {
            Text = "Granny Legacy Trainer - Infinite Coins v1.1.0";
            Width = 640;
            Height = 340;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(16, 19, 20);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 11f);

            var title = new Label
            {
                Text = "Granny Legacy - Infinite Coins",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(195, 255, 0),
                AutoSize = true,
                Location = new Point(24, 20)
            };
            Controls.Add(title);

            var hint = new Label
            {
                Text = "پوشه بازی را انتخاب کن، بعد Install را بزن. سکه داخل بازی 999,999 می‌شود.",
                AutoSize = true,
                Location = new Point(24, 62)
            };
            Controls.Add(hint);

            _folderBox = new TextBox
            {
                Location = new Point(24, 96),
                Width = 430,
                Height = 30,
                BackColor = Color.FromArgb(26, 31, 34),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_folderBox);

            var browse = MakeButton("Browse...", 466, 94, 130);
            browse.Click += (s, e) => Browse();
            Controls.Add(browse);

            _installButton = MakeButton("Install Trainer", 24, 146, 190);
            _installButton.BackColor = Color.FromArgb(195, 255, 0);
            _installButton.ForeColor = Color.Black;
            _installButton.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _installButton.Click += (s, e) => Install();
            Controls.Add(_installButton);

            _launchButton = MakeButton("Launch Game", 230, 146, 170);
            _launchButton.Click += (s, e) => LaunchGame();
            Controls.Add(_launchButton);

            var melon = MakeButton("Get MelonLoader", 416, 146, 180);
            melon.Click += (s, e) => Process.Start("https://github.com/LavaGang/MelonLoader/releases");
            Controls.Add(melon);

            _status = new Label
            {
                Text = "",
                AutoSize = false,
                Width = 572,
                Height = 80,
                Location = new Point(24, 204),
                ForeColor = Color.FromArgb(220, 220, 220)
            };
            Controls.Add(_status);

            string found = FindGameFolder();
            if (found != null)
            {
                _folderBox.Text = found;
                SetStatus("پوشه بازی پیدا شد: " + found);
            }
            else
            {
                SetStatus("پوشه بازی خودکار پیدا نشد؛ با Browse انتخابش کن.");
            }
        }

        private Button MakeButton(string text, int x, int y, int width)
        {
            return new Button
            {
                Text = text,
                Location = new Point(x, y),
                Width = width,
                Height = 40,
                BackColor = Color.FromArgb(26, 31, 34),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
        }

        private void SetStatus(string text)
        {
            _status.Text = text;
        }

        private void Browse()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "پوشه Granny Legacy را انتخاب کن";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    _folderBox.Text = dialog.SelectedPath;
                    SetStatus(IsGameFolder(dialog.SelectedPath)
                        ? "پوشه بازی درست است. Install را بزن."
                        : "این پوشه شبیه پوشه بازی نیست؛ فایل اجرایی بازی باید داخلش باشد.");
                }
            }
        }

        private static bool IsGameFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) return false;
            foreach (string exe in Directory.GetFiles(folder, "*.exe"))
            {
                string name = Path.GetFileNameWithoutExtension(exe).ToLowerInvariant();
                if (name.Contains("granny")) return true;
            }
            foreach (string dir in Directory.GetDirectories(folder, "*_Data"))
            {
                if (Path.GetFileName(dir).ToLowerInvariant().Contains("granny")) return true;
            }
            return false;
        }

        private static string FindGameFolder()
        {
            var candidates = new List<string>();
            candidates.Add(AppDomain.CurrentDomain.BaseDirectory);
            candidates.Add(Directory.GetCurrentDirectory());

            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
                @"C:\Games",
                @"D:\Games",
                @"C:\Program Files (x86)\Steam\steamapps\common",
                @"C:\Program Files\Steam\steamapps\common"
            };

            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                candidates.Add(root);
                try
                {
                    foreach (string dir in Directory.GetDirectories(root))
                    {
                        if (Path.GetFileName(dir).ToLowerInvariant().Contains("granny"))
                            candidates.Add(dir);
                    }
                }
                catch { }
            }

            foreach (string candidate in candidates)
            {
                if (IsGameFolder(candidate)) return candidate;
            }
            return null;
        }

        private static bool HasMelonLoader(string folder)
        {
            return Directory.Exists(Path.Combine(folder, "MelonLoader"))
                || File.Exists(Path.Combine(folder, "version.dll"))
                || File.Exists(Path.Combine(folder, "dobby.dll"));
        }

        private void Install()
        {
            string folder = _folderBox.Text.Trim();
            if (!IsGameFolder(folder))
            {
                SetStatus("اول پوشه درست بازی را انتخاب کن (پوشه‌ای که فایل اجرایی Granny داخلش است).");
                return;
            }

            try
            {
                string mods = Path.Combine(folder, "Mods");
                Directory.CreateDirectory(mods);
                string target = Path.Combine(mods, "GrannyLegacyInfiniteCoins.dll");

                if (File.Exists(target))
                {
                    string backup = target + ".bak";
                    if (File.Exists(backup)) File.Delete(backup);
                    File.Copy(target, backup);
                }

                using (Stream resource = Assembly.GetExecutingAssembly()
                           .GetManifestResourceStream("GrannyLegacyInfiniteCoins.dll"))
                {
                    if (resource == null)
                        throw new InvalidOperationException("Trainer DLL is missing inside the EXE.");
                    using (FileStream file = File.Create(target))
                    {
                        resource.CopyTo(file);
                    }
                }

                if (HasMelonLoader(folder))
                {
                    SetStatus("نصب شد ✅ حالا بازی را اجرا کن و وارد منو/فروشگاه شو؛ سکه باید 999,999 شود.");
                }
                else
                {
                    SetStatus("ترینر نصب شد، ولی MelonLoader روی بازی نیست. " +
                              "دکمه Get MelonLoader را بزن، نسخه 0.7.3 را روی فایل اجرایی بازی نصب کن، " +
                              "یک بار بازی را اجرا کن و بعد دوباره اینجا Install را بزن.");
                }
            }
            catch (Exception ex)
            {
                SetStatus("خطا: " + ex.Message);
            }
        }

        private void LaunchGame()
        {
            string folder = _folderBox.Text.Trim();
            if (!IsGameFolder(folder))
            {
                SetStatus("اول پوشه درست بازی را انتخاب کن.");
                return;
            }

            foreach (string exe in Directory.GetFiles(folder, "*.exe"))
            {
                if (Path.GetFileNameWithoutExtension(exe).ToLowerInvariant().Contains("granny"))
                {
                    Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = folder });
                    SetStatus("بازی اجرا شد.");
                    return;
                }
            }
            SetStatus("فایل اجرایی بازی پیدا نشد.");
        }
    }
}
