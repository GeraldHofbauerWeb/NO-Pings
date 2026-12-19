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

        /// <summary>Sets new limits; a lower cap drops each sender's oldest pings at once. Returns the dropped ones.</summary>
        public List<Ping> ApplyLimits(PingLimits limits)
        {
            Limits = limits ?? new PingLimits();
            var dropped = new List<Ping>();
            foreach (List<Ping> list in bySender.Values)
            {
                while (list.Count > Limits.MaxPerSender)
                {
                    dropped.Add(list[0]);
                    list.RemoveAt(0);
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
            if (ping == null || ping.Sender == 0 || !PingRules.CarriedInPhase1(ping.Kind)) return AddResult.Rejected;
            if (IsExpired(ping, now)) return AddResult.Expired;
            if (!bySender.TryGetValue(ping.Sender, out List<Ping> list))
                bySender[ping.Sender] = list = new List<Ping>();
            int existing = list.FindIndex(p => p.Id == ping.Id);
            if (existing >= 0) list.RemoveAt(existing);
            list.Add(ping);
            if (list.Count > Limits.MaxPerSender)
            {
                dropped = list[0];
                list.RemoveAt(0);
            }
            Revision++;
            return existing >= 0 ? AddResult.Replaced : AddResult.Added;
        }

        public AddResult Add(Ping ping, double now) => Add(ping, now, out _);

        /// <summary>Removes and returns the sender's most recently placed ping, or null when he has none.</summary>
        public Ping RemoveLast(ulong sender)
        {
            if (!bySender.TryGetValue(sender, out List<Ping> list) || list.Count == 0) return null;
            Ping last = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            Revision++;
            return last;
        }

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

        /// <summary>All pings that are still alive, oldest first.</summary>
        public List<Ping> Snapshot(double now) =>
            bySender.Values.SelectMany(l => l).Where(p => !IsExpired(p, now)).OrderBy(p => p.Created).ToList();

        /// <summary>One sender's pings in the order he placed them.</summary>
        public IReadOnlyList<Ping> Of(ulong sender) =>
            bySender.TryGetValue(sender, out List<Ping> list) ? (IReadOnlyList<Ping>)list.ToList() : new Ping[0];

        public IEnumerable<ulong> Senders => bySender.Where(kv => kv.Value.Count > 0).Select(kv => kv.Key).ToList();

        public double ExpiresAt(Ping ping) => ping.Created + Limits.LifetimeOf(ping.Kind);

        public bool IsExpired(Ping ping, double now) => now >= ExpiresAt(ping);
    }
}
