using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>A saved object other than a boat that Keevi Fixes removed from a save while it loaded.</summary>
    internal sealed class RemovedObject
    {
        public RemovedObject(int saveIndex, Vector3 position, SavedObjectOrigin origin)
        {
            SaveIndex = saveIndex;
            Position = position;
            Origin = origin;
        }

        public int SaveIndex { get; }

        /// <summary>Gets the object's position as the save stores it.</summary>
        public Vector3 Position { get; }

        /// <summary>Gets what is remembered of the object from an earlier game, or null when nothing is.</summary>
        public SavedObjectOrigin Origin { get; }
    }
}
