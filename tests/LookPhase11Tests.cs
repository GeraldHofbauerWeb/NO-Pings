using System;
using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 11 (Seb, 2026-12-21): pings like the game's target lock.
public class UnitPingRulesTests
{
    [Theory]
    [InlineData(HoverTarget.EnemyUnit)]
    [InlineData(HoverTarget.FriendlyPlayer)]
    [InlineData(HoverTarget.FriendlyAiUnit)]
    public void AnyUnit_GivesAUnitPing(HoverTarget hover) => Assert.Equal(PingKind.Target, PingRules.KindFor(hover));

    [Fact]
    public void NoHover_AsksForAWingman()
    {
        // Requests go only through ASK on the WING tab now.
        foreach (HoverTarget h in Enum.GetValues(typeof(HoverTarget))) Assert.NotEqual(PingKind.Wingman, PingRules.KindFor(h));
    }

    [Fact]
    public void TheViewer_DecidesFriendOrFoe()
    {
        Assert.Equal(PingLookKind.FriendlyUnit, PingStyle.SideOf(unitKnown: true, sameSideAsViewer: true));
        Assert.Equal(PingLookKind.EnemyUnit, PingStyle.SideOf(true, false));
        Assert.Equal(PingLookKind.UnknownUnit, PingStyle.SideOf(false, true));
        Assert.Equal(PingLookKind.UnknownUnit, PingStyle.SideOf(false, false));
    }
}

public class PingLabelLayoutTests
{
    [Fact]
    public void AGroundPing_NameAbove_RangeBelow_TheRing()
    {
        PingLabelLayout l = PingStyle.Layout(PingKind.Ground, PingLookKind.Ground, "Gerry", null, "4.7nm");
        Assert.Equal(PingLookKind.Ground, l.Kind);
        Assert.Equal("Gerry", l.Top);
        Assert.Equal("4.7nm", l.Bottom);
        Assert.False(l.UnitIcon);
        Assert.Null(l.Frame);
        Assert.Equal(1, l.IconScale);
    }

    [Fact]
    public void AnEnemyUnit_CodeAbove_OrangeFrame_Bigger()
    {
        PingLabelLayout l = PingStyle.Layout(PingKind.Target, PingLookKind.EnemyUnit, "Gerry", "MBT", "2.1nm");
        Assert.Equal("MBT", l.Top);
        Assert.Equal("2.1nm", l.Bottom);
        Assert.True(l.UnitIcon);
        Assert.Equal(PingStyle.EnemyFrame, l.Frame);
        Assert.Equal(PingStyle.UnitIconScale, l.IconScale);
        Assert.True(l.IconScale > 1);
    }

    [Fact]
    public void AFriendlyUnit_TheSameWithABlueFrame()
    {
        PingLabelLayout l = PingStyle.Layout(PingKind.Target, PingLookKind.FriendlyUnit, "Gerry", "SAM R", "");
        Assert.Equal("SAM R", l.Top);
        Assert.Equal("", l.Bottom);
        Assert.Equal(PingStyle.FriendlyFrame, l.Frame);
    }

    [Fact]
    public void AnUnknownUnit_KeepsTheDiamond_WithTheSendersName()
    {
        PingLabelLayout l = PingStyle.Layout(PingKind.Target, PingLookKind.UnknownUnit, "Seb", null, "9km");
        Assert.False(l.UnitIcon);
        Assert.Equal("Seb", l.Top);
        Assert.Equal(PingStyle.EnemyFrame, l.Frame);
        // A unit ping handed the ground side counts as unknown.
        Assert.Equal(PingLookKind.UnknownUnit, PingStyle.Layout(PingKind.Target, PingLookKind.Ground, "Seb", null, "").Kind);
    }

    [Theory]
    [InlineData("MBT", "Type-12", "MBT")]
    [InlineData(" SAM R ", null, "SAM R")]
    [InlineData("", "Type-12", "Type-12")]
    [InlineData("  ", " Boltstrike ", "Boltstrike")]
    [InlineData(null, null, "UNIT")]
    public void TheCode_FallsBackToTheName(string code, string name, string expected) => Assert.Equal(expected, PingStyle.UnitCode(code, name));

