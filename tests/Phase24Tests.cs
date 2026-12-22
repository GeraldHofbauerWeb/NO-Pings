using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 24 (Seb, 2026-12-22): commander markers for mission targets only, on top, one per unit, in a look of their own.
public class CommanderSourceTests
{
    [Fact]
    public void ObjectivesAndRequests_AreNeverShown()
    {
        var d = new DisplaySettings { MissionTargets = true, AcceptedRequests = true, Objectives = true };
        Assert.True(d.Shows(PingSource.MissionTarget, own: false));
        Assert.False(d.Shows(PingSource.AcceptedRequest, own: false));
        Assert.False(d.Shows(PingSource.Objective, own: false));
        Assert.True(DisplaySettings.ShownOnClients(PingSource.Player));
        Assert.True(DisplaySettings.ShownOnClients(PingSource.MissionTarget));
        Assert.False(DisplaySettings.ShownOnClients(PingSource.Objective));
        Assert.False(DisplaySettings.ShownOnClients(PingSource.AcceptedRequest));
    }

    [Fact]
    public void TheCommanderSwitch_StillHidesItsTargets() =>
        Assert.False(new DisplaySettings { MissionTargets = false }.Shows(PingSource.MissionTarget, own: false));
}

public class CommanderPriorityTests
{
    private static readonly List<(double x, double y)> NoLocks = new List<(double x, double y)>();

    [Fact]
    public void ANewerPlayerMark_DoesNotMaskACommanderMark()
    {
        // The commander's (rank 1) is older; the player's (rank 0) next to it is the one that dims.
        var marks = new List<(double, double, double, int)> { (0, 0, 1, 1), (30, 0, 5, 0) };
        Assert.Equal(new[] { false, true }, MapBoxRules.Masked(marks, NoLocks));
    }

    [Fact]
    public void WithinARank_TheNewestWins()
    {
        var commanders = new List<(double, double, double, int)> { (0, 0, 1, 1), (30, 0, 2, 1) };
        Assert.Equal(new[] { true, false }, MapBoxRules.Masked(commanders, NoLocks));
        var players = new List<(double, double, double, int)> { (0, 0, 1, 0), (30, 0, 2, 0) };
        Assert.Equal(new[] { true, false }, MapBoxRules.Masked(players, NoLocks));
        // Apart, nothing is masked.
        Assert.Equal(new[] { false, false }, MapBoxRules.Masked(new List<(double, double, double, int)> { (0, 0, 1, 1), (300, 0, 5, 0) }, NoLocks));
    }

    [Fact]
    public void OnTheHud_TheCommandersLabelStays()
    {
        var spots = new List<LabelSpot> { new LabelSpot(0, 0, 1, rank: 1), new LabelSpot(10, 0, 9, rank: 0) };
        Assert.Equal(new[] { true, false }, LabelSpread.Shown(spots, 10));
        var players = new List<LabelSpot> { new LabelSpot(0, 0, 1), new LabelSpot(10, 0, 9) };
        Assert.Equal(new[] { false, true }, LabelSpread.Shown(players, 10));
    }
}

public class CommanderOnePerUnitTests
{
    private const ulong Gerry = 1, Seb = 2;

    private static Ping Player(ulong sender, uint id, uint unit, double created) => new Ping(sender, id, PingKind.Target, 0, 0, unit, created);

    private static Ping Commander(uint id, uint unit, double created, string label = "Strike") =>
        new Ping(PingRules.ServerSender, id, PingKind.Target, 0, 0, unit, created, PingSource.MissionTarget, 0, null, label, 0);

    [Fact]
    public void TheCommanderTakesOverAUnit_ThePlayerPingLeaves()
    {
        var book = new PingBook();
        book.Add(Player(Gerry, 1, 77, 10), 10);
        Assert.Equal(AddResult.Added, book.Add(Commander(500, 77, 11), 11));
        Assert.Single(book.LastMerged);
        Assert.Empty(book.Of(Gerry));
        Assert.True(book.CommanderOn(77, 12));
    }

    [Fact]
    public void APlayerPingOnACommanderTarget_IsNotKept()
    {
        var book = new PingBook();
        book.Add(Commander(500, 77, 10), 10);
        Assert.Equal(AddResult.Superseded, book.Add(Player(Seb, 3, 77, 20), 20));
        Assert.Empty(book.Of(Seb));
        // The commander's marker stays, and a ping on another unit is fine.
        Assert.True(book.CommanderOn(77, 21));
        Assert.Equal(AddResult.Added, book.Add(Player(Seb, 4, 78, 21), 21));
    }

    [Fact]
    public void ThePick_CountsCommanderTargetsAsTaken()
    {
        var book = new PingBook();
        book.Add(Commander(500, 77, 10), 10);
        book.Add(Commander(501, 0, 10, "Recon I9"), 10);
        Assert.Equal(new HashSet<uint> { 77 }, book.CommanderUnits(11));
        // The nearer unit is the commander's: the other one in range is picked.
        var candidates = new List<(double, bool)> { (100, true), (400, false) };
        Assert.Equal(1, MapPickRules.Choose(candidates, 10000));
        Assert.False(CommanderLabels.AllowsPlayerPing(commanderOnUnit: true));
        Assert.True(CommanderLabels.AllowsPlayerPing(commanderOnUnit: false));
    }
}

