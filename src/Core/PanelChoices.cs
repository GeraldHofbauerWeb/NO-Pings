using System;
using System.Globalization;

namespace NOPings.Core
{
    /// <summary>
    /// The fixed value sets of the panels' segmented rows (phase 7, Seb 2026-12-20), and how older config values move onto
    /// them: one lifetime for ground pings and target designations together (15 s, 30 s, 1 min, 5 min; 30 s by default),
    /// pings per player (1, 3, 5, 10; 5 by default) and the waypoint arrival radius (1, 3, 5, 8 nm; 3 nm by default since
    /// 0.8.0, Seb 2026-12-21; 0.5 to 3 nm and 2 nm in 0.6-0.7).
    /// A value that is not in its set snaps to the nearest one; a value that is still the old default (never changed by
    /// the player) gets the new default instead.
    /// </summary>
    public static class PanelChoices
    {
        public const double NauticalMile = 1852;

        /// <summary>Ping lifetimes in seconds, for ground pings and target designations alike.</summary>
        public static readonly double[] Lifetimes = { 15, 30, 60, 300 };
        public static readonly string[] LifetimeLabels = { "15S", "30S", "1M", "5M" };
        public const double DefaultLifetime = 30;

        public static readonly double[] PingsPerPlayer = { 1, 3, 5, 10 };
        public static readonly string[] PingsPerPlayerLabels = { "1", "3", "5", "10" };
        public const int DefaultPingsPerPlayer = 5;

        /// <summary>Arrival radii in nautical miles; <see cref="ArrivalRadii"/> holds them in metres.</summary>
        public static readonly double[] ArrivalRadiiNm = { 1, 3, 5, 8 };
        public static readonly double[] ArrivalRadii = { 1 * NauticalMile, 3 * NauticalMile, 5 * NauticalMile, 8 * NauticalMile };
        public const double DefaultArrivalRadius = 3 * NauticalMile;

        /// <summary>The defaults before 0.6.0 (PingLimits and RouteState of 0.5.x): a config still holding them was never changed.</summary>
        public const double OldGroundLifetime = 90;
        public const double OldTargetLifetime = 300;
        public const double OldArrivalRadius = 1500;
        /// <summary>The default of 0.6.0 and 0.7.0 (2 nm); halfway between 1 and 3 nm, so it is taken as untouched.</summary>
        public const double OldArrivalRadius2 = 2 * NauticalMile;

        /// <summary>The index of the value nearest to <paramref name="value"/>; on a tie the smaller one.</summary>
        public static int NearestIndex(double[] values, double value)
        {
            if (values == null || values.Length == 0) throw new ArgumentException("needs values");
            if (double.IsNaN(value)) return 0;
            int best = 0;
            for (int i = 1; i < values.Length; i++)
                if (Math.Abs(values[i] - value) < Math.Abs(values[best] - value) - 1e-9) best = i;
            return best;
        }

        /// <summary>The offered value nearest to <paramref name="value"/>.</summary>
        public static double Snap(double[] values, double value) => values[NearestIndex(values, value)];

        /// <summary>Whether <paramref name="value"/> is one of the offered values already.</summary>
        public static bool Offered(double[] values, double value) => Math.Abs(Snap(values, value) - value) < 1e-6;

        /// <summary>
        /// The one lifetime of 0.6.0 from the two of 0.5.x: both untouched gives the new default; otherwise the one the player
        /// changed (the ground ping's first, it is the common one), snapped.
        /// </summary>
        public static double MigrateLifetime(double ground, double target)
        {
            bool groundChanged = Math.Abs(ground - OldGroundLifetime) > 1e-6;
            bool targetChanged = Math.Abs(target - OldTargetLifetime) > 1e-6;
            if (groundChanged) return Snap(Lifetimes, ground);
            if (targetChanged) return Snap(Lifetimes, target);
            return DefaultLifetime;
        }

        /// <summary>
        /// The arrival radius from an older config: an old default (1.5 km before 0.6.0, 2 nm in 0.6-0.7) gives the new
        /// default, any other value snaps to the nearest offered one.
        /// </summary>
        public static double MigrateArrivalRadius(double metres) =>
            Math.Abs(metres - OldArrivalRadius) < 1 || Math.Abs(metres - OldArrivalRadius2) < 1 ? DefaultArrivalRadius : Snap(ArrivalRadii, metres);

        /// <summary>The offered radius a waypoint's radius is (within 1 m), or -1 (a wingman's own value): lit on the WP tab.</summary>
        public static int RadiusIndex(double metres)
        {
            for (int i = 0; i < ArrivalRadii.Length; i++)
                if (Math.Abs(ArrivalRadii[i] - metres) < 1) return i;
            return -1;
        }

        /// <summary>Pings per player from an older config: snapped onto 1, 3, 5, 10.</summary>
        public static int MigratePingsPerPlayer(int count) => (int)Snap(PingsPerPlayer, count);

        /// <summary>"1NM" … "8NM"; under metric units the same radii in km, one decimal ("1.9KM" … "14.8KM").</summary>
        public static string ArrivalRadiusLabel(int index, bool imperial)
        {
            if (index < 0 || index >= ArrivalRadii.Length) return "";
            if (imperial) return ArrivalRadiiNm[index].ToString("0.#", CultureInfo.InvariantCulture) + "NM";
            return (ArrivalRadii[index] / 1000).ToString("0.0", CultureInfo.InvariantCulture) + "KM";
        }
    }
}
