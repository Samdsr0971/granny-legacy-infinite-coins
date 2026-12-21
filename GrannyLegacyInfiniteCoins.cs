using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MelonLoader;

[assembly: MelonInfo(typeof(GrannyLegacyInfiniteCoins.CoinMod),
    "Granny Legacy Full Trainer", "1.4.0", "Samdsr0971")]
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

        private static readonly string[] PlayerPrefsKeys =
        {
            "Coins", "Coin", "coins", "coin", "Money", "money",
            "Currency", "currency", "Gold", "gold", "Cash", "cash",
            "PlayerCoins", "playerCoins", "TotalCoins", "totalCoins",
            "CoinCount", "coinCount", "CoinsCount", "coinsCount",
            "EscapeCoins", "escapeCoins", "CoinAmount", "coinAmount",
            "CurrentCoins", "currentCoins", "SavedCoins", "savedCoins",
            "ShopCoins", "shopCoins", "Balance", "balance"
        };

        private DateTime _nextScan = DateTime.MinValue;
        private bool _loggedSummary;
        private readonly HashSet<string> _loggedMembers = new HashSet<string>();

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("Full Trainer loaded (target game: Granny Legacy PC 1.8.2, cracked copies OK): coins, health, ammo, weapons, skins.");
            LogGameVersion();
            ScanAndSet("start");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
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
                    // Only touch keys the game itself already created.
                    if (!(bool)hasKey.Invoke(null, new object[] { key })) continue;
                    int current = (int)getInt.Invoke(null, new object[] { key });
                    LogOnce("prefs:" + key,
                        "PlayerPrefs key '" + key + "' = " + current);
                    if (current < CoinAmount)
                    {
                        setInt.Invoke(null, new object[] { key, CoinAmount });
                        changed++;
                    }
                }
                catch { /* one bad key must not stop the rest */ }
            }

            if (changed > 0 && save != null)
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
                                       BindingFlags.Static | BindingFlags.Instance |
                                       BindingFlags.DeclaredOnly;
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

                MethodInfo find = unityObject.GetMethod("FindObjectsOfType",
                    new[] { typeof(Type) });
                if (find == null) return found;

                var result = find.Invoke(null, new object[] { type }) as IEnumerable;
                if (result == null) return found;
                foreach (object item in result)
                    if (item != null) found.Add(item);
            }
            catch { }
            return found;
        }

        // ---- Helpers ------------------------------------------------------

        private static bool IsGameAssembly(Assembly assembly)
        {
            string name = assembly.GetName().Name ?? "";
            if (name.StartsWith("System") || name.StartsWith("Microsoft") ||
                name.StartsWith("UnityEngine") || name.StartsWith("Unity.") ||
                name.StartsWith("MelonLoader") || name.StartsWith("Harmony") ||
                name.StartsWith("0Harmony") || name.StartsWith("Il2Cpp") ||
                name == "mscorlib" || name == "netstandard")
                return false;
            return name.StartsWith("Assembly-CSharp") ||
                   name.IndexOf("Granny", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Legacy", StringComparison.OrdinalIgnoreCase) >= 0;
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
            if (!isBool && !IsNumeric(valueType)) return false;

            if ((n.Contains("skin") || n.Contains("outfit") || n.Contains("costume")) && !Toggle("skins")) return false;
            if ((n.Contains("weapon") || n.Contains("gun")) && !Toggle("weapons")) return false;
            bool unlockWord = n.Contains("unlock") || n.Contains("owned") ||
                n.Contains("purchased") || n.Contains("available") || n.Contains("has") ||
                n.Contains("bought") || n.Contains("equipped");
            if ((n.Contains("skin") || n.Contains("weapon") || n.Contains("gun") ||
                 n.Contains("outfit") || n.Contains("costume")) && (unlockWord || isBool))
            { target = 1; return true; }

            if (isBool) return false;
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
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    Type type = assembly.GetType(fullName);
                    if (type != null) return type;
                }
                catch { }
            }
            return null;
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
