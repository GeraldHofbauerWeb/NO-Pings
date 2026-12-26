using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>
    /// The route of one owner as this client sees it (Gerry, 2026-12-20): his waypoints in placement order (WP1, WP2 ...),
    /// one of them current, those flown past done. The state is local: for a wingman's shared route the receiver's own
    /// aircraft decides what is done. Deselected waypoints (hidden on map and HUD) are skipped as current.
    /// The vanilla mission waypoints (ReachWaypointsObjective.CheckComplete) complete inside a 3D range around the point;
    /// here the range is horizontal and the height is ignored, as Gerry chose.
    /// Phase 8 (Seb, 2026-12-21): each waypoint may have its own arrival radius (the owner's, set at placing or on the WP
    /// tab, sent in its own line); a waypoint without one completes at the receiver's "radius for new waypoints".
    /// </summary>
    public sealed class RouteState
    {
        /// <summary>2 nm (Seb, 2026-12-20, phase 7); 1.5 km before 0.6.0.</summary>
        public const double DefaultArrivalRadius = PanelChoices.DefaultArrivalRadius;

        private readonly HashSet<(ulong, uint)> done = new HashSet<(ulong, uint)>();
        private readonly HashSet<(ulong, uint)> hidden = new HashSet<(ulong, uint)>();
        /// <summary>Each owner's current waypoint: its id and its place in the route (phase 18: placement, not the number).</summary>
        private readonly Dictionary<ulong, (uint id, double created)> current = new Dictionary<ulong, (uint, double)>();
        /// <summary>Whose route the player is on (phase 26); 0 before there is one.</summary>
        private ulong activeOwner;
        private readonly Dictionary<(ulong, uint), double> radii = new Dictionary<(ulong, uint), double>();

        public bool IsDone(Ping p) => done.Contains((p.Sender, p.Id));

        public bool IsHidden(Ping p) => hidden.Contains((p.Sender, p.Id));

        /// <summary>
        /// The owner's waypoints in route order: by placement (phase 18, Seb: the numbers run 1 to 10 and wrap, so a new WP1
        /// comes after WP2 to WP10; the number is only the label), then by id.
        /// </summary>
        public static List<Ping> Ordered(IEnumerable<Ping> waypoints, ulong owner) =>
            waypoints.Where(p => p.Sender == owner && p.Kind == PingKind.Waypoint).OrderBy(p => p.Created).ThenBy(p => p.Id).ToList();

        /// <summary>Whether <paramref name="p"/> comes after the place (created, id) in route order.</summary>
        private static bool After(Ping p, (uint id, double created) place) =>
            p.Created > place.created || (p.Created == place.created && p.Id > place.id);

        /// <summary>
        /// The owner's current waypoint: the one chosen before while it is still there, not done and not hidden; else the
        /// next one after it in the route; else the first open one. Null when the route is finished or empty.
        /// </summary>
        public Ping Current(IEnumerable<Ping> waypoints, ulong owner)
        {
            List<Ping> route = Ordered(waypoints, owner);
            if (route.Count == 0)
            {
                current.Remove(owner);
                return null;
            }
            if (current.TryGetValue(owner, out (uint id, double created) was))
            {
                Ping same = route.Find(p => p.Id == was.id);
                if (same != null && Open(same)) return same;
                // Gone, done or hidden: the next open one after where it was.
                Ping next = route.FirstOrDefault(p => After(p, was) && Open(p)) ?? route.FirstOrDefault(Open);
                Remember(owner, next);
                return next;
            }
            Ping first = route.FirstOrDefault(Open);
            Remember(owner, first);
            return first;
        }

        /// <summary>
        /// The one active waypoint across all routes (phase 26, Seb 2026-12-24): the current one of the route the player is on.
        /// A click on a row picks the route (<see cref="MakeCurrent"/>); when that route has no open waypoint left, the own
        /// route takes over, then a wingman's. A new waypoint does not change it. Null when nothing is open.
        /// </summary>
        public Ping Active(IEnumerable<Ping> waypoints, ulong self)
        {
            List<Ping> all = waypoints as List<Ping> ?? waypoints.ToList();
            IEnumerable<ulong> others = all.Where(p => p.Kind == PingKind.Waypoint).Select(p => p.Sender).Distinct().OrderBy(o => o);
            foreach (ulong owner in new[] { activeOwner, self }.Concat(others).Where(o => o != 0).Distinct())
            {
                Ping c = Current(all, owner);
                if (c == null) continue;
                activeOwner = owner;
                return c;
            }
            activeOwner = 0;
            return null;
        }

        /// <summary>Makes a waypoint the active one (a click in the list); a done one opens again.</summary>
        public void MakeCurrent(Ping p)
        {
            done.Remove((p.Sender, p.Id));
            hidden.Remove((p.Sender, p.Id));
            current[p.Sender] = (p.Id, p.Created);
            activeOwner = p.Sender;
        }

        /// <summary>
        /// Completes the active waypoint when the aircraft is within its arrival radius horizontally (its own
        /// radius, else <paramref name="fallbackRadius"/>); the next open one becomes current. Returns the completed
        /// waypoint, or null.
        /// </summary>
        public Ping Advance(IEnumerable<Ping> waypoints, ulong self, double x, double z, double fallbackRadius)
        {
            List<Ping> all = waypoints as List<Ping> ?? waypoints.ToList();
            Ping now = Active(all, self);
            if (now == null || Distance.Metres(x, z, now.X, now.Z) > RadiusOf(now, fallbackRadius)) return null;
            return Complete(all, self);
        }

        /// <summary>
        /// DONE (phase 26): the active waypoint is done and the next open one in line becomes active, also from the last one.
        /// Returns the completed waypoint, or null when there was none.
        /// </summary>
        public Ping Complete(IEnumerable<Ping> waypoints, ulong self)
        {
            List<Ping> all = waypoints as List<Ping> ?? waypoints.ToList();
            Ping now = Active(all, self);
            if (now == null) return null;
            done.Add((now.Sender, now.Id));
            Active(all, self);
            return now;
        }

        /// <summary>
        /// Hides or shows a waypoint for this viewer only; a hidden one is skipped as current. Since 0.8.0 only a wingman's
        /// waypoint is hidden (unticking an own one deletes it, Seb 2026-12-21).
        /// </summary>
        public void SetVisible(Ping p, bool visible)
        {
            if (visible) hidden.Remove((p.Sender, p.Id));
            else hidden.Add((p.Sender, p.Id));
        }

        /// <summary>The waypoint's own arrival radius (the owner's), kept by sender and id; a change of height keeps it.</summary>
        public void SetRadius(Ping p, double metres)
        {
            if (p == null || double.IsNaN(metres) || metres <= 0) return;
            radii[(p.Sender, p.Id)] = metres;
        }

        /// <summary>The same for a waypoint known only by its key (a radius line from a wingman).</summary>
        public void SetRadius(ulong sender, uint id, double metres)
        {
            if (double.IsNaN(metres) || metres <= 0) return;
            radii[(sender, id)] = metres;
        }

        public bool HasRadius(Ping p) => p != null && radii.ContainsKey((p.Sender, p.Id));

        /// <summary>The waypoint's own radius, else <paramref name="fallback"/> (the receiver's radius for new waypoints).</summary>
        public double RadiusOf(Ping p, double fallback) => p != null && radii.TryGetValue((p.Sender, p.Id), out double r) ? r : fallback;

        /// <summary>Forgets the state of waypoints that are gone.</summary>
        public void Prune(IEnumerable<Ping> alive)
        {
            var keys = new HashSet<(ulong, uint)>(alive.Select(p => (p.Sender, p.Id)));
            done.RemoveWhere(k => !keys.Contains(k));
            hidden.RemoveWhere(k => !keys.Contains(k));
            foreach ((ulong, uint) gone in radii.Keys.Where(k => !keys.Contains(k)).ToList()) radii.Remove(gone);
        }

        public void Clear()
        {
            done.Clear();
            hidden.Clear();
            current.Clear();
            activeOwner = 0;
            radii.Clear();
        }

        private bool Open(Ping p) => !IsDone(p) && !IsHidden(p);

        private void Remember(ulong owner, Ping p)
        {
            if (p == null) current.Remove(owner);
            else current[owner] = (p.Id, p.Created);
        }

    }

    /// <summary>
    /// Waypoint numbers 1 to 10 (phase 18, Seb 2026-12-21: "the numbers do not grow without end"): a new own waypoint takes
    /// the first free number, the search starting at the last placed number itself and going up, wrapping after 10 (so
    /// an unticked last one's number is used again: WP5 unticked, the next is WP5); nothing is removed while a number is
    /// free. With all 10 taken the oldest waypoint goes and the new one takes its number (WP1, then WP2 ...). With none
    /// left the route starts again at WP1. The route order follows placement (<see cref="RouteState.Ordered"/>).
    /// </summary>
    public static class WaypointNumbers
    {
        public const int Max = PingLimits.DefaultMaxWaypoints;

        /// <param name="own">The owner's waypoints (any order).</param>
        /// <param name="lastPlaced">The number of the last one placed (0 before the first).</param>
        /// <param name="replaced">The oldest waypoint that has to go first, or null.</param>
        public static int Next(IEnumerable<Ping> own, int lastPlaced, out Ping replaced, int max = Max)
        {
            replaced = null;
            List<Ping> list = (own ?? Enumerable.Empty<Ping>()).Where(p => p.Kind == PingKind.Waypoint).ToList();
            if (list.Count == 0) return 1;
            if (list.Count >= max)
            {
                replaced = list.OrderBy(p => p.Created).ThenBy(p => p.Id).First();
                if (replaced.Number >= 1 && replaced.Number <= max) return replaced.Number;
                list.Remove(replaced);
            }
            var taken = new HashSet<int>(list.Select(p => p.Number));
            int start = lastPlaced >= 1 && lastPlaced <= max ? lastPlaced : 1;
            for (int i = 0; i < max; i++)
            {
                int n = (start - 1 + i) % max + 1;
                if (!taken.Contains(n)) return n;
            }
            // Every number taken by fewer waypoints than the cap (numbers from before 0.14.0): the oldest goes.
            replaced = replaced ?? list.OrderBy(p => p.Created).ThenBy(p => p.Id).First();
            return replaced.Number >= 1 && replaced.Number <= max ? replaced.Number : 1;
        }
    }

    /// <summary>
    /// The placement heights of the WP pane: GRD and five steps, in the player's unit system (Gerry, 2026-12-20).
    /// Imperial: 10k to 50k ft; metric: 3k to 15k m, round numbers as the game's metric readings are. The height is
    /// stored in metres; GRD means on the ground at the spot.
    /// </summary>
    public static class WaypointHeights
    {
        public const double MetresPerFoot = 0.3048;
        public const int DefaultIndex = 3;
        public static readonly string[] Labels = { "GRD", "10k", "20k", "30k", "40k", "50k" };
        public static readonly string[] MetricLabels = { "GRD", "3k", "6k", "9k", "12k", "15k" };

        public static int Count => Labels.Length;

        public static string Label(int index, bool imperial) => (imperial ? Labels : MetricLabels)[Clamp(index)];

        /// <summary>Metres above sea level for a preset, or null for GRD.</summary>
        public static double? Metres(int index, bool imperial)
        {
            index = Clamp(index);
            if (index == 0) return null;
            return imperial ? index * 10000 * MetresPerFoot : index * 3000;
        }

        /// <summary>
        /// The preset a waypoint's height is in the player's system (0 for GRD), or -1 for any other height (a wingman's in
        /// the other unit system): the WP tab's height row lights that button for a selected waypoint (phase 8).
        /// </summary>
        public static int IndexOf(double? metres, bool imperial)
        {
            if (!metres.HasValue) return 0;
            for (int i = 1; i < Count; i++)
                if (Math.Abs(Metres(i, imperial).Value - metres.Value) < 0.5) return i;
            return -1;
        }

        /// <summary>
        /// A waypoint's height as a short label: "GRD", or "30k ft" / "9k m" when it is one of the presets of the player's
        /// system; null for any other height (the game side then uses its own altitude reading).
        /// </summary>
        public static string ShortLabel(double? metres, bool imperial)
        {
            if (!metres.HasValue) return "GRD";
            for (int i = 1; i < Count; i++)
            {
                if (Math.Abs(Metres(i, imperial).Value - metres.Value) < 1) return Label(i, imperial) + (imperial ? " ft" : " m");
            }
            return null;
        }

        /// <summary>
        /// A waypoint's height for the WP list, the same style in every row (Seb, 2026-12-21: "3048m" stood next to "9k m"):
        /// the preset label when it is one in the player's system, else thousands with at most one decimal ("3k m",
        /// "9.1k m", "10k ft"), below a thousand tens ("800 m").
        /// </summary>
        public static string ShortText(double? metres, bool imperial)
        {
            string preset = ShortLabel(metres, imperial);
            if (preset != null) return preset;
            double value = imperial ? metres.Value / MetresPerFoot : metres.Value;
            string unit = imperial ? " ft" : " m";
            if (Math.Abs(value) >= 999.5)
            {
                double thousands = Math.Round(value / 1000, 1);
                return thousands.ToString("0.#", CultureInfo.InvariantCulture) + "k" + unit;
            }
            return (Math.Round(value / 10) * 10).ToString("0", CultureInfo.InvariantCulture) + unit;
        }

        public static int Clamp(int index) => Math.Max(0, Math.Min(Count - 1, index));
    }

    /// <summary>
    /// Stale contacts (Gerry, 2026-12-20, replacing the faction colours of 0.3.0): an enemy icon that is no longer
    /// observed fades from the game's hostile red through orange to a warm yellow over a set time, so the colour says how
    /// long it has been unseen. The fade starts when TrackingInfo.Observed() turns false (4 s after the last sighting,
    /// 0.35 IL) and counts from TrackingInfo.lastSpottedTime. The yellow is not the target designation's #FFEE2F.
    /// </summary>
    /// <summary>The game's Unit subclasses (0.35 IL), as far as the stale-contact fade cares.</summary>
    public enum UnitKind
    {
        Other,
        Aircraft,
        GroundVehicle,
        Ship,
        Missile,
        Pilot,
        Container,
        Building,
        Scenery,
        Observer,
    }

    public static class StaleFade
    {
        /// <summary>TrackingInfo.Observed(): seen within the last 4 s.</summary>
        public const double ObservedWindow = 4;

        /// <summary>
        /// The game's own "outdated" distance in metres: a contact that is not observed counts as current while its last
        /// known position is within this of the unit (FactionHQ.IsTargetPositionAccurate(unit, 20) in
        /// HUDUnitMarker.UpdateVisibility, which marks HUD targets outdated, and in MapToolTip's speed/heading lines; 0.35 IL).
        /// </summary>
        public const float OutdatedMetres = 20f;

        /// <summary>The light grey the hostile red is mixed with, and how much of it.</summary>
        public const double LightGrey = 0.75, OutdatedMix = 0.5;

        /// <summary>
        /// True when the game would paint the icon hostile (enemy, not selected), it is not seen any more, and the unit can
        /// move: a structure's known position never goes stale (Gerry, 2026-12-20).
        /// </summary>
        public static bool Applies(bool enabled, bool enemy, bool selected, bool tracked, bool observed, bool moves = true) =>
            enabled && enemy && !selected && tracked && !observed && moves;

        /// <summary>
        /// Whether a unit of this kind can move, by the game's own classes (0.35 IL: the Unit subclasses) and, for ground
        /// vehicles, the prefab's own GroundVehicle.mobile flag (false: the vehicle job never drives it, an emplacement).
        /// Buildings, scenery and observers stay; aircraft (helicopters on the ground too), mobile vehicles, ships,
        /// missiles, dismounted pilots and containers (sling-loaded, air-dropped) move. A kind the mod does not know fades.
        /// </summary>
        public static bool Moves(UnitKind kind, bool vehicleMobile = true)
        {
            switch (kind)
            {
                case UnitKind.Building:
                case UnitKind.Scenery:
                case UnitKind.Observer:
                    return false;
                case UnitKind.GroundVehicle:
                    return vehicleMobile;
                default:
                    return true;
            }
        }

        /// <summary>
        /// The colour of an outdated enemy contact (Gerry, 2026-12-20, Seb's bug 3: the yellow fade looked like the game's
        /// selected contact): one light red between grey and red, no fade. Half the theme's hostile red, half light grey;
        /// for the vanilla theme's #FF140A that is #DF6A65.
        /// </summary>
        public static (double r, double g, double b) Outdated((double r, double g, double b) hostile) =>
            (Mix(hostile.r), Mix(hostile.g), Mix(hostile.b));

        private static double Mix(double c) => c * (1 - OutdatedMix) + LightGrey * OutdatedMix;
    }
}

