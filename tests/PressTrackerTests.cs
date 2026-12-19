using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

public class ChordTrackerTests
{
    private const double Delay = 0.4;

    /// <summary>Feeds (down, time) frames with the chord armed and returns the events in order.</summary>
    private static List<PressEvent> Run(ChordTracker t, params (bool down, double at)[] frames) =>
        frames.Select(f => t.Update(f.down, armed: true, f.at, Delay)).Where(e => e != PressEvent.None).ToList();

    [Fact]
    public void ShortAndHold_AShortPressFiresShortOnRelease()
    {
        var t = new ChordTracker(hasShort: true, hasHold: true);
        Assert.Equal(PressEvent.None, t.Update(true, true, 0, Delay));
        Assert.Equal(PressEvent.None, t.Update(true, true, 0.2, Delay));
        Assert.Equal(PressEvent.Short, t.Update(false, true, 0.3, Delay));
    }

    [Fact]
    public void ShortAndHold_AHoldFiresOnceAndNoShort()
    {
        var t = new ChordTracker(true, true);
        Assert.Equal(new[] { PressEvent.Hold }, Run(t, (true, 0), (true, 0.39), (true, 0.4), (true, 0.9), (true, 2), (false, 2.1)));
    }

    [Fact]
    public void ShortOnly_FiresOnThePress()
    {
        var t = new ChordTracker(true, false);
        Assert.Equal(PressEvent.Short, t.Update(true, true, 0, Delay));
        Assert.Equal(PressEvent.None, t.Update(true, true, 5, Delay));
        Assert.Equal(PressEvent.None, t.Update(false, true, 6, Delay));
    }

    [Fact]
    public void HoldOnly_IgnoresAShortPress()
    {
        var t = new ChordTracker(false, true);
        Assert.Empty(Run(t, (true, 0), (false, 0.1)));
        Assert.Equal(new[] { PressEvent.Hold }, Run(t, (true, 1), (true, 1.5), (false, 1.6)));
    }

    [Fact]
    public void ANotArmedPress_IsIgnoredAndNotOwned()
    {
        var t = new ChordTracker(true, true);
        Assert.Equal(PressEvent.None, t.Update(true, armed: false, 0, Delay));
        Assert.False(t.Owned);
        Assert.Equal(PressEvent.None, t.Update(true, armed: true, 1, Delay));
        Assert.Equal(PressEvent.None, t.Update(false, armed: true, 1.1, Delay));
        Assert.False(t.Owned);
    }

    [Fact]
    public void ArmedOnlyMatters_AtThePress()
    {
        var t = new ChordTracker(true, true);
        t.Update(true, armed: true, 0, Delay);
        Assert.Equal(PressEvent.Short, t.Update(false, armed: false, 0.1, Delay));
    }

    [Fact]
    public void Owned_LastsUntilOneUpdateAfterTheRelease()
    {
        var t = new ChordTracker(true, true);
        t.Update(true, true, 0, Delay);
        Assert.True(t.Owned);
        t.Update(false, true, 0.1, Delay);
        Assert.False(t.Active);
        Assert.True(t.ReleasedThisUpdate);
        Assert.True(t.Owned);
        t.Update(false, true, 0.2, Delay);
        Assert.False(t.Owned);
    }

    [Fact]
    public void TheHoldDelay_HasAFloor()
    {
        var t = new ChordTracker(false, true);
        Assert.Equal(PressEvent.None, t.Update(true, true, 0, holdDelay: 0));
        Assert.Equal(PressEvent.None, t.Update(true, true, 0.01, holdDelay: 0));
        Assert.Equal(PressEvent.Hold, t.Update(true, true, 0.05, holdDelay: 0));
    }

    [Fact]
    public void Reset_ForgetsThePress()
    {
        var t = new ChordTracker(true, true);
        t.Update(true, true, 0, Delay);
        t.Reset();
        Assert.False(t.Owned);
        Assert.Equal(PressEvent.None, t.Update(false, true, 0.1, Delay));
    }
}

public class BindingSetTests
{
    private static readonly string[] Keys = { "P", "F5" };
    private static Binding B(string text) => Binding.Parse(text, k => Keys.Contains(k));

    private static KeyValuePair<PingAction, Binding> Pair(PingAction a, string text) => new KeyValuePair<PingAction, Binding>(a, B(text));

    [Fact]
    public void TheDefaults_MakeTwoGroups()
    {
        var warnings = new List<string>();
        List<BindingGroup> groups = BindingSet.Build(new[]
        {
            Pair(PingAction.Ping, "Alt+Select"),
            Pair(PingAction.UnpingLast, "Alt+Cancel"),
            Pair(PingAction.ClearAll, "Alt+Cancel:hold"),
        }, warnings);
        Assert.Empty(warnings);
        Assert.Equal(2, groups.Count);
        Assert.Equal(PingAction.Ping, groups[0].ShortAction);
        Assert.Null(groups[0].HoldAction);
        Assert.False(groups[0].Tracker.HasHold);
        Assert.Equal(PingAction.UnpingLast, groups[1].ShortAction);
        Assert.Equal(PingAction.ClearAll, groups[1].HoldAction);
        Assert.True(groups[1].Tracker.HasShort && groups[1].Tracker.HasHold);
    }

    [Fact]
    public void ChordsDiffer_ByModifiers()
    {
        List<BindingGroup> groups = BindingSet.Build(new[]
        {
            Pair(PingAction.UnpingLast, "Alt+Cancel"),
            Pair(PingAction.ClearAll, "Ctrl+Cancel:hold"),
        }, null);
        Assert.Equal(2, groups.Count);
    }

    [Fact]
    public void Chords_AreCaseInsensitive()
    {
        List<BindingGroup> groups = BindingSet.Build(new[]
        {
            Pair(PingAction.UnpingLast, "alt+cancel"),
            Pair(PingAction.ClearAll, "Alt+Cancel:hold"),
        }, null);
        Assert.Single(groups);
    }

    [Fact]
    public void AConflict_KeepsTheFirstAndWarns()
    {
        var warnings = new List<string>();
        List<BindingGroup> groups = BindingSet.Build(new[]
        {
            Pair(PingAction.Ping, "Alt+Select"),
            Pair(PingAction.UnpingLast, "Alt+Select"),
        }, warnings);
        Assert.Single(groups);
        Assert.Equal(PingAction.Ping, groups[0].ShortAction);
        Assert.Single(warnings);
    }

    [Fact]
    public void NullBindings_AreSkipped()
    {
        List<BindingGroup> groups = BindingSet.Build(new[]
        {
            Pair(PingAction.Ping, "Meta+Select"),
            Pair(PingAction.UnpingLast, "F5"),
        }, null);
        Assert.Single(groups);
        Assert.Equal(TriggerKind.Key, groups[0].Chord.Kind);
    }

    [Fact]
    public void ActionFor_MapsEvents()
    {
        BindingGroup g = BindingSet.Build(new[] { Pair(PingAction.UnpingLast, "Alt+Cancel"), Pair(PingAction.ClearAll, "Alt+Cancel:hold") }, null)[0];
        Assert.Equal(PingAction.UnpingLast, g.ActionFor(PressEvent.Short));
        Assert.Equal(PingAction.ClearAll, g.ActionFor(PressEvent.Hold));
        Assert.Null(g.ActionFor(PressEvent.None));
    }
}
