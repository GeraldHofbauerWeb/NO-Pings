using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

public class BindingListTests
{
    private static readonly string[] Keys = { "P", "F5" };
    private static bool IsKey(string k) => Keys.Contains(k);

    [Fact]
    public void TheNewPingDefault_IsTwoBindings()
    {
        List<Binding> list = Binding.ParseList("Alt+Select, Alt+Mouse0", IsKey);
        Assert.Equal(2, list.Count);
        Assert.Equal(TriggerKind.GameAction, list[0].Kind);
        Assert.Equal(TriggerKind.Mouse, list[1].Kind);
        Assert.Equal(0, list[1].MouseButton);
        Assert.All(list, b => Assert.Equal(Modifiers.Alt, b.Modifiers));
    }

    [Fact]
    public void ASingleBinding_IsAListOfOne() => Assert.Single(Binding.ParseList("Alt+Cancel:hold", IsKey));

    [Fact]
    public void HoldStaysPerEntry()
    {
        List<Binding> list = Binding.ParseList("Alt+Cancel:hold, Ctrl+P", IsKey);
        Assert.True(list[0].Hold);
        Assert.False(list[1].Hold);
    }

    [Fact]
    public void InvalidEntries_AreReportedAndTheRestCounts()
    {
        var invalid = new List<string>();
        List<Binding> list = Binding.ParseList("Meta+Select, Alt+Select,  , Alt+", IsKey, invalid);
        Assert.Single(list);
        Assert.Equal(new[] { "Meta+Select", "Alt+" }, invalid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(",,")]
    [InlineData(null)]
    public void Empty_IsNoBinding(string text) => Assert.Empty(Binding.ParseList(text, IsKey));

    [Fact]
    public void TwoBindingsOfOneAction_MakeTwoGroups()
    {
        var pairs = Binding.ParseList("Alt+Select, Alt+Mouse0", IsKey).Select(b => new KeyValuePair<PingAction, Binding>(PingAction.Ping, b))
            .Concat(new[] { new KeyValuePair<PingAction, Binding>(PingAction.UnpingLast, Binding.Parse("Alt+Cancel", IsKey)) });
        var warnings = new List<string>();
        List<BindingGroup> groups = BindingSet.Build(pairs, warnings);
        Assert.Empty(warnings);
        Assert.Equal(3, groups.Count);
        Assert.Equal(2, groups.Count(g => g.ShortAction == PingAction.Ping));
    }

    [Fact]
    public void TheSameBindingTwice_Warns()
    {
        var pairs = Binding.ParseList("Alt+Select, alt+select", IsKey).Select(b => new KeyValuePair<PingAction, Binding>(PingAction.Ping, b));
        var warnings = new List<string>();
        Assert.Single(BindingSet.Build(pairs, warnings));
        Assert.Single(warnings);
    }
}

public class BindingContextTests
{
    private static Binding B(string text) => Binding.Parse(text, k => k == "P");

    [Theory]
    [InlineData("Alt+Mouse0", true, false)]
    [InlineData("Alt+Mouse1", true, false)]
    [InlineData("Alt+Mouse4", true, true)]
    [InlineData("Alt+Select", true, true)]
    [InlineData("Alt+Cancel:hold", true, true)]
    [InlineData("Ctrl+P", true, true)]
    public void LeftAndRightMouse_AreMapOnly(string text, bool map, bool cockpit)
    {
        Binding b = B(text);
        Assert.Equal(map, b.WorksIn(InputContext.Map));
        Assert.Equal(cockpit, b.WorksIn(InputContext.Cockpit));
        Assert.False(b.WorksIn(InputContext.None));
    }
}

public class InputGateTests
{
    private static InputState Map() => new InputState { MapMaximized = true, HasMap = true, CursorInMap = true, CursorOnMapUi = true };
    private static InputState Cockpit() => new InputState { Flying = true, FlightControls = true };

    [Fact]
    public void TheOpenMap_IsTheMapContext()
    {
        Assert.Equal(InputContext.Map, InputGate.Resolve(Map(), out string block));
        Assert.Null(block);
    }

    [Fact]
    public void FlyingWithTheMapClosed_IsTheCockpitContext() => Assert.Equal(InputContext.Cockpit, InputGate.Resolve(Cockpit(), out _));

    [Fact]
    public void TheOpenMap_WinsOverFlying()
    {
        InputState s = Map();
        s.Flying = s.FlightControls = true;
        Assert.Equal(InputContext.Map, InputGate.Resolve(s, out _));
    }

    [Fact]
    public void OnTheOpenMap_TheCursorMustBeOnTheMap()
    {
        InputState s = Map();
        s.Flying = s.FlightControls = true;
        s.CursorOnMapUi = false;
        Assert.Equal(InputContext.None, InputGate.Resolve(s, out string block));
        Assert.Equal("map: cursor over a panel above the map", block);
        s.CursorInMap = false;
        InputGate.Resolve(s, out block);
        Assert.Equal("map: cursor outside the map", block);
        s.HasMap = false;
        InputGate.Resolve(s, out block);
        Assert.Equal("map: no map", block);
    }

    [Fact]
    public void TheCockpit_NeedsAnAircraftAndFlightControls()
    {
        InputState s = Cockpit();
        s.FlightControls = false;
        Assert.Equal(InputContext.None, InputGate.Resolve(s, out string block));
        Assert.StartsWith("cockpit: flight controls off", block);
        s.Flying = false;
        InputGate.Resolve(s, out block);
        Assert.StartsWith("cockpit: map closed and not flying", block);
    }

