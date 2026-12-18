namespace KeeviFixes.Runtime
{
    /// <summary>Tells apart the save parents the game gives items.</summary>
    internal static class SaveParents
    {
        public const int Loose = -1;

        public const int Sunk = -3;

        /// <summary>
        /// Returns whether <paramref name="parent"/> marks a copy left behind: an item the game destroys because its
        /// boat or house cached it or because it sank with its boat.
        /// </summary>
        public static bool IsLeftBehind(int parent)
        {
            return parent < Loose;
        }
    }
}
