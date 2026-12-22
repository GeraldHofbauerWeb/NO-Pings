using System.Linq;
using NOPings.Core;
using Xunit;

public class PingBookTests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055;

    private static Ping Ground(ulong sender, uint id, double created = 0) => new Ping(sender, id, PingKind.Ground, 100, 200, 0, created);
    private static Ping Target(ulong sender, uint id, double created = 0) => new Ping(sender, id, PingKind.Target, 100, 200, 42, created);

    /// <summary>Different lifetimes per kind, for the per-kind tests (the defaults are one 30 s since 0.6.0).</summary>
    private static readonly PingLimits PerKind = new PingLimits(90, 300);

    [Fact]
    public void Defaults_AreTheAssumedOnes()
    {
        // One lifetime for both kinds since 0.6.0, 30 s (Seb, 2026-12-20; the server aligned in 0.6.1, decision 63).
        var limits = new PingLimits();
        Assert.Equal(30, limits.GroundLifetime);
        Assert.Equal(30, limits.TargetLifetime);
        Assert.Equal(5, limits.MaxPerSender);
    }

    [Fact]
    public void Limits_AreClamped()
    {
        var limits = new PingLimits(0, 99999, 0);
        Assert.Equal(5, limits.GroundLifetime);
        Assert.Equal(3600, limits.TargetLifetime);
        Assert.Equal(1, limits.MaxPerSender);
        Assert.Equal(20, new PingLimits(maxPerSender: 100).MaxPerSender);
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
    public void TheSixthPing_DropsTheOldest()
    {
        var book = new PingBook();
        for (uint i = 1; i <= 5; i++) book.Add(Ground(Gerry, i, i), 10);
        book.Add(Ground(Gerry, 6, 6), 10, out Ping dropped);
        Assert.Equal(1u, dropped.Id);
        Assert.Equal(new uint[] { 2, 3, 4, 5, 6 }, book.Of(Gerry).Select(p => p.Id));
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
    public void AnOldPing_ArrivesExpired()
    {
        var book = new PingBook(PerKind);
        Assert.Equal(AddResult.Expired, book.Add(Ground(Gerry, 1, created: 0), 90));
        Assert.Equal(AddResult.Added, book.Add(Target(Gerry, 2, created: 0), 90));
    }

    [Fact]
    public void Sweep_RemovesByLifetimePerKind()
    {
        var book = new PingBook(PerKind);
        book.Add(Ground(Gerry, 1, 0), 0);
        book.Add(Target(Gerry, 2, 0), 0);
        Assert.Empty(book.Sweep(89.9));
        Assert.Equal(new uint[] { 1 }, book.Sweep(90).Select(p => p.Id));
        Assert.Single(book.Of(Gerry));
        Assert.Equal(new uint[] { 2 }, book.Sweep(300).Select(p => p.Id));
        Assert.Equal(0, book.Count);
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
        var book = new PingBook(PerKind);
        book.Add(Ground(Seb, 1, 5), 5);
        book.Add(Target(Gerry, 1, 1), 5);
        book.Add(Ground(Gerry, 2, 0), 5);
        Assert.Equal(new double[] { 0, 1, 5 }, book.Snapshot(5).Select(p => p.Created));
        Assert.Equal(new double[] { 1, 5 }, book.Snapshot(91).Select(p => p.Created));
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
