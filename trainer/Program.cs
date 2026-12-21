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
    // compare/subtract float prices, e.g. 5.0 for Grandpa) and every shop
    // option is a PlayerPrefs int key "*_BOUGHT". v2.1 wrote Coins as the
    // integer 999999; read back as float bits that is ~1.4e-39, so the shop
    // showed 0 while *_BOUGHT=1 correctly showed PURCHASED. v2.2 writes the
    // IEEE-754 bits of 999999f (0x497423F0) into the same DWORD.
    // (MainMenu.AttemptBuy_GR / _EX / ...). On Windows Unity stores
    // PlayerPrefs in HKCU\Software\<Company>\<Product> as DWORD values
    // named "<key>_h<hash>", hash = djb2-xor seed 5381. While a cheat is
    // on, a timer re-writes it, so the value stays frozen.
    //
    // Health + ammo are runtime fields in the game (Health / AmmoAmount
    // in the metadata), not PlayerPrefs, so there is no fixed address to
    // write from outside. Num 3 / Num 4 are guided memory scans: type the
    // value you see in game, Scan, change it in game, type the new value,
    // Next Scan, then Freeze. Experimental until tested on Reza's PC.
    internal sealed class TrainerForm : Form
    {
        // DWORD bits of the float 999999f, because "Coins" is a
        // PlayerPrefs float, not an int (see note above).
        private const int CoinAmount = unchecked((int)0x497423F0);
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
        private readonly TextBox _healthBox;
        private readonly TextBox _ammoBox;
        private readonly Timer _freezeTimer;
        private readonly MemoryCheat _health = new MemoryCheat("Health");
        private readonly MemoryCheat _ammo = new MemoryCheat("Ammo");
        private bool _gameWasRunning;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mod, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public TrainerForm()
        {
            Text = "Granny Legacy v1.8.2 Trainer";
            Width = 580; Height = 760;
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
                Text = "Trainer Version: v2.2  |  Game Version: v1.8.2  |  Credit: Samdsr0971",
                AutoSize = true, Location = new Point(24, 54),
                ForeColor = Color.FromArgb(170, 170, 170),
                Font = new Font("Segoe UI", 9.5f)
            });

            string[] features =
            {
                "Num 1 - Infinite Coins (999,999)",
                "Num 2 - All Shop Options Bought (Grandpa, Extras, ...)",
                "Num 3 - Infinite Health (guided scan, experimental)",
                "Num 4 - Infinite Ammo (guided scan, experimental)",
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
                };
                _toggles[i] = chip;
                Controls.Add(chip);
            }

            // Guided scan rows for health / ammo.
            _healthBox = AddScanRow("Health value:", 282, _health);
            _ammoBox = AddScanRow("Ammo value:", 322, _ammo);

            var activate = MakeButton("Activate Trainer", 24, 368, 200);
            activate.BackColor = Color.FromArgb(255, 193, 7);
            activate.ForeColor = Color.Black;
            activate.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            activate.Click += (s, e) => Activate(true);
            Controls.Add(activate);

            var launch = MakeButton("Launch Game", 238, 368, 160);
            launch.Click += (s, e) => LaunchGame();
            Controls.Add(launch);

            _folderBox = new TextBox
            {
                Location = new Point(24, 424), Width = 380, Height = 28,
                BackColor = Color.FromArgb(32, 32, 40), ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_folderBox);
            var browse = MakeButton("Browse...", 416, 422, 128);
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
                Location = new Point(24, 464),
                ForeColor = Color.FromArgb(220, 220, 220)
            };
            Controls.Add(_status);

            Controls.Add(new Label
            {
                Text = "LOG - Granny-Trainer.log on Desktop",
                AutoSize = true, Location = new Point(24, 512),
                ForeColor = Color.FromArgb(255, 193, 7),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            });
            _logBox = new TextBox
            {
                Location = new Point(24, 536), Width = 520, Height = 150,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(10, 10, 12),
                ForeColor = Color.FromArgb(195, 255, 0),
                Font = new Font("Consolas", 9f),
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_logBox);

            string found = FindGameFolder();
            if (found != null) _folderBox.Text = found;
            Log("Trainer v2.2 started. Game folder: " +
                (found ?? "not found yet"));

            for (int i = 0; i < 5; i++)
                RegisterHotKey(Handle, i + 1, 0, (uint)(Keys.NumPad1 + i));
            FormClosed += (s, e) =>
            {
                for (int i = 0; i < 5; i++) UnregisterHotKey(Handle, i + 1);
            };

            // Freeze loop: keep coins/shop written, keep scanned
            // health/ammo values pinned, watch for the game process.
            _freezeTimer = new Timer { Interval = 1000 };
            _freezeTimer.Tick += (s, e) =>
            {
                bool running = MemoryCheat.FindGameProcess() != null;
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
                if (_toggles[2].Checked) _health.FreezeTick(Log);
                if (_toggles[3].Checked) _ammo.FreezeTick(Log);
            };
            _freezeTimer.Start();
        }

        private TextBox AddScanRow(string label, int y, MemoryCheat cheat)
        {
            Controls.Add(new Label
            {
                Text = label, AutoSize = true, Location = new Point(24, y + 4),
                ForeColor = Color.FromArgb(220, 220, 220)
            });
            var box = new TextBox
            {
                Location = new Point(140, y), Width = 80, Height = 28,
                BackColor = Color.FromArgb(32, 32, 40), ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(box);
            var scan = MakeButton("Scan", 232, y - 2, 90);
            scan.Height = 32;
            scan.Click += (s, e) => cheat.Scan(box.Text, Log);
            Controls.Add(scan);
            var next = MakeButton("Next Scan", 332, y - 2, 110);
            next.Height = 32;
            next.Click += (s, e) => cheat.NextScan(box.Text, Log);
            Controls.Add(next);
            var freeze = MakeButton("Freeze", 452, y - 2, 92);
            freeze.Height = 32;
            freeze.Click += (s, e) =>
            {
                cheat.FreezeValue = box.Text;
                cheat.Frozen = true;
                int toggle = cheat == _health ? 2 : 3;
                _toggles[toggle].Checked = true;
                Log(cheat.Name + " freeze ON at " + box.Text +
                    " (" + cheat.CandidateCount + " addresses)");
            };
            Controls.Add(freeze);
            return box;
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

    // Guided memory scan for one runtime value (health or ammo).
    // Scan finds every int32/float32 equal to the typed value in the
    // game's writable memory, Next Scan keeps only addresses that now
    // hold the new typed value, Freeze keeps writing the value back.
    // Freeze refuses to run with too many candidates, so a bad scan
    // cannot scribble over the whole game.
    internal sealed class MemoryCheat
    {
        public string Name { get; private set; }
        public string FreezeValue;
        public bool Frozen;
        public int CandidateCount { get { return _candidates.Count; } }

        private const int MaxFreezeCandidates = 50;
        private readonly List<long> _candidates = new List<long>();
        private readonly List<bool> _isFloat = new List<bool>();
        private int _processId;

        public MemoryCheat(string name) { Name = name; }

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

        private IntPtr OpenGame()
        {
            Process p = FindGameProcess();
            if (p == null) return IntPtr.Zero;
            _processId = p.Id;
            IntPtr handle = OpenProcess(
                ProcessAccess.QueryInformation | ProcessAccess.VmRead |
                ProcessAccess.VmWrite | ProcessAccess.VmOperation,
                false, p.Id);
            p.Dispose();
            return handle;
        }

        public void Scan(string text, Action<string> log)
        {
            double value;
            if (!double.TryParse(text, out value))
            {
                log(Name + " scan: type the value you see in game first.");
                return;
            }
            IntPtr handle = OpenGame();
            if (handle == IntPtr.Zero)
            {
                log(Name + " scan: game is not running.");
                return;
            }
            _candidates.Clear();
            _isFloat.Clear();
            try
            {
                long address = 0;
                MemoryBasicInformation mbi;
                while (VirtualQueryEx(handle, new IntPtr(address), out mbi,
                           Marshal.SizeOf(typeof(MemoryBasicInformation))) != 0)
                {
                    long regionSize = mbi.RegionSize.ToInt64();
                    if (regionSize <= 0) break;
                    bool committed = mbi.State == MemCommit;
                    bool writable = (mbi.Protect & PageReadWrite) != 0 ||
                                    (mbi.Protect & PageExecuteReadWrite) != 0;
                    bool priv = mbi.Type == MemPrivate;
                    if (committed && writable && priv && regionSize < 512L * 1024 * 1024)
                        ScanRegion(handle, mbi.BaseAddress.ToInt64(),
                                   regionSize, value);
                    address = mbi.BaseAddress.ToInt64() + regionSize;
                    if (address <= 0) break;
                }
            }
            finally { CloseHandle(handle); }
            log(Name + " scan for " + text + ": " + _candidates.Count +
                " candidates. Change it in game, type the new value, " +
                "press Next Scan.");
        }

        private void ScanRegion(IntPtr handle, long baseAddress, long size,
                                double value)
        {
            byte[] buffer = new byte[size];
            IntPtr read;
            if (!ReadProcessMemory(handle, new IntPtr(baseAddress), buffer,
                                   new IntPtr(size), out read)) return;
            long got = read.ToInt64();
            int intValue = (int)value;
            float floatValue = (float)value;
            for (long i = 0; i + 4 <= got; i += 4)
            {
                if (BitConverter.ToInt32(buffer, (int)i) == intValue &&
                    value == intValue)
                {
                    _candidates.Add(baseAddress + i);
                    _isFloat.Add(false);
                }
                else if (BitConverter.ToSingle(buffer, (int)i) == floatValue)
                {
                    _candidates.Add(baseAddress + i);
                    _isFloat.Add(true);
                }
                if (_candidates.Count > 200000) return;
            }
        }

        public void NextScan(string text, Action<string> log)
        {
            double value;
            if (!double.TryParse(text, out value) || _candidates.Count == 0)
            {
                log(Name + " next scan: run Scan first, then type the new value.");
                return;
            }
            IntPtr handle = OpenGame();
            if (handle == IntPtr.Zero)
            {
                log(Name + " next scan: game is not running.");
                return;
            }
            var kept = new List<long>();
            var keptFloat = new List<bool>();
            byte[] buffer = new byte[4];
            try
            {
                for (int i = 0; i < _candidates.Count; i++)
                {
                    IntPtr read;
                    if (!ReadProcessMemory(handle, new IntPtr(_candidates[i]),
                                           buffer, new IntPtr(4), out read))
                        continue;
                    bool match = _isFloat[i]
                        ? BitConverter.ToSingle(buffer, 0) == (float)value
                        : BitConverter.ToInt32(buffer, 0) == (int)value;
                    if (match)
                    {
                        kept.Add(_candidates[i]);
                        keptFloat.Add(_isFloat[i]);
                    }
                }
            }
            finally { CloseHandle(handle); }
            _candidates.Clear(); _candidates.AddRange(kept);
            _isFloat.Clear(); _isFloat.AddRange(keptFloat);
            log(Name + " next scan for " + text + ": " + _candidates.Count +
                " candidates left." +
                (_candidates.Count <= MaxFreezeCandidates
                    ? " Press Freeze."
                    : " Change it again and Next Scan once more."));
        }

        public void FreezeTick(Action<string> log)
        {
            if (!Frozen || _candidates.Count == 0 ||
                _candidates.Count > MaxFreezeCandidates) return;
            double value;
            if (!double.TryParse(FreezeValue, out value)) return;
            IntPtr handle = OpenGame();
            if (handle == IntPtr.Zero) return;
            try
            {
                for (int i = 0; i < _candidates.Count; i++)
                {
                    byte[] bytes = _isFloat[i]
                        ? BitConverter.GetBytes((float)value)
                        : BitConverter.GetBytes((int)value);
                    IntPtr written;
                    WriteProcessMemory(handle, new IntPtr(_candidates[i]),
                                       bytes, new IntPtr(4), out written);
                }
            }
            finally { CloseHandle(handle); }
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
            IntPtr baseAddress, byte[] buffer, IntPtr size, out IntPtr written);
    }
}
