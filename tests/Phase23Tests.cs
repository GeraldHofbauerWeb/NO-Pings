using NOPings.Core;
using Xunit;

// Phase 23 (Seb, 2026-12-21): the wingman map info and the wingman name tags on the HUD.
public class WingmanInfoNameTests
{
    [Fact]
    public void ARepeatedName_IsDroppedOnce()
    {
        Assert.Equal("Gerry3010 [TA-30 Compass]", WingmanInfo.OneName("Gerry3010 [TA-30 Compass]\nGerry3010"));
        // Spaces around the repeat do not keep it.
        Assert.Equal("Gerry3010 [TA-30 Compass]", WingmanInfo.OneName("Gerry3010 [TA-30 Compass]\n Gerry3010 "));
    }

    [Fact]
    public void OtherLines_Stay()
    {
        Assert.Equal("Gerry3010 [TA-30 Compass]\nSPD 450kt\nALT 3000ft",
            WingmanInfo.OneName("Gerry3010 [TA-30 Compass]\nGerry3010\nSPD 450kt\nALT 3000ft"));
        // A second line that is not the name stays.
        Assert.Equal("Seb [FS-20]\nSPD 400kt", WingmanInfo.OneName("Seb [FS-20]\nSPD 400kt"));
    }

    [Fact]
    public void AUnitWithoutAPlayer_IsUnchanged()
    {
        Assert.Equal("FS-20 Vortex", WingmanInfo.OneName("FS-20 Vortex"));
        Assert.Equal("", WingmanInfo.OneName(""));
        Assert.Equal("", WingmanInfo.OneName(null));
    }
}

public class WingmanTagTests
{
    [Fact]
    public void TheTag_IsTheGamesText()
    {
        // AllyInfo.UpdateAllyInfoOnHover: name, "\n", code, "\n\n\n " (the gap for the marker).
        Assert.Equal("Gerry3010\nTA-30\n\n\n ", WingmanTag.Text("Gerry3010", "TA-30"));
        Assert.Equal("TA-30\n\n\n ", WingmanTag.Text(null, "TA-30"));
    }

    [Theory]
    // switch, on screen, locked, jammed, tagged by the game -> shows
    [InlineData(true, true, false, false, false, true)]
    [InlineData(false, true, false, false, false, false)]
    [InlineData(true, false, false, false, false, false)]
    [InlineData(true, true, true, false, false, false)]
    [InlineData(true, true, false, true, false, false)]
    [InlineData(true, true, false, false, true, false)]
    public void TheTag_ShowsWhileOnAndInView_NotForTheOneTheGameTags(bool on, bool onScreen, bool locked, bool jammed, bool tagged, bool shows) =>
        Assert.Equal(shows, WingmanTag.Shows(on, onScreen, locked, jammed, tagged));
}