    [Fact]
    public void AUnitPingsLabel_TakesThePingColour_AGroundPingsTheSenders()
    {
        // Phase 14 (Seb): enemy pings orange everywhere, friendly teal.
        Assert.Equal(PingStyle.EnemyFrame, PingStyle.LabelColour("#40FFFF", PingStyle.EnemyFrame));
        Assert.Equal("#40FFFF", PingStyle.LabelColour("#40FFFF", null));
    }
}

public class FrameColourTests
{
    private static (double l, double a, double b) Lab(string hex)
    {
        Assert.True(PlayerColours.TryParse(hex, out (byte r, byte g, byte b) c), hex);
        double Lin(byte v)
        {
            double x = v / 255.0;
            return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
        }
        double r = Lin(c.r), g = Lin(c.g), bl = Lin(c.b);
        double X = (r * 0.4124 + g * 0.3576 + bl * 0.1805) / 0.95047, Y = r * 0.2126 + g * 0.7152 + bl * 0.0722,
            Z = (r * 0.0193 + g * 0.1192 + bl * 0.9505) / 1.08883;
        double F(double t) => t > 0.008856 ? Math.Pow(t, 1 / 3.0) : 7.787 * t + 16 / 116.0;
        return (116 * F(Y) - 16, 500 * (F(X) - F(Y)), 200 * (F(Y) - F(Z)));
    }

    private static double DeltaE(string a, string b)
    {
        var x = Lab(a);
        var y = Lab(b);
        return Math.Sqrt((x.l - y.l) * (x.l - y.l) + (x.a - y.a) * (x.a - y.a) + (x.b - y.b) * (x.b - y.b));
    }

    /// <summary>What a player sees next to a framed ping: the game's meaning colours, the wingman cyan, the palette.</summary>
    private static IEnumerable<string> Shown() =>
        PlayerColours.Reserved
            .Concat(new[] { "#FF140A", "#DF6A65", "#FFEB04", "#FFF35A", "#008FFF", WingmanColour.Default, "#80FF83", "#FFB800" })
            .Concat(PlayerColours.Palette);

    [Fact]
    public void TheFrames_AreValidColours()
    {
        Assert.True(PlayerColours.TryParse(PingStyle.EnemyFrame, out _));
        Assert.True(PlayerColours.TryParse(PingStyle.FriendlyFrame, out _));
    }

    [Fact]
    public void TheOrange_KeepsAwayFromWhatIsShown()
    {
        // Phase 15 (Seb's brightest pair): the neon orange comes near two ambers no player sees next to a ping: the
        // Primeva faction orange (a player sees only red and blue sides, decision 31) and the retired fade yellow.
        var ambers = new[] { "#FFB800", "#FFD23F" };
        foreach (string c in Shown().Except(ambers)) Assert.True(DeltaE(PingStyle.EnemyFrame, c) >= 30, "orange vs " + c + ": " + DeltaE(PingStyle.EnemyFrame, c));
        foreach (string c in ambers) Assert.True(DeltaE(PingStyle.EnemyFrame, c) >= 13, "orange vs " + c + ": " + DeltaE(PingStyle.EnemyFrame, c));
    }

    [Fact]
    public void TheTeal_KeepsAwayFromWhatIsShown()
    {
        // Phase 15: the neon teal; the cyans and the palette spring green are the closest (CIE76 24 to 28, Seb accepts).
        foreach (string c in Shown()) Assert.True(DeltaE(PingStyle.FriendlyFrame, c) >= 24, "teal vs " + c + ": " + DeltaE(PingStyle.FriendlyFrame, c));
        // The Boscali spectator violet (the blue's closest before 0.11.0): far from the teal.
        Assert.True(DeltaE(PingStyle.FriendlyFrame, "#A76BFF") >= 20);
    }

    [Fact]
    public void OrangeAndTeal_AreFarApart() => Assert.True(DeltaE(PingStyle.EnemyFrame, PingStyle.FriendlyFrame) >= 80);
}

public class PingVisibilityTests
{
    private const ulong Me = 1, Seb = 2;

    private static Ping P(ulong sender, uint id) => new Ping(sender, id, PingKind.Ground, 0, 0, 0, 0);

