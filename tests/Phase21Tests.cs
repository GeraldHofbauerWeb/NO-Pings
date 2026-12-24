using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 21 (Seb, 2026-12-21): repeated pings on one unit filled the list. Phase 22: holding "Unping last" clears all.
public class Phase21Tests
{
    private const ulong Gerry = 1, Seb = 2;

    private static Ping Unit(ulong sender, uint id, uint unit, double created) =>
        new Ping(sender, id, PingKind.Target, 10, 20, unit, created);

    private static PingBook Book() => new PingBook();

    [Fact]
    public void TwoSenders_OneUnit_TheNewestStays()
    {
        PingBook book = Book();
        Assert.Equal(AddResult.Added, book.Add(Unit(Gerry, 1, 77, 100), 100));
        Assert.Equal(AddResult.Added, book.Add(Unit(Seb, 5, 77, 110), 110));
        Assert.Empty(book.Of(Gerry));
        Assert.Single(book.Of(Seb));
        Assert.Single(book.LastMerged);
    }

    [Fact]
    public void AnOlderPingArrivingLater_IsNotKept()
    {
        PingBook book = Book();
        book.Add(Unit(Seb, 5, 77, 110), 112);
        Assert.Equal(AddResult.Superseded, book.Add(Unit(Gerry, 1, 77, 100), 112));
        Assert.Empty(book.Of(Gerry));
        Assert.Single(book.Of(Seb));
    }

    [Fact]
    public void ASendersDuplicates_FromAnOlderClient_CollapseToTheNewest()
    {
        PingBook book = Book();
        book.Add(Unit(Seb, 5, 77, 100), 100);
        book.Add(Unit(Seb, 6, 77, 101), 101);
        book.Add(Unit(Seb, 7, 77, 102), 102);
        Assert.Equal(new uint[] { 7 }, book.Of(Seb).Select(p => p.Id).ToArray());
    }

    [Fact]
    public void OtherUnits_GroundPings_AndServerMarkers_AreNotMerged()
    {
        PingBook book = Book();
        book.Add(Unit(Gerry, 1, 77, 100), 100);
        book.Add(Unit(Gerry, 2, 78, 100), 100);
        book.Add(new Ping(Gerry, 3, PingKind.Ground, 10, 20, 0, 100), 100);
        book.Add(new Ping(Gerry, 4, PingKind.Ground, 10, 20, 0, 101), 101);
        Assert.Equal(4, book.Of(Gerry).Count);
        Assert.False(PingBook.OnePerUnit(new Ping(PingRules.ServerSender, 9, PingKind.Target, 0, 0, 77, 100, PingSource.MissionTarget)));
    }

    [Fact]
    public void ARefresh_KeepsTheId_RestartsTheTimer_AndMovesToTheTop()
    {
        PingBook book = Book();
        book.Add(Unit(Gerry, 1, 77, 100), 100);
        book.Add(Unit(Gerry, 2, 78, 101), 101);
        Ping mine = book.OnUnit(Gerry, 77, 105);
        Assert.NotNull(mine);
        Assert.Equal(AddResult.Replaced, book.Add(Unit(Gerry, mine.Id, 77, 105), 105));
        Assert.Equal(new uint[] { 2, 1 }, book.Of(Gerry).Select(p => p.Id).ToArray());
        Assert.Equal(105, book.Of(Gerry).Last().Created);
        Assert.Equal(2, book.Of(Gerry).Count);
    }

    [Fact]
    public void PingedUnits_ListsActivePlayerPingsOfAnyone()
    {
        PingBook book = Book();
        book.Add(Unit(Gerry, 1, 77, 100), 100);
        book.Add(Unit(Seb, 2, 78, 100), 100);
        Assert.Equal(new HashSet<uint> { 77, 78 }, book.PingedUnits(100));
        // Phase 26: still pinged however old; gone once removed.
        Assert.Equal(2, book.PingedUnits(100000).Count);
        book.Remove(Seb, 2);
        Assert.Equal(new HashSet<uint> { 77 }, book.PingedUnits(100000));
    }

    [Fact]
    public void ThePick_PrefersTheNearestUnpingedUnit()
    {
        var c = new List<(double, bool)> { (100, true), (400, false), (900, false) };
        Assert.Equal(1, MapPickRules.Choose(c, 10000));
    }

    [Fact]
    public void ThePick_AllPinged_TakesTheNearestPinged()
    {
        var c = new List<(double, bool)> { (400, true), (100, true) };
        Assert.Equal(1, MapPickRules.Choose(c, 10000));
    }

    [Fact]
    public void ThePick_NothingInRange_IsNone()
    {
        var c = new List<(double, bool)> { (10000, false), (20000, true) };
        Assert.Equal(-1, MapPickRules.Choose(c, 10000));
        Assert.Equal(-1, MapPickRules.Choose(new List<(double, bool)>(), 10000));
    }

    [Fact]
    public void HoldingUnpingLast_ClearsAll_ShortRemovesOneOnRelease()
    {
        var bindings = new List<KeyValuePair<PingAction, Binding>>
        {
            new KeyValuePair<PingAction, Binding>(PingAction.UnpingLast, Binding.Direct("NOPingsUnpingLast")),
            new KeyValuePair<PingAction, Binding>(PingAction.ClearAll, Binding.Direct("NOPingsUnpingLast", hold: true)),
        };
        List<BindingGroup> groups = BindingSet.Build(bindings, new List<string>());
        BindingGroup g = Assert.Single(groups);
        Assert.Equal(PingAction.UnpingLast, g.ShortAction);
        Assert.Equal(PingAction.ClearAll, g.HoldAction);

        // A short press: nothing on the press, "short" on the release.
        Assert.Equal(PressEvent.None, g.Tracker.Update(true, true, 0.0, 0.5));
        Assert.Equal(PressEvent.Short, g.Tracker.Update(false, false, 0.2, 0.5));
        // A hold: "hold" once at the delay, nothing on the release after it.
        Assert.Equal(PressEvent.None, g.Tracker.Update(true, true, 1.0, 0.5));
        Assert.Equal(PressEvent.Hold, g.Tracker.Update(true, false, 1.6, 0.5));
        Assert.Equal(PressEvent.None, g.Tracker.Update(true, false, 1.8, 0.5));
        Assert.Equal(PressEvent.None, g.Tracker.Update(false, false, 2.0, 0.5));
    }
}
