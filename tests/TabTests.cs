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

public class LifetimeTests
{
    private const ulong Gerry = 1, Seb = 2;

    [Fact]
    public void OneLifetimePerKind_AppliesToOwnAndOtherPings()
    {
        var book = new PingBook(new PingLimits(groundLifetime: 60));
        book.Add(new Ping(Gerry, 1, PingKind.Ground, 0, 0, 0, 0), 0);
        book.Add(new Ping(Seb, 1, PingKind.Ground, 0, 0, 0, 0), 0);
        Assert.Equal(book.ExpiresAt(book.Of(Gerry)[0]), book.ExpiresAt(book.Of(Seb)[0]));
    }

    [Fact]
    public void AChangedLifetime_AppliesToExistingPings()
    {
        var book = new PingBook(new PingLimits(groundLifetime: 90));
        book.Add(new Ping(Gerry, 1, PingKind.Ground, 0, 0, 0, 0), 0);
        Assert.Empty(book.Sweep(60));
        book.ApplyLimits(new PingLimits(groundLifetime: 45));
        Assert.Single(book.Sweep(60));
    }

    [Fact]
    public void ALongerLifetime_KeepsPingsLonger()
    {
        var book = new PingBook(new PingLimits(targetLifetime: 60));
        book.Add(new Ping(Gerry, 1, PingKind.Target, 0, 0, 9, 0), 0);
        book.ApplyLimits(new PingLimits(targetLifetime: 600));
        Assert.Empty(book.Sweep(300));
        Assert.Equal(600, book.ExpiresAt(book.Of(Gerry)[0]));
    }

    [Fact]
    public void ALowerCap_DropsTheOldestAtOnce()
    {
        var book = new PingBook();
        for (uint i = 1; i <= 5; i++) book.Add(new Ping(Gerry, i, PingKind.Ground, 0, 0, 0, i), 10);
        book.Add(new Ping(Seb, 1, PingKind.Ground, 0, 0, 0, 1), 10);
        int revision = book.Revision;
        List<Ping> dropped = book.ApplyLimits(new PingLimits(maxPerSender: 2));
        Assert.Equal(new uint[] { 1, 2, 3 }, dropped.Select(p => p.Id));
        Assert.Equal(new uint[] { 4, 5 }, book.Of(Gerry).Select(p => p.Id));
        Assert.Single(book.Of(Seb));
        Assert.NotEqual(revision, book.Revision);
    }
}

public class PingListTests
{
    private const ulong Gerry = 1, Seb = 2;

    private static PingBook Book()
    {
        var book = new PingBook(new PingLimits(groundLifetime: 90, targetLifetime: 300));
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
        Assert.Equal("4:40", rows[0].RemainingLabel);
        Assert.Equal("You", rows[1].Sender);
        Assert.True(rows[1].Own);
        Assert.Equal("5.0 km / 2.7 nm", rows[1].DistanceLabel);
        Assert.Equal("1:00", rows[1].RemainingLabel);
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

    [Fact]
    public void ExpiredPings_AreNotListed() =>
        Assert.Single(PingList.Rows(Book(), 95, Gerry, p => (p.X, p.Z), id => "Seb", null));

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(0.2, "0:01")]
    [InlineData(59.5, "1:00")]
    [InlineData(61, "1:01")]
    [InlineData(600, "10:00")]
    public void Clock_IsMinutesAndSeconds(double seconds, string expected) => Assert.Equal(expected, PingList.Clock(seconds));
}

public class StepperTests
{
    [Fact]
    public void Lifetimes_GoFrom30sTo10min()
    {
        Assert.Equal(30, Stepper.Lifetimes.First());
        Assert.Equal(600, Stepper.Lifetimes.Last());
        Assert.Contains(90.0, Stepper.Lifetimes);
        Assert.Contains(300.0, Stepper.Lifetimes);
    }

    [Theory]
    [InlineData(90, 1, 120)]
    [InlineData(90, -1, 60)]
    [InlineData(600, 1, 600)]
    [InlineData(30, -1, 30)]
    [InlineData(100, 1, 120)]
    [InlineData(100, -1, 90)]
    [InlineData(5, -1, 30)]
    [InlineData(5000, 1, 600)]
    [InlineData(90, 0, 90)]
    public void Step_MovesOneStepAndClamps(double current, int direction, double expected) =>
        Assert.Equal(expected, Stepper.Step(Stepper.Lifetimes, current, direction));

    [Fact]
    public void TheEnds_AreKnown()
    {
        Assert.True(Stepper.AtStart(Stepper.PingsPerPlayer, 1));
        Assert.False(Stepper.AtStart(Stepper.PingsPerPlayer, 5));
        Assert.True(Stepper.AtEnd(Stepper.PingsPerPlayer, 20));
    }

    [Theory]
    [InlineData(45, "45 s")]
    [InlineData(60, "1 min")]
    [InlineData(150, "2 min 30 s")]
    [InlineData(600, "10 min")]
    public void Duration_IsShort(double seconds, string expected) => Assert.Equal(expected, Stepper.Duration(seconds));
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
