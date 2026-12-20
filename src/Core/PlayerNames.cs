namespace NOPings.Core
{
    /// <summary>
    /// A player's name. A dedicated server cannot look Steam names up, so the game's display name there is the
    /// placeholder "Player"; the name the client reported about itself, or the raw Steam name, is better (the same
    /// order as NO-Commander's PlayerNameMath).
    /// </summary>
    public static class PlayerNames
    {
        public const string Placeholder = "Player";

        /// <summary>A name worth showing: not empty and not the placeholder.</summary>
        public static bool IsReal(string name) => !string.IsNullOrWhiteSpace(name) && name.Trim() != Placeholder;

        /// <summary>The first real name of the candidates, else null.</summary>
        public static string Pick(params string[] candidates)
        {
            if (candidates == null) return null;
            foreach (string name in candidates)
                if (IsReal(name)) return name.Trim();
            return null;
        }
    }
}
