using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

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

    // External trainer in the classic FLiNG style (the God of War trainer
    // Reza sent): one small EXE, Num-key cheat list, status line, credit.
    // No MelonLoader, no downloads, nothing to install.
    //
    // How it works, from Reza's own GameAssembly.dll + global-metadata.dat
    // (Granny Legacy 1.8.2): the shop balance is the PlayerPrefs int key
    // "Coins" and every shop option is a PlayerPrefs int key "*_BOUGHT"
    // (MainMenu.AttemptBuy_GR / _EX / ...). On Windows Unity stores
    // PlayerPrefs in HKCU\Software\<Company>\<Product> as DWORD values
    // named "<key>_h<hash>", hash = djb2-xor seed 5381 (verified against
    // Unity's documented examples). So this trainer finds the game's
    // registry key and writes Coins=999999 and every *_BOUGHT=1 directly.
    internal sealed class TrainerForm : Form
    {
        private const int CoinAmount = 999999;
        private static readonly string[] UnlockKeys =
        {
            "NM_BOUGHT", "GRANDPA_BOUGHT", "EXTRAS_BOUGHT", "CC_BOUGHT",
            "CH_BOUGHT", "TRAP_BOUGHT", "VERC_BOUGHT", "FLASH_BOUGHT",
            "EXTRAPS_BOUGHT", "SH_BOUGHT", "IM_BOUGHT", "ROBO_BOUGHT",
            "HO_BOUGHT"
        };

        private readonly CheckBox[] _toggles = new CheckBox[3];
        private readonly Label _status;
        private readonly TextBox _folderBox;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mod, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public TrainerForm()
        {
            Text = "Granny Legacy v1.8.2 Trainer";
            Width = 560; Height = 430;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 24, 28);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 11f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label
            {
                Text = "Granny Legacy Trainer",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(195, 255, 0),
                AutoSize = true, Location = new Point(24, 16)
            });
            Controls.Add(new Label
            {
                Text = "Trainer Version: v2.0  |  Credit: Samdsr0971",
                AutoSize = true, Location = new Point(24, 52),
                ForeColor = Color.FromArgb(170, 170, 170),
                Font = new Font("Segoe UI", 9.5f)
            });

            string[] features =
            {
                "Num 1 - Infinite Coins (999,999)",
                "Num 2 - All Shop Options Bought (Grandpa, Extras, ...)",
                "Num 3 - Unlock Everything (Coins + Shop)"
            };
            for (int i = 0; i < features.Length; i++)
            {
                var chip = new CheckBox
                {
                    Text = features[i], AutoSize = false, Width = 500, Height = 32,
                    Location = new Point(24, 92 + i * 38), Checked = true,
                    BackColor = Color.FromArgb(36, 36, 42),
                    ForeColor = Color.FromArgb(195, 255, 0),
                    Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand
                };
                chip.CheckedChanged += (s, e) =>
                {
                    var b = (CheckBox)s;
                    b.ForeColor = b.Checked ? Color.FromArgb(195, 255, 0)
                                            : Color.FromArgb(130, 130, 130);
                };
                _toggles[i] = chip;
                Controls.Add(chip);
            }

            var activate = MakeButton("Activate Trainer", 24, 220, 200);
            activate.BackColor = Color.FromArgb(195, 255, 0);
            activate.ForeColor = Color.Black;
            activate.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            activate.Click += (s, e) => Activate();
            Controls.Add(activate);

            var launch = MakeButton("Launch Game", 238, 220, 160);
            launch.Click += (s, e) => LaunchGame();
            Controls.Add(launch);

            _folderBox = new TextBox
            {
                Location = new Point(24, 276), Width = 380, Height = 28,
                BackColor = Color.FromArgb(36, 36, 42), ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_folderBox);
            var browse = MakeButton("Browse...", 416, 274, 108);
            browse.Height = 32;
            browse.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog())
                    if (d.ShowDialog() == DialogResult.OK) _folderBox.Text = d.SelectedPath;
            };
            Controls.Add(browse);

            _status = new Label
            {
                Text = "Game not found, trainer is waiting. " +
                       "Close the game, press Activate Trainer, then launch the game.",
                AutoSize = false, Width = 500, Height = 64,
                Location = new Point(24, 320),
                ForeColor = Color.FromArgb(220, 220, 220)
            };
            Controls.Add(_status);

            string found = FindGameFolder();
            if (found != null) _folderBox.Text = found;

            for (int i = 0; i < 3; i++)
                RegisterHotKey(Handle, i + 1, 0, (uint)(Keys.NumPad1 + i));
            FormClosed += (s, e) =>
            {
                for (int i = 0; i < 3; i++) UnregisterHotKey(Handle, i + 1);
            };
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) // WM_HOTKEY
            {
                int id = m.WParam.ToInt32();
                if (id >= 1 && id <= 3)
                {
                    _toggles[id - 1].Checked = !_toggles[id - 1].Checked;
                    Activate();
                }
            }
            base.WndProc(ref m);
        }

        private Button MakeButton(string text, int x, int y, int w)
        {
            return new Button
            {
                Text = text, Location = new Point(x, y), Width = w, Height = 42,
                BackColor = Color.FromArgb(36, 36, 42), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand
            };
        }

        // Unity PlayerPrefs registry value name hash (djb2 xor, seed 5381).
        private static string PrefName(string key)
        {
            uint h = 5381;
            foreach (char c in key) h = (h * 33) ^ (byte)c;
            return key + "_h" + h;
        }

        // Find HKCU\Software\<Company>\<Product> for this game: the key that
        // already holds Coins / a *_BOUGHT value, else a Granny-named key
        // holding Unity's own UnityGraphicsQuality value.
        private static RegistryKey FindPrefsKey(bool create)
        {
            string coins = PrefName("Coins");
            string grandpa = PrefName("GRANDPA_BOUGHT");
            RegistryKey fallback = null;
            using (RegistryKey software = Registry.CurrentUser.OpenSubKey("Software"))
            {
                if (software == null) return null;
                foreach (string company in software.GetSubKeyNames())
                {
                    RegistryKey companyKey;
                    try { companyKey = software.OpenSubKey(company); }
                    catch { continue; }
                    if (companyKey == null) continue;
                    using (companyKey)
                    {
                        foreach (string product in companyKey.GetSubKeyNames())
                        {
                            RegistryKey key;
                            try { key = companyKey.OpenSubKey(product, true); }
                            catch { continue; }
                            if (key == null) continue;
                            bool hasCoins = key.GetValue(coins) != null ||
                                            key.GetValue(grandpa) != null;
                            bool granny = (company + product).ToLowerInvariant()
                                .Contains("granny");
                            bool unity = false;
                            foreach (string v in key.GetValueNames())
                                if (v.StartsWith("UnityGraphicsQuality_h")) unity = true;
                            if (hasCoins && granny) return key;
                            if (hasCoins && fallback == null) fallback = key;
                            else if (granny && unity && fallback == null) fallback = key;
                            else key.Dispose();
                        }
                    }
                }
            }
            if (fallback != null || !create) return fallback;
            // Game never saved prefs yet: create the standard location.
            // Company/product from the game itself (MelonLoader log:
            // "Granny: Legacy" by "Omega Mega Gigal Intel").
            return Registry.CurrentUser.CreateSubKey(
                @"Software\Omega Mega Gigal Intel\Granny: Legacy");
        }

        private void Activate()
        {
            try
            {
                bool coins = _toggles[0].Checked || _toggles[2].Checked;
                bool unlocks = _toggles[1].Checked || _toggles[2].Checked;
                using (RegistryKey key = FindPrefsKey(true))
                {
                    if (key == null)
                    {
                        _status.Text = "Address not found. Run the game once, " +
                            "close it, then press Activate Trainer again.";
                        return;
                    }
                    var done = new List<string>();
                    if (coins)
                    {
                        key.SetValue(PrefName("Coins"), CoinAmount,
                            RegistryValueKind.DWord);
                        done.Add("Coins = 999,999");
                    }
                    if (unlocks)
                    {
                        foreach (string k in UnlockKeys)
                            key.SetValue(PrefName(k), 1, RegistryValueKind.DWord);
                        done.Add("all shop options bought");
                    }
                    key.Flush();
                    _status.Text = "Trainer activated! " +
                        string.Join(", ", done) +
                        ". Now launch the game and open the shop.";
                }
            }
            catch (Exception ex)
            {
                _status.Text = "Fail to write, please run the trainer with " +
                    "administrator permission. (" + ex.Message + ")";
            }
        }

        private static string FindGameExe(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return null;
            foreach (string exe in Directory.GetFiles(folder, "*.exe"))
            {
                string name = Path.GetFileNameWithoutExtension(exe);
                string lower = name.ToLowerInvariant();
                if (lower.Contains("trainer") || lower.Contains("unins") ||
                    lower.Contains("setup") || lower.Contains("crash")) continue;
                if (lower.Contains("granny")) return exe;
                if (Directory.Exists(Path.Combine(folder, name + "_Data")))
                    return exe;
            }
            return null;
        }

        private static string FindGameFolder()
        {
            string[] roots =
            {
                AppDomain.CurrentDomain.BaseDirectory,
                Directory.GetCurrentDirectory(),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.UserProfile), "Downloads"),
                @"C:\Games", @"D:\Games", @"E:\Games", @"K:\"
            };
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                if (FindGameExe(root) != null) return root;
                try
                {
                    foreach (string dir in Directory.GetDirectories(root))
                        if (Path.GetFileName(dir).ToLowerInvariant().Contains("granny") &&
                            FindGameExe(dir) != null) return dir;
                }
                catch { }
            }
            return null;
        }

        private void LaunchGame()
        {
            string exe = FindGameExe(_folderBox.Text.Trim());
            if (exe == null)
            {
                _status.Text = "Game not found, trainer is waiting. " +
                    "Pick the game folder with Browse... first.";
                return;
            }
            Activate();
            Process.Start(new ProcessStartInfo(exe)
            {
                WorkingDirectory = Path.GetDirectoryName(exe)
            });
            _status.Text = "Game is running, trainer is activated!";
        }
    }
}
