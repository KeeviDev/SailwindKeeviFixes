using System.Collections.Generic;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>A boat Keevi Fixes removed from a save while it loaded, with the items removed along with it.</summary>
    internal sealed class RemovedBoat
    {
        public RemovedBoat(int saveIndex, Vector3 position, bool owned, SavedObjectOrigin origin)
        {
            SaveIndex = saveIndex;
            Position = position;
            Owned = owned;
            Name = origin != null ? origin.Name : null;
            Mod = origin != null ? origin.Mod : null;
        }

        public int SaveIndex { get; }

        /// <summary>Gets the boat's position as the save stores it.</summary>
        public Vector3 Position { get; }

        /// <summary>Gets whether the player had bought the boat.</summary>
        public bool Owned { get; }

        /// <summary>Gets the boat's name as remembered from an earlier game, or null when it is not known.</summary>
        public string Name { get; }

        /// <summary>
        /// Gets the mod the boat came from as remembered from an earlier game, or null when not known.
        /// </summary>
        public string Mod { get; }

        public List<SavedItem> Items { get; } = new List<SavedItem>();
    }
}
