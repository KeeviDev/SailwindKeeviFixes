using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Remembers, in a file under BepInEx/cache, which mod each modded item and saved object came from, so a later
    /// game can name the mod after it is gone.
    /// </summary>
    internal static class ModOrigins
    {
        private const string ItemKind = "item";
        private const string ObjectKind = "object";
        private const string BoatType = "boat";
        private const string OtherType = "other";

        private static readonly string FilePath =
            Path.Combine(Path.Combine(Paths.CachePath, "KeeviFixes"), "mod-origins.tsv");

        private static readonly Dictionary<int, string> ItemMods = new Dictionary<int, string>();
        private static readonly Dictionary<int, SavedObjectOrigin> Objects = new Dictionary<int, SavedObjectOrigin>();
        private static readonly Dictionary<int, string> ObjectCreators = new Dictionary<int, string>();
        private static readonly FieldInfo AnchorBoat = AccessTools.Field(typeof(Anchor), "boatSaveable");

        private static GameObject[] vanillaItems;
        private static PluginIndex plugins;
        private static bool read;
        private static bool broken;

        /// <summary>
        /// Returns the mod the item with prefab index <paramref name="prefabIndex"/> last came from, or null.
        /// </summary>
        public static string ItemMod(int prefabIndex)
        {
            ReadOnce();
            string mod;
            return ItemMods.TryGetValue(prefabIndex, out mod) ? mod : null;
        }

        /// <summary>
        /// Returns what is remembered of the saved object with scene index <paramref name="sceneIndex"/> from an
        /// earlier game, or null when it did not come from a known mod.
        /// </summary>
        public static SavedObjectOrigin Object(int sceneIndex)
        {
            ReadOnce();
            SavedObjectOrigin origin;
            return Objects.TryGetValue(sceneIndex, out origin) ? origin : null;
        }

        /// <summary>Takes <paramref name="directory"/> as the game's own items, before any mod adds to it.</summary>
        public static void RememberGameItems(GameObject[] directory)
        {
            if (vanillaItems == null && directory != null)
                vanillaItems = (GameObject[])directory.Clone();
        }

        /// <summary>Notes the mod that is creating <paramref name="saved"/>, when one is.</summary>
        public static void OnObjectAdded(SaveableObject saved)
        {
            if (broken || saved == null)
                return;

            try
            {
                string mod = Plugins().CallingMod();
                if (mod != null)
                    ObjectCreators[saved.sceneIndex] = mod;
            }
            catch (Exception ex)
            {
                Break(ex);
            }
        }

        /// <summary>
        /// Notes the mod of every modded item and saved object in the game now, and writes the file when that changed
        /// it.
        /// </summary>
        public static void Update()
        {
            if (broken)
                return;

            try
            {
                ReadOnce();
                var assets = new BundleAssets(Plugins());
                var tally = new Tally();
                bool changed = NoteItems(assets, tally) | NoteObjects(assets, tally);
                if (changed)
                    Write();

                Plugin.Log.LogInfo(string.Format(
                    "Found the mod of {0} of {1} modded item(s); {2} of {3} saved object(s) came from a mod; kept in " +
                    "{4}.",
                    tally.KnownItems,
                    tally.Items,
                    tally.KnownObjects,
                    tally.Objects,
                    SaveRepairText.HideUserName(FilePath)));
            }
            catch (Exception ex)
            {
                Break(ex);
            }
        }

        /// <summary>Returns whether <paramref name="saved"/> is a boat, as the save tells boats apart.</summary>
        public static bool IsBoat(SaveableObject saved)
        {
            return saved.GetComponent<SaveableBoatCustomization>() != null;
        }

        /// <summary>
        /// Returns the name players know a boat or another saved object by from the name of its object.
        /// </summary>
        public static string ObjectName(string objectName)
        {
            string name = CleanName(objectName);
            if (name.StartsWith("BOAT ", StringComparison.OrdinalIgnoreCase))
                name = name.Substring(5);

            int number = name.LastIndexOf(" (", StringComparison.Ordinal);
            if (number > 0 && name.EndsWith(")", StringComparison.Ordinal)
                && name.Substring(number + 2, name.Length - number - 3).All(char.IsDigit))
                name = name.Substring(0, number);

            return name.Replace('_', ' ').Trim();
        }

        private static bool NoteItems(BundleAssets assets, Tally tally)
        {
            GameObject[] directory = PrefabsDirectory.instance != null ? PrefabsDirectory.instance.directory : null;
            if (directory == null || vanillaItems == null)
                return false;

            bool changed = false;
            for (int i = 0; i < directory.Length; i++)
            {
                GameObject prefab = directory[i];
                if (prefab == null || (i < vanillaItems.Length && vanillaItems[i] == prefab))
                    continue;

                string mod = assets.ModOf(CleanName(prefab.name)) ?? Plugins().ComponentMod(prefab);
                tally.Items++;
                if (mod != null)
                    tally.KnownItems++;

                string known;
                if (mod == null || (ItemMods.TryGetValue(i, out known) && known == mod))
                    continue;

                ItemMods[i] = mod;
                changed = true;
            }

            return changed;
        }

        private static bool NoteObjects(BundleAssets assets, Tally tally)
        {
            bool changed = false;
            foreach (SaveableObject saved in SaveLoadManager.instance.GetCurrentObjects())
            {
                if (saved == null)
                    continue;

                tally.Objects++;
                string mod;
                if (!ObjectCreators.TryGetValue(saved.sceneIndex, out mod))
                    mod = assets.SceneMod(saved.gameObject.scene.path);

                if (mod == null)
                    continue;

                tally.KnownObjects++;
                var origin = new SavedObjectOrigin(IsBoat(saved), ObjectName(saved.name), mod, OwnerBoat(saved));
                SavedObjectOrigin known;
                if (Objects.TryGetValue(saved.sceneIndex, out known)
                    && (known.Equals(origin) || KeepsOwner(known, origin)))
                    continue;

                Objects[saved.sceneIndex] = origin;
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Returns whether <paramref name="known"/> is the same object as <paramref name="found"/> with the boat it is
        /// part of, where <paramref name="found"/> has none.
        /// </summary>
        private static bool KeepsOwner(SavedObjectOrigin known, SavedObjectOrigin found)
        {
            return found.OwnerBoat == 0 && known.OwnerBoat > 0 && known.IsBoat == found.IsBoat
                && known.Name == found.Name && known.Mod == found.Mod;
        }

        /// <summary>
        /// Returns the scene index of the boat <paramref name="saved"/> is part of, such as the boat a mooring line or
        /// an anchor belongs to, or 0 for none.
        /// </summary>
        private static int OwnerBoat(SaveableObject saved)
        {
            SaveableObject owner = LinkedBoat(saved);
            if (owner == null)
            {
                Transform parent = saved.transform.parent;
                owner = parent != null ? parent.GetComponentInParent<SaveableObject>() : null;
            }

            return owner != null && IsBoat(owner) ? owner.sceneIndex : 0;
        }

        private static SaveableObject LinkedBoat(SaveableObject saved)
        {
            var rope = saved.GetComponent<PickupableBoatMooringRope>();
            Rigidbody boat = rope != null ? rope.GetBoatRigidbody() : null;
            if (boat != null)
                return boat.GetComponentInParent<SaveableObject>();

            var anchor = saved.GetComponent<Anchor>();
            return anchor != null && AnchorBoat != null ? AnchorBoat.GetValue(anchor) as SaveableObject : null;
        }

        /// <summary>Returns <paramref name="name"/> without the suffix Unity gives a copy.</summary>
        private static string CleanName(string name)
        {
            const string copy = "(Clone)";
            while (name.EndsWith(copy, StringComparison.Ordinal))
                name = name.Substring(0, name.Length - copy.Length).TrimEnd();

            return name;
        }

        private static PluginIndex Plugins()
        {
            return plugins ?? (plugins = new PluginIndex());
        }

        private static void ReadOnce()
        {
            if (read || broken)
                return;

            read = true;
            try
            {
                if (!File.Exists(FilePath))
                    return;

                foreach (string line in File.ReadAllLines(FilePath))
                    ReadLine(line.Split('\t'));
            }
            catch (Exception ex)
            {
                Break(ex);
            }
        }

        private static void ReadLine(string[] fields)
        {
            int index;
            if (fields.Length < 3 || !int.TryParse(fields[1], out index))
                return;

            int owner;
            if (fields[0] == ItemKind)
                ItemMods[index] = fields[2];
            else if (fields[0] == ObjectKind && fields.Length >= 6 && int.TryParse(fields[5], out owner))
                Objects[index] = new SavedObjectOrigin(fields[2] == BoatType, fields[3], fields[4], owner);
        }

        private static void Write()
        {
            var text = new StringBuilder();
            text.AppendLine("# Keevi Fixes: the mods that items and saved objects came from");
            text.AppendLine("# item <prefab index> <mod>");
            text.AppendLine("# object <save index> <boat or other> <name> <mod> <save index of its boat, or 0>");
            foreach (KeyValuePair<int, SavedObjectOrigin> saved in Objects.OrderBy(entry => entry.Key))
            {
                text.AppendFormat(
                    "{0}\t{1}\t{2}\t{3}\t{4}\t{5}",
                    ObjectKind,
                    saved.Key,
                    saved.Value.IsBoat ? BoatType : OtherType,
                    Field(saved.Value.Name),
                    Field(saved.Value.Mod),
                    saved.Value.OwnerBoat).AppendLine();
            }

            foreach (KeyValuePair<int, string> item in ItemMods.OrderBy(entry => entry.Key))
                text.AppendFormat("{0}\t{1}\t{2}", ItemKind, item.Key, Field(item.Value)).AppendLine();

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, text.ToString());
            if (File.Exists(FilePath))
                File.Delete(FilePath);

            File.Move(temporary, FilePath);
        }

        private static string Field(string value)
        {
            return value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        }

        private static void Break(Exception error)
        {
            broken = true;
            Plugin.Log.LogError("Could not keep track of which mods items and saved objects came from: " + error);
        }

        /// <summary>
        /// Counts the modded items and the saved objects one update looked at and those whose mod it found.
        /// </summary>
        private sealed class Tally
        {
            public int Items { get; set; }

            public int KnownItems { get; set; }

            public int Objects { get; set; }

            public int KnownObjects { get; set; }
        }

        /// <summary>The loaded plugins, by the assemblies and folders they come from.</summary>
        private sealed class PluginIndex
        {
            private readonly Dictionary<Assembly, string> byAssembly = new Dictionary<Assembly, string>();
            private readonly Dictionary<string, string> byFolder =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            private readonly Assembly own = typeof(ModOrigins).Assembly;
            private Dictionary<string, List<string>> filesByName;

            public PluginIndex()
            {
                string root = Path.GetFullPath(Paths.PluginPath).TrimEnd(Path.DirectorySeparatorChar);
                foreach (PluginInfo info in Chainloader.PluginInfos.Values)
                {
                    if (info == null || info.Metadata == null)
                        continue;

                    string name = info.Metadata.Name;
                    if (info.Instance != null)
                    {
                        Assembly assembly = info.Instance.GetType().Assembly;
                        if (assembly != own && !byAssembly.ContainsKey(assembly))
                            byAssembly[assembly] = name;
                    }

                    string folder = string.IsNullOrEmpty(info.Location)
                        ? null
                        : Path.GetFullPath(Path.GetDirectoryName(info.Location)).TrimEnd(Path.DirectorySeparatorChar);
                    if (folder != null && !string.Equals(folder, root, StringComparison.OrdinalIgnoreCase)
                        && !byFolder.ContainsKey(folder))
                        byFolder[folder] = name;
                }
            }

            /// <summary>Returns the mod whose code called into the current call, or null when none did.</summary>
            public string CallingMod()
            {
                foreach (StackFrame frame in new StackTrace(false).GetFrames() ?? new StackFrame[0])
                {
                    MethodBase method = frame.GetMethod();
                    Assembly assembly = method != null && method.DeclaringType != null
                        ? method.DeclaringType.Assembly
                        : null;
                    string mod;
                    if (assembly != null && byAssembly.TryGetValue(assembly, out mod))
                        return mod;
                }

                return null;
            }

            /// <summary>
            /// Returns the one mod whose scripts are on <paramref name="prefab"/>, or null when there are none or
            /// scripts of several mods.
            /// </summary>
            public string ComponentMod(GameObject prefab)
            {
                string found = null;
                foreach (MonoBehaviour behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    string mod;
                    if (behaviour == null || !byAssembly.TryGetValue(behaviour.GetType().Assembly, out mod))
                        continue;

                    if (found != null && found != mod)
                        return null;

                    found = mod;
                }

                return found;
            }

            /// <summary>
            /// Returns the one mod whose folder holds a file named <paramref name="bundleName"/>, or null when no
            /// mod's folder or several do.
            /// </summary>
            public string FolderModOf(string bundleName)
            {
                if (string.IsNullOrEmpty(bundleName))
                    return null;

                List<string> paths;
                if (!Files().TryGetValue(Path.GetFileName(bundleName).ToLowerInvariant(), out paths))
                    return null;

                var mods = new HashSet<string>();
                foreach (string path in paths)
                {
                    string mod = ModOfFolder(Path.GetDirectoryName(path));
                    if (mod != null)
                        mods.Add(mod);
                }

                return mods.Count == 1 ? mods.First() : null;
            }

            private string ModOfFolder(string folder)
            {
                string root = Path.GetFullPath(Paths.PluginPath).TrimEnd(Path.DirectorySeparatorChar);
                while (!string.IsNullOrEmpty(folder))
                {
                    string full = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
                    if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
                        return null;

                    string mod;
                    if (byFolder.TryGetValue(full, out mod))
                        return mod;

                    folder = Path.GetDirectoryName(full);
                }

                return null;
            }

            private Dictionary<string, List<string>> Files()
            {
                if (filesByName != null)
                    return filesByName;

                filesByName = new Dictionary<string, List<string>>();
                foreach (string path in Directory.GetFiles(Paths.PluginPath, "*", SearchOption.AllDirectories))
                {
                    AddFile(Path.GetFileName(path), path);
                    AddFile(Path.GetFileNameWithoutExtension(path), path);
                }

                return filesByName;
            }

            private void AddFile(string name, string path)
            {
                string key = name.ToLowerInvariant();
                List<string> paths;
                if (!filesByName.TryGetValue(key, out paths))
                    filesByName[key] = paths = new List<string>();

                if (!paths.Contains(path))
                    paths.Add(path);
            }
        }

        /// <summary>The assets and scenes of the loaded asset bundles, by the mod each bundle came with.</summary>
        private sealed class BundleAssets
        {
            private readonly Dictionary<string, string> assets = new Dictionary<string, string>();
            private readonly Dictionary<string, string> scenes =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            public BundleAssets(PluginIndex plugins)
            {
                foreach (AssetBundle bundle in AssetBundle.GetAllLoadedAssetBundles())
                {
                    string mod = bundle != null ? plugins.FolderModOf(bundle.name) : null;
                    if (mod == null)
                        continue;

                    foreach (string asset in bundle.GetAllAssetNames())
                        Add(assets, Path.GetFileNameWithoutExtension(asset).ToLowerInvariant(), mod);

                    foreach (string scene in bundle.GetAllScenePaths())
                        Add(scenes, scene, mod);
                }
            }

            /// <summary>
            /// Returns the one mod whose bundles hold an asset named <paramref name="name"/>, or null.
            /// </summary>
            public string ModOf(string name)
            {
                string mod;
                return assets.TryGetValue(name.ToLowerInvariant(), out mod) ? mod : null;
            }

            /// <summary>Returns the mod whose bundle holds the scene at <paramref name="path"/>, or null.</summary>
            public string SceneMod(string path)
            {
                string mod;
                return !string.IsNullOrEmpty(path) && scenes.TryGetValue(path, out mod) ? mod : null;
            }

            private static void Add(Dictionary<string, string> names, string name, string mod)
            {
                string known;
                if (!names.TryGetValue(name, out known))
                    names[name] = mod;
                else if (known != null && known != mod)
                    names[name] = null;
            }
        }
    }
}