namespace NOPings.Core
{
    /// <summary>The MAP tab's tooltip modes (MapOptions.TooltipType, 0.35 IL): HIDE, INFO, AMMO, ORDERS.</summary>
    public enum TooltipMode
    {
        None = 0,
        Info = 1,
        Ammo = 2,
        Order = 3,
    }

    /// <summary>What a wingman's aircraft shows on the open map besides its icon.</summary>
    public enum WingmanDisplay
    {
        /// <summary>Nothing extra: the game's tooltip on hover only.</summary>
        Nothing,
        /// <summary>The game's own tooltip all the time (speed, altitude and heading, or the weapons), without the target line.</summary>
        GameTooltip,
        /// <summary>His name, and the locked target's code with the line to it, in the tooltip's look (phase 29).</summary>
        NameAndTarget,
    }

    /// <summary>
    /// Seb (2026-12-20, phase 6): a wingman's map info follows the game's own tooltip mode, no switch of the mod's. HIDE
    /// shows nothing extra; INFO and AMMO show the game's tooltip all the time; ORDERS shows the name and, since phase 29
    /// (Seb, 2026-12-26), the locked target with the line to it, which left INFO and AMMO. One per wingman while the map is
    /// open; none while the game's own hover shows the same aircraft, so it is not drawn twice.
    /// </summary>
    public static class WingmanInfo
    {
        public static WingmanDisplay DisplayFor(int tooltipMode)
        {
            switch ((TooltipMode)tooltipMode)
            {
                case TooltipMode.Info:
                case TooltipMode.Ammo:
                    return WingmanDisplay.GameTooltip;
                case TooltipMode.Order:
                    return WingmanDisplay.NameAndTarget;
                default:
                    return WingmanDisplay.Nothing;
            }
        }

