using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 30 (Gerry, 2026-12-30): a double lock. The first press of LOCK PINGS takes the players' targets, the next one adds
// the commander's; the target list decides whose turn it is, not a count of presses.
public class DoubleLockTests
{
    private static LockCandidate Unit(uint id, bool commander = false, double distance = 1000) =>
        new LockCandidate { UnitId = id, Enemy = true, Alive = true, Known = true, Commander = commander, Distance = distance };

    /// <summary>One press: the units it adds, which are then in the target list.</summary>
    private static List<uint> Press(LockCandidate[] pings, HashSet<uint> targets)
    {
        List<uint> added = LockPings.Order(pings.Select(c => { c.Locked = targets.Contains(c.UnitId); return c; }), targets.Count);
        targets.UnionWith(added);
        return added;
    }

    [Fact]
    public void PlayersFirst_ThenTheCommanders_ThenNothing()
    {
        LockCandidate[] pings = { Unit(1, distance: 900), Unit(8, true, 700), Unit(2, distance: 500), Unit(9, true, 100) };
        var targets = new HashSet<uint>();
        Assert.Equal(new uint[] { 1, 2 }, Press(pings, targets));
        Assert.Equal(new uint[] { 8, 9 }, Press(pings, targets));
        Assert.Empty(Press(pings, targets));
    }

    [Fact]
    public void PlayerTargetsLockedByHand_MakeTheFirstPressTheCommanders()
    {
        var targets = new HashSet<uint> { 1, 2 };
        Assert.Equal(new uint[] { 9 }, Press(new[] { Unit(1), Unit(2), Unit(9, true) }, targets));
    }

    [Fact]
    public void AnOpenPlayerTarget_ComesBeforeTheCommanders_WhateverWasPressedBefore()
    {
        LockCandidate[] pings = { Unit(1), Unit(2), Unit(9, true) };
        var targets = new HashSet<uint>();
        Press(pings, targets);
        // Unlocked by the player, or pinged since: a player's target is open again.
        targets.Remove(2);
        Assert.Equal(new uint[] { 2 }, Press(pings, targets));
        Assert.Equal(new uint[] { 3 }, Press(pings.Append(Unit(3)).ToArray(), targets));
        Assert.Equal(new uint[] { 9 }, Press(pings, targets));
    }

    [Fact]
    public void OtherLockedUnits_DoNotCountAsPlayerTargets()
    {
        var targets = new HashSet<uint> { 50, 51 };
        Assert.Equal(new uint[] { 1 }, Press(new[] { Unit(1), Unit(9, true) }, targets));
    }

    [Fact]
    public void ALockedUnitPingedByBoth_IsDone()
    {
        var targets = new HashSet<uint> { 5 };
        Assert.Equal(new uint[] { 9 }, Press(new[] { Unit(5, true), Unit(5), Unit(9, true) }, targets));
    }
}
