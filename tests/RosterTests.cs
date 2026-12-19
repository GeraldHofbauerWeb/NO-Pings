using System;
using System.Collections.Generic;
using NOPings.Core;
using Xunit;

public class PeerRosterTests
{
    private const ulong A = 11, B = 22, C = 33;

    private static List<ulong> Due(PeerRoster r, double now)
    {
        var due = new List<ulong>();
        r.DueHellos(now, due);
        return due;
    }

    [Fact]
    public void NewTeammates_AreGreetedAtOnce()
    {
        var r = new PeerRoster();
        r.SetTeammates(new[] { A, B }, 0, null);
        Assert.Equal(new[] { A, B }, Due(r, 0));
        Assert.Empty(Due(r, 0.1));
    }

    [Fact]
    public void Hellos_BackOffThenGoSilent()
    {
        var r = new PeerRoster(new double[] { 0, 3, 7 }) { AnswerTimeout = 10 };
        r.SetTeammates(new[] { A }, 0, null);
        Assert.Single(Due(r, 0));
        Assert.Empty(Due(r, 2.9));
        Assert.Single(Due(r, 3));
        Assert.Empty(Due(r, 9.9));
        Assert.Single(Due(r, 10));
        Assert.Equal(PeerState.Pending, r.StateOf(A));
        Assert.Empty(Due(r, 19.9));
        Assert.Equal(PeerState.Pending, r.StateOf(A));
        Assert.Empty(Due(r, 20));
        Assert.Equal(PeerState.Silent, r.StateOf(A));
        Assert.Empty(Due(r, 1000));
    }

    [Fact]
    public void AnAck_MakesAPeerModdedAndStopsHellos()
    {
        var r = new PeerRoster();
        r.SetTeammates(new[] { A }, 0, null);
        Due(r, 0);
        Assert.True(r.OnAck(A));
        Assert.True(r.IsModded(A));
        Assert.Empty(Due(r, 100));
        Assert.Equal(new[] { A }, r.Modded);
    }

    [Fact]
    public void AHelloFromASilentPeer_StillCounts()
    {
        var r = new PeerRoster(new double[] { 0 }) { AnswerTimeout = 1 };
        r.SetTeammates(new[] { A }, 0, null);
        Due(r, 0);
        Due(r, 5);
        Assert.Equal(PeerState.Silent, r.StateOf(A));
        Assert.True(r.OnHello(A));
        Assert.True(r.IsModded(A));
    }

    [Fact]
    public void Strangers_AreNotPeers()
    {
        var r = new PeerRoster();
        r.SetTeammates(new[] { A }, 0, null);
        Assert.False(r.OnHello(C));
        Assert.False(r.OnAck(C));
        Assert.False(r.IsTeammate(C));
        Assert.Null(r.StateOf(C));
    }

    [Fact]
    public void LeavingTeammates_AreReportedAndForgotten()
    {
        var r = new PeerRoster();
        r.SetTeammates(new[] { A, B }, 0, null);
        Due(r, 0);
        r.OnAck(A);
        var left = new List<ulong>();
        r.SetTeammates(new[] { B, C }, 1, left);
        Assert.Equal(new[] { A }, left);
        Assert.False(r.IsTeammate(A));
        Assert.Equal(new[] { C }, Due(r, 1));
    }

    [Fact]
    public void ARejoiningPlayer_IsGreetedAgain()
    {
        var r = new PeerRoster();
        r.SetTeammates(new[] { A }, 0, null);
        r.OnAck(A);
        r.SetTeammates(new ulong[0], 1, null);
        r.SetTeammates(new[] { A }, 2, null);
        Assert.Equal(PeerState.Pending, r.StateOf(A));
        Assert.Equal(new[] { A }, Due(r, 2));
    }

    [Fact]
    public void ZeroIds_AreIgnored()
    {
        var r = new PeerRoster();
        r.SetTeammates(new ulong[] { 0, A }, 0, null);
        Assert.Equal(new[] { A }, r.All);
    }

    [Fact]
    public void NoDelays_IsAnError() => Assert.Throws<ArgumentException>(() => new PeerRoster(new double[0]));
}

public class RateLimiterTests
{
    [Fact]
    public void ABurst_ThenTheRate()
    {
        var l = new RateLimiter(capacity: 3, perSecond: 1);
        Assert.True(l.Allow(1, 0));
        Assert.True(l.Allow(1, 0));
        Assert.True(l.Allow(1, 0));
        Assert.False(l.Allow(1, 0));
        Assert.False(l.Allow(1, 0.5));
        Assert.True(l.Allow(1, 1.5));
        Assert.True(l.Allow(2, 1.5));
    }

    [Fact]
    public void Tokens_DoNotPileUpBeyondTheCapacity()
    {
        var l = new RateLimiter(capacity: 2, perSecond: 1);
        l.Allow(1, 0);
        Assert.True(l.Allow(1, 1000));
        Assert.True(l.Allow(1, 1000));
        Assert.False(l.Allow(1, 1000));
    }
}
