using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>Lists what Keevi Fixes removed from or repaired in a save while it loaded.</summary>
    internal sealed class SaveRepairReport
    {
        private const int PartIndexSpan = 9;
        private const float PartDistance = 100f;

        private readonly List<RemovedBoat> boats = new List<RemovedBoat>();
        private readonly List<SavedItem> items = new List<SavedItem>();
        private readonly List<RemovedObject> objects = new List<RemovedObject>();
        private readonly List<SavedItem> takenOut = new List<SavedItem>();

        /// <summary>Gets the removed boats, each with the items removed along with it.</summary>
        public IList<RemovedBoat> Boats
        {
            get { return boats; }
        }

        /// <summary>Gets the removed items that were not aboard a removed boat.</summary>
        public IList<SavedItem> Items
        {
            get { return items; }
        }

        /// <summary>Gets the removed saved objects that are not boats.</summary>
        public IList<RemovedObject> Objects
        {
            get { return objects; }
        }

        /// <summary>Gets the items taken out of crates missing from the save, left where their crate was.</summary>
        public IList<SavedItem> TakenOut
        {
            get { return takenOut; }
        }

        /// <summary>Gets the removed saved objects that are not part of a removed boat.</summary>
        public IEnumerable<RemovedObject> LooseObjects
        {
            get { return objects.Where(removed => OwnerOf(removed) == null); }
        }

        public int Duplicates { get; set; }

        public int Markets { get; set; }

        /// <summary>Gets whether a boat, an item or a saved object was removed for good.</summary>
        public bool HasLosses
        {
            get { return boats.Count > 0 || items.Count > 0 || objects.Count > 0; }
        }

        /// <summary>Gets whether the report has anything to tell the player.</summary>
        public bool HasSummary
        {
            get { return HasLosses || Duplicates > 0 || Markets > 0; }
        }

        public bool IsEmpty
        {
            get { return !HasSummary && takenOut.Count == 0; }
        }

        public void AddBoat(RemovedBoat boat)
        {
            boats.Add(boat);
        }

        public void AddObject(RemovedObject removed)
        {
            objects.Add(removed);
        }

        /// <summary>
        /// Adds <paramref name="item"/> to the removed boat it was aboard, or to the other removed items.
        /// </summary>
        public void AddItem(SavedItem item)
        {
            RemovedBoat boat = item.ParentObject > 0
                ? boats.FirstOrDefault(removed => removed.SaveIndex == item.ParentObject)
                : null;
            (boat != null ? boat.Items : items).Add(item);
        }

        /// <summary>
        /// Returns the removed boat <paramref name="removed"/> is part of, such as one of its mooring lines, or null
        /// for none. An object other than a boat with no boat remembered is taken for part of the removed boat whose
        /// save index is at most nine below its own, or else of the nearest removed boat within 100 m.
        /// </summary>
        public RemovedBoat OwnerOf(RemovedObject removed)
        {
            if (removed.Origin != null && removed.Origin.OwnerBoat > 0)
                return boats.FirstOrDefault(boat => boat.SaveIndex == removed.Origin.OwnerBoat);

            if (removed.Origin != null && removed.Origin.IsBoat)
                return null;

            RemovedBoat byIndex = boats
                .Where(boat => removed.SaveIndex > boat.SaveIndex
                    && removed.SaveIndex <= boat.SaveIndex + PartIndexSpan)
                .OrderByDescending(boat => boat.SaveIndex)
                .FirstOrDefault();
            if (byIndex != null)
                return byIndex;

            return boats.Where(boat => Apart(boat.Position, removed.Position) <= PartDistance)
                .OrderBy(boat => Apart(boat.Position, removed.Position))
                .FirstOrDefault();
        }

        private static float Apart(Vector3 a, Vector3 b)
        {
            return new Vector2(a.x - b.x, a.z - b.z).magnitude;
        }
    }
}