    [Fact]
    public void TypingChatAndMenu_BlockBoth()
    {
        foreach (InputState start in new[] { Map(), Cockpit() })
        {
            InputState s = start;
            s.Typing = true;
            Assert.Equal(InputContext.None, InputGate.Resolve(s, out string block));
            Assert.Equal("typing in a text field", block);
            s = start;
            s.ChatOpen = true;
            InputGate.Resolve(s, out block);
            Assert.Equal("chat open", block);
            s = start;
            s.MenuOpen = true;
            InputGate.Resolve(s, out block);
            Assert.Equal("game menu open", block);
        }
    }
}

public class CockpitPickRulesTests
{
    private static PickCandidate<string> C(string name, double x, double y, double priority) =>
        new PickCandidate<string> { Item = name, ScreenX = x, ScreenY = y, Priority = priority };

    [Fact]
    public void InRange_IsStrictlyWithin100Pixels()
    {
        Assert.True(CockpitPickRules.InRange(0, 0, 99.9, 0));
        Assert.False(CockpitPickRules.InRange(0, 0, 100, 0));
        Assert.True(CockpitPickRules.InRange(0, 0, 70, 70));
        Assert.False(CockpitPickRules.InRange(0, 0, 71, 71));
    }

    [Fact]
    public void TheHighestPriorityInRange_Wins()
    {
        Assert.True(CockpitPickRules.TryBest(new[] { C("near", 10, 0, 1), C("better", 50, 0, 5), C("outside", 500, 0, 99) }, 0, 0, out string best));
        Assert.Equal("better", best);
    }

    [Fact]
    public void NothingInRange_IsNoPick()
    {
        Assert.False(CockpitPickRules.TryBest(new[] { C("far", 300, 300, 1) }, 0, 0, out string best));
        Assert.Null(best);
        Assert.False(CockpitPickRules.TryBest(new PickCandidate<string>[0], 0, 0, out _));
    }

    [Fact]
    public void Ties_KeepTheFirst()
    {
        CockpitPickRules.TryBest(new[] { C("a", 1, 0, 2), C("b", 2, 0, 2) }, 0, 0, out string best);
        Assert.Equal("a", best);
    }

    [Fact]
    public void APing_SnapsOnlyCloseToTheAimPoint()
    {
        // Seb's bug 2: 2 % of the screen height, at least 12 px.
        Assert.Equal(28.8, CockpitPickRules.PingSnapRadius(1440), 6);
        Assert.Equal(21.6, CockpitPickRules.PingSnapRadius(1080), 6);
        Assert.Equal(12, CockpitPickRules.PingSnapRadius(400));
        double r = CockpitPickRules.PingSnapRadius(1440);
        // A unit 50 px off the aim point is a target for the game's Target Select, but the ping goes to the ground.
        Assert.True(CockpitPickRules.TryBest(new[] { C("unit", 50, 0, 1) }, 0, 0, out string _));
        Assert.False(CockpitPickRules.TryBest(new[] { C("unit", 50, 0, 1) }, 0, 0, out string _, r));
        Assert.True(CockpitPickRules.TryBest(new[] { C("unit", 20, 0, 1) }, 0, 0, out string hit, r));
        Assert.Equal("unit", hit);
    }

    [Fact]
    public void FallbackPriority_PrefersCloseOnScreenAndInTheWorld()
    {
        double nearBoth = CockpitPickRules.FallbackPriority(1000, 25);
        double farOnScreen = CockpitPickRules.FallbackPriority(1000, 2500);
        double farInWorld = CockpitPickRules.FallbackPriority(10000, 25);
        Assert.True(nearBoth > farOnScreen);
        Assert.True(nearBoth > farInWorld);
        Assert.Equal(0.1, CockpitPickRules.FallbackPriority(0, 0), 9);
    }

    [Fact]
    public void GroundDistance_TakesTheTerrainHit()
    {
        Assert.Equal(5000, CockpitPickRules.GroundDistance(5000, 1000, -0.1, 0));
    }

    [Fact]
    public void GroundDistance_OverTheSea_StopsAtTheSurface()
    {
        // From 1000 m, looking down at 0.1 per metre: the sea surface is 10 km away, the sea floor further.
        Assert.Equal(10000, CockpitPickRules.GroundDistance(12000, 1000, -0.1, 0).Value, 6);
        Assert.Equal(10000, CockpitPickRules.GroundDistance(null, 1000, -0.1, 0).Value, 6);
    }

    [Fact]
    public void GroundDistance_IsCappedAndNullForTheSky()
    {
        Assert.Null(CockpitPickRules.GroundDistance(50000, 1000, -0.01, -1e9));
        Assert.Null(CockpitPickRules.GroundDistance(null, 1000, 0.2, 0));
        Assert.Null(CockpitPickRules.GroundDistance(null, 1000, -0.001, 0));
        Assert.Equal(39000, CockpitPickRules.GroundDistance(39000, 1000, 0.5, 0).Value);
    }

    [Fact]
    public void GroundDistance_BelowSeaLevel_IgnoresTheSurfaceBehind()
    {
        // A camera below the sea level (a valley under 0) looking down: the surface lies behind it.
        Assert.Equal(300, CockpitPickRules.GroundDistance(300, -50, -0.5, 0));
    }
}
