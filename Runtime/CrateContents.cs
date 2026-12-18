using System.Collections.Generic;
using System.Linq;
using KeeviFixes.Configuration;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Keeps the items stored in a crate saved, cached and loaded together with that crate while
    /// <see cref="ModConfig.FixItemsFallingOutOfCrates"/> is on.
    /// </summary>
    internal static class CrateContents
    {
        /// <summary>
        /// Gives every stored item in <paramref name="savedItems"/> its crate's save parent and position, and turns the
        /// stored items whose crate has no entry in the list into loose items. A copy left behind, as
        /// <see cref="SaveParents.IsLeftBehind"/> marks it, is neither moved as a stored item nor taken for a crate, and
        /// a stored item whose crate is in the list only as such a copy keeps its crate.
        /// </summary>
        public static void RepairSave(List<SavePrefabData> savedItems)
        {
            if (savedItems == null || !FixGuard.IsOn(ModConfig.FixItemsFallingOutOfCrates))
                return;

            Dictionary<int, SavePrefabData> savedById = IndexByInstanceId(savedItems);
            var leftBehindIds = new HashSet<int>(savedItems
                .Where(saved => saved != null && SaveParents.IsLeftBehind(saved.itemParentObject))
                .Select(saved => saved.instanceId));
            int rejoined = 0;
            int freed = 0;
            foreach (SavePrefabData item in savedItems)
            {
                if (item == null || item.crateId <= 0 || SaveParents.IsLeftBehind(item.itemParentObject))
                    continue;

                SavePrefabData crate;
                if (savedById.TryGetValue(item.crateId, out crate))
                {
                    if (item.itemParentObject != crate.itemParentObject)
                    {
                        JoinCrate(item, crate);
                        rejoined++;
                    }
                }
                else if (!leftBehindIds.Contains(item.crateId))
                {
                    SaveRepair.ReportTakenOutOfCrate(item);
                    item.crateId = 0;
                    freed++;
                }
            }

            if (rejoined > 0 || freed > 0)
            {
                Plugin.Log.LogInfo(string.Format(
                    "Put {0} stored item(s) back with their crate and took {1} out of crates missing from the save.",
                    rejoined,
                    freed));
            }
        }

        /// <summary>
        /// Gives <paramref name="item"/>, stored in <paramref name="crate"/>, the crate's save parent and position while
        /// <see cref="ModConfig.FixItemsFallingOutOfCrates"/> is on.
        /// </summary>
        public static void JoinCrate(SavePrefabData item, SavePrefabData crate)
        {
            if (!FixGuard.IsOn(ModConfig.FixItemsFallingOutOfCrates))
                return;

            item.itemParentObject = crate.itemParentObject;
            item.position = crate.position;
        }

        /// <summary>
        /// Turns the items in <paramref name="cachedItems"/> stored in a crate that is neither loaded, other than as a
        /// copy left behind (see <see cref="SaveParents.IsLeftBehind"/>), nor in any cache into loose items.
        /// </summary>
        public static void FreeItemsOfMissingCrates(BoatLocalItems owner, List<SavePrefabData> cachedItems)
        {
            if (cachedItems == null || !FixGuard.IsOn(ModConfig.FixItemsFallingOutOfCrates))
                return;

            HashSet<int> existing = ExistingInstanceIds();
            List<SavePrefabData> freed = cachedItems
                .Where(item => item != null && item.crateId > 0 && !existing.Contains(item.crateId))
                .ToList();
            if (freed.Count == 0)
                return;

            foreach (SavePrefabData item in freed)
                item.crateId = 0;

            Plugin.Log.LogInfo(string.Format(
                "{0}: took {1} cached item(s) out of crates that no longer exist.",
                owner.name,
                freed.Count));
        }

        /// <summary>Gives every item stored in a loaded crate that crate's save parent.</summary>
        public static void MatchCrateParents()
        {
            if (!FixGuard.IsOn(ModConfig.FixItemsFallingOutOfCrates) || SaveLoadManager.instance == null)
                return;

            foreach (SaveablePrefab saveable in SaveLoadManager.instance.GetCurrentPrefabs())
            {
                if (saveable == null || SaveParents.IsLeftBehind(saveable.GetParentObject()))
                    continue;

                CrateInventory crate = saveable.GetComponent<CrateInventory>();
                if (crate != null)
                    GiveParent(crate.containedItems, saveable.GetParentObject());
            }
        }

        /// <summary>
        /// Gives the items stored in <paramref name="crate"/> whose save parent is still
        /// <paramref name="previousParent"/> the crate's current save parent, when the crate has left that boat or
        /// house for no owner or another one.
        /// </summary>
        public static void FollowCrate(ShipItem crate, int previousParent)
        {
            if (previousParent <= 0 || !FixGuard.IsOn(ModConfig.FixItemsFallingOutOfCrates))
                return;

            CrateInventory inventory = crate.GetComponent<CrateInventory>();
            SaveablePrefab crateSaveable = crate.GetComponent<SaveablePrefab>();
            if (inventory == null || crateSaveable == null)
                return;

            int parent = crateSaveable.GetParentObject();
            if (parent == previousParent || SaveParents.IsLeftBehind(parent))
                return;

            foreach (ShipItem item in inventory.containedItems)
            {
                if (item == null)
                    continue;

                SaveablePrefab saveable = item.GetComponent<SaveablePrefab>();
                if (saveable != null && saveable.GetParentObject() == previousParent)
                    saveable.SetParentObject(parent);
            }
        }

        /// <summary>Returns the save parent of <paramref name="crate"/> if it stores any item, otherwise zero.</summary>
        public static int ParentOfFilledCrate(ShipItem crate)
        {
            CrateInventory inventory = crate.GetComponent<CrateInventory>();
            if (inventory == null || inventory.containedItems.Count == 0)
                return 0;

            SaveablePrefab saveable = crate.GetComponent<SaveablePrefab>();
            return saveable != null ? saveable.GetParentObject() : 0;
        }

        private static void GiveParent(List<ShipItem> storedItems, int parent)
        {
            foreach (ShipItem item in storedItems)
            {
                if (item == null)
                    continue;

                SaveablePrefab saveable = item.GetComponent<SaveablePrefab>();
                if (saveable != null && !SaveParents.IsLeftBehind(saveable.GetParentObject()))
                    saveable.SetParentObject(parent);
            }
        }

        private static Dictionary<int, SavePrefabData> IndexByInstanceId(List<SavePrefabData> savedItems)
        {
            var savedById = new Dictionary<int, SavePrefabData>();
            foreach (SavePrefabData saved in savedItems)
            {
                if (saved != null && !SaveParents.IsLeftBehind(saved.itemParentObject)
                    && !savedById.ContainsKey(saved.instanceId))
                    savedById.Add(saved.instanceId, saved);
            }

            return savedById;
        }

        private static HashSet<int> ExistingInstanceIds()
        {
            var ids = new HashSet<int>();
            foreach (SaveablePrefab saveable in SaveLoadManager.instance.GetCurrentPrefabs())
            {
                if (saveable != null && !SaveParents.IsLeftBehind(saveable.GetParentObject()))
                    ids.Add(saveable.instanceId);
            }

            foreach (SaveableObject owner in SaveLoadManager.instance.GetCurrentObjects())
            {
                List<SavePrefabData> cache = owner != null && owner.localItems != null
                    ? owner.localItems.GetCachedItems()
                    : null;
                if (cache != null)
                    ids.UnionWith(cache.Where(item => item != null).Select(item => item.instanceId));
            }

            return ids;
        }
    }
}
