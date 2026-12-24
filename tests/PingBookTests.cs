using System.Linq;
using NOPings.Core;
using Xunit;

public class PingBookTests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055;

    private static Ping Ground(ulong sender, uint id, double created = 0) => new Ping(sender, id, PingKind.Ground, 100, 200, 0, created);
    private static Ping Target(ulong sender, uint id, double created = 0) => new Ping(sender, id, PingKind.Target, 100, 200, 42, created);

    [Fact]
    public void TheLimit_IsTenPings_AndTenWaypoints()
    {
        // Phase 26 (Seb, 2026-12-24): fixed, not a setting; no lifetime.
        var limits = new PingLimits();
        Assert.Equal(10, limits.MaxPerSender);
        Assert.Equal(10, limits.MaxWaypoints);
        Assert.Equal(1, new PingLimits(0).MaxPerSender);
        Assert.Equal(20, new PingLimits(100).MaxPerSender);
    }

    [Fact]
    public void Add_KeepsOneListPerSender()
    {
        var book = new PingBook();
        Assert.Equal(AddResult.Added, book.Add(Ground(Gerry, 1), 0));
        Assert.Equal(AddResult.Added, book.Add(Ground(Seb, 1), 0));
        Assert.Equal(AddResult.Added, book.Add(Target(Gerry, 2), 0));
        Assert.Equal(new uint[] { 1, 2 }, book.Of(Gerry).Select(p => p.Id));
        Assert.Single(book.Of(Seb));
        Assert.Equal(3, book.Count);
    }

    [Fact]
    public void TheEleventhPing_DropsTheOldest_WhateverTheKind()
    {
        var book = new PingBook();
        for (uint i = 1; i <= 10; i++)
        {
            book.Add(i % 2 == 0 ? Ground(Gerry, i, i) : new Ping(Gerry, i, PingKind.Target, 0, 0, 100 + i, i), 20, out Ping none);
            Assert.Null(none);
        }
        book.Add(Ground(Gerry, 11, 11), 20, out Ping dropped);
        Assert.Equal(1u, dropped.Id);
        Assert.Equal(10, book.Of(Gerry).Count);
    }

    [Fact]
    public void ARefreshedPing_IsTheLastToMakeRoom()
    {
        var book = new PingBook();
        for (uint i = 1; i <= 10; i++) book.Add(new Ping(Gerry, i, PingKind.Target, 0, 0, 100 + i, i), 20);
        book.Add(new Ping(Gerry, 1, PingKind.Target, 5, 5, 101, 15), 20);
        book.Add(Ground(Gerry, 11, 16), 20, out Ping dropped);
        Assert.Equal(2u, dropped.Id);
        Assert.NotNull(book.Get(Gerry, 1));
    }

    [Fact]
    public void TheCap_IsPerSender()
    {
        var book = new PingBook(new PingLimits(maxPerSender: 2));
        book.Add(Ground(Gerry, 1), 0);
        book.Add(Ground(Gerry, 2), 0);
        book.Add(Ground(Seb, 1), 0, out Ping dropped);
        Assert.Null(dropped);
        Assert.Equal(3, book.Count);
    }

    [Fact]
    public void TheSameId_Replaces()
    {
        var book = new PingBook();
        book.Add(Ground(Gerry, 1), 0);
        book.Add(Ground(Gerry, 2), 0);
        Assert.Equal(AddResult.Replaced, book.Add(new Ping(Gerry, 1, PingKind.Ground, 5, 5, 0, 1), 1));
        Assert.Equal(new uint[] { 2, 1 }, book.Of(Gerry).Select(p => p.Id));
        Assert.Equal(5, book.Of(Gerry)[1].X);
    }

    [Fact]
    public void AnEdit_KeepsItsPlace()
    {
        // Phase 8: a waypoint's new height comes with the same id and creation time; it stays where it was, so it does not
        // turn into the newest for the cap.
        var book = new PingBook();
        var wp1 = new Ping(Gerry, 1, PingKind.Waypoint, 0, 0, 0, 0, PingSource.Player, 1, 9144);
        book.Add(wp1, 0);
        book.Add(new Ping(Gerry, 2, PingKind.Waypoint, 0, 0, 0, 0.2, PingSource.Player, 2, 9144), 0.2);
        Assert.Equal(AddResult.Replaced, book.Add(WaypointEdit.WithAltitude(wp1, null), 1));
        Assert.Equal(new uint[] { 1, 2 }, book.Of(Gerry).Select(p => p.Id));
        Assert.Null(book.Get(Gerry, 1).Altitude);
    }

    [Theory]
    [InlineData(PingKind.None)]
    [InlineData(PingKind.Wingman)]
    [InlineData(PingKind.Follow)]
    public void Phase2Kinds_AreRejected(PingKind kind) =>
        Assert.Equal(AddResult.Rejected, new PingBook().Add(new Ping(Gerry, 1, kind, 0, 0, 0, 0), 0));

    [Fact]
    public void NoSender_IsRejected() => Assert.Equal(AddResult.Rejected, new PingBook().Add(Ground(0, 1), 0));

    [Fact]
    public void PlayerPings_NeverExpire_EvenWhenTheyArriveOld()
    {
        var book = new PingBook();
        Assert.Equal(AddResult.Added, book.Add(Ground(Gerry, 1, 0), 36000));
        Assert.Equal(AddResult.Added, book.Add(Target(Gerry, 2, 0), 36000));
        Assert.Empty(book.Sweep(1e9));
        Assert.Equal(2, book.Snapshot(1e9).Count);
        Assert.Equal(1, PingLook.Alpha(1e6, book.Limits.LifetimeOf(book.Get(Gerry, 1))), 6);
    }

    [Fact]
    public void RemoveLast_TakesTheNewest()
    {
        var book = new PingBook();
        book.Add(Ground(Gerry, 1), 0);
        book.Add(Ground(Gerry, 2), 0);
        Assert.Equal(2u, book.RemoveLast(Gerry).Id);
        Assert.Equal(1u, book.RemoveLast(Gerry).Id);
        Assert.Null(book.RemoveLast(Gerry));
        Assert.Null(book.RemoveLast(Seb));
    }

    [Fact]
    public void Remove_AndClear_ActOnOneSender()
    {
        var book = new PingBook();
        book.Add(Ground(Gerry, 1), 0);
        book.Add(Ground(Gerry, 2), 0);
        book.Add(Ground(Seb, 1), 0);
        Assert.True(book.Remove(Gerry, 1));
        Assert.False(book.Remove(Gerry, 1));
        Assert.Equal(1, book.Clear(Gerry));
        Assert.Equal(0, book.Clear(Gerry));
        Assert.Single(book.Of(Seb));
    }

    [Fact]
    public void Snapshot_IsOldestFirstAndSkipsExpired()
    {
        var book = new PingBook();
        book.Add(Ground(Seb, 1, 5), 5);
        book.Add(Target(Gerry, 1, 1), 5);
        book.Add(Ground(Gerry, 2, 0), 5);
        Assert.Equal(new double[] { 0, 1, 5 }, book.Snapshot(5).Select(p => p.Created));
        // Only a commander ping with a TTL expires (phase 26).
        book.Add(new Ping(PingRules.ServerSender, 9, PingKind.Ground, 0, 0, 0, 6, PingSource.MissionTarget, ttl: 60), 6);
        Assert.Equal(new double[] { 0, 1, 5, 6 }, book.Snapshot(65).Select(p => p.Created));
        Assert.Equal(new double[] { 0, 1, 5 }, book.Snapshot(91).Select(p => p.Created));
    }

    [Fact]
    public void Revision_CountsChangesOnly()
    {
        var book = new PingBook();
        int r0 = book.Revision;
        book.Add(Ground(Gerry, 1), 0);
        int r1 = book.Revision;
        Assert.NotEqual(r0, r1);
        book.Remove(Seb, 1);
        book.Clear(Seb);
        book.Sweep(1);
        Assert.Equal(r1, book.Revision);
        book.ClearAll();
        Assert.NotEqual(r1, book.Revision);
    }
}

