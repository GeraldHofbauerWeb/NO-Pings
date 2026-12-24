using System;
using System.Globalization;

namespace NOPings.Core
{
    /// <summary>
    /// The fixed value set of the WP tab's radius row (phase 7, Seb 2026-12-20), and how older config values move onto it:
    /// the waypoint arrival radius (1, 3, 5, 8 nm; 3 nm by default since 0.8.0, Seb 2026-12-21; 0.5 to 3 nm and 2 nm in
    /// 0.6-0.7). Ping lifetimes and pings per player had sets here until phase 26 removed both settings.
    /// A value that is not in its set snaps to the nearest one; a value that is still the old default (never changed by
    /// the player) gets the new default instead.
    /// </summary>
    public static class PanelChoices
    {
        public const double NauticalMile = 1852;

        /// <summary>Arrival radii in nautical miles; <see cref="ArrivalRadii"/> holds them in metres.</summary>
        public static readonly double[] ArrivalRadiiNm = { 1, 3, 5, 8 };
        public static readonly double[] ArrivalRadii = { 1 * NauticalMile, 3 * NauticalMile, 5 * NauticalMile, 8 * NauticalMile };
        public const double DefaultArrivalRadius = 3 * NauticalMile;

        /// <summary>The defaults before 0.6.0 (RouteState of 0.5.x): a config still holding them was never changed.</summary>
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

        /// <summary>"1NM" … "8NM"; under metric units the same radii in km, one decimal ("1.9KM" … "14.8KM").</summary>
        public static string ArrivalRadiusLabel(int index, bool imperial)
        {
            if (index < 0 || index >= ArrivalRadii.Length) return "";
            if (imperial) return ArrivalRadiiNm[index].ToString("0.#", CultureInfo.InvariantCulture) + "NM";
            return (ArrivalRadii[index] / 1000).ToString("0.0", CultureInfo.InvariantCulture) + "KM";
        }
    }
}
