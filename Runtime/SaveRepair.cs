using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KeeviFixes.Configuration;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Keeps a save loading when parts of it can't be created, while <see cref="ModConfig.FixFailedLoads"/>
    /// is on.
    /// </summary>
    internal static class SaveRepair
    {
        private const int NoMission = -1;

        private const float LateItemSeconds = 1f;

        private static readonly AccessTools.FieldRef<BoatLocalItems, bool> ItemsLoaded =
            AccessTools.FieldRefAccess<BoatLocalItems, bool>("itemsLoaded");

        private static SaveRepairReport loadReport;

        private static List<SavePrefabData> heldItems = new List<SavePrefabData>();

        private static List<SavePrefabData> heldContents = new List<SavePrefabData>();

        private static bool loadReported;

        private static BoatLocalItems spawningOwner;

        private static SaveRepairReport cacheReport;

        private static Dictionary<int, string> crateNames = new Dictionary<int, string>();

        /// <summary>
        /// Removes from <paramref name="save"/> the objects and items the game can't create and every copy of an item
        /// after the first, not counting the copies left behind that <see cref="SaveParents.IsLeftBehind"/> marks, and
        /// takes goods off missions the save doesn't have. Holds back for <see cref="FinishLoad"/> the items whose item
        /// is missing from the game but whose boat is not, and the items stored in them.
        /// </summary>
        /// <returns>The removals, which later failed item loads of this save add to.</returns>
        public static SaveRepairReport RepairSave(SaveContainer save)
        {
            loadReport = new SaveRepairReport();
            heldItems = new List<SavePrefabData>();
            heldContents = new List<SavePrefabData>();
            crateNames = new Dictionary<int, string>();
            loadReported = false;
            spawningOwner = null;
            cacheReport = null;
            if (!FixGuard.IsOn(ModConfig.FixFailedLoads))
                return loadReport;

            if (save.savedPrefabs != null)
                crateNames = NameCrates(save.savedPrefabs);

            if (save.savedObjects != null)
                RemoveMissingObjects(save.savedObjects);

            if (save.savedPrefabs != null)
            {
                RemoveDuplicates(save.savedPrefabs);
                TakeOffMissingMissions(save.savedPrefabs, save.savedMissions != null ? save.savedMissions.Length : 0);
                HoldOrRemoveUncreatableItems(save.savedPrefabs);
            }

            return loadReport;
        }

        /// <summary>
        /// Waits until the player has been playing the loaded save for <see cref="LateItemSeconds"/>, then loads the
        /// held-back items whose item has appeared in the game since, with the items stored in them, removes the rest,
        /// taking out the items stored in those, and shows <paramref name="report"/> to the player as
        /// <see cref="SaveRepairNotice"/> does.
        /// </summary>
        public static IEnumerator FinishLoad(SaveRepairReport report)
        {
            while (GameState.currentlyLoading || !GameState.playing || GameState.justStarted)
                yield return null;

            yield return new WaitForSecondsRealtime(LateItemSeconds);

            try
            {
                LoadOrRemoveHeldItems();
            }
            catch (Exception ex)
            {
                FixGuard.Stop(ModConfig.FixFailedLoads, ex);
            }

            loadReported = true;
            yield return SaveRepairNotice.Show(report);

            if (FixGuard.IsOn(ModConfig.FixFailedLoads))
                ModOrigins.Update();
        }

        /// <summary>
        /// Destroys the loaded copies left behind (see <see cref="SaveParents.IsLeftBehind"/>) of the items in
        /// <paramref name="cachedItems"/>, and removes from <paramref name="cachedItems"/> the items the game can't create
        /// and the items that are already loaded, counting them and the items of the cache that fail to load into a
        /// report of their own when the save's report was already shown.
        /// </summary>
        public static void RepairCache(BoatLocalItems owner, List<SavePrefabData> cachedItems)
        {
            if (cachedItems == null || !FixGuard.IsOn(ModConfig.FixFailedLoads))
                return;

            spawningOwner = loadReported ? owner : null;
            cacheReport = loadReported ? new SaveRepairReport() : null;

            DestroyLeftBehindCopies(owner, cachedItems);
            var loaded = new HashSet<long>(SaveLoadManager.instance.GetCurrentPrefabs()
                .Where(saveable => saveable != null && saveable.instanceId != 0
                    && !SaveParents.IsLeftBehind(saveable.GetParentObject()))
                .Select(saveable => Identity(saveable.instanceId, saveable.prefabIndex)));
            List<SavePrefabData> uncreatable = Extract(cachedItems, item => item == null || !HasPrefab(item));
            List<SavePrefabData> duplicates =
                Extract(cachedItems, item => item.instanceId != 0 && loaded.Contains(Identity(item)));
            foreach (SavePrefabData item in uncreatable.Where(item => item != null))
                AddRemoved(item);

            if (duplicates.Count == 0)
                return;

            AddDuplicates(duplicates.Count);
            Plugin.Log.LogWarning(string.Format(
                "{0}: skipped {1} cached item(s) already loaded: {2}.",
                owner.name,
                duplicates.Count,
                DescribePrefabs(duplicates)));
        }

        private static void DestroyLeftBehindCopies(BoatLocalItems owner, List<SavePrefabData> cachedItems)
        {
            var cached = new HashSet<long>(cachedItems
                .Where(item => item != null && item.instanceId != 0)
                .Select(item => Identity(item)));
            List<ShipItem> copies = SaveLoadManager.instance.GetCurrentPrefabs()
                .Where(saveable => saveable != null && saveable.instanceId != 0
                    && SaveParents.IsLeftBehind(saveable.GetParentObject())
                    && cached.Contains(Identity(saveable.instanceId, saveable.prefabIndex)))
                .Select(saveable => saveable.GetComponent<ShipItem>())
                .Where(item => item != null)
                .ToList();
            if (copies.Count == 0)
                return;

            foreach (ShipItem copy in copies)
                copy.DestroyItem();

            Plugin.Log.LogInfo(string.Format(
                "{0}: destroyed {1} copy(ies) of its cached items left behind in the world.",
                owner.name,
                copies.Count));
        }

        /// <summary>
        /// Logs what was removed while <paramref name="owner"/> loaded its cached items after the save's report was
        /// shown, and tells the player as <see cref="SaveRepairNotice.ShowLate"/> does.
        /// </summary>
        public static void FinishCache(BoatLocalItems owner)
        {
            if (owner == null || spawningOwner != owner)
                return;

            SaveRepairReport report = cacheReport;
            spawningOwner = null;
            cacheReport = null;
            if (report != null && !report.IsEmpty)
                owner.StartCoroutine(SaveRepairNotice.ShowLate(report, owner.GetComponent<SaveableObject>()));
        }

        /// <summary>
        /// Removes <paramref name="saveable"/> from the game unless it was registered to save before its load threw
        /// <paramref name="error"/>, and logs the error.
        /// </summary>
        public static void OnLoadFailed(SaveablePrefab saveable, SavePrefabData data, Exception error)
        {
            if (SaveLoadManager.instance.GetCurrentPrefabs().Contains(saveable))
            {
                Plugin.Log.LogError(string.Format(
                    "Could not finish loading {0}; it stays in the game: {1}",
                    saveable.name,
                    error));
                return;
            }

            if (data != null)
                AddRemoved(data, true);

            UnityEngine.Object.Destroy(saveable.gameObject);
            Plugin.Log.LogError(string.Format("Could not load {0}; removed it: {1}", saveable.name, error));
        }

        private static void RemoveMissingObjects(List<SaveObjectData> savedObjects)
        {
            List<SaveObjectData> missing = Extract(savedObjects, saved => saved == null || !HasObject(saved.sceneIndex));
            if (missing.Count == 0)
                return;

            if (loadReport == null)
                return;

            foreach (SaveObjectData saved in missing.Where(saved => saved != null))
            {
                SavedObjectOrigin origin = ModOrigins.Object(saved.sceneIndex);
                if (saved.customization != null)
                    loadReport.AddBoat(new RemovedBoat(saved.sceneIndex, saved.position, saved.extraSetting, origin));
                else
                    loadReport.AddObject(new RemovedObject(saved.sceneIndex, saved.position, origin));
            }
        }

        private static void HoldOrRemoveUncreatableItems(List<SavePrefabData> savedItems)
        {
            List<SavePrefabData> uncreatable = Extract(savedItems, item => item == null || !CanCreate(item));
            heldItems = Extract(uncreatable, item => item != null && HasPlace(item));
            foreach (SavePrefabData item in uncreatable.Where(item => item != null))
                AddRemoved(item);

            HashSet<int> heldIds = InstanceIds(heldItems);
            heldContents = heldIds.Count > 0
                ? Extract(savedItems, item => item != null && item.crateId > 0 && heldIds.Contains(item.crateId))
                : new List<SavePrefabData>();
        }

        private static void LoadOrRemoveHeldItems()
        {
            List<SavePrefabData> held = heldItems;
            List<SavePrefabData> contents = heldContents;
            heldItems = new List<SavePrefabData>();
            heldContents = new List<SavePrefabData>();
            List<SavePrefabData> missing = Extract(held, item => !CanCreate(item));
            HashSet<int> removedCrates = InstanceIds(missing);
            var loadedCrates = new Dictionary<int, SavePrefabData>();
            foreach (SavePrefabData item in held.Where(item => item.instanceId != 0 && !IsLeftBehind(item)))
                loadedCrates[item.instanceId] = item;

            foreach (SavePrefabData item in held.Concat(contents))
            {
                if (!IsLeftBehind(item))
                    RejoinHeldCrate(item, removedCrates, loadedCrates);

                LoadLate(item);
            }

            List<SavePrefabData> loadedItems = held.Where(item => !IsLeftBehind(item)).ToList();
            if (loadedItems.Count > 0)
            {
                Plugin.Log.LogInfo(string.Format(
                    "Loaded {0} saved item(s) whose item appeared after the save loaded: {1}.",
                    loadedItems.Count,
                    DescribePrefabs(loadedItems)));
            }

            foreach (SavePrefabData item in missing)
                AddRemoved(item);
        }

        /// <summary>
        /// Takes <paramref name="item"/> out of its crate when the crate is in <paramref name="removedCrates"/>, or gives
        /// it the save parent and position of its crate in <paramref name="loadedCrates"/>.
        /// </summary>
        private static void RejoinHeldCrate(
            SavePrefabData item,
            HashSet<int> removedCrates,
            Dictionary<int, SavePrefabData> loadedCrates)
        {
            SavePrefabData crate;
            if (item.crateId > 0 && removedCrates.Contains(item.crateId))
            {
                ReportTakenOutOfCrate(item);
                item.crateId = 0;
            }
            else if (item.crateId > 0 && loadedCrates.TryGetValue(item.crateId, out crate))
            {
                CrateContents.JoinCrate(item, crate);
            }
        }

        private static HashSet<int> InstanceIds(IEnumerable<SavePrefabData> items)
        {
            return new HashSet<int>(items.Where(item => item.instanceId != 0).Select(item => item.instanceId));
        }

        private static void LoadLate(SavePrefabData item)
        {
            if (item.itemParentObject > 0 && CacheLate(item))
                return;

            GameObject prefab = PrefabsDirectory.instance.directory[item.prefabIndex];
            UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity)
                .GetComponent<SaveablePrefab>()
                .Load(item);
        }

        /// <summary>
        /// Adds <paramref name="item"/> to the cache of its boat or house while that cache is still to be spawned, as
        /// it is until the owner first comes into range and while a boat lies sunk, and keeps a sunk boat's cache from
        /// spawning until the boat is recovered.
        /// </summary>
        /// <returns>Whether the item was added to the cache.</returns>
        private static bool CacheLate(SavePrefabData item)
        {
            SaveableObject owner = SaveLoadManager.instance.GetObject(item.itemParentObject);
            bool sunk = owner.damage != null && owner.damage.sunk;
            if (!sunk && ItemsLoaded(owner.localItems))
                return false;

            owner.localItems.AddCachedItemFromSaveData(item);
            if (sunk)
                owner.localItems.SetItemsLoaded(true);

            return true;
        }

        private static void RemoveDuplicates(List<SavePrefabData> savedItems)
        {
            var seen = new HashSet<long>();
            List<SavePrefabData> duplicates = Extract(
                savedItems,
                item => item.instanceId != 0 && !IsLeftBehind(item) && !seen.Add(Identity(item)));
            if (duplicates.Count == 0)
                return;

            AddDuplicates(duplicates.Count);
            Plugin.Log.LogWarning(string.Format(
                "Removed {0} duplicated saved item(s): {1}.",
                duplicates.Count,
                DescribePrefabs(duplicates)));
        }

        private static void TakeOffMissingMissions(List<SavePrefabData> savedItems, int missionCount)
        {
            List<SavePrefabData> goods = savedItems.Where(item => item.itemMissionIndex >= missionCount).ToList();
            if (goods.Count == 0)
                return;

            foreach (SavePrefabData good in goods)
                good.itemMissionIndex = NoMission;

            Plugin.Log.LogWarning(string.Format(
                "Took {0} saved good(s) off missions missing from the save: {1}.",
                goods.Count,
                DescribePrefabs(goods)));
        }

        private static bool IsLeftBehind(SavePrefabData item)
        {
            return SaveParents.IsLeftBehind(item.itemParentObject);
        }

        private static bool CanCreate(SavePrefabData item)
        {
            return HasPrefab(item.prefabIndex) && HasPlace(item);
        }

        private static bool HasPlace(SavePrefabData item)
        {
            return item.itemParentObject <= 0 || HasLocalItems(item.itemParentObject);
        }

        private static bool HasPrefab(SavePrefabData item)
        {
            return HasPrefab(item.prefabIndex);
        }

        private static bool HasPrefab(int prefabIndex)
        {
            GameObject[] prefabs = PrefabsDirectory.instance.directory;
            return prefabIndex >= 0 && prefabIndex < prefabs.Length && prefabs[prefabIndex] != null;
        }

        private static bool HasObject(int sceneIndex)
        {
            SaveableObject[] objects = SaveLoadManager.instance.GetCurrentObjects();
            return sceneIndex >= 0 && sceneIndex < objects.Length && objects[sceneIndex] != null;
        }

        private static bool HasLocalItems(int sceneIndex)
        {
            return HasObject(sceneIndex) && SaveLoadManager.instance.GetObject(sceneIndex).localItems != null;
        }

        private static List<T> Extract<T>(List<T> entries, Func<T, bool> match)
        {
            var extracted = new List<T>();
            var kept = new List<T>(entries.Count);
            foreach (T entry in entries)
                (match(entry) ? extracted : kept).Add(entry);

            if (extracted.Count > 0)
            {
                entries.Clear();
                entries.AddRange(kept);
            }

            return extracted;
        }

        /// <summary>Adds <paramref name="count"/> repaired markets to the notice of the save being loaded.</summary>
        public static void ReportRepairedMarkets(int count)
        {
            if (loadReport != null)
                loadReport.Markets += count;
        }

        /// <summary>
        /// Adds <paramref name="item"/>, stored in a crate missing from the save being loaded, to the items of its
        /// report taken out of crates.
        /// </summary>
        public static void ReportTakenOutOfCrate(SavePrefabData item)
        {
            if (loadReport == null)
                return;

            string crate;
            if (!crateNames.TryGetValue(item.crateId, out crate))
                crate = "crate missing from the save";

            loadReport.TakenOut.Add(Describe(item, crate, false));
        }

        private static void AddRemoved(SavePrefabData item, bool loadFailed = false)
        {
            if (IsLeftBehind(item))
                return;

            string crate;
            if (item.crateId <= 0 || !crateNames.TryGetValue(item.crateId, out crate))
                crate = null;

            AddRemoved(Describe(item, crate, loadFailed));
        }

        private static SavedItem Describe(SavePrefabData item, string crate, bool loadFailed)
        {
            string name = SavePlaces.ItemName(item.prefabIndex);
            return new SavedItem(
                item.prefabIndex,
                name,
                ModOrigins.ItemMod(item.prefabIndex),
                PlaceOf(item),
                item.itemParentObject,
                item.position,
                crate,
                loadFailed);
        }

        private static SavedItemPlace PlaceOf(SavePrefabData item)
        {
            if (item.inventorySlot > -1)
                return SavedItemPlace.Inventory;

            return item.itemParentObject > 0 ? SavedItemPlace.Object : SavedItemPlace.World;
        }

        private static void AddRemoved(SavedItem item)
        {
            SaveRepairReport report = Unshown();
            if (report != null)
                report.AddItem(item);
        }

        private static void AddDuplicates(int count)
        {
            SaveRepairReport report = Unshown();
            if (report != null)
                report.Duplicates += count;
        }

        /// <summary>
        /// Returns the report of the cache being loaded, or of the save while it is not shown yet, or null for none.
        /// </summary>
        private static SaveRepairReport Unshown()
        {
            if (spawningOwner != null)
                return cacheReport;

            return loadReported ? null : loadReport;
        }

        /// <summary>
        /// Returns the names of the crates the items of <paramref name="savedItems"/> are stored in, by the crate's
        /// instance id, naming a crate the game no longer has by its prefab index and mod.
        /// </summary>
        private static Dictionary<int, string> NameCrates(List<SavePrefabData> savedItems)
        {
            var prefabsById = new Dictionary<int, int>();
            foreach (SavePrefabData item in savedItems)
            {
                if (item != null && item.instanceId != 0 && !prefabsById.ContainsKey(item.instanceId))
                    prefabsById[item.instanceId] = item.prefabIndex;
            }

            var names = new Dictionary<int, string>();
            foreach (SavePrefabData item in savedItems)
            {
                int crate;
                if (item == null || item.crateId <= 0 || names.ContainsKey(item.crateId)
                    || !prefabsById.TryGetValue(item.crateId, out crate))
                    continue;

                names[item.crateId] = SavePlaces.ItemName(crate) ?? RemovedCrateName(crate);
            }

            return names;
        }

        private static string RemovedCrateName(int prefabIndex)
        {
            string mod = ModOrigins.ItemMod(prefabIndex);
            return mod != null
                ? string.Format("removed item #{0} from {1}", prefabIndex, mod)
                : string.Format("removed item #{0}", prefabIndex);
        }

        private static long Identity(SavePrefabData item)
        {
            return Identity(item.instanceId, item.prefabIndex);
        }

        private static long Identity(int instanceId, int prefabIndex)
        {
            return ((long)instanceId << 32) | (uint)prefabIndex;
        }

        private static string DescribePrefabs(IEnumerable<SavePrefabData> items)
        {
            return string.Join(", ", items.Where(item => item != null)
                .GroupBy(item => item.prefabIndex)
                .Select(group => group.Count() == 1
                    ? DescribePrefab(group.Key)
                    : string.Format("{0} x{1}", DescribePrefab(group.Key), group.Count()))
                .ToArray());
        }

        private static string DescribePrefab(int prefabIndex)
        {
            string name = SavePlaces.ItemName(prefabIndex);
            return name != null ? string.Format("{0} (prefab {1})", name, prefabIndex) : "prefab " + prefabIndex;
        }
    }
}
