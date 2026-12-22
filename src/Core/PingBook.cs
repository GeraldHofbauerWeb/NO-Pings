using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    public enum AddResult
    {
        /// <summary>A new ping.</summary>
        Added,
        /// <summary>The sender already had a ping with this id; the new one took its place.</summary>
        Replaced,
        /// <summary>Not a kind the book carries (only ground pings and target designations), or no sender.</summary>
        Rejected,
        /// <summary>Its age already exceeds the lifetime of its kind.</summary>
        Expired,
        /// <summary>
        /// Phase 21 (Seb, 2026-12-21: one ping per unit): a newer player ping on the same unit is already there; this one
        /// is not kept.
        /// </summary>
        Superseded,
    }

    /// <summary>
    /// The active pings of all players, one list per sender in the order they were placed.
    /// - At most <see cref="PingLimits.MaxPerSender"/> per sender: a new one drops that sender's oldest.
    /// - Each kind has a lifetime; <see cref="Sweep"/> removes the expired ones.
    /// - Remove-last and clear-all act on one sender.
    /// Every change bumps <see cref="Revision"/>, so views rebuild only when something changed.
    /// </summary>
    public sealed class PingBook
    {
        private readonly Dictionary<ulong, List<Ping>> bySender = new Dictionary<ulong, List<Ping>>();

        public PingBook(PingLimits limits = null)
        {
            Limits = limits ?? new PingLimits();
        }

        /// <summary>
        /// One lifetime per kind for every ping on this client, own ones included (Gerry, 2026-12-20). Expiry is worked
        /// out from these limits each time, so a changed lifetime applies to the pings already there.
        /// </summary>
        public PingLimits Limits { get; private set; }

        /// <summary>Sets new limits; a lower cap drops each sender's oldest at once. Returns the dropped ones.</summary>
        public List<Ping> ApplyLimits(PingLimits limits)
        {
            Limits = limits ?? new PingLimits();
            var dropped = new List<Ping>();
            foreach (KeyValuePair<ulong, List<Ping>> kv in bySender)
            {
                // The server's markers have their own bound, not a player's cap.
                if (kv.Key == PingRules.ServerSender) continue;
                List<Ping> list = kv.Value;
                foreach (PingKind representative in new[] { PingKind.Ground, PingKind.Waypoint })
                {
                    int group = CapGroup(representative);
                    int cap = Limits.CapFor(representative);
                    while (list.Count(p => CapGroup(p.Kind) == group) > cap)
                    {
                        int oldest = list.FindIndex(p => CapGroup(p.Kind) == group);
                        dropped.Add(list[oldest]);
                        list.RemoveAt(oldest);
                    }
                }
            }
            Revision++;
            return dropped;
        }
        public int Revision { get; private set; }
        public int Count
        {
            get
            {
                int n = 0;
                foreach (List<Ping> list in bySender.Values) n += list.Count;
                return n;
            }
        }

        /// <param name="dropped">The sender's oldest ping when the new one exceeded the cap, otherwise null.</param>
        public AddResult Add(Ping ping, double now, out Ping dropped)
        {
            dropped = null;
            LastMerged.Clear();
            if (ping == null || ping.Sender == 0 || !PingRules.Carried(ping.Kind)) return AddResult.Rejected;
            if (IsExpired(ping, now)) return AddResult.Expired;
            // Phase 21 (Seb, 2026-12-21): one player ping per unit. Of two on the same unit (two senders, or a sender's
            // duplicates from an older client) the newest stays, on every client and the server half alike, whatever
            // order they arrive in; no wire message is needed.
            if (OnePerUnit(ping))
            {
                // Phase 24 (Seb, 2026-12-22): no player ping on a commander target; the commander's marker stays.
                if (CommanderOn(ping.UnitId, now)) return AddResult.Superseded;
                var same = new List<Ping>();
                foreach (List<Ping> l in bySender.Values)
                    foreach (Ping p in l)
                        if (OnePerUnit(p) && p.UnitId == ping.UnitId && !(p.Sender == ping.Sender && p.Id == ping.Id) && !IsExpired(p, now))
                            same.Add(p);
                if (same.Any(p => p.Created > ping.Created)) return AddResult.Superseded;
                foreach (Ping p in same)
                {
                    bySender[p.Sender].Remove(p);
                    LastMerged.Add(p);
                }
            }
            else if (CommanderTarget(ping))
            {
                // Phase 24 (Seb): the commander takes over a unit: the player pings on it leave the book (on every
                // client alike, so no wire message is needed); server markers are never removed by player pings.
                foreach (List<Ping> l in bySender.Values)
                    foreach (Ping p in l.Where(p => OnePerUnit(p) && p.UnitId == ping.UnitId).ToList())
                    {
                        l.Remove(p);
                        LastMerged.Add(p);
                    }
            }
            if (!bySender.TryGetValue(ping.Sender, out List<Ping> list))
                bySender[ping.Sender] = list = new List<Ping>();
            int existing = list.FindIndex(p => p.Id == ping.Id);
            // An edit (the same creation time within half a second, also when rebuilt from a line's age: a waypoint's new
            // height, phase 8) keeps its place, so it does not become the newest for the cap; a newer copy of the same id
            // moves to the end as before.
            if (existing >= 0 && Math.Abs(list[existing].Created - ping.Created) < 0.5) list[existing] = ping;
            else
            {
                if (existing >= 0) list.RemoveAt(existing);
                list.Add(ping);
            }
            // Each cap group on its own: pings (ground and target together) and waypoints.
            int group = CapGroup(ping.Kind);
            int inGroup = 0;
            foreach (Ping p in list) if (CapGroup(p.Kind) == group) inGroup++;
            if (inGroup > (ping.IsServer ? PingLimits.MaxServerPings : Limits.CapFor(ping.Kind)))
            {
                int oldest = list.FindIndex(p => CapGroup(p.Kind) == group);
                dropped = list[oldest];
                list.RemoveAt(oldest);
            }
            Revision++;
            return existing >= 0 ? AddResult.Replaced : AddResult.Added;
        }

        public AddResult Add(Ping ping, double now) => Add(ping, now, out _);

        /// <summary>The pings the last <see cref="Add"/> took out because the new one is on the same unit (phase 21).</summary>
        public List<Ping> LastMerged { get; } = new List<Ping>();

        /// <summary>A player's ping on a unit (not a server marker): one per unit (phase 21).</summary>
        public static bool OnePerUnit(Ping p) => p != null && p.Kind == PingKind.Target && !p.IsServer && p.UnitId != 0;

        /// <summary>The commander's mission target on a unit (phase 24): it ranks above player pings on that unit.</summary>
        public static bool CommanderTarget(Ping p) =>
            p != null && p.IsServer && p.Source == PingSource.MissionTarget && p.Kind == PingKind.Target && p.UnitId != 0;

        /// <summary>Whether the commander has an active mission target on that unit.</summary>
        public bool CommanderOn(uint unitId, double now) =>
            unitId != 0 && bySender.Values.Any(l => l.Any(p => CommanderTarget(p) && p.UnitId == unitId && !IsExpired(p, now)));

        /// <summary>The units with an active commander target (phase 24: the pick counts them as taken).</summary>
        public HashSet<uint> CommanderUnits(double now)
        {
            var set = new HashSet<uint>();
            foreach (List<Ping> list in bySender.Values)
                foreach (Ping p in list)
                    if (CommanderTarget(p) && !IsExpired(p, now)) set.Add(p.UnitId);
            return set;
        }

        /// <summary>The sender's active ping on that unit, or null (phase 21: a press on it refreshes it).</summary>
        public Ping OnUnit(ulong sender, uint unitId, double now) =>
            unitId == 0 || !bySender.TryGetValue(sender, out List<Ping> list) ? null
                : list.LastOrDefault(p => OnePerUnit(p) && p.UnitId == unitId && !IsExpired(p, now));

        /// <summary>The units with an active player ping from anyone (phase 21: the map pick prefers the others).</summary>
        public HashSet<uint> PingedUnits(double now)
        {
            var set = new HashSet<uint>();
            foreach (List<Ping> l in bySender.Values)
                foreach (Ping p in l)
                    if (OnePerUnit(p) && !IsExpired(p, now)) set.Add(p.UnitId);
            return set;
        }

        private static int CapGroup(PingKind kind) => kind == PingKind.Waypoint ? 1 : 0;

        /// <summary>Removes and returns the sender's most recently placed ping (not a waypoint), or null when he has none.</summary>
        public Ping RemoveLast(ulong sender)
        {
            if (!bySender.TryGetValue(sender, out List<Ping> list)) return null;
            int index = list.FindLastIndex(p => p.Category == PingCategory.Ping);
            if (index < 0) return null;
            Ping last = list[index];
            list.RemoveAt(index);
            Revision++;
            return last;
        }

        /// <summary>Removes one category of a sender's entries (his pings, or his waypoints); returns how many.</summary>
        public int Clear(ulong sender, PingCategory category)
        {
            if (!bySender.TryGetValue(sender, out List<Ping> list)) return 0;
            int n = list.RemoveAll(p => p.Category == category);
            if (n > 0) Revision++;
            return n;
        }

        public Ping Get(ulong sender, uint id) =>
            bySender.TryGetValue(sender, out List<Ping> list) ? list.Find(p => p.Id == id) : null;

        public bool Remove(ulong sender, uint id)
        {
            if (!bySender.TryGetValue(sender, out List<Ping> list)) return false;
            int index = list.FindIndex(p => p.Id == id);
            if (index < 0) return false;
            list.RemoveAt(index);
            Revision++;
            return true;
        }

        /// <summary>Removes all pings of one sender; returns how many there were.</summary>
        public int Clear(ulong sender)
        {
            if (!bySender.TryGetValue(sender, out List<Ping> list)) return 0;
            bySender.Remove(sender);
            if (list.Count > 0) Revision++;
            return list.Count;
        }

        public void ClearAll()
        {
            if (bySender.Count == 0) return;
            bySender.Clear();
            Revision++;
        }

        /// <summary>Removes the pings whose lifetime has run out and returns them.</summary>
        public List<Ping> Sweep(double now)
        {
            var removed = new List<Ping>();
            foreach (List<Ping> list in bySender.Values)
            {
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (!IsExpired(list[i], now)) continue;
                    removed.Add(list[i]);
                    list.RemoveAt(i);
                }
            }
            if (removed.Count > 0) Revision++;
            return removed;
        }

        /// <summary>All entries that are still alive, oldest first.</summary>
        public List<Ping> Snapshot(double now) =>
            bySender.Values.SelectMany(l => l).Where(p => !IsExpired(p, now)).OrderBy(p => p.Created).ToList();

        /// <summary>The live entries of one category, oldest first.</summary>
        public List<Ping> Snapshot(double now, PingCategory category) => Snapshot(now).Where(p => p.Category == category).ToList();

        /// <summary>One sender's pings in the order he placed them.</summary>
        public IReadOnlyList<Ping> Of(ulong sender) =>
            bySender.TryGetValue(sender, out List<Ping> list) ? (IReadOnlyList<Ping>)list.ToList() : new Ping[0];

        public IEnumerable<ulong> Senders => bySender.Where(kv => kv.Value.Count > 0).Select(kv => kv.Key).ToList();

        public double ExpiresAt(Ping ping) => ping.Created + Limits.LifetimeOf(ping);

        public bool IsExpired(Ping ping, double now) => now >= ExpiresAt(ping);
    }
}
