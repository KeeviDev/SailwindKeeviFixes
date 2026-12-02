using System;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// What is remembered of a modded saved object: whether it is a boat, its name, its mod and its boat.
    /// </summary>
    internal sealed class SavedObjectOrigin : IEquatable<SavedObjectOrigin>
    {
        public SavedObjectOrigin(bool isBoat, string name, string mod, int ownerBoat)
        {
            IsBoat = isBoat;
            Name = name;
            Mod = mod;
            OwnerBoat = ownerBoat;
        }

        public bool IsBoat { get; }

        public string Name { get; }

        public string Mod { get; }

        /// <summary>
        /// Gets the save index of the boat the object is part of, such as a mooring line's, or 0 for none.
        /// </summary>
        public int OwnerBoat { get; }

        public bool Equals(SavedObjectOrigin other)
        {
            return other != null && IsBoat == other.IsBoat && Name == other.Name && Mod == other.Mod
                && OwnerBoat == other.OwnerBoat;
        }

        public override bool Equals(object other)
        {
            return Equals(other as SavedObjectOrigin);
        }

        public override int GetHashCode()
        {
            return (Name ?? string.Empty).GetHashCode() ^ OwnerBoat;
        }
    }
}
