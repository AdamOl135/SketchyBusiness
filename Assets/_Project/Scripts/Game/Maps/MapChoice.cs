namespace Scrubble.Game
{
    /// <summary>
    /// The host's map setting: an index into the <see cref="MapCatalog"/>, or <see cref="Random"/>. Index 0 is the default,
    /// so preferences saved before maps existed load as the first map.
    /// </summary>
    public static class MapChoice
    {
        public const int Random = -1;

        /// <summary>A valid choice for a catalog of <paramref name="count"/> maps (anything out of range falls back to the first map).</summary>
        public static int Clamp(int choice, int count)
        {
            if (count <= 1)
                return 0;
            if (choice == Random)
                return Random;
            return choice < 0 || choice >= count ? 0 : choice;
        }

        /// <summary>The next choice when the host presses the map button: each map in turn, then Random (only with several maps).</summary>
        public static int Next(int choice, int count)
        {
            if (count <= 1)
                return 0;
            choice = Clamp(choice, count);
            if (choice == Random)
                return 0;
            return choice + 1 >= count ? Random : choice + 1;
        }

        /// <summary>The map that is actually loaded for <paramref name="choice"/>; Random picks one of the <paramref name="count"/> maps.</summary>
        public static int Resolve(int choice, int count, System.Random random)
        {
            if (count <= 1)
                return 0;
            return choice == Random ? random.Next(count) : Clamp(choice, count);
        }
    }
}
