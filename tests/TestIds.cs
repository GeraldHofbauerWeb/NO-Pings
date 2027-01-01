using System;
using System.Globalization;

/// <summary>
/// The Steam IDs the tests play with. They come from the environment (NOPINGS_TEST_ID_GERRY, NOPINGS_TEST_ID_SEB), so no
/// real account is in the repo. Without them the tests use made-up IDs from the unassigned top of the Steam ID range.
/// </summary>
internal static class TestIds
{
    public static readonly ulong Gerry = Read("NOPINGS_TEST_ID_GERRY", 76561202255233001);
    public static readonly ulong Seb = Read("NOPINGS_TEST_ID_SEB", 76561202255233002);

    /// <summary>Fills {gerry} and {seb} in a line; attributes like InlineData only take constants.</summary>
    public static string Fill(string line) => line
        .Replace("{gerry}", Gerry.ToString(CultureInfo.InvariantCulture))
        .Replace("{seb}", Seb.ToString(CultureInfo.InvariantCulture));

    private static ulong Read(string name, ulong fallback)
    {
        string value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        if (ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong id) && id != 0) return id;
        throw new InvalidOperationException(name + " is not a Steam ID");
    }
}