        public static bool Shows(WingmanDisplay display, bool mapMaximized, bool online, bool hasAircraftIcon, bool hoveredByGame) =>
            display != WingmanDisplay.Nothing && mapMaximized && online && hasAircraftIcon && !hoveredByGame;

        /// <summary>
        /// ORDERS: the player's name and, on a second line, the first locked target's code with "+n" for the other ones.
        /// Only targets the side knows a position for count; when the first is not known, the name stays alone, so nothing
        /// unknown is given away. <paramref name="line"/>: draw the line to the first target.
        /// </summary>
        public static string OrdersText(string name, IReadOnlyList<(string code, bool known)> targets, out bool line)
        {
            line = targets != null && targets.Count > 0 && targets[0].known;
            if (!line) return name ?? "";
            int more = 0;
            for (int i = 1; i < targets.Count; i++) if (targets[i].known) more++;
            return (name ?? "") + "\n" + targets[0].code + (more > 0 ? " +" + more.ToString(System.Globalization.CultureInfo.InvariantCulture) : "");
        }

        /// <summary>
        /// Phase 23 (Seb: "once is enough"): our copy of a wingman's map info keeps its first line ("Gerry3010 [TA-30
        /// Compass]", the unit's name) and drops a second line that only repeats the player's name (MapIcon.GetInfoText:
        /// unitName + "\n" + the display name), that is when the first line already holds it. Every other line stays; a unit
        /// without a player (one line) is unchanged.
        /// </summary>
        public static string OneName(string infoText)
        {
            if (string.IsNullOrEmpty(infoText)) return infoText ?? "";
            string[] lines = infoText.Split('\n');
            if (lines.Length < 2) return infoText;
            string second = lines[1].Trim();
            if (second.Length == 0 || lines[0].IndexOf(second, StringComparison.Ordinal) < 0) return infoText;
            var kept = new List<string> { lines[0] };
            for (int i = 2; i < lines.Length; i++) kept.Add(lines[i]);
            return string.Join("\n", kept);
        }
    }

