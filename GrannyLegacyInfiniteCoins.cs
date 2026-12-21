using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MelonLoader;

[assembly: MelonInfo(typeof(GrannyLegacyInfiniteCoins.CoinMod),
    "Granny Legacy Full Trainer", "1.4.2", "Samdsr0971")]
[assembly: MelonColor(255, 195, 255, 0)]

namespace GrannyLegacyInfiniteCoins
{
    // Sets the coin balance to a large value and keeps it there.
    // The exact coin field name inside Granny Legacy is not public, so the mod
    // finds it at runtime: it scans the game's own assemblies for numeric
    // fields/properties whose names look like a coin balance, checks the
    // common PlayerPrefs keys, and logs everything it touches to
    // MelonLoader/Latest.log so a failed run still shows what exists.
    public class CoinMod : MelonMod
    {
        private const int CoinAmount = 999999;
        private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(2);

        private static readonly string[] BalanceWords =
        {
            "coin", "money", "currency", "cash", "gold"
        };

        // Names that contain a balance word but are prices, not the balance.
        private static readonly string[] ExcludeWords =
        {
            "price", "cost", "needed", "required", "requirement",
            "prefab", "object", "sprite", "icon", "text", "label",
            "sound", "audio", "material", "mesh", "anim", "particle",
            "spawn", "pickup", "collect", "rewardamount"
        };

        // Exact keys from global-metadata.dat of Reza's 1.8.2 copy:
        // string literal "Coins" is the balance; *_BOUGHT are shop unlocks.
        private static readonly string[] PlayerPrefsKeys = { "Coins" };
        private static readonly string[] UnlockKeys =
        {
            "NM_BOUGHT", "GRANDPA_BOUGHT", "EXTRAS_BOUGHT", "CC_BOUGHT",
            "CH_BOUGHT", "TRAP_BOUGHT", "VERC_BOUGHT", "FLASH_BOUGHT",
            "EXTRAPS_BOUGHT", "SH_BOUGHT", "IM_BOUGHT", "ROBO_BOUGHT",
            "HO_BOUGHT"
        };

        private DateTime _nextScan = DateTime.MinValue;
        private bool _loggedSummary;
        private bool _loggedDiagnostics;
        private readonly HashSet<string> _loggedMembers = new HashSet<string>();

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("Full Trainer loaded (target game: Granny Legacy PC 1.8.2, cracked copies OK): coins, health, ammo, weapons, skins.");
            LogGameVersion();
            ScanAndSet("start");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            LoggerInstance.Msg("Scene loaded: " + sceneName);
            _loggedSummary = false;
            _nextScan = DateTime.UtcNow.AddSeconds(1);
        }

        public override void OnUpdate()
        {
            if (DateTime.UtcNow < _nextScan) return;
            _nextScan = DateTime.UtcNow + ScanInterval;
            ScanAndSet("update");
        }

