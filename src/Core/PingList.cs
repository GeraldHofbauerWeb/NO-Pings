using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>One row of the "Pings" page on the map's PNG tab.</summary>
    public sealed class PingRow
    {
        public Ping Ping { get; internal set; }
        public bool Own { get; internal set; }
        /// <summary>"Ground" or "Target".</summary>
        public string KindLabel { get; internal set; }
        public string Sender { get; internal set; }
        /// <summary>"12.3 km / 6.7 nm", or empty without a position to measure from.</summary>
        public string DistanceLabel { get; internal set; }
        /// <summary>"1:25" (minutes and seconds left).</summary>
        public string RemainingLabel { get; internal set; }
        public double RemainingSeconds { get; internal set; }
    }

    /// <summary>The list of active pings as the PNG tab shows it: newest first, with what is left of each.</summary>
    public static class PingList
    {
        /// <param name="where">The ping's current map position (a target follows its unit).</param>
        /// <param name="nameOf">The sender's display name.</param>
        /// <param name="viewer">Where distances are measured from (own aircraft or camera), or null.</param>
        /// <param name="shows">Whether the player wants to see this ping at all (the display toggles).</param>
        /// <param name="formatDistance">Metres to text; in the game its own UnitConverter.DistanceReading, so the list
        /// follows the player's unit setting. Default: <see cref="Distance.Label"/>.</param>
        /// <param name="rangeOf">Phase 15: the range as the game measures it (3D from the own aircraft, "" without one);
        /// when given it replaces the horizontal one from <paramref name="viewer"/>.</param>
        public static List<PingRow> Rows(PingBook book, double now, ulong self, Func<Ping, (double x, double z)> where,
            Func<ulong, string> nameOf, (double x, double z)? viewer, Func<Ping, bool> shows = null, Func<double, string> formatDistance = null,
            Func<Ping, string> rangeOf = null)
        {
            var rows = new List<PingRow>();
            formatDistance = formatDistance ?? Distance.Label;
            foreach (Ping p in book.Snapshot(now, PingCategory.Ping).OrderByDescending(p => p.Created))
            {
                if (shows != null && !shows(p)) continue;
                double left = Math.Max(0, book.ExpiresAt(p) - now);
                string distance = "";
                if (rangeOf != null) distance = rangeOf(p) ?? "";
                else if (viewer.HasValue)
                {
                    (double x, double z) at = where(p);
                    distance = formatDistance(Distance.Metres(viewer.Value.x, viewer.Value.z, at.x, at.z));
                }
                rows.Add(new PingRow
                {
                    Ping = p,
                    Own = p.Sender == self,
                    KindLabel = KindLabelOf(p),
                    Sender = p.Sender == self ? "You" : p.IsServer ? ServerName(p) : nameOf(p.Sender),
                    DistanceLabel = distance,
                    RemainingSeconds = left,
                    // A server ping without a TTL stays until the commander removes it.
                    RemainingLabel = double.IsInfinity(left) ? "" : Clock(left),
                });
            }
            return rows;
        }

        /// <summary>"Ground", "Target"; for server pings the toggle they belong to.</summary>
        public static string KindLabelOf(Ping p)
        {
            if (p.Source == PingSource.MissionTarget) return "Mission target";
            if (p.Source == PingSource.AcceptedRequest) return "Request";
            if (p.Source == PingSource.Objective) return "Objective";
            return p.Kind == PingKind.Target ? "Target" : "Ground";
        }

        /// <summary>A server ping's name in lists and labels: its label, else "Commander".</summary>
        public static string ServerName(Ping p) => string.IsNullOrEmpty(p.Label) ? "Commander" : p.Label;

        /// <summary>"m:ss", rounded up so a ping never shows 0:00 while it is still there.</summary>
        public static string Clock(double seconds)
        {
            int s = (int)Math.Ceiling(Math.Max(0, seconds));
            return (s / 60).ToString(CultureInfo.InvariantCulture) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