    /// <summary>
    /// "Wingman names on HUD" as the game's own ally name tag (phase 23, Seb 2026-12-21; AllyInfo / PhysicalAllyInfo
    /// .UpdateAllyInfoOnHover, 0.35 IL): the same text as the game writes (the display name, "\n", the aircraft's code and
    /// "\n\n\n " so the marker sits in the gap), for every wingman in view all the time while the switch is on.
    /// </summary>
    public static class WingmanTag
    {
        public static string Text(string displayName, string code) =>
            (string.IsNullOrEmpty(displayName) ? "" : displayName + "\n") + (code ?? "") + "\n\n\n ";

        /// <summary>
        /// Whether a wingman's tag shows: the switch on, his marker drawn on screen, not locked by the player and the HUD
        /// not jammed (where the game hides its own tag too), and not the ally the game tags itself right now (no second
        /// tag).
        /// </summary>
        public static bool Shows(bool switchOn, bool markerOnScreen, bool locked, bool jammed, bool taggedByGame) =>
            switchOn && markerOnScreen && !locked && !jammed && !taggedByGame;
    }

    /// <summary>
    /// The wingman colour (Gerry, 2026-12-20, "Game / Map Icon Wingman" in the colour document): one colour for every
    /// wingman on the server, ticked or not, on the map and the HUD. A selected icon keeps the game's selected colour.
    /// Phase 5 turns this into a colour slot; until then a config hex value.
    /// </summary>
    public static class WingmanColour
    {
        /// <summary>
        /// Phase 29 (Seb, 2026-12-26): a darker green, apart from the HUD green #00FF00 and the map's muted green fields
        /// (compared on a screenshot of the map; #00A000 is the second choice).
        /// </summary>
        public const string Default = "#00B400";

