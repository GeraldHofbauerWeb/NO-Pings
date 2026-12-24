using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

public class ModBindingTests
{
    private static Binding B(string text) => Binding.Parse(text, k => k == "P");

    [Fact]
    public void Mod_ParsesAsTheNoPingsModifier()
    {
        Binding b = B("Mod+Select");
        Assert.Equal(Modifiers.Mod, b.Modifiers);
        Assert.Equal("Mod+Select", b.ToString());
        Assert.Equal("Mod+Cancel:hold", B("mod+Cancel:hold").ToString());
    }

    [Fact]
    public void Mod_NeedsTheModifierAndIgnoresOtherKeys()
    {
        Binding b = B("Mod+Select");
        Assert.True(b.ModifiersMatch(Modifiers.Mod));
        // The modifier is usually Left Alt, so Alt is held as well.
        Assert.True(b.ModifiersMatch(Modifiers.Mod | Modifiers.Alt));
        Assert.True(b.ModifiersMatch(Modifiers.Mod | Modifiers.Ctrl));
        Assert.False(b.ModifiersMatch(Modifiers.Alt));
        Assert.False(b.ModifiersMatch(Modifiers.None));
    }

    [Fact]
    public void ModWithAKey_NeedsBoth()
    {
        Binding b = B("Mod+Shift+Select");
        Assert.True(b.ModifiersMatch(Modifiers.Mod | Modifiers.Shift | Modifiers.Alt));
        Assert.False(b.ModifiersMatch(Modifiers.Mod | Modifiers.Alt));
    }

    [Fact]
    public void KeyBindings_StayExactAndIgnoreMod()
    {
        Binding b = B("Alt+Select");
        Assert.True(b.ModifiersMatch(Modifiers.Alt | Modifiers.Mod));
        Assert.False(b.ModifiersMatch(Modifiers.Alt | Modifiers.Ctrl | Modifiers.Mod));
    }

    [Fact]
    public void ADirectAction_FiresWithAnyModifiers()
    {
        Binding b = Binding.Direct("NOPingsPing");
        Assert.True(b.AnyModifiers);
        Assert.Equal(TriggerKind.GameAction, b.Kind);
        Assert.True(b.ModifiersMatch(Modifiers.None));
        Assert.True(b.ModifiersMatch(Modifiers.Ctrl | Modifiers.Shift));
        Assert.True(b.WorksIn(InputContext.Cockpit));
        Assert.False(B("Select").AnyModifiers);
    }

    [Fact]
    public void ADirectAction_IsItsOwnChord()
    {
        var pairs = new[]
        {
            new KeyValuePair<PingAction, Binding>(PingAction.Ping, B("Mod+Select")),
            new KeyValuePair<PingAction, Binding>(PingAction.Ping, Binding.Direct("NOPingsPing")),
            new KeyValuePair<PingAction, Binding>(PingAction.ClearAll, Binding.Direct("NOPingsClearAll")),
        };
        Assert.Equal(3, BindingSet.Build(pairs, null).Count);
    }
}

public class PingListTests
{
    private const ulong Gerry = 1, Seb = 2;

    private static PingBook Book()
    {
        var book = new PingBook();
        book.Add(new Ping(Gerry, 1, PingKind.Ground, 3000, 4000, 0, 0), 0);
        book.Add(new Ping(Seb, 7, PingKind.Target, 0, 1852, 42, 10), 10);
        return book;
    }

    [Fact]
    public void Rows_AreNewestFirstWithTheirLabels()
    {
        List<PingRow> rows = PingList.Rows(Book(), 30, Gerry, p => (p.X, p.Z), id => "Seb", (0, 0));
        Assert.Equal(2, rows.Count);
        Assert.Equal("Target", rows[0].KindLabel);
        Assert.Equal("Seb", rows[0].Sender);
        Assert.False(rows[0].Own);
        Assert.Equal("1.9 km / 1.0 nm", rows[0].DistanceLabel);
        Assert.Equal("You", rows[1].Sender);
        Assert.True(rows[1].Own);
        Assert.Equal("5.0 km / 2.7 nm", rows[1].DistanceLabel);
    }

    [Fact]
    public void Rows_FollowTheCurrentPosition()
    {
        List<PingRow> rows = PingList.Rows(Book(), 30, Gerry, p => (0.0, 0.0), id => "Seb", (0, 0));
        Assert.All(rows, r => Assert.Equal("0.0 km / 0.0 nm", r.DistanceLabel));
    }

    [Fact]
    public void WithoutAViewer_ThereIsNoDistance() =>
        Assert.All(PingList.Rows(Book(), 30, Gerry, p => (p.X, p.Z), id => "Seb", null), r => Assert.Equal("", r.DistanceLabel));

