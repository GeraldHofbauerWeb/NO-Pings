using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    public enum PeerState
    {
        /// <summary>A teammate we said hello to (or are about to); no answer yet.</summary>
        Pending,
        /// <summary>Answered a hello, or said hello himself: he runs NO-Pings.</summary>
        Modded,
        /// <summary>Never answered; no more hellos until he leaves and comes back.</summary>
        Silent,
    }

    /// <summary>
    /// Which teammates run the mod. The game side feeds it the current teammates (from the game's player list) and
    /// what arrives; it says whom to greet when. Hellos go out when a teammate shows up and then after the back-off
    /// delays; a teammate who never answers turns silent. Pure logic, the clock is passed in.
    /// </summary>
    public sealed class PeerRoster
    {
        /// <summary>Delay before each hello, counted from the previous one: right away, then after 3, 7, 20 and 60 s
        /// (about 90 s in all, enough for a teammate who is still loading). After the last one he is silent.</summary>
        public static readonly double[] DefaultHelloDelays = { 0, 3, 7, 20, 60 };

        private sealed class Peer
        {
            public PeerState State;
            public int HellosSent;
            public double NextHello;
        }

        private readonly Dictionary<ulong, Peer> peers = new Dictionary<ulong, Peer>();
        private readonly double[] delays;

        /// <summary>How long to wait for an answer to the last hello before giving up.</summary>
        public double AnswerTimeout { get; set; } = 10;

        public PeerRoster(double[] helloDelays = null)
        {
            delays = helloDelays ?? DefaultHelloDelays;
            if (delays.Length == 0) throw new ArgumentException("needs at least one hello delay");
        }

        /// <summary>
        /// Brings the roster up to date with the current teammates. New ones are greeted on the next
        /// <see cref="DueHellos"/>; those no longer on the team are dropped and added to <paramref name="left"/>.
        /// </summary>
        public void SetTeammates(IEnumerable<ulong> teammates, double now, List<ulong> left)
        {
            var current = new HashSet<ulong>(teammates.Where(id => id != 0));
            foreach (ulong id in peers.Keys.Where(id => !current.Contains(id)).ToList())
            {
                peers.Remove(id);
                left?.Add(id);
            }
            foreach (ulong id in current)
            {
                if (!peers.ContainsKey(id))
                    peers[id] = new Peer { State = PeerState.Pending, NextHello = now + delays[0] };
            }
        }

        /// <summary>
        /// Adds the teammates due a hello now to <paramref name="due"/> and books the next attempt. A teammate who has
        /// not answered <see cref="AnswerTimeout"/> seconds after the last hello turns silent.
        /// </summary>
        public void DueHellos(double now, List<ulong> due)
        {
            foreach (KeyValuePair<ulong, Peer> kv in peers)
            {
                Peer p = kv.Value;
                if (p.State != PeerState.Pending || now < p.NextHello) continue;
                if (p.HellosSent >= delays.Length)
                {
                    p.State = PeerState.Silent;
                    continue;
                }
                due.Add(kv.Key);
                p.HellosSent++;
                p.NextHello = now + (p.HellosSent < delays.Length ? delays[p.HellosSent] : AnswerTimeout);
            }
        }

        /// <summary>A hello arrived. Returns false for someone who is not a teammate.</summary>
        public bool OnHello(ulong id) => MarkModded(id);

        /// <summary>A hello-ack arrived. Returns false for someone who is not a teammate.</summary>
        public bool OnAck(ulong id) => MarkModded(id);

        private bool MarkModded(ulong id)
        {
            if (!peers.TryGetValue(id, out Peer p)) return false;
            p.State = PeerState.Modded;
            return true;
        }

        public bool IsTeammate(ulong id) => peers.ContainsKey(id);

        public bool IsModded(ulong id) => peers.TryGetValue(id, out Peer p) && p.State == PeerState.Modded;

        public PeerState? StateOf(ulong id) => peers.TryGetValue(id, out Peer p) ? p.State : (PeerState?)null;

        public List<ulong> Modded => peers.Where(kv => kv.Value.State == PeerState.Modded).Select(kv => kv.Key).ToList();

        public List<ulong> All => peers.Keys.ToList();

        public void Clear() => peers.Clear();
    }

    /// <summary>A token bucket per sender: a burst of <c>capacity</c> messages, then <c>perSecond</c>.</summary>
    public sealed class RateLimiter
    {
        private readonly double capacity;
        private readonly double perSecond;
        private readonly Dictionary<ulong, (double tokens, double at)> buckets = new Dictionary<ulong, (double, double)>();

        public RateLimiter(double capacity = 20, double perSecond = 5)
        {
            this.capacity = capacity;
            this.perSecond = perSecond;
        }

        public bool Allow(ulong sender, double now)
        {
            (double tokens, double at) = buckets.TryGetValue(sender, out var b) ? b : (capacity, now);
            tokens = Math.Min(capacity, tokens + Math.Max(0, now - at) * perSecond);
            bool ok = tokens >= 1;
            if (ok) tokens -= 1;
            buckets[sender] = (tokens, now);
            return ok;
        }

        public void Forget(ulong sender) => buckets.Remove(sender);

        public void Clear() => buckets.Clear();
    }
}