        /// <summary>The default until 0.17.2.</summary>
        public const string RetiredDefault = "#00FFFF";

        public static bool Applies(bool wingmanAircraft, bool selected) => wingmanAircraft && !selected;

        /// <summary>The configured colour, or the default when the text is no "#RRGGBB".</summary>
        public static (byte r, byte g, byte b) Parse(string hex) =>
            PlayerColours.TryParse(hex == null ? null : hex.Trim().ToUpperInvariant(), out (byte r, byte g, byte b) c) ? c : ((byte)0x00, (byte)0xB4, (byte)0x00);
    }

    /// <summary>
    /// Seb (2026-12-20): pings go to the wingmen only by default. BepInEx keeps a value already in the config file, so a
    /// file written before phase 6 (with "Pings to the whole team" on) is reset to off once; the marker remembers it.
    /// </summary>
    public static class TeamDefault
    {
        public const int Marker = 2;

        public static bool NeedsReset(int storedMarker) => storedMarker < Marker;
    }

    /// <summary>
    /// Which side-panel buttons the mod's tabs take (phase 10, Seb 2026-12-21; counted from 0 at the top, the game's
    /// faction button first): left PNG on 4 and WING on 5, right WP on 4; the right 5 stays empty (a later DIST tool) and
    /// so does 3 on both sides. A tab takes its own button, or the next free one when the game ever uses it.
    /// </summary>
    public static class PanelButtons
    {
        public const int First = 3, Last = 5;
        public const int Png = 4, Wing = 5, Wp = 4;

        /// <summary>The fixed button first, then the next ones after it, wrapping round within 3 to 5.</summary>
        public static int[] Plan(int fixedIndex)
        {
            int n = Last - First + 1;
            var order = new int[n];
            for (int k = 0; k < n; k++) order[k] = First + (fixedIndex - First + k) % n;
            return order;
        }

        public static int FirstFree(IEnumerable<int> order, Func<int, bool> isFree)
        {
            foreach (int i in order) if (isFree(i)) return i;
            return -1;
        }
    }

    /// <summary>
    /// The TGT tab's unit rows (phase 6): TargetListSelector_UnitItem.Update writes "?" instead of the grid when the game's
    /// own test fails (ShouldShowGrid: IsTargetPositionAccurate(unit, 100), 0.35 IL), then " | distance" when the position
    /// is known. A hostile row showing "?" takes the outdated colour; a grid gives the game's colour back.
    /// </summary>
    public static class TargetRows
    {
        public static bool ShowsUnknown(string distanceText) => !string.IsNullOrEmpty(distanceText) && distanceText[0] == '?';

        public static bool Tinted(bool hostile, string distanceText) => hostile && ShowsUnknown(distanceText);
    }
}
