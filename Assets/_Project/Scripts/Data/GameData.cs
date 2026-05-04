namespace SiegeBreaker.Data
{
    public static class GameData
    {
        public static DataManifest Manifest { get; private set; }

        internal static void SetManifest(DataManifest m) => Manifest = m;
    }
}
