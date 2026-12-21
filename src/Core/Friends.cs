using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace NOPings.Core
{
    public enum FriendStatus
    {
        None,
        /// <summary>We asked him; no answer yet.</summary>
        RequestSent,
        /// <summary>He asked us; we have not answered yet.</summary>
        RequestReceived,
        /// <summary>Wingmen: both agreed.</summary>
        Friend,
    }

    /// <summary>What the game side must do after a friend book operation.</summary>
    public enum FriendOutcome
    {
        Nothing,
        /// <summary>Send him a request.</summary>
        SendRequest,
        /// <summary>Send him "accepted" (we are wingmen now).</summary>
        SendAccept,
        /// <summary>Send him "declined".</summary>
        SendDecline,
        /// <summary>Tell him we are no longer wingmen.</summary>
        SendUnfriend,
        /// <summary>A request arrived: show it.</summary>
        ShowRequest,
        /// <summary>We became wingmen (he accepted, or we both asked).</summary>
        BecameFriends,
        /// <summary>He declined our request.</summary>
        Declined,
        /// <summary>He removed us.</summary>
        Removed,
    }

    public sealed class FriendEntry
    {
        public ulong SteamId { get; internal set; }
        public FriendStatus Status { get; internal set; }
        /// <summary>Sharing on: waypoints (and, with the team switched off, pings) go to him, and his waypoints show.</summary>
        public bool Selected { get; internal set; } = true;
        /// <summary>A colour the player picked ("#RRGGBB"), or null for the one made from his Steam ID.</summary>
        public string Colour { get; internal set; }
        public string Name { get; internal set; }
        /// <summary>When the open request was made (local clock), for its timeout.</summary>
        public double RequestAt { get; internal set; }
    }

    /// <summary>
    /// The player's wingmen (Gerry, 2026-12-19/20): mutual (both agree), several, kept by Steam ID across rounds and
    /// servers, each with a colour (made from the Steam ID by default) and a sharing switch. A wingman who leaves the
    /// server drops out of the visible list (the game side shows only those online) and comes back with his switch as
    /// it was, because the book keeps it. Pure logic; the clock is passed in.
    /// </summary>
    public sealed class FriendBook
    {
        /// <summary>An unanswered request is dropped after this many seconds.</summary>
        public const double RequestTimeout = 120;

        private readonly Dictionary<ulong, FriendEntry> entries = new Dictionary<ulong, FriendEntry>();

        public int Revision { get; private set; }

        public FriendEntry Get(ulong id) => entries.TryGetValue(id, out FriendEntry e) ? e : null;

        public FriendStatus StatusOf(ulong id) => Get(id)?.Status ?? FriendStatus.None;

        public bool IsFriend(ulong id) => StatusOf(id) == FriendStatus.Friend;

        /// <summary>A wingman with sharing on.</summary>
        public bool IsSelectedFriend(ulong id) => Get(id) is FriendEntry e && e.Status == FriendStatus.Friend && e.Selected;

        public List<FriendEntry> Friends => entries.Values.Where(e => e.Status == FriendStatus.Friend).OrderBy(e => e.SteamId).ToList();

        public List<FriendEntry> IncomingRequests => entries.Values.Where(e => e.Status == FriendStatus.RequestReceived).OrderBy(e => e.RequestAt).ToList();

        public List<FriendEntry> OutgoingRequests => entries.Values.Where(e => e.Status == FriendStatus.RequestSent).OrderBy(e => e.RequestAt).ToList();

        /// <summary>The player asks him (Mod+Select on a friendly player).</summary>
        public FriendOutcome Ask(ulong id, double now, string name = null)
        {
            FriendEntry e = Entry(id, name);
            switch (e.Status)
            {
                case FriendStatus.Friend:
                    return FriendOutcome.Nothing;
                case FriendStatus.RequestReceived:
                    // He asked first: asking back is accepting.
                    e.Status = FriendStatus.Friend;
                    Revision++;
                    return FriendOutcome.SendAccept;
                default:
                    e.Status = FriendStatus.RequestSent;
                    e.RequestAt = now;
                    Revision++;
                    return FriendOutcome.SendRequest;
            }
        }

        /// <summary>His request arrived.</summary>
        public FriendOutcome OnRequest(ulong id, double now, string name = null)
        {
            FriendEntry e = Entry(id, name);
            switch (e.Status)
            {
                case FriendStatus.Friend:
                    // He lost his list (new install); confirm again so both sides agree.
                    return FriendOutcome.SendAccept;
                case FriendStatus.RequestSent:
                    // Both asked: wingmen.
                    e.Status = FriendStatus.Friend;
                    Revision++;
                    return FriendOutcome.SendAccept;
                default:
                    e.Status = FriendStatus.RequestReceived;
                    e.RequestAt = now;
                    Revision++;
                    return FriendOutcome.ShowRequest;
            }
        }

        /// <summary>The player accepts his request.</summary>
        public FriendOutcome Accept(ulong id)
        {
            FriendEntry e = Get(id);
            if (e == null || e.Status != FriendStatus.RequestReceived) return FriendOutcome.Nothing;
            e.Status = FriendStatus.Friend;
            Revision++;
            return FriendOutcome.SendAccept;
        }

        /// <summary>The player declines his request.</summary>
        public FriendOutcome Decline(ulong id)
        {
            FriendEntry e = Get(id);
            if (e == null || e.Status != FriendStatus.RequestReceived) return FriendOutcome.Nothing;
            entries.Remove(id);
            Revision++;
            return FriendOutcome.SendDecline;
        }

        /// <summary>His answer to our request arrived.</summary>
        public FriendOutcome OnAnswer(ulong id, bool accepted)
        {
            FriendEntry e = Get(id);
            if (e == null) return FriendOutcome.Nothing;
            if (accepted)
            {
                if (e.Status == FriendStatus.Friend) return FriendOutcome.Nothing;
                if (e.Status != FriendStatus.RequestSent) return FriendOutcome.Nothing;
                e.Status = FriendStatus.Friend;
                Revision++;
                return FriendOutcome.BecameFriends;
            }
            if (e.Status != FriendStatus.RequestSent) return FriendOutcome.Nothing;
            entries.Remove(id);
            Revision++;
            return FriendOutcome.Declined;
        }

        /// <summary>The player removes a wingman.</summary>
        public FriendOutcome Remove(ulong id)
        {
            if (!IsFriend(id)) return FriendOutcome.Nothing;
            entries.Remove(id);
            Revision++;
            return FriendOutcome.SendUnfriend;
        }

        /// <summary>He removed us.</summary>
        public FriendOutcome OnUnfriend(ulong id)
        {
            if (!entries.ContainsKey(id)) return FriendOutcome.Nothing;
            entries.Remove(id);
            Revision++;
            return FriendOutcome.Removed;
        }

        /// <summary>Drops requests older than <see cref="RequestTimeout"/>; returns them.</summary>
        public List<FriendEntry> Expire(double now)
        {
            List<FriendEntry> old = entries.Values
                .Where(e => (e.Status == FriendStatus.RequestSent || e.Status == FriendStatus.RequestReceived) && now - e.RequestAt >= RequestTimeout)
                .ToList();
            foreach (FriendEntry e in old) entries.Remove(e.SteamId);
            if (old.Count > 0) Revision++;
            return old;
        }

        public void SetSelected(ulong id, bool selected)
        {
            if (Get(id) is FriendEntry e && e.Selected != selected)
            {
                e.Selected = selected;
                Revision++;
            }
        }

        public void SetColour(ulong id, string colour)
        {
            if (Get(id) is FriendEntry e)
            {
                e.Colour = colour != null && PlayerColours.TryParse(colour, out _) ? colour.ToUpperInvariant() : null;
                Revision++;
            }
        }

        public void SetName(ulong id, string name)
        {
            if (Get(id) is FriendEntry e && !string.IsNullOrEmpty(name) && e.Name != name) e.Name = name;
        }

        /// <summary>The wingmen as one config line: "steamId:selected:#RRGGBB" joined by ';' (colour empty = automatic).
        /// Open requests are not kept.</summary>
        public string Serialize() =>
            string.Join(";", Friends.Select(e => e.SteamId.ToString(CultureInfo.InvariantCulture) + ":" + (e.Selected ? "1" : "0") + ":" + (e.Colour ?? "")));

        /// <summary>Reads <see cref="Serialize"/>'s line; broken entries are skipped. Returns how many were read.</summary>
        public int Load(string text)
        {
            entries.Clear();
            Revision++;
            if (string.IsNullOrWhiteSpace(text)) return 0;
            int n = 0;
            foreach (string part in text.Split(';'))
            {
                string[] f = part.Trim().Split(':');
                if (f.Length < 2 || !ulong.TryParse(f[0], NumberStyles.None, CultureInfo.InvariantCulture, out ulong id) || id == 0) continue;
                if (f[1] != "0" && f[1] != "1") continue;
                string colour = f.Length > 2 && PlayerColours.TryParse(f[2], out _) ? f[2].ToUpperInvariant() : null;
                entries[id] = new FriendEntry { SteamId = id, Status = FriendStatus.Friend, Selected = f[1] == "1", Colour = colour };
                n++;
            }
            return n;
        }

        private FriendEntry Entry(ulong id, string name)
        {
            if (!entries.TryGetValue(id, out FriendEntry e)) entries[id] = e = new FriendEntry { SteamId = id };
            if (!string.IsNullOrEmpty(name)) e.Name = name;
            return e;
        }
    }


    /// <summary>Who gets what (Gerry, 2026-12-20).</summary>
    public static class ShareRules
    {
        /// <summary>
        /// The receivers of an own entry among the modded teammates: pings go to the whole team while "Team" is on,
        /// otherwise only to the selected wingmen; waypoints only ever go to the selected wingmen.
        /// </summary>
        public static List<ulong> Receivers(PingCategory category, bool teamOn, IEnumerable<ulong> moddedTeammates, Func<ulong, bool> isSelectedFriend)
        {
            if (category == PingCategory.Ping && teamOn) return moddedTeammates.ToList();
            return moddedTeammates.Where(isSelectedFriend).ToList();
        }

        /// <summary>A received waypoint is kept only from a wingman (pairing is mutual, so he is ours too).</summary>
        public static bool AcceptWaypointFrom(ulong sender, FriendBook friends) => friends.IsFriend(sender);

        /// <summary>
        /// A received arrival radius (phase 8) is kept only from a wingman and only for one of his waypoints already in the
        /// book (it comes after the waypoint's line); null when taken, else why not.
        /// </summary>
        public static string RejectRadius(ulong sender, uint id, PingBook book, FriendBook friends)
        {
            if (!friends.IsFriend(sender)) return "not a wingman";
            Ping p = book.Get(sender, id);
            if (p == null) return "no such waypoint";
            return p.Kind == PingKind.Waypoint ? null : "not a waypoint";
        }

        /// <summary>A wingman's waypoints show while his sharing switch is on.</summary>
        public static bool ShowWaypointsOf(ulong sender, ulong self, FriendBook friends) => sender == self || friends.IsSelectedFriend(sender);
    }
}
