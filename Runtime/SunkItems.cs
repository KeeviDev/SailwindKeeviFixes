using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>Keeps the copies a sunk boat leaves in the world sunk until the player picks one up.</summary>
    internal static class SunkItems
    {
        private const string HouseTag = "House";

        public static bool IsSunkCopy(ShipItem item)
        {
            SaveablePrefab saveable = item.GetComponent<SaveablePrefab>();
            return saveable != null && saveable.GetParentObject() == SaveParents.Sunk;
        }

        public static void MarkSunk(ShipItem item)
        {
            SaveablePrefab saveable = item.GetComponent<SaveablePrefab>();
            if (saveable != null)
                saveable.SetParentObject(SaveParents.Sunk);
        }

        /// <summary>
        /// Turns the sunk copy <paramref name="item"/>, and the sunk copies stored in it, into items of the boat or
        /// house it is in, or into loose items, keeping the stored ones stored, and takes them out of every boat and
        /// house cache, so that recovery neither destroys them nor brings them back.
        /// </summary>
        public static void Salvage(ShipItem item)
        {
            if (!IsSunkCopy(item))
                return;

            int owner = OwnerIndex(item);
            CrateInventory crate = item.GetComponent<CrateInventory>();
            List<ShipItem> stored = crate != null
                ? crate.containedItems.Where(storedItem => storedItem != null && IsSunkCopy(storedItem)).ToList()
                : new List<ShipItem>();
            List<SaveablePrefab> salvaged = stored
                .Select(storedItem => storedItem.GetComponent<SaveablePrefab>())
                .ToList();
            salvaged.Add(item.GetComponent<SaveablePrefab>());
            foreach (SaveablePrefab saveable in salvaged)
                saveable.SetParentObject(owner);

            foreach (ShipItem storedItem in stored)
                crate.InsertItem(storedItem);

            Plugin.Log.LogInfo(string.Format(
                "{0}: picked up from a sunk boat with {1} item(s) stored in it; took {2} copy(ies) out of caches.",
                item.name,
                stored.Count,
                Uncache(salvaged)));
        }

        private static int OwnerIndex(ShipItem item)
        {
            Transform boat = item.currentActualBoat != null ? item.currentActualBoat.parent : null;
            SaveableObject boatOwner = boat != null ? boat.GetComponent<SaveableObject>() : null;
            if (boatOwner != null && (boatOwner.damage == null || !boatOwner.damage.sunk))
                return boatOwner.sceneIndex;

            Transform parent = item.transform.parent;
            SaveableObject house = parent != null && parent.CompareTag(HouseTag)
                ? parent.GetComponent<SaveableObject>()
                : null;
            return house != null ? house.sceneIndex : SaveParents.Loose;
        }

        private static int Uncache(List<SaveablePrefab> items)
        {
            int removed = 0;
            foreach (SaveableObject owner in SaveLoadManager.instance.GetCurrentObjects())
            {
                List<SavePrefabData> cache = owner != null && owner.localItems != null
                    ? owner.localItems.GetCachedItems()
                    : null;
                if (cache != null)
                    removed += cache.RemoveAll(cached => cached != null && items.Any(item => IsSaveOf(cached, item)));
            }

            return removed;
        }

        private static bool IsSaveOf(SavePrefabData saved, SaveablePrefab item)
        {
            return saved.instanceId == item.instanceId && saved.prefabIndex == item.prefabIndex;
        }
    }
}