    [Fact]
    public void HiddenPings_AreLeftOut() =>
        Assert.Single(PingList.Rows(Book(), 30, Gerry, p => (p.X, p.Z), id => "Seb", null, p => p.Sender == Gerry));
}

public class PanelChoicesTests
{
    [Fact]
    public void TheValueSets_AreSebs()
    {
        Assert.Equal(new double[] { 1, 3, 5, 8 }, PanelChoices.ArrivalRadiiNm);
        Assert.Equal(new[] { 1852.0, 5556.0, 9260.0, 14816.0 }, PanelChoices.ArrivalRadii);
    }

    [Fact]
    public void TheDefaults_AreInTheirSets()
    {
        Assert.Equal(5556, PanelChoices.DefaultArrivalRadius, 6);
        Assert.True(PanelChoices.Offered(PanelChoices.ArrivalRadii, PanelChoices.DefaultArrivalRadius));
    }

    [Theory]
    [InlineData(1, 1852)]
    [InlineData(3704, 1852)]
    [InlineData(3705, 5556)]
    [InlineData(99999, 14816)]
    public void Snap_TakesTheNearestAndTheSmallerOnATie(double value, double expected) =>
        Assert.Equal(expected, PanelChoices.Snap(PanelChoices.ArrivalRadii, value));

    [Fact]
    public void NearestIndex_CopesWithNaN() => Assert.Equal(0, PanelChoices.NearestIndex(PanelChoices.ArrivalRadii, double.NaN));

    [Theory]
    [InlineData(1500, 5556)]
    [InlineData(3704, 5556)]
    [InlineData(300, 1852)]
    [InlineData(926, 1852)]
    [InlineData(1852, 1852)]
    [InlineData(3700, 1852)]
    [InlineData(5556, 5556)]
    [InlineData(7408, 5556)]
    [InlineData(8000, 9260)]
    [InlineData(12038, 9260)]
    [InlineData(12100, 14816)]
    [InlineData(20000, 14816)]
    public void MigrateArrivalRadius_SnapsAndTheOldDefaultGetsTheNew(double metres, double expected) =>
        Assert.Equal(expected, PanelChoices.MigrateArrivalRadius(metres), 6);

    [Theory]
    [InlineData(0, true, "1NM")]
    [InlineData(1, true, "3NM")]
    [InlineData(2, true, "5NM")]
    [InlineData(3, true, "8NM")]
    [InlineData(0, false, "1.9KM")]
    [InlineData(1, false, "5.6KM")]
    [InlineData(2, false, "9.3KM")]
    [InlineData(3, false, "14.8KM")]
    [InlineData(4, false, "")]
    public void ArrivalRadiusLabel_FollowsTheUnits(int index, bool imperial, string expected) =>
        Assert.Equal(expected, PanelChoices.ArrivalRadiusLabel(index, imperial));
}

public class ModifierDefaultsTests
{
    [Theory]
    [InlineData(false, false, false, false, DefaultKeysDecision.Fallback)]
    [InlineData(false, true, true, true, DefaultKeysDecision.Fallback)]
    [InlineData(true, false, false, false, DefaultKeysDecision.Add)]
    [InlineData(true, true, false, false, DefaultKeysDecision.SkipBound)]
    [InlineData(true, true, true, false, DefaultKeysDecision.SkipBound)]
    [InlineData(true, false, true, false, DefaultKeysDecision.SkipUnbound)]
    [InlineData(true, false, true, true, DefaultKeysDecision.Add)]
    [InlineData(true, true, true, true, DefaultKeysDecision.SkipBound)]
    public void Decide_RespectsADeliberateUnbind(bool available, bool bound, bool appliedBefore, bool restore, DefaultKeysDecision expected) =>
        Assert.Equal(expected, ModifierDefaults.Decide(available, bound, appliedBefore, restore));

    [Theory]
    [InlineData(ModifierState.Bound, true, false, false)]
    [InlineData(ModifierState.Bound, false, true, true)]
    [InlineData(ModifierState.Added, true, false, false)]
    [InlineData(ModifierState.Unbound, true, false, false)]
    [InlineData(ModifierState.Fallback, true, false, true)]
    [InlineData(ModifierState.Fallback, false, true, true)]
    [InlineData(ModifierState.Fallback, false, false, false)]
    [InlineData(ModifierState.Unknown, true, false, true)]
    public void ModHeld_UsesAltOnlyInTheFallback(ModifierState state, bool alt, bool action, bool expected) =>
        Assert.Equal(expected, ModifierDefaults.ModHeld(state, alt, action));
}
