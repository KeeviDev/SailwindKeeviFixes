using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>Where an item was when the game saved it.</summary>
    internal enum SavedItemPlace
    {
        /// <summary>In the player's inventory.</summary>
        Inventory,

        /// <summary>In a boat or a house.</summary>
        Object,

        /// <summary>Loose in the world.</summary>
        World,
    }

    /// <summary>
    /// An item of a save that Keevi Fixes removed, or took out of a crate missing from the save, while it loaded.
    /// </summary>
    internal sealed class SavedItem
    {
        public SavedItem(
            int prefabIndex,
            string name,
            string mod,
            SavedItemPlace place,
            int parentObject,
            Vector3 position,
            string crate,
            bool loadFailed)
        {
            PrefabIndex = prefabIndex;
            Name = name;
            Mod = mod;
            Place = place;
            ParentObject = parentObject;
            Position = position;
            Crate = crate;
            LoadFailed = loadFailed;
        }

        public int PrefabIndex { get; }

        /// <summary>Gets the item's name in the game, or null when the game no longer has the item.</summary>
        public string Name { get; }

        /// <summary>Gets the mod the item last came from, as remembered, or null when it is not known.</summary>
        public string Mod { get; }

        public SavedItemPlace Place { get; }

        /// <summary>Gets the scene index of the boat or house the item was in, or 0 or less for none.</summary>
        public int ParentObject { get; }

        /// <summary>Gets the item's position as the save stores it, which is in the world for a loose item.</summary>
        public Vector3 Position { get; }

        /// <summary>
        /// Gets the crate the item was stored in, such as "crate of tobacco" or "removed item #471 from Kemy's
        /// Furniture", or null when it was in none.
        /// </summary>
        public string Crate { get; }

        /// <summary>Gets whether the game has the item but loading it threw an error.</summary>
        public bool LoadFailed { get; }
    }
}