        // Menu toggles written by the trainer EXE to
        // UserData/GrannyTrainer.cfg; missing file = everything on.
        private static bool Toggle(string key)
        {
            try
            {
                string path = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "UserData", "GrannyTrainer.cfg");
                if (!File.Exists(path)) return true;
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] parts = line.Split('=');
                    if (parts.Length == 2 &&
                        parts[0].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                        return !parts[1].Trim().Equals("false",
                            StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { }
            return true;
        }

        private void ScanAndSet(string reason)
        {
            int changed = 0;
            try { if (Toggle("coins")) changed += SetPlayerPrefsCoins(); }
            catch (Exception ex) { LoggerInstance.Warning("PlayerPrefs scan failed: " + ex.Message); }

            try { changed += SetCoinMembers(); }
            catch (Exception ex) { LoggerInstance.Warning("Member scan failed: " + ex.Message); }

            try { if (Toggle("coins")) changed += SetExactMainMenuCoinText(); } catch (Exception ex) { LoggerInstance.Warning("MainMenu coin text failed: " + ex.Message); }
            try { if (Toggle("coins")) changed += SetShopUiText(); }
            catch (Exception ex) { LoggerInstance.Warning("Shop UI scan failed: " + ex.Message); }

            if (!_loggedDiagnostics)
            {
                _loggedDiagnostics = true;
                try { LogDiagnostics(); } catch (Exception ex) { LoggerInstance.Warning("Diagnostics failed: " + ex.Message); }
            }

            if (!_loggedSummary)
            {
                _loggedSummary = true;
                if (changed == 0)
                    LoggerInstance.Warning(
                        "No coin balance found yet (" + reason + "). " +
                        "Open the shop/menu once; if coins still do not change, " +
                        "send MelonLoader/Latest.log so the exact field can be targeted.");
                else
                    LoggerInstance.Msg("Coin balance set in " + changed + " place(s).");
            }
        }

        private void LogGameVersion()
        {
            try
            {
                Type app = FindType("UnityEngine.Application");
                if (app == null) return;
                PropertyInfo version = app.GetProperty("version");
                if (version != null)
                    LoggerInstance.Msg("Game version reported by Unity: " +
                        version.GetValue(null, null));
            }
            catch { }
        }

        // ---- PlayerPrefs -------------------------------------------------

        private int SetPlayerPrefsCoins()
        {
            Type prefs = FindType("UnityEngine.PlayerPrefs");
            if (prefs == null) return 0;

            MethodInfo hasKey = prefs.GetMethod("HasKey", new[] { typeof(string) });
            MethodInfo getInt = prefs.GetMethod("GetInt", new[] { typeof(string) });
            MethodInfo setInt = prefs.GetMethod("SetInt", new[] { typeof(string), typeof(int) });
            MethodInfo save = prefs.GetMethod("Save", Type.EmptyTypes);
            if (hasKey == null || getInt == null || setInt == null) return 0;

            int changed = 0;
            foreach (string key in PlayerPrefsKeys)
            {
                try
                {
                    bool exists = (bool)hasKey.Invoke(null, new object[] { key });
                    int current = exists ? (int)getInt.Invoke(null, new object[] { key }) : 0;
                    if (exists)
                        LogOnce("prefs:" + key,
                            "PlayerPrefs key '" + key + "' = " + current);
                    // Set even missing keys: if the shop reads one of these
                    // names with GetInt(key, 0), creating it is the fix.
                    if (!exists || current < CoinAmount)
                    {
                        setInt.Invoke(null, new object[] { key, CoinAmount });
                        changed++;
                        LogOnce("exact:" + key, "Exact PlayerPrefs '" + key + "' " + current + " -> " + CoinAmount);
                    }
                }
                catch { /* one bad key must not stop the rest */ }
            }

            if (Toggle("unlocks"))
            {
                foreach (string key in UnlockKeys)
                {
                    try
                    {
                        int cur = (int)getInt.Invoke(null, new object[] { key });
                        if (cur < 1) { setInt.Invoke(null, new object[] { key, 1 }); changed++; }
                    } catch { }
                }
            }
            if (save != null)
            {
                try { save.Invoke(null, null); } catch { }
            }
            return changed;
        }

        // ---- Game fields / properties ------------------------------------

        private int SetCoinMembers()
        {
            int changed = 0;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!IsGameAssembly(assembly)) continue;

                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                catch { continue; }

                foreach (Type type in types)
                {
                    if (type == null) continue;
                    changed += SetMembersOnType(type);
                }
            }
            return changed;
        }

        private int SetMembersOnType(Type type)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.Static | BindingFlags.Instance;
            int changed = 0;

            foreach (FieldInfo field in SafeFields(type, flags))
            {
                int target; if (!TryCategoryTarget(type, field.Name, field.FieldType, out target)) continue;
                if (field.IsInitOnly || field.IsLiteral) continue;

                if (field.IsStatic)
                {
                    changed += TrySet(type.Name + "." + field.Name,
                        () => field.GetValue(null),
                        v => field.SetValue(null, v), field.FieldType, target);
                }
                else
                {
                    foreach (object instance in FindInstances(type))
                    {
                        object captured = instance;
                        changed += TrySet(type.Name + "." + field.Name,
                            () => field.GetValue(captured),
                            v => field.SetValue(captured, v), field.FieldType, target);
                    }
                }
            }

            foreach (PropertyInfo prop in SafeProperties(type, flags))
            {
                if (!prop.CanRead || !prop.CanWrite) continue;
                if (prop.GetIndexParameters().Length > 0) continue;
                int target; if (!TryCategoryTarget(type, prop.Name, prop.PropertyType, out target)) continue;

                MethodInfo getter = prop.GetGetMethod(true);
                MethodInfo setter = prop.GetSetMethod(true);
                if (getter == null || setter == null) continue;

                if (getter.IsStatic)
                {
                    changed += TrySet(type.Name + "." + prop.Name,
                        () => prop.GetValue(null, null),
                        v => prop.SetValue(null, v, null), prop.PropertyType, target);
                }
                else
                {
                    foreach (object instance in FindInstances(type))
                    {
                        object captured = instance;
                        changed += TrySet(type.Name + "." + prop.Name,
                            () => prop.GetValue(captured, null),
                            v => prop.SetValue(captured, v, null), prop.PropertyType, target);
                    }
                }
            }

            return changed;
        }

        private int TrySet(string label, Func<object> get, Action<object> set, Type valueType, int target = CoinAmount)
        {
            try
            {
                object raw = get();
                if (raw == null) return 0;
                if (valueType == typeof(string))
                {
                    LogOnce("member:" + label, label + " = " + raw);
                    if (raw.ToString() == target.ToString()) return 0;
                    set(target.ToString());
                    LoggerInstance.Msg(label + ": " + raw + " -> " + target);
                    return 1;
                }
                double current = Convert.ToDouble(raw);
                LogOnce("member:" + label, label + " = " + raw);
                if (current < 0 || current >= target) return 0;
                set(Convert.ChangeType(target, valueType));
                LoggerInstance.Msg(label + ": " + raw + " -> " + target);
                return 1;
            }
            catch { return 0; }
        }

        // Live objects of a type: singleton Instance first, then Unity scene objects.
        private IEnumerable<object> FindInstances(Type type)
        {
            var found = new List<object>();

            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.Static;
            foreach (FieldInfo field in SafeFields(type, flags))
            {
                if (!type.IsAssignableFrom(field.FieldType)) continue;
                try
                {
                    object value = field.GetValue(null);
                    if (value != null && !found.Contains(value)) found.Add(value);
                }
                catch { }
            }
            foreach (PropertyInfo prop in SafeProperties(type, flags))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length > 0) continue;
                if (!type.IsAssignableFrom(prop.PropertyType)) continue;
                try
                {
                    object value = prop.GetValue(null, null);
                    if (value != null && !found.Contains(value)) found.Add(value);
                }
                catch { }
            }

            if (found.Count == 0)
            {
                foreach (object sceneObject in FindSceneObjects(type))
                    if (!found.Contains(sceneObject)) found.Add(sceneObject);
            }
            return found;
        }

        private IEnumerable<object> FindSceneObjects(Type type)
        {
            var found = new List<object>();
            try
            {
                Type unityObject = FindType("UnityEngine.Object");
                if (unityObject == null || !unityObject.IsAssignableFrom(type))
                    return found;

                foreach (string methodName in new[] { "FindObjectsOfType", "FindObjectsByType" })
                {
                    try
                    {
                        foreach (MethodInfo find in unityObject.GetMethods(
                            BindingFlags.Public | BindingFlags.Static))
                        {
                            if (find.Name != methodName || find.IsGenericMethod) continue;
                            ParameterInfo[] ps = find.GetParameters();
                            if (ps.Length == 0 || ps[0].ParameterType != typeof(Type)) continue;
                            object[] args = new object[ps.Length];
                            args[0] = type;
                            for (int i = 1; i < ps.Length; i++)
                                args[i] = ps[i].ParameterType.IsEnum
                                    ? Enum.ToObject(ps[i].ParameterType, 0) : null;
                            var result = find.Invoke(null, args) as IEnumerable;
                            if (result == null) continue;
                            foreach (object item in result)
                                if (item != null && !found.Contains(item)) found.Add(item);
                            if (found.Count > 0) return found;
                        }
                    }
                    catch { }
                }
                // Inactive shop objects: Resources.FindObjectsOfTypeAll
                try
                {
                    Type resources = FindType("UnityEngine.Resources");
                    MethodInfo all = resources == null ? null :
                        resources.GetMethod("FindObjectsOfTypeAll", new[] { typeof(Type) });
                    if (all != null)
                    {
                        var result = all.Invoke(null, new object[] { type }) as IEnumerable;
                        if (result != null)
                            foreach (object item in result)
                                if (item != null && !found.Contains(item)) found.Add(item);
                    }
                }
                catch { }
            }
            catch { }
            return found;
        }


        // MainMenu.CoinAmount is a TMP_Text field (metadata field 11920 on
        // type MainMenu, next to GrandpaBought/ExtrasBought). Set its text.
        private int SetExactMainMenuCoinText()
        {
            int changed = 0;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!IsGameAssembly(a)) continue;
                Type mainMenu = a.GetType("MainMenu") ?? a.GetType("Il2CppMainMenu");
                if (mainMenu == null) continue;
                FieldInfo f = mainMenu.GetField("CoinAmount",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f == null) continue;
                foreach (object inst in FindInstances(mainMenu))
                {
                    try
                    {
                        object label = f.GetValue(inst);
                        if (label == null) continue;
                        PropertyInfo text = label.GetType().GetProperty("text");
                        if (text == null || !text.CanWrite) continue;
                        string cur = Convert.ToString(text.GetValue(label, null));
                        if (cur != CoinAmount.ToString())
                        { text.SetValue(label, CoinAmount.ToString(), null); changed++; }
                        LogOnce("mainmenu-coin", "MainMenu.CoinAmount text was '" + cur + "'");
                    } catch { }
                }
            }
            return changed;
        }

        // ---- Shop UI text --------------------------------------------------
        // Last resort + evidence: if a UI label named like a coin balance
        // shows a number, set the label too, and log every shop-ish label.
        private int SetShopUiText()
        {
            int changed = 0;
            string[] textTypeNames = { "Text", "TMP_Text", "TextMeshProUGUI", "TextMeshPro" };
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                string an = assembly.GetName().Name ?? "";
                if (an.IndexOf("UnityEngine.UI", StringComparison.OrdinalIgnoreCase) < 0 &&
                    an.IndexOf("TextMeshPro", StringComparison.OrdinalIgnoreCase) < 0 &&
                    an.IndexOf("Assembly-CSharp", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                catch { continue; }
                foreach (Type type in types)
                {
                    if (type == null || Array.IndexOf(textTypeNames, type.Name) < 0) continue;
                    PropertyInfo textProp = type.GetProperty("text");
                    PropertyInfo nameProp = type.GetProperty("name");
                    if (textProp == null || !textProp.CanWrite) continue;
                    foreach (object ui in FindSceneObjects(type))
                    {
                        try
                        {
                            string objName = nameProp == null ? "" :
                                Convert.ToString(nameProp.GetValue(ui, null)) ?? "";
                            string text = Convert.ToString(textProp.GetValue(ui, null)) ?? "";
                            string lower = objName.ToLowerInvariant();
                            bool coinish = lower.Contains("coin") || lower.Contains("money") ||
                                           lower.Contains("balance") || lower.Contains("currency") ||
                                           lower.Contains("shop");
                            if (coinish)
                                LogOnce("ui:" + type.Name + ":" + objName,
                                    "UI " + type.Name + " '" + objName + "' text='" + text + "'");
                            int shown;
                            if (coinish && int.TryParse(text.Trim(), out shown) && shown < CoinAmount)
                            {
                                textProp.SetValue(ui, CoinAmount.ToString(), null);
                                changed++;
                            }
                        }
                        catch { }
                    }
                }
            }
            return changed;
        }

        // ---- Diagnostics ---------------------------------------------------
        private void LogDiagnostics()
        {
            LoggerInstance.Msg("--- Trainer diagnostics ---");
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                string an = assembly.GetName().Name ?? "";
                if (IsGameAssembly(assembly))
                    LoggerInstance.Msg("Game assembly scanned: " + an);
            }
            int typeHits = 0, memberHits = 0;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!IsGameAssembly(assembly)) continue;
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                catch { continue; }
                foreach (Type type in types)
                {
                    if (type == null) continue;
                    string tn = type.Name.ToLowerInvariant();
                    bool interestingType = tn.Contains("coin") || tn.Contains("shop") ||
                        tn.Contains("save") || tn.Contains("money") || tn.Contains("currency") ||
                        tn.Contains("player") || tn.Contains("game") || tn.Contains("menu");
                    const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Static | BindingFlags.Instance;
                    foreach (PropertyInfo prop in SafeProperties(type, flags))
                    {
                        string pn = prop.Name.ToLowerInvariant();
                        if ((pn.Contains("coin") || pn.Contains("money") || pn.Contains("currency") ||
                             pn.Contains("balance") || pn.Contains("cash") || pn.Contains("gold")) &&
                            memberHits < 120)
                        {
                            memberHits++;
                            LoggerInstance.Msg("Candidate property: " + type.FullName + "." +
                                prop.Name + " : " + prop.PropertyType.Name +
                                " writable=" + prop.CanWrite);
                        }
                    }
                    foreach (FieldInfo field in SafeFields(type, flags))
                    {
                        string fn = field.Name.ToLowerInvariant();
                        if ((fn.Contains("coin") || fn.Contains("money") || fn.Contains("currency") ||
                             fn.Contains("balance") || fn.Contains("cash") || fn.Contains("gold")) &&
                            memberHits < 120)
                        {
                            memberHits++;
                            LoggerInstance.Msg("Candidate field: " + type.FullName + "." +
                                field.Name + " : " + field.FieldType.Name);
                        }
                    }
                    if (interestingType && typeHits < 80)
                    {
                        typeHits++;
                        LoggerInstance.Msg("Interesting type: " + type.FullName);
                    }
                }
            }
            LoggerInstance.Msg("Diagnostics done: " + typeHits + " types, " +
                memberHits + " coin-like members listed.");
        }

        // ---- Helpers ------------------------------------------------------

        private static bool IsGameAssembly(Assembly assembly)
        {
            string name = assembly.GetName().Name ?? "";
            // IL2CPP games: MelonLoader generates interop assemblies named
            // Il2CppAssembly-CSharp etc. Excluding every Il2Cpp* assembly
            // (the old bug) meant the scan never saw the game's types.
            if (name.IndexOf("Assembly-CSharp", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (name.IndexOf("Granny", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Legacy", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }


        // Full trainer categories. Bool unlock flags (weapons/skins) -> true (1);
        // numeric balances -> big value. Enemy/Granny health is never touched.
        private static bool TryCategoryTarget(Type owner, string name, Type valueType, out int target)
        {
            target = 0;
            string n = name.ToLowerInvariant();
            string t = owner.Name.ToLowerInvariant();
            foreach (string exclude in ExcludeWords)
                if (n.Contains(exclude)) return false;
            bool isBool = valueType == typeof(bool);
            if (!isBool && !IsNumeric(valueType) && valueType != typeof(string)) return false;

            if ((n.Contains("skin") || n.Contains("outfit") || n.Contains("costume")) && !Toggle("skins")) return false;
            if ((n.Contains("weapon") || n.Contains("gun")) && !Toggle("weapons")) return false;
            bool unlockWord = n.Contains("unlock") || n.Contains("owned") ||
                n.Contains("purchased") || n.Contains("available") || n.Contains("has") ||
                n.Contains("bought") || n.Contains("equipped");
            if ((n.Contains("skin") || n.Contains("weapon") || n.Contains("gun") ||
                 n.Contains("outfit") || n.Contains("costume")) && (unlockWord || isBool))
            { target = 1; return true; }

            if (isBool) return false;
            if (valueType == typeof(string) && !IsBalanceName(name)) return false;
            if (IsBalanceName(name)) { if (!Toggle("coins")) return false; target = CoinAmount; return true; }
            if (!Toggle("ammo") && (n.Contains("ammo") || n.Contains("bullet"))) return false;
            if ((n.Contains("ammo") || n.Contains("bullet") || n.Contains("magazine") ||
                 n.Contains("shots") || n.Contains("shells")) && !n.Contains("max"))
            { target = 999; return true; }
            if (!Toggle("health") && (n.Contains("health") || n == "hp")) return false;
            bool enemy = t.Contains("granny") || t.Contains("enemy") || t.Contains("grandpa") || t.Contains("spider");
            if (!enemy && (n.Contains("playerhealth") || n.Contains("playerhp") ||
                ((n == "health" || n == "hp" || n.Contains("currenthealth")) &&
                 (t.Contains("player") || t.Contains("character") || t.Contains("fps")))))
            { target = 999; return true; }
            return false;
        }

        private static bool IsBalanceName(string name)
        {
            string lower = name.ToLowerInvariant();
            foreach (string exclude in ExcludeWords)
                if (lower.Contains(exclude)) return false;
            foreach (string word in BalanceWords)
                if (lower.Contains(word)) return true;
            return false;
        }

        private static bool IsNumeric(Type type)
        {
            return type == typeof(int) || type == typeof(long) ||
                   type == typeof(uint) || type == typeof(short) ||
                   type == typeof(float) || type == typeof(double);
        }

        private static Type FindType(string fullName)
        {
            // IL2CPP interop types are prefixed: Il2CppUnityEngine.PlayerPrefs
            string shortName = fullName.Substring(fullName.LastIndexOf('.') + 1);
            Type suffixMatch = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    Type type = assembly.GetType(fullName) ??
                                assembly.GetType("Il2Cpp" + fullName);
                    if (type != null) return type;
                    foreach (Type candidate in assembly.GetTypes())
                    {
                        if (candidate.Name == shortName &&
                            (candidate.FullName.EndsWith(fullName) ||
                             candidate.FullName.EndsWith("Il2Cpp" + fullName)))
                            suffixMatch = candidate;
                    }
                }
                catch { }
            }
            return suffixMatch;
        }

        private static FieldInfo[] SafeFields(Type type, BindingFlags flags)
        {
            try { return type.GetFields(flags); }
            catch { return new FieldInfo[0]; }
        }

        private static PropertyInfo[] SafeProperties(Type type, BindingFlags flags)
        {
            try { return type.GetProperties(flags); }
            catch { return new PropertyInfo[0]; }
        }

        private void LogOnce(string key, string message)
        {
            if (_loggedMembers.Add(key))
                LoggerInstance.Msg("Found: " + message);
        }
    }
}
