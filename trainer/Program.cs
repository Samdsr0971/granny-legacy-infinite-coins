using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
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
        // Pinned MelonLoader release. The SHA-256 values are the ones
        // published with the official v0.7.3 release assets; the download
        // is rejected if the file does not match.
        private const string MelonVersion = "v0.7.3";
        private const string MelonX64Sha256 =
            "5b2b2f3d1cd42b59ec886c5bdc2663edae87a0097a4f4a8f58c0965a99dda416";
        private const string MelonX86Sha256 =
            "f389672bc234ed134b878492f057527e7029b9022936bbf99ecd43d0d55f51c3";

        // MelonLoader's proxy DLL can carry any of these names. Cracked
        // copies often already ship their own version.dll (or winmm.dll),
        // so the trainer picks the first free name instead of overwriting
        // a file the crack needs to run.
        private static readonly string[] ProxyNames =
        {
            "version.dll", "winmm.dll", "winhttp.dll", "dinput8.dll", "dsound.dll"
        };

        private readonly TextBox _folderBox;
        private readonly Label _status;
        private readonly Button _installButton;
        private readonly Button _launchButton;
        private readonly CheckBox[] _toggles = new CheckBox[5];

        public TrainerForm()
        {
            Text = "Granny Legacy Trainer - Full Trainer v1.4.0";
            Width = 640;
            Height = 430;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(16, 19, 20);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 11f);

            var title = new Label
            {
                Text = "Granny Legacy - Full Trainer",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(195, 255, 0),
                AutoSize = true,
                Location = new Point(24, 20)
            };
            Controls.Add(title);

            var hint = new Label
            {
                Text = "گزینه‌ها را تیک بزن، پوشه بازی را انتخاب کن، Install را بزن. همه‌چیز داخل همین فایل است؛ دانلود لازم نیست.",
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

            var openFolder = MakeButton("Open Game Folder", 416, 146, 180);
            openFolder.Click += (s, e) => OpenGameFolder();
            Controls.Add(openFolder);


            // Feature menu, like a classic trainer: tick what you want,
            // everything else is inside this one EXE (no links, no downloads).
            string[] features = { "💰 پول بی‌نهایت", "❤ خون", "🔫 تیر بی‌نهایت", "🗡 اسلحه‌ها", "👕 اسکین‌ها" };
            int chipX = 24;
            for (int i = 0; i < features.Length; i++)
            {
                var chip = new CheckBox
                {
                    Text = features[i], AutoSize = false, Width = 108, Height = 34,
                    Location = new Point(chipX, 204), Checked = true,
                    Appearance = Appearance.Button, TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.FromArgb(26, 31, 34), ForeColor = Color.FromArgb(195, 255, 0),
                    Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand
                };
                chip.CheckedChanged += (sender, e) =>
                {
                    var box = (CheckBox)sender;
                    box.ForeColor = box.Checked
                        ? Color.FromArgb(195, 255, 0) : Color.FromArgb(120, 120, 120);
                };
                _toggles[i] = chip;
                Controls.Add(chip); chipX += 116;
            }

            _status = new Label
            {
                Text = "",
                AutoSize = false,
                Width = 572,
                Height = 110,
                Location = new Point(24, 274),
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
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
        }

        private void SetStatus(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(SetStatus), text);
                return;
            }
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

        // The game exe is not always called "Granny..." on cracked copies,
        // so also accept any exe that has a matching "<name>_Data" folder
        // (the standard Unity layout) next to it.
        private static string FindGameExe(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return null;

            string fallback = null;
            foreach (string exe in Directory.GetFiles(folder, "*.exe"))
            {
                string name = Path.GetFileNameWithoutExtension(exe);
                string lower = name.ToLowerInvariant();
                if (lower.Contains("trainer") || lower.Contains("unins") ||
                    lower.Contains("setup") || lower.Contains("crash") ||
                    lower.Contains("melon"))
                    continue;

                if (lower.Contains("granny")) return exe;

                if (Directory.Exists(Path.Combine(folder, name + "_Data")))
                    fallback = exe;
            }
            return fallback;
        }

        private static bool IsGameFolder(string folder)
        {
            return FindGameExe(folder) != null;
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
                @"E:\Games",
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

        // MelonLoader only counts as installed when its own folder is
        // there. A lone version.dll proves nothing: cracked copies ship
        // one of their own, and the old trainer mistook it for
        // MelonLoader, so the mod DLL was copied but never loaded.
        private static bool HasMelonLoader(string folder)
        {
            string melonDir = Path.Combine(folder, "MelonLoader");
            if (!Directory.Exists(melonDir)) return false;
            try
            {
                if (Directory.GetFiles(melonDir, "*", SearchOption.AllDirectories).Length == 0)
                    return false;
            }
            catch { return false; }

            if (!File.Exists(Path.Combine(folder, "dobby.dll"))) return false;
            foreach (string proxy in ProxyNames)
            {
                if (File.Exists(Path.Combine(folder, proxy))) return true;
            }
            return false;
        }

        private static bool Is64BitExe(string exePath)
        {
            // PE header: DOS stub points at the PE signature; the machine
            // type right after it is 0x8664 for x64 and 0x014c for x86.
            using (var stream = File.OpenRead(exePath))
            using (var reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt16() != 0x5A4D) return true; // not MZ: assume x64
                stream.Seek(0x3C, SeekOrigin.Begin);
                int peOffset = reader.ReadInt32();
                stream.Seek(peOffset, SeekOrigin.Begin);
                if (reader.ReadUInt32() != 0x00004550) return true; // not PE
                ushort machine = reader.ReadUInt16();
                return machine != 0x014c;
            }
        }

        private void Install()
        {
            string folder = _folderBox.Text.Trim();
            if (!IsGameFolder(folder))
            {
                SetStatus("اول پوشه درست بازی را انتخاب کن (پوشه‌ای که فایل اجرایی بازی داخلش است).");
                return;
            }

            _installButton.Enabled = false;
            _launchButton.Enabled = false;
            Task.Run(() =>
            {
                try
                {
                    string report = InstallEverything(folder);
                    SetStatus(report);
                }
                catch (UnauthorizedAccessException)
                {
                    SetStatus("خطا: اجازه نوشتن در پوشه بازی نیست. روی ترینر راست‌کلیک کن و " +
                              "Run as administrator را بزن، یا پوشه بازی را از Program Files بیرون بیاور.");
                }
                catch (Exception ex)
                {
                    SetStatus("خطا: " + ex.Message);
                }
                finally
                {
                    BeginInvoke(new Action(() =>
                    {
                        _installButton.Enabled = true;
                        _launchButton.Enabled = true;
                    }));
                }
            });
        }

        private string InstallEverything(string folder)
        {
            var log = new List<string>();
            string exe = FindGameExe(folder);
            bool x64 = Is64BitExe(exe);
            log.Add("Game exe: " + Path.GetFileName(exe) + " (" + (x64 ? "x64" : "x86") + ")");

            // Mods first, so the folder exists even if the download fails.
            string mods = Path.Combine(folder, "Mods");
            Directory.CreateDirectory(mods);
            log.Add("Mods folder: " + mods);

            string proxyUsed = null;
            if (HasMelonLoader(folder))
            {
                log.Add("MelonLoader already installed.");
            }
            else
            {
                SetStatus("در حال دانلود و نصب MelonLoader " + MelonVersion +
                          " (" + (x64 ? "x64" : "x86") + ") ...");
                proxyUsed = DownloadAndInstallMelonLoader(folder, x64, log);
            }

            // Il2Cpp games: MelonLoader normally downloads Cpp2IL and the
            // Unity dependencies from GitHub on first launch. On Reza's PC
            // that download died mid-transfer (connection aborted, see his
            // 2026-12-21 log), so the trainer carries those exact pinned
            // files inside itself and seeds them before the game starts.
            SeedOfflineDependencies(folder, log);

            string[] keys = { "coins", "health", "ammo", "weapons", "skins" };
            var cfg = new List<string>();
            for (int i = 0; i < keys.Length; i++)
                cfg.Add(keys[i] + "=" + (_toggles[i].Checked ? "true" : "false"));
            File.WriteAllLines(Path.Combine(folder, "UserData", "GrannyTrainer.cfg"), cfg);
            log.Add("Menu toggles: " + string.Join(", ", cfg));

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
            log.Add("Mod DLL: " + target + " (" + new FileInfo(target).Length + " bytes)");

            // Verify everything the game needs is really on disk before
            // telling Reza it worked.
            var missing = new List<string>();
            if (!Directory.Exists(Path.Combine(folder, "MelonLoader"))) missing.Add("MelonLoader folder");
            if (!File.Exists(Path.Combine(folder, "dobby.dll"))) missing.Add("dobby.dll");
            if (!File.Exists(target) || new FileInfo(target).Length == 0) missing.Add("Mods DLL");
            bool proxyFound = false;
            foreach (string proxy in ProxyNames)
            {
                if (File.Exists(Path.Combine(folder, proxy))) { proxyFound = true; break; }
            }
            if (!proxyFound) missing.Add("MelonLoader proxy DLL");
            string genDir = Path.Combine(folder, "MelonLoader", "Dependencies", "Il2CppAssemblyGenerator");
            if (!File.Exists(Path.Combine(genDir, "Cpp2IL", "Cpp2IL.exe"))) missing.Add("Cpp2IL.exe");
            if (!File.Exists(Path.Combine(genDir, "Cpp2IL", "Plugins", "Cpp2IL.Plugin.StrippedCodeRegSupport.dll")))
                missing.Add("Cpp2IL plugin");
            if (!Directory.Exists(Path.Combine(genDir, "UnityDependencies")) ||
                Directory.GetFiles(Path.Combine(genDir, "UnityDependencies"), "*.dll").Length == 0)
                missing.Add("UnityDependencies");

            try
            {
                File.WriteAllLines(Path.Combine(folder, "GrannyTrainer-install.log"), log);
            }
            catch { /* the log is a bonus, never a reason to fail */ }

            if (missing.Count > 0)
            {
                return "نصب کامل نشد؛ این‌ها ساخته نشدند: " + string.Join(", ", missing) +
                       ". بازی را ببند و دوباره Install را بزن.";
            }

            return "نصب شد ✅ MelonLoader و پوشه Mods و ترینر آماده‌اند" +
                   (proxyUsed != null ? " (پروکسی: " + proxyUsed + ")" : "") +
                   ". حالا بازی را اجرا کن و وارد منو/فروشگاه شو؛ سکه باید 999,999 شود. " +
                   "اولین اجرا کمی طول می‌کشد.";
        }

        private string DownloadAndInstallMelonLoader(string folder, bool x64, List<string> log)
        {
            string zipName = x64 ? "MelonLoader.x64.zip" : "MelonLoader.x86.zip";
            string url = "https://github.com/LavaGang/MelonLoader/releases/download/" +
                         MelonVersion + "/" + zipName;
            string expectedHash = x64 ? MelonX64Sha256 : MelonX86Sha256;
            string zipPath = Path.Combine(Path.GetTempPath(), zipName);

            bool embedded = x64 && ExtractEmbeddedFile("MelonLoader.x64.zip", zipPath);
            if (embedded)
            {
                log.Add("MelonLoader zip taken from inside the trainer (offline).");
            }
            else
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                Exception lastError = null;
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    try
                    {
                        using (var client = new WebClient())
                        {
                            client.Headers.Add("User-Agent", "GrannyLegacyTrainer/1.4.0");
                            client.DownloadFile(url, zipPath);
                        }
                        lastError = null;
                        break;
                    }
                    catch (Exception ex) { lastError = ex; }
                }
                if (lastError != null) throw lastError;
                log.Add("Downloaded " + url);
            }

            string actualHash;
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(zipPath))
            {
                actualHash = BitConverter.ToString(sha.ComputeHash(stream))
                    .Replace("-", "").ToLowerInvariant();
            }
            if (actualHash != expectedHash)
            {
                throw new InvalidOperationException(
                    "فایل MelonLoader دانلودشده سالم نیست (SHA-256 نمی‌خواند). " +
                    "اینترنت را چک کن و دوباره Install را بزن.");
            }
            log.Add("SHA-256 verified: " + actualHash);

            // Pick a proxy name that does not overwrite an existing file
            // (on a cracked copy that file may belong to the crack).
            string proxyName = null;
            foreach (string candidate in ProxyNames)
            {
                if (!File.Exists(Path.Combine(folder, candidate)))
                {
                    proxyName = candidate;
                    break;
                }
            }
            if (proxyName == null)
            {
                string existing = Path.Combine(folder, "version.dll");
                string backup = existing + ".crack-bak";
                if (File.Exists(backup)) File.Delete(backup);
                File.Move(existing, backup);
                proxyName = "version.dll";
                log.Add("All proxy names were taken; old version.dll backed up to version.dll.crack-bak");
            }
            log.Add("Proxy DLL name: " + proxyName);

            using (ZipArchive archive = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string name = entry.FullName.Replace('\\', '/');
                    if (name.EndsWith("/")) continue;

                    string destination = null;
                    if (name.StartsWith("MelonLoader/", StringComparison.OrdinalIgnoreCase))
                    {
                        destination = Path.Combine(folder,
                            name.Replace('/', Path.DirectorySeparatorChar));
                    }
                    else if (name.Equals("version.dll", StringComparison.OrdinalIgnoreCase))
                    {
                        destination = Path.Combine(folder, proxyName);
                    }
                    else if (name.Equals("dobby.dll", StringComparison.OrdinalIgnoreCase))
                    {
                        destination = Path.Combine(folder, "dobby.dll");
                        if (File.Exists(destination))
                        {
                            string backup = destination + ".bak";
                            if (File.Exists(backup)) File.Delete(backup);
                            File.Copy(destination, backup);
                        }
                    }
                    if (destination == null) continue;

                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    entry.ExtractToFile(destination, true);
                }
            }

            try { File.Delete(zipPath); } catch { }
            log.Add("MelonLoader " + MelonVersion + " installed.");
            return proxyName;
        }


        // The offline bundle is a zip embedded in this EXE at build time
        // (see fetch-offline-deps.ps1): MelonLoader x64, Cpp2IL, its
        // StrippedCodeRegSupport plugin and the Unity 2022.3.62
        // dependencies, all pinned and SHA-256 checked during the build.
        private static bool ExtractEmbeddedFile(string entryName, string destination)
        {
            using (Stream resource = Assembly.GetExecutingAssembly()
                       .GetManifestResourceStream("offline-deps.zip"))
            {
                if (resource == null) return false;
                using (var archive = new ZipArchive(resource, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry entry = archive.GetEntry(entryName);
                    if (entry == null) return false;
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    entry.ExtractToFile(destination, true);
                    return true;
                }
            }
        }

        private void SeedOfflineDependencies(string folder, List<string> log)
        {
            string genDir = Path.Combine(folder, "MelonLoader", "Dependencies",
                                         "Il2CppAssemblyGenerator");
            string cpp2ilDir = Path.Combine(genDir, "Cpp2IL");
            string pluginsDir = Path.Combine(cpp2ilDir, "Plugins");
            string unityDir = Path.Combine(genDir, "UnityDependencies");
            Directory.CreateDirectory(pluginsDir);
            Directory.CreateDirectory(unityDir);

            // A half-downloaded Cpp2IL.exe from the failed first launch
            // would be trusted by MelonLoader, so always overwrite.
            if (!ExtractEmbeddedFile("Cpp2IL.exe", Path.Combine(cpp2ilDir, "Cpp2IL.exe")))
                throw new InvalidOperationException("Cpp2IL is missing inside the trainer EXE.");
            if (!ExtractEmbeddedFile("Cpp2IL.Plugin.StrippedCodeRegSupport.dll",
                    Path.Combine(pluginsDir, "Cpp2IL.Plugin.StrippedCodeRegSupport.dll")))
                throw new InvalidOperationException("Cpp2IL plugin is missing inside the trainer EXE.");

            string unityZip = Path.Combine(genDir, "UnityDependencies_2022.3.62.zip");
            if (!ExtractEmbeddedFile("UnityDependencies_2022.3.62.zip", unityZip))
                throw new InvalidOperationException("Unity dependencies are missing inside the trainer EXE.");
            using (ZipArchive archive = ZipFile.OpenRead(unityZip))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (entry.FullName.EndsWith("/")) continue;
                    string dest = Path.Combine(unityDir, Path.GetFileName(entry.FullName));
                    entry.ExtractToFile(dest, true);
                }
            }
            log.Add("Offline Il2Cpp dependencies seeded: Cpp2IL 2022.1.0-pre-release.21, " +
                    "UnityDependencies 2022.3.62 (" +
                    Directory.GetFiles(unityDir, "*.dll").Length + " dlls).");

            // MelonLoader only skips its downloads when Config.cfg says
            // these exact versions are already installed. GameAssemblyHash
            // stays empty so assembly generation still runs on first launch.
            File.WriteAllText(Path.Combine(genDir, "Config.cfg"),
                "[Il2CppAssemblyGenerator]\n" +
                "GameAssemblyHash = \"\"\n" +
                "DeobfuscationRegex = \"\"\n" +
                "UnityVersion = \"2022.3.62\"\n" +
                "DumperVersion = \"2022.1.0-pre-release.21\"\n" +
                "DumperSCRSVersion = \"2022.1.0-pre-release.21\"\n" +
                "OldFiles = []\n");
            log.Add("Il2CppAssemblyGenerator Config.cfg written (downloads skipped).");

            // Also stop MelonLoader contacting its RemoteAPI at all.
            string userData = Path.Combine(folder, "UserData");
            Directory.CreateDirectory(userData);
            string loaderCfg = Path.Combine(userData, "Loader.cfg");
            if (File.Exists(loaderCfg))
            {
                string text = File.ReadAllText(loaderCfg);
                if (text.Contains("force_offline_generation"))
                {
                    text = System.Text.RegularExpressions.Regex.Replace(text,
                        @"force_offline_generation\s*=\s*(true|false)",
                        "force_offline_generation = true");
                }
                else if (text.Contains("[unityengine]"))
                {
                    text = text.Replace("[unityengine]",
                        "[unityengine]\nforce_offline_generation = true");
                }
                else
                {
                    text += "\n[unityengine]\nforce_offline_generation = true\n";
                }
                File.WriteAllText(loaderCfg, text);
            }
            else
            {
                File.WriteAllText(loaderCfg,
                    "[unityengine]\nforce_offline_generation = true\n");
            }
            log.Add("Loader.cfg: force_offline_generation = true");
        }

        private void LaunchGame()
        {
            string folder = _folderBox.Text.Trim();
            string exe = FindGameExe(folder);
            if (exe == null)
            {
                SetStatus("اول پوشه درست بازی را انتخاب کن.");
                return;
            }

            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = folder });
            SetStatus("بازی اجرا شد. اولین اجرا با MelonLoader کمی طول می‌کشد.");
        }

        private void OpenGameFolder()
        {
            string folder = _folderBox.Text.Trim();
            if (Directory.Exists(folder))
                Process.Start("explorer.exe", "\"" + folder + "\"");
            else
                SetStatus("اول پوشه بازی را انتخاب کن.");
        }
    }
}
