using System;
using System.Globalization;

namespace NOPings.Core
{
    /// <summary>Distances for the measuring line and the "distance to the latest waypoint" readout.</summary>
    public static class Distance
    {
        public const double MetresPerNauticalMile = 1852.0;

        /// <summary>Horizontal distance in metres between two map points (game x/z in metres).</summary>
        public static double Metres(double x1, double z1, double x2, double z2)
        {
            double dx = x2 - x1, dz = z2 - z1;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>"12.3 km / 6.6 nm": one decimal below 100, whole numbers above.</summary>
        public static string Label(double metres)
        {
            double km = metres / 1000.0, nm = metres / MetresPerNauticalMile;
            return Format(km) + " km / " + Format(nm) + " nm";
        }

        private static string Format(double value) =>
            value < 100 ? value.ToString("0.0", CultureInfo.InvariantCulture) : value.ToString("0", CultureInfo.InvariantCulture);
    }
}
