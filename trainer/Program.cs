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
    // Reza sent): one small EXE, Num-key cheat list, waiting/activated
    // status, log, credit. No MelonLoader, no downloads, nothing to install.
    //
    // Coins + shop, from Reza's own GameAssembly.dll + global-metadata.dat
    // (Granny Legacy 1.8.2): the shop balance is the PlayerPrefs FLOAT key
    // "Coins" (MainMenu.AttemptBuy_* call PlayerPrefs.GetFloat/SetFloat and
    // compare/subtract float prices, e.g. 5.0 for Grandpa; CoinAmount is
    // only the shop text field) and every shop option is a PlayerPrefs int
    // key "*_BOUGHT", which is why PURCHASED already worked.
    // v2.1 wrote Coins as integer 999999 and v2.2 as the 4-byte float bits
    // 0x497423F0; the shop still showed 0 both times. Reason: on Windows
    // Unity does NOT store a PlayerPrefs float as 4 bytes. It stores it as
    // an 8-byte DOUBLE labelled REG_DWORD (the famous "invalid DWORD" /
    // hex(4) value in regedit). GetFloat expects that 8-byte form, so a
    // plain 4-byte DWORD is ignored and the default 0 is shown.
    // v2.3 therefore writes Coins exactly like Unity itself: raw
    // RegSetValueEx, type REG_DWORD, data = 8 bytes of double 999999.0
    // (00 00 00 00 7E 84 2E 41), then reads it back and logs the result.
    // PlayerPrefs live in HKCU\Software\<Company>\<Product> as values
    // named "<key>_h<hash>", hash = djb2-xor seed 5381. While a cheat is
    // on, a timer re-writes it, so the value stays frozen. The game must
    // be closed when activating, then launched, so it reads the new value
    // at start instead of overwriting it from its in-memory copy on exit.
    //
    // Health + ammo (v2.4, from disassembling Reza's GameAssembly.dll):
    // the player has NO health pool in this game. "Health" in the
    // metadata belongs to AI_Slendrina, PickRay.HP is a HandlePuzzles
    // reference, and death is scripted: PlayerStatus.GrannyCaughtYou /
    // GrandpaCaughtYou / MomDeath / KnockDeath / NormalDeath (all void)
    // set PlayerStatus.Killed (+0xA9) and start the death sequence.
    // Num 3 is therefore a real god mode: AOB-scan GameAssembly.dll for
    // those exact death/damage method prologues (verified unique in the
    // 1.8.2 binary) and patch the first byte to RET, restoring the
    // original byte when toggled off.
    // Ammo is PickRay.AmmoAmount, a float at PickRay+0x128 holding
    // 0 / 1 / 2 shells. PickRay.Update decrements it with
    // subss/movss [rbx+0x128] at exactly two sites, and the shoot branch
    // only fires when AmmoAmount is exactly 1 or 2, so freezing it to
    // 999 would break shooting. Num 4 NOPs both decrement stores and
    // freezes the live PickRay instance's AmmoAmount to 2. The instance
    // is found by scanning the heap for an object whose klass pointer
    // lies in GameAssembly's .data and whose PickRay fields (pointers,
    // floats, bools at the offsets below) all validate - no typed-value
    // guessing like the old guided scan.
    internal sealed class TrainerForm : Form
    {
        // "Coins" is a PlayerPrefs float; Unity stores floats on Windows
        // as an 8-byte double under a REG_DWORD label (see note above).
        private const double CoinAmount = 999999.0;
        private static readonly string[] UnlockKeys =
        {
            "NM_BOUGHT", "GRANDPA_BOUGHT", "EXTRAS_BOUGHT", "CC_BOUGHT",
            "CH_BOUGHT", "TRAP_BOUGHT", "VERC_BOUGHT", "FLASH_BOUGHT",
            "EXTRAPS_BOUGHT", "SH_BOUGHT", "IM_BOUGHT", "ROBO_BOUGHT",
            "HO_BOUGHT"
        };

        private readonly CheckBox[] _toggles = new CheckBox[5];
        private readonly Label _status;
        private readonly TextBox _folderBox;
        private readonly TextBox _logBox;
        private readonly Timer _freezeTimer;
        private readonly GamePatcher _patcher = new GamePatcher();
        private bool _gameWasRunning;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mod, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public TrainerForm()
        {
            Text = "Granny Legacy v1.8.2 Trainer";
            Width = 580; Height = 730;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(18, 18, 22);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 11f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label
            {
                Text = "Granny Legacy Trainer",
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 193, 7),
                AutoSize = true, Location = new Point(24, 14)
            });
            Controls.Add(new Label
            {
                Text = "Trainer Version: v2.4  |  Game Version: v1.8.2  |  Credit: Samdsr0971",
                AutoSize = true, Location = new Point(24, 54),
                ForeColor = Color.FromArgb(170, 170, 170),
                Font = new Font("Segoe UI", 9.5f)
            });

            string[] features =
            {
                "Num 1 - Infinite Coins (999,999)",
                "Num 2 - All Shop Options Bought (Grandpa, Extras, ...)",
                "Num 3 - Infinite Health (God Mode, no death)",
                "Num 4 - Infinite Ammo (Shotgun shells = 2)",
                "Num 5 - Unlock Everything (Coins + Shop + Skins)"
            };
            for (int i = 0; i < features.Length; i++)
            {
                int index = i;
                var chip = new CheckBox
                {
                    Text = features[i], AutoSize = false, Width = 520, Height = 32,
                    Location = new Point(24, 86 + i * 38),
                    Checked = i == 0 || i == 1 || i == 4,
                    BackColor = Color.FromArgb(32, 32, 40),
                    Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand
                };
                chip.ForeColor = chip.Checked ? Color.FromArgb(195, 255, 0)
                                              : Color.FromArgb(130, 130, 130);
                chip.CheckedChanged += (s, e) =>
                {
                    var b = (CheckBox)s;
                    b.ForeColor = b.Checked ? Color.FromArgb(195, 255, 0)
                                            : Color.FromArgb(130, 130, 130);
                    Log("Num " + (index + 1) + (b.Checked ? " ON" : " OFF") +
                        " - " + features[index]);
                    if (index <= 1 || index == 4) Activate(false);
                    if (index == 2 || index == 3)
                        _patcher.Apply(_toggles[2].Checked,
                                       _toggles[3].Checked, Log);
                };
                _toggles[i] = chip;
                Controls.Add(chip);
            }

            var activate = MakeButton("Activate Trainer", 24, 282, 200);
            activate.BackColor = Color.FromArgb(255, 193, 7);
            activate.ForeColor = Color.Black;
            activate.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            activate.Click += (s, e) => Activate(true);
            Controls.Add(activate);

            var launch = MakeButton("Launch Game", 238, 282, 160);
            launch.Click += (s, e) => LaunchGame();
            Controls.Add(launch);

            _folderBox = new TextBox
            {
                Location = new Point(24, 338), Width = 380, Height = 28,
                BackColor = Color.FromArgb(32, 32, 40), ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_folderBox);
            var browse = MakeButton("Browse...", 416, 336, 128);
            browse.Height = 32;
            browse.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog())
                    if (d.ShowDialog() == DialogResult.OK) _folderBox.Text = d.SelectedPath;
            };
            Controls.Add(browse);

            _status = new Label
            {
                Text = "Game not found, trainer is waiting.",
                AutoSize = false, Width = 520, Height = 44,
                Location = new Point(24, 378),
                ForeColor = Color.FromArgb(220, 220, 220)
            };
            Controls.Add(_status);

            Controls.Add(new Label
            {
                Text = "LOG - Granny-Trainer.log on Desktop",
                AutoSize = true, Location = new Point(24, 426),
                ForeColor = Color.FromArgb(255, 193, 7),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            });
            _logBox = new TextBox
            {
                Location = new Point(24, 450), Width = 520, Height = 236,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(10, 10, 12),
                ForeColor = Color.FromArgb(195, 255, 0),
                Font = new Font("Consolas", 9f),
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_logBox);

            string found = FindGameFolder();
            if (found != null) _folderBox.Text = found;
            Log("Trainer v2.4 started. Game folder: " +
                (found ?? "not found yet"));

            for (int i = 0; i < 5; i++)
                RegisterHotKey(Handle, i + 1, 0, (uint)(Keys.NumPad1 + i));
            FormClosed += (s, e) =>
            {
                for (int i = 0; i < 5; i++) UnregisterHotKey(Handle, i + 1);
                _patcher.RestoreAll(Log);
            };

            // Freeze loop: keep coins/shop written, keep god-mode /
            // ammo patches applied (also after a game restart), watch
            // for the game process.
            _freezeTimer = new Timer { Interval = 500 };
            _freezeTimer.Tick += (s, e) =>
            {
                bool running = GamePatcher.FindGameProcess() != null;
                if (running != _gameWasRunning)
                {
                    _gameWasRunning = running;
                    _status.Text = running
                        ? "Game is running, trainer is activated!"
                        : "Game not found, trainer is waiting.";
                    Log(running ? "Game process found."
                                : "Game process closed.");
                }
                if (_toggles[0].Checked || _toggles[1].Checked ||
                    _toggles[4].Checked)
                    Activate(false);
                if (running && (_toggles[2].Checked || _toggles[3].Checked))
                    _patcher.Apply(_toggles[2].Checked,
                                   _toggles[3].Checked, Log);
            };
            _freezeTimer.Start();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) // WM_HOTKEY
            {
                int id = m.WParam.ToInt32();
                if (id >= 1 && id <= 5)
                    _toggles[id - 1].Checked = !_toggles[id - 1].Checked;
            }
            base.WndProc(ref m);
        }

        private Button MakeButton(string text, int x, int y, int w)
        {
            return new Button
            {
                Text = text, Location = new Point(x, y), Width = w, Height = 42,
                BackColor = Color.FromArgb(32, 32, 40), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand
            };
        }

        private void Log(string message)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                          "  " + message;
            if (_logBox != null)
            {
                _logBox.AppendText(line + Environment.NewLine);
                _logBox.SelectionStart = _logBox.TextLength;
                _logBox.ScrollToCaret();
            }
            try
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.DesktopDirectory),
                    "Granny-Trainer.log");
                File.AppendAllText(path, line + Environment.NewLine);
            }
            catch { }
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

        private void Activate(bool loud)
        {
            try
            {
                bool coins = _toggles[0].Checked || _toggles[4].Checked;
                bool unlocks = _toggles[1].Checked || _toggles[4].Checked;
                if (!coins && !unlocks) return;
                using (RegistryKey key = FindPrefsKey(true))
                {
                    if (key == null)
                    {
                        if (loud)
                        {
                            _status.Text = "Address not found. Run the game once, " +
                                "close it, then press Activate Trainer again.";
                            Log("ERROR prefs key not found");
                        }
                        return;
                    }
                    var done = new List<string>();
                    if (coins)
                    {
                        WriteUnityFloat(key, PrefName("Coins"), CoinAmount);
                        done.Add("Coins = 999,999");
                        if (loud)
                            Log("Coins registry read-back: " +
                                ReadUnityFloat(key, PrefName("Coins")));
                    }
                    if (unlocks)
                    {
                        foreach (string k in UnlockKeys)
                            key.SetValue(PrefName(k), 1, RegistryValueKind.DWord);
                        done.Add("all shop options bought");
                    }
                    key.Flush();
                    if (loud)
                    {
                        _status.Text = "Trainer activated! " +
                            string.Join(", ", done) +
                            ". Now launch the game and open the shop.";
                        Log("ACTIVATE " + string.Join(", ", done));
                    }
                }
            }
            catch (Exception ex)
            {
                if (loud)
                {
                    _status.Text = "Fail to write, please run the trainer with " +
                        "administrator permission. (" + ex.Message + ")";
                    Log("ERROR " + ex.Message);
                }
            }
        }

        // Unity's Windows PlayerPrefs float format: REG_DWORD type with
        // 8 bytes of double data. .NET's RegistryKey.SetValue cannot
        // produce that (DWord wants an int, byte[] becomes REG_BINARY),
        // so write it raw, exactly like Unity's own SetFloat does.
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode,
            SetLastError = true)]
        private static extern int RegSetValueEx(IntPtr hKey, string name,
            int reserved, int type, byte[] data, int dataLength);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode,
            SetLastError = true)]
        private static extern int RegQueryValueEx(IntPtr hKey, string name,
            IntPtr reserved, out int type, byte[] data, ref int dataLength);

        private const int RegDword = 4;

        private static void WriteUnityFloat(RegistryKey key, string name,
                                            double value)
        {
            byte[] data = BitConverter.GetBytes(value); // 8 bytes
            int rc = RegSetValueEx(key.Handle.DangerousGetHandle(), name,
                                   0, RegDword, data, data.Length);
            if (rc != 0)
                throw new InvalidOperationException(
                    "RegSetValueEx failed, error " + rc);
        }

        private static string ReadUnityFloat(RegistryKey key, string name)
        {
            var data = new byte[16];
            int length = data.Length;
            int type;
            int rc = RegQueryValueEx(key.Handle.DangerousGetHandle(), name,
                                     IntPtr.Zero, out type, data,
                                     ref length);
            if (rc != 0) return "read failed, error " + rc;
            string hex = BitConverter.ToString(data, 0, length);
            if (length == 8)
                return "type=" + type + " bytes=8 value=" +
                       BitConverter.ToDouble(data, 0) + " hex=" + hex;
            return "type=" + type + " bytes=" + length + " hex=" + hex;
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
                @"C:\Games", @"D:\Games", @"E:\Games",
                @"K:\granny-legacy-1.8.2-by-sf-store\Granny_Legacy 1.8.2 BY SF_STORE",
                @"K:\"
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
                Log("Launch failed: game exe not found in " + _folderBox.Text);
                return;
            }
            Activate(true);
            Process.Start(new ProcessStartInfo(exe)
            {
                WorkingDirectory = Path.GetDirectoryName(exe)
            });
            _status.Text = "Game is running, trainer is activated!";
            Log("Launched " + exe);
        }
    }

    // God mode + infinite ammo by patching GameAssembly.dll in the
    // running game (external, FLiNG style). Signatures are the exact
    // method prologues from Reza's Granny Legacy 1.8.2 GameAssembly.dll,
    // each verified to occur exactly once in that binary. If a signature
    // is not found exactly once (different game version), that patch is
    // skipped and logged - never guessed.
    internal sealed class GamePatcher
    {
        private sealed class Patch
        {
            public string Name;
            public byte[] Signature;
            public int PatchOffset;      // byte to overwrite, from match
            public byte[] PatchBytes;
            public long Address;         // live address, 0 = not applied
            public byte[] Original;
        }

        private static byte[] Hex(string hex)
        {
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }

        // Player death is scripted (no health pool): these void methods
        // are the death/damage entry points. RET at the first byte makes
        // the catch / knock / mom / spider death simply not happen.
        private readonly Patch[] _healthPatches =
        {
            new Patch { Name = "PlayerStatus.MomDeath",
                Signature = Hex("40574883ec20803d4780a90000488bf9") },
            new Patch { Name = "PlayerStatus.GrannyCaughtYou",
                Signature = Hex("40534883ec2080b9a900000000488bd97560488b") },
            new Patch { Name = "PlayerStatus.GrannyCaughtYouBed",
                Signature = Hex("40574883ec2080b9a900000000488bf90f85b5000000803d9d87a900") },
            new Patch { Name = "PlayerStatus.GrandpaCaughtYou",
                Signature = Hex("40534883ec2080b9a900000000488bd9755d33d2") },
            new Patch { Name = "PlayerStatus.GrandpaCaughtYouBed",
                Signature = Hex("40574883ec2080b9a900000000488bf90f85b5000000803dfd88a900") },
            new Patch { Name = "PlayerStatus.KnockDeath",
                Signature = Hex("40574883ec60803d4986a90000488bf9") },
            new Patch { Name = "PlayerStatus.NormalDeath",
                Signature = Hex("40574883ec60803d1a7da90000488bf9") },
            new Patch { Name = "AI_MomSpider.MomCaughtPlayer",
                Signature = Hex("40574883ec20803db368b00000488bf9") },
            new Patch { Name = "SpiderWall.DeathInitiates",
                Signature = Hex("40534883ec20488bd9488b49604885c9") },
            new Patch { Name = "PickRay.DeathAction",
                Signature = Hex("40534883ec2033d2488bd9e8c0f9ffff") },
            new Patch { Name = "PlayerStatus.DamageFeet",
                Signature = Hex("48895c2408574883ec40488bb9b00000") },
            new Patch { Name = "PlayerStatus.DamageSpider",
                Signature = Hex("4883ec28488b89980000004885c97426") },
        };

        // PickRay.Update: movss xmm0,[rbx+0x128] / mov rcx,[rbx+0x250] /
        // subss xmm0,xmm6 (xmm6 = 1.0) / movss [rbx+0x128],xmm0.
        // Exactly two sites (AmmoAmount == 1 and == 2 branches). NOP the
        // 8-byte store so the shell count never drops.
        private readonly Patch _ammoPatch = new Patch
        {
            Name = "PickRay.AmmoAmount decrement x2",
            Signature = Hex("f30f108328010000488b8b50020000f30f5cc6f30f118328010000"),
            PatchOffset = 20,
            PatchBytes = new byte[] { 0x90, 0x90, 0x90, 0x90,
                                      0x90, 0x90, 0x90, 0x90 }
        };

        private int _patchedPid;
        private long _moduleBase;
        private int _moduleSize;
        private long _pickRay;       // live PickRay instance, 0 = unknown
        private DateTime _nextScan = DateTime.MinValue;
        private bool _ammoSearchLogged;

        public static Process FindGameProcess()
        {
            foreach (Process p in Process.GetProcesses())
            {
                string n = p.ProcessName.ToLowerInvariant();
                if (n.Contains("granny") && !n.Contains("trainer"))
                    return p;
                p.Dispose();
            }
            return null;
        }

        public void Apply(bool godMode, bool infiniteAmmo,
                          Action<string> log)
        {
            Process game = FindGameProcess();
            if (game == null)
            {
                if (_patchedPid != 0)
                {
                    // Game closed: patches died with it.
                    _patchedPid = 0;
                    _pickRay = 0;
                    foreach (Patch p in _healthPatches) p.Address = 0;
                    _ammoPatch.Address = 0;
                }
                return;
            }
            using (game)
            {
                IntPtr handle = OpenProcess(
                    ProcessAccess.QueryInformation | ProcessAccess.VmRead |
                    ProcessAccess.VmWrite | ProcessAccess.VmOperation,
                    false, game.Id);
                if (handle == IntPtr.Zero)
                {
                    log("Health/Ammo: cannot open game process, " +
                        "run the trainer as administrator.");
                    return;
                }
                try
                {
                    if (_patchedPid != game.Id)
                    {
                        _patchedPid = game.Id;
                        _pickRay = 0;
                        foreach (Patch p in _healthPatches) p.Address = 0;
                        _ammoPatch.Address = 0;
                        if (!FindModule(game, log)) return;
                    }
                    if (godMode)
                    {
                        foreach (Patch p in _healthPatches)
                            ApplyPatch(handle, p, new byte[] { 0xC3 },
                                       1, log);
                    }
                    else
                    {
                        foreach (Patch p in _healthPatches)
                            RestorePatch(handle, p, log);
                    }
                    if (infiniteAmmo)
                    {
                        ApplyAmmoPatch(handle, log);
                        FreezeAmmo(handle, log);
                    }
                    else
                    {
                        RestorePatch(handle, _ammoPatch, log);
                        _pickRay = 0;
                    }
                }
                finally { CloseHandle(handle); }
            }
        }

        public void RestoreAll(Action<string> log)
        {
            Process game = FindGameProcess();
            if (game == null) return;
            using (game)
            {
                IntPtr handle = OpenProcess(
                    ProcessAccess.QueryInformation | ProcessAccess.VmRead |
                    ProcessAccess.VmWrite | ProcessAccess.VmOperation,
                    false, game.Id);
                if (handle == IntPtr.Zero) return;
                try
                {
                    foreach (Patch p in _healthPatches)
                        RestorePatch(handle, p, log);
                    RestorePatch(handle, _ammoPatch, log);
                }
                finally { CloseHandle(handle); }
            }
        }

        private bool FindModule(Process game, Action<string> log)
        {
            try
            {
                foreach (ProcessModule m in game.Modules)
                {
                    if (string.Equals(m.ModuleName, "GameAssembly.dll",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        _moduleBase = m.BaseAddress.ToInt64();
                        _moduleSize = m.ModuleMemorySize;
                        log("GameAssembly.dll at 0x" +
                            _moduleBase.ToString("X") + " size 0x" +
                            _moduleSize.ToString("X"));
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                log("Health/Ammo: module list failed (" + ex.Message +
                    "), run the trainer as administrator.");
                return false;
            }
            log("Health/Ammo: GameAssembly.dll not loaded yet, waiting.");
            _patchedPid = 0;
            return false;
        }

        // Read the whole module once per patch search. The module is
        // ~16 MB, this only runs until every patch is applied.
        private byte[] ReadModule(IntPtr handle)
        {
            var data = new byte[_moduleSize];
            int done = 0;
            while (done < _moduleSize)
            {
                int chunk = Math.Min(1024 * 1024, _moduleSize - done);
                var buffer = new byte[chunk];
                IntPtr read;
                if (!ReadProcessMemory(handle,
                        new IntPtr(_moduleBase + done), buffer,
                        new IntPtr(chunk), out read) ||
                    read.ToInt64() == 0)
                    break;
                Array.Copy(buffer, 0, data, done, (int)read.ToInt64());
                done += (int)read.ToInt64();
            }
            return data;
        }

        private static List<long> FindAll(byte[] data, byte[] signature)
        {
            var hits = new List<long>();
            for (int i = 0; i + signature.Length <= data.Length; i++)
            {
                if (data[i] != signature[0]) continue;
                bool match = true;
                for (int j = 1; j < signature.Length; j++)
                    if (data[i + j] != signature[j]) { match = false; break; }
                if (match) hits.Add(i);
            }
            return hits;
        }

        private void ApplyPatch(IntPtr handle, Patch patch,
                                byte[] patchBytes, int expectedHits,
                                Action<string> log)
        {
            if (patch.Address != 0) return;
            byte[] module = ReadModule(handle);
            List<long> hits = FindAll(module, patch.Signature);
            if (hits.Count != expectedHits)
            {
                log("Health/Ammo: " + patch.Name + " signature found " +
                    hits.Count + "x (expected " + expectedHits +
                    "), skipped. Game version may differ from 1.8.2.");
                patch.Address = -1; // do not rescan every tick
                return;
            }
            long address = _moduleBase + hits[0] + patch.PatchOffset;
            patch.Original = new byte[patchBytes.Length];
            Array.Copy(module, hits[0] + patch.PatchOffset,
                       patch.Original, 0, patchBytes.Length);
            if (WriteCode(handle, address, patchBytes))
            {
                patch.Address = address;
                log("PATCHED " + patch.Name + " at GameAssembly+0x" +
                    (hits[0] + patch.PatchOffset).ToString("X"));
            }
            else
            {
                log("Health/Ammo: write failed for " + patch.Name +
                    ", run the trainer as administrator.");
                patch.Address = -1;
            }
        }

        private void ApplyAmmoPatch(IntPtr handle, Action<string> log)
        {
            if (_ammoPatch.Address != 0) return;
            byte[] module = ReadModule(handle);
            List<long> hits = FindAll(module, _ammoPatch.Signature);
            if (hits.Count != 2)
            {
                log("Ammo: decrement signature found " + hits.Count +
                    "x (expected 2), skipped.");
                _ammoPatch.Address = -1;
                return;
            }
            _ammoPatch.Original = new byte[_ammoPatch.PatchBytes.Length];
            Array.Copy(module, hits[0] + _ammoPatch.PatchOffset,
                       _ammoPatch.Original, 0,
                       _ammoPatch.PatchBytes.Length);
            foreach (long hit in hits)
            {
                long address = _moduleBase + hit + _ammoPatch.PatchOffset;
                if (WriteCode(handle, address, _ammoPatch.PatchBytes))
                    log("PATCHED ammo decrement at GameAssembly+0x" +
                        (hit + _ammoPatch.PatchOffset).ToString("X"));
            }
            // Remember the first site; restore writes both back by
            // rescanning for the NOPed pattern is fragile, so store the
            // second address in Original's companion field via Address2.
            _ammoPatch.Address = _moduleBase + hits[0] +
                                 _ammoPatch.PatchOffset;
            _ammoSecondSite = _moduleBase + hits[1] +
                              _ammoPatch.PatchOffset;
        }

        private long _ammoSecondSite;

        private void RestorePatch(IntPtr handle, Patch patch,
                                  Action<string> log)
        {
            if (patch.Address <= 0 || patch.Original == null)
            {
                patch.Address = 0;
                return;
            }
            WriteCode(handle, patch.Address, patch.Original);
            if (patch == _ammoPatch && _ammoSecondSite != 0)
            {
                WriteCode(handle, _ammoSecondSite, patch.Original);
                _ammoSecondSite = 0;
            }
            log("RESTORED " + patch.Name);
            patch.Address = 0;
        }

        private bool WriteCode(IntPtr handle, long address, byte[] bytes)
        {
            uint oldProtect;
            if (!VirtualProtectEx(handle, new IntPtr(address),
                    new IntPtr(bytes.Length), PageExecuteReadWrite,
                    out oldProtect))
                return false;
            IntPtr written;
            bool ok = WriteProcessMemory(handle, new IntPtr(address),
                                         bytes, new IntPtr(bytes.Length),
                                         out written) &&
                      written.ToInt64() == bytes.Length;
            uint ignored;
            VirtualProtectEx(handle, new IntPtr(address),
                             new IntPtr(bytes.Length), oldProtect,
                             out ignored);
            FlushInstructionCache(handle, new IntPtr(address),
                                  new IntPtr(bytes.Length));
            return ok;
        }

        // ---- PickRay instance + AmmoAmount freeze -------------------
        // PickRay field offsets (1.8.2, verified in PickRay.Update):
        //   +0x20 Button, +0x28 Ring, +0x30 Drop1, +0x38 Player (refs)
        //   +0x40 RaycastDis, +0x44 RaycastCheckItemDis (floats)
        //   +0x48 CanDropDis (bool), +0x50 DropP (ref)
        //   +0x88 PlayerStatus, +0x98 WJ (refs)
        //   +0xD0 ShootSpeed (float), +0xD8 ShootCB1, +0xE0 ShootB1
        //   +0xE8 ImpactS1, +0xEC Gun1RayDistance (floats)
        //   +0xF0 RayShoot1 (ref), +0xF8 LoadedGun (bool)
        //   +0x100 ShootB2, +0x110 MuzzleFront, +0x118 Gun2RayDistance
        //   +0x120 RayShoot2 (ref), +0x128 AmmoAmount (float 0/1/2)
        //   +0x130 ShotgunHandMain, +0x220 AmmoUI1, +0x228 AmmoUI2,
        //   +0x250 (ref), +0x4D0/+0x4D1 buttonClicked(2) (bools),
        //   +0x4D8 HP = HandlePuzzles (ref)
        private const int AmmoOffset = 0x128;

        private void FreezeAmmo(IntPtr handle, Action<string> log)
        {
            if (_pickRay != 0 && !ValidatePickRay(handle, _pickRay))
                _pickRay = 0;
            if (_pickRay == 0)
            {
                if (DateTime.Now < _nextScan) return;
                _nextScan = DateTime.Now.AddSeconds(3);
                _pickRay = FindPickRay(handle);
                if (_pickRay == 0)
                {
                    if (!_ammoSearchLogged)
                    {
                        _ammoSearchLogged = true;
                        log("Ammo: PickRay not found yet " +
                            "(start a run in game, then it freezes to 2).");
                    }
                    return;
                }
                _ammoSearchLogged = false;
                log("Ammo: PickRay instance at 0x" +
                    _pickRay.ToString("X") +
                    ", AmmoAmount frozen to 2.");
            }
            byte[] two = BitConverter.GetBytes(2.0f);
            IntPtr written;
            WriteProcessMemory(handle, new IntPtr(_pickRay + AmmoOffset),
                               two, new IntPtr(4), out written);
        }

        private bool ReadBytes(IntPtr handle, long address, byte[] buffer)
        {
            IntPtr read;
            return ReadProcessMemory(handle, new IntPtr(address), buffer,
                                     new IntPtr(buffer.Length), out read) &&
                   read.ToInt64() == buffer.Length;
        }

        private bool IsKlassPointer(long value)
        {
            // Managed klass pointers live in GameAssembly .data
            // (RVA 0xBF9000..0xF89844 in 1.8.2).
            return value >= _moduleBase + 0xBF9000 &&
                   value < _moduleBase + 0xF90000;
        }

        private bool ValidatePickRay(IntPtr handle, long address)
        {
            var data = new byte[0x4E0];
            if (!ReadBytes(handle, address, data)) return false;
            return ValidatePickRayBytes(data);
        }

        private bool ValidatePickRayBytes(byte[] d)
        {
            long klass = BitConverter.ToInt64(d, 0);
            if (!IsKlassPointer(klass)) return false;
            float ammo = BitConverter.ToSingle(d, AmmoOffset);
            if (ammo != 0f && ammo != 1f && ammo != 2f) return false;
            int[] refOffsets = { 0x20, 0x28, 0x30, 0x38, 0x50, 0x88,
                                 0x98, 0xD8, 0xE0, 0xF0, 0x100, 0x110,
                                 0x120, 0x130, 0x220, 0x228, 0x250,
                                 0x4D8 };
            int validRefs = 0;
            foreach (int off in refOffsets)
            {
                long ptr = BitConverter.ToInt64(d, off);
                if (ptr >= 0x10000 && ptr <= 0x7FFFFFFFFFFF) validRefs++;
                else if (ptr != 0) return false;
            }
            if (validRefs < 14) return false;
            int[] floatOffsets = { 0x40, 0x44, 0xD0, 0xE8, 0xEC, 0x118 };
            int positiveFloats = 0;
            foreach (int off in floatOffsets)
            {
                float v = BitConverter.ToSingle(d, off);
                if (float.IsNaN(v) || v < 0f || v > 1000f) return false;
                if (v > 0f) positiveFloats++;
            }
            if (positiveFloats < 3) return false;
            int[] boolOffsets = { 0x48, 0xF8, 0x4D0, 0x4D1 };
            foreach (int off in boolOffsets)
                if (d[off] > 1) return false;
            return true;
        }

        private long FindPickRay(IntPtr handle)
        {
            long address = 0;
            MemoryBasicInformation mbi;
            while (VirtualQueryEx(handle, new IntPtr(address), out mbi,
                       Marshal.SizeOf(typeof(MemoryBasicInformation))) != 0)
            {
                long regionSize = mbi.RegionSize.ToInt64();
                if (regionSize <= 0) break;
                long baseAddress = mbi.BaseAddress.ToInt64();
                bool committed = mbi.State == MemCommit;
                bool writable = (mbi.Protect & PageReadWrite) != 0 ||
                                (mbi.Protect & PageExecuteReadWrite) != 0;
                bool priv = mbi.Type == MemPrivate;
                if (committed && writable && priv &&
                    regionSize >= 0x4E0 &&
                    regionSize < 512L * 1024 * 1024)
                {
                    long found = ScanRegionForPickRay(handle, baseAddress,
                                                      regionSize);
                    if (found != 0) return found;
                }
                address = baseAddress + regionSize;
                if (address <= 0) break;
            }
            return 0;
        }

        private long ScanRegionForPickRay(IntPtr handle, long baseAddress,
                                          long size)
        {
            const int chunkSize = 1024 * 1024;
            var buffer = new byte[chunkSize + 0x4E0];
            for (long offset = 0; offset + 0x4E0 <= size; offset += chunkSize)
            {
                int want = (int)Math.Min(buffer.Length, size - offset);
                var part = new byte[want];
                IntPtr read;
                if (!ReadProcessMemory(handle,
                        new IntPtr(baseAddress + offset), part,
                        new IntPtr(want), out read) ||
                    read.ToInt64() < 0x4E0)
                    continue;
                int got = (int)read.ToInt64();
                for (int i = 0; i + 0x4E0 <= got; i += 8)
                {
                    long klass = BitConverter.ToInt64(part, i);
                    if (!IsKlassPointer(klass)) continue;
                    float ammo = BitConverter.ToSingle(part,
                                                       i + AmmoOffset);
                    if (ammo != 0f && ammo != 1f && ammo != 2f) continue;
                    var candidate = new byte[0x4E0];
                    Array.Copy(part, i, candidate, 0, 0x4E0);
                    if (ValidatePickRayBytes(candidate))
                        return baseAddress + offset + i;
                }
            }
            return 0;
        }

        private const uint MemCommit = 0x1000;
        private const uint MemPrivate = 0x20000;
        private const uint PageReadWrite = 0x04;
        private const uint PageExecuteReadWrite = 0x40;

        [Flags]
        private enum ProcessAccess : uint
        {
            QueryInformation = 0x0400,
            VmOperation = 0x0008,
            VmRead = 0x0010,
            VmWrite = 0x0020
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryBasicInformation
        {
            public IntPtr BaseAddress;
            public IntPtr AllocationBase;
            public uint AllocationProtect;
            public IntPtr RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(ProcessAccess access,
            bool inheritHandle, int processId);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern int VirtualQueryEx(IntPtr process,
            IntPtr address, out MemoryBasicInformation buffer, int length);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr process,
            IntPtr baseAddress, byte[] buffer, IntPtr size, out IntPtr read);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr process,
            IntPtr baseAddress, byte[] buffer, IntPtr size,
            out IntPtr written);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualProtectEx(IntPtr process,
            IntPtr address, IntPtr size, uint newProtect,
            out uint oldProtect);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FlushInstructionCache(IntPtr process,
            IntPtr baseAddress, IntPtr size);
    }

}