    [Fact]
    public void UntickingOwn_Removes_SomeoneElses_Hides_TickingShows()
    {
        Assert.Equal(PingCheck.RemoveOwn, PingVisibility.Click(P(Me, 1), Me, hiddenNow: false));
        Assert.Equal(PingCheck.Hide, PingVisibility.Click(P(Seb, 1), Me, false));
        Assert.Equal(PingCheck.Show, PingVisibility.Click(P(Seb, 1), Me, true));
        // A server marker is someone else's.
        Assert.Equal(PingCheck.Hide, PingVisibility.Click(new Ping(PingRules.ServerSender, 1, PingKind.Ground, 0, 0, 0, 0, PingSource.Objective), Me, false));
        // Without a Steam id of one's own nothing is own.
        Assert.Equal(PingCheck.Hide, PingVisibility.Click(P(0, 1), 0, false));
    }

    [Fact]
    public void AHiddenPing_StaysUntilItGoes()
    {
        var v = new PingVisibility();
        Ping a = P(Seb, 1), b = P(Seb, 2);
        int rev = v.Revision;
        v.Hide(a);
        Assert.True(v.IsHidden(a));
        Assert.False(v.IsHidden(b));
        Assert.True(v.Revision > rev);
        v.Prune(new List<Ping> { a, b });
        Assert.True(v.IsHidden(a));
        v.Prune(new List<Ping> { b });
        Assert.False(v.IsHidden(a));
    }

    [Fact]
    public void ShowAndClear_Unhide()
    {
        var v = new PingVisibility();
        Ping a = P(Seb, 1);
        v.Hide(a);
        v.Show(a);
        Assert.False(v.IsHidden(a));
        v.Hide(a);
        v.Clear();
        Assert.False(v.IsHidden(a));
        Assert.False(v.IsHidden(null));
    }
}

public class NextWaypointTests
{
    private const ulong Me = 1, Seb = 2;

    private static Ping Wp(ulong owner, uint id, int number) =>
        new Ping(owner, id, PingKind.Waypoint, number * 10000, 0, 0, number, PingSource.Player, number, 9144);

    [Fact]
    public void Next_MarksTheCurrentDone_AndMovesOn()
    {
        var route = new RouteState();
        var list = new List<Ping> { Wp(Me, 1, 1), Wp(Me, 2, 2), Wp(Me, 3, 3) };
        Assert.Equal(1u, route.Current(list, Me).Id);
        Assert.Equal(2u, route.NextOf(list, Me).Id);
        Assert.Equal(2u, route.Next(list, Me).Id);
        Assert.True(route.IsDone(list[0]));
        Assert.Equal(2u, route.Current(list, Me).Id);
    }

    [Fact]
    public void Next_AtTheEnd_DoesNothing()
    {
        var route = new RouteState();
        var list = new List<Ping> { Wp(Me, 1, 1), Wp(Me, 2, 2) };
        route.MakeCurrent(list[1]);
        Assert.Null(route.NextOf(list, Me));
        Assert.Null(route.Next(list, Me));
        Assert.False(route.IsDone(list[1]));
        Assert.Equal(2u, route.Current(list, Me).Id);
        Assert.Null(new RouteState().NextOf(new List<Ping>(), Me));
    }

    [Fact]
    public void Next_SkipsDoneAndHidden()
    {
        var route = new RouteState();
        var list = new List<Ping> { Wp(Seb, 1, 1), Wp(Seb, 2, 2), Wp(Seb, 3, 3), Wp(Seb, 4, 4) };
        route.SetVisible(list[1], false);
        route.Advance(list, Seb, list[2].X, 0, 10);
        // WP3 was never current, so it is not done; WP1 is current, WP2 hidden: next is WP3.
        Assert.Equal(1u, route.Current(list, Seb).Id);
        Assert.Equal(3u, route.Next(list, Seb).Id);
        Assert.Equal(4u, route.NextOf(list, Seb).Id);
    }
}

public class HeightTextTests
{
    [Theory]
    [InlineData(null, true, "GRD")]
    [InlineData(9144.0, true, "30k ft")]
    [InlineData(9000.0, false, "9k m")]
    [InlineData(3048.0, false, "3k m")]
    [InlineData(9144.0, false, "9.1k m")]
    [InlineData(3000.0, true, "9.8k ft")]
    [InlineData(500.0, false, "500 m")]
    [InlineData(154.0, false, "150 m")]
    [InlineData(304.8, true, "1k ft")]
    public void EveryRow_TheSameShortStyle(double? metres, bool imperial, string expected) =>
        Assert.Equal(expected, WaypointHeights.ShortText(metres, imperial));
}