public class CommanderLookTests
{
    private static Ping Server(PingKind kind, uint unit, string label) =>
        new Ping(PingRules.ServerSender, 9, kind, 0, 0, unit, 0, PingSource.MissionTarget, 0, null, label, 0);

    [Fact]
    public void TheTopLines()
    {
        Assert.Equal("CMD PRIO TGT", PingLines.TopLine(PingLookKind.EnemyUnit, commander: true));
        Assert.Equal("CMD PRIO TGT", PingLines.TopLine(PingLookKind.FriendlyUnit, commander: true));
        Assert.Equal("TGT", PingLines.TopLine(PingLookKind.EnemyUnit, commander: false));
        Assert.Null(PingLines.TopLine(PingLookKind.Ground, commander: true));
        Assert.Equal("RECON", PingLines.Recon);
        // While locked the line stays above the code (phase 18).
        Assert.StartsWith("CMD PRIO TGT\n", PingLines.LockedHudText(PingLines.Commander, false));
    }

    [Fact]
    public void ReconIsTheGroundTarget()
    {
        Assert.True(CommanderLabels.IsRecon(Server(PingKind.Ground, 0, "Recon I9")));
        Assert.False(CommanderLabels.IsRecon(Server(PingKind.Target, 77, "Strike")));
        Assert.True(CommanderLabels.IsCommander(Server(PingKind.Target, 77, "Strike")));
        Assert.False(CommanderLabels.IsCommander(new Ping(1, 1, PingKind.Target, 0, 0, 77, 0)));
    }

    [Theory]
    [InlineData("Strike")]
    [InlineData("SEAD")]
    [InlineData("Hunt")]
    [InlineData("")]
    [InlineData(null)]
    public void TheSenderColumn_ForAUnitTarget_IsCmdPrioTgt_WhateverTheMission(string label) =>
        Assert.Equal("CMD PRIO TGT", CommanderLabels.Sender(Server(PingKind.Target, 77, label)));

    [Fact]
    public void TheSenderColumn_ForRecon_IsRecon() =>
        Assert.Equal("RECON", CommanderLabels.Sender(Server(PingKind.Ground, 0, "Recon I9")));

    [Fact]
    public void ThePngRow_ReadsLikeTheCommandersTarget()
    {
        var book = new PingBook();
        book.Add(Server(PingKind.Target, 77, "SEAD"), 0);
        List<PingRow> rows = PingList.Rows(book, 30, 1, p => (p.X, p.Z), id => "?", null);
        PingRow row = rows.Single();
        Assert.Equal("CMD PRIO TGT", row.Sender);
        Assert.Equal("CMD PRIO TGT", row.KindLabel);
        // TTL 0: kept until the commander removes it, the timer blank.
        Assert.Equal("", row.RemainingLabel);
    }
}

public class CommanderColourTests
{
    [Theory]
    [InlineData("#FFEB04", 7)] // the game's map lock yellow (Seb accepted 7.4)
    [InlineData("#FFEE2F", 6)] // the target designation yellow
    [InlineData("#00FF00", 20)] // the HUD and lock green
    [InlineData("#80FF83", 20)] // the panel green
    [InlineData("#FFA726", 30)] // the enemy ping orange
    [InlineData("#00F5C4", 30)] // the friendly ping teal
    [InlineData("#FFB800", 20)] // the Primeva orange
    [InlineData("#FFFFFF", 30)] // white
    public void TheLemon_StaysApart(string other, double least)
    {
        double d = ColourDistance.DeltaE2000(PingColours.CommanderDefault, other);
        Assert.True(d >= least, PingColours.CommanderDefault + " vs " + other + ": " + d.ToString("0.0"));
    }

    [Theory]
    [InlineData(3, "#00FF00", "#F2FF00")]
    [InlineData(1, "#00FF00", "#F2FF00")]
    [InlineData(4, "#00FF00", "#00FF00")]
    [InlineData(3, "#123456", "#123456")]
    public void Version4_MovesTheUntouchedGreen(int version, string stored, string expected)
    {
        var set = new PingColourSet();
        set.Load("{\n  \"version\": " + version + ",\n  \"colours\": {\n    \"commanderMission\": \"" + stored + "\"\n  }\n}\n", out _);
        Assert.Equal(expected, set.Commander(PingSource.MissionTarget));
    }

    [Fact]
    public void TheOldRequestAndObjectiveSlots_AreSkipped()
    {
        var set = new PingColourSet();
        set.Load("{\n  \"version\": 3,\n  \"colours\": {\n    \"commanderRequest\": \"#FFAA00\",\n    \"commanderObjective\": \"#FFAA00\"\n  }\n}\n",
            out List<string> skipped);
        Assert.Equal(new[] { "commanderRequest", "commanderObjective" }, skipped);
        Assert.Equal("#F2FF00", set.Commander(PingSource.MissionTarget));
    }
}