public class DisplaySettingsTests
{
    [Fact]
    public void ThePlayersAndTheCommandersTargets_AreOnByDefault()
    {
        var s = new DisplaySettings();
        foreach (PingSource source in new[] { PingSource.Player, PingSource.MissionTarget })
            Assert.True(s.Shows(source, own: false));
        // Phase 24: requests and objectives are never shown.
        foreach (PingSource source in new[] { PingSource.AcceptedRequest, PingSource.Objective })
            Assert.False(s.Shows(source, own: false));
    }

    [Fact]
    public void PlayerPingsOff_HidesTeammatesButNotOwn()
    {
        var s = new DisplaySettings { PlayerPings = false };
        Assert.False(s.Shows(PingSource.Player, own: false));
        Assert.True(s.Shows(PingSource.Player, own: true));
    }

    [Fact]
    public void ServerTypes_FollowTheirSwitch()
    {
        var s = new DisplaySettings { MissionTargets = false, Objectives = false };
        Assert.False(s.Shows(PingSource.MissionTarget, own: false));
        Assert.False(s.Shows(PingSource.AcceptedRequest, own: false));
        Assert.False(s.Shows(PingSource.Objective, own: false));
        Assert.True(new DisplaySettings().Shows(PingSource.MissionTarget, own: false));
    }
}
