using NOPings.Core;
using Xunit;

public class PlayerNamesTests
{
    [Fact]
    public void ThePlaceholder_IsNoRealName()
    {
        Assert.False(PlayerNames.IsReal("Player"));
        Assert.False(PlayerNames.IsReal(" Player "));
        Assert.False(PlayerNames.IsReal(""));
        Assert.False(PlayerNames.IsReal(null));
        Assert.True(PlayerNames.IsReal("Gerry3010"));
    }

    [Fact]
    public void OnADedicatedServer_TheReportedNameWins()
    {
        // The server's sanitized name is the placeholder; the client reported its own Steam name.
        Assert.Equal("Gerry3010", PlayerNames.Pick("Player", "Gerry3010", "Player"));
        Assert.Equal("Seb", PlayerNames.Pick("", null, " Seb "));
        Assert.Null(PlayerNames.Pick("Player", "", null));
        Assert.Null(PlayerNames.Pick(null));
    }
}
