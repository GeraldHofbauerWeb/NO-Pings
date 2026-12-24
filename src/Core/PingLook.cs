using System;

namespace NOPings.Core
{
    /// <summary>How a ping looks over its life: a short pulse when it appears; one with a TTL (only the commander's, phase 26) fades slowly.</summary>
    public static class PingLook
    {
        /// <summary>Alpha at the end of the lifetime, before the last fade-out.</summary>
        public const double MinAlpha = 0.35;
        /// <summary>The last seconds of a ping fade it out completely.</summary>
        public const double FadeOutSeconds = 2;
        public const double PulseSeconds = 0.6;
        public const double PulseScale = 1.8;

        /// <summary>1 when new, down to <see cref="MinAlpha"/> at the end of its life, then to 0 in the last
        /// <see cref="FadeOutSeconds"/>.</summary>
        public static double Alpha(double age, double lifetime)
        {
            if (lifetime <= 0 || age >= lifetime) return 0;
            age = Math.Max(0, age);
            double t = age / lifetime;
            double alpha = 1 - (1 - MinAlpha) * t;
            double left = lifetime - age;
            if (left < FadeOutSeconds) alpha *= left / FadeOutSeconds;
            return alpha;
        }

        /// <summary>Size factor: <see cref="PulseScale"/> when the ping appears, easing to 1 within
        /// <see cref="PulseSeconds"/>.</summary>
        public static double Pulse(double age)
        {
            if (age <= 0) return PulseScale;
            if (age >= PulseSeconds) return 1;
            double t = age / PulseSeconds;
            double ease = 1 - (1 - t) * (1 - t);
            return PulseScale + (1 - PulseScale) * ease;
        }
    }

    /// <summary>Where a marker for a world point goes on the screen, pinned to the edge when the point is off screen.</summary>
    public struct EdgePin
    {
        public double X;
        public double Y;
        public bool OnScreen;
        /// <summary>For a pinned marker: the direction from the screen centre to the point, in degrees
        /// (0 = right, 90 = up), for an arrow.</summary>
        public double Angle;
    }

    public static class ScreenEdge
    {
        /// <summary>
        /// <paramref name="x"/>, <paramref name="y"/>, <paramref name="depth"/> are Unity's WorldToScreenPoint result
        /// (pixels from the bottom left, depth in front of the camera). A point behind the camera projects mirrored,
        /// so its direction is flipped and it is always pinned.
        /// </summary>
        public static EdgePin Pin(double x, double y, double depth, double width, double height, double margin)
        {
            margin = Math.Max(0, Math.Min(margin, Math.Min(width, height) / 2 - 1));
            bool inFront = depth > 0;
            if (inFront && x >= margin && x <= width - margin && y >= margin && y <= height - margin)
                return new EdgePin { X = x, Y = y, OnScreen = true };
            double cx = width / 2, cy = height / 2;
            double dx = x - cx, dy = y - cy;
            if (!inFront)
            {
                dx = -dx;
                dy = -dy;
            }
            if (Math.Abs(dx) < 1e-6 && Math.Abs(dy) < 1e-6) dy = -1;
            double hw = cx - margin, hh = cy - margin;
            double sx = Math.Abs(dx) > 1e-9 ? hw / Math.Abs(dx) : double.MaxValue;
            double sy = Math.Abs(dy) > 1e-9 ? hh / Math.Abs(dy) : double.MaxValue;
            double s = Math.Min(sx, sy);
            return new EdgePin
            {
                X = cx + dx * s,
                Y = cy + dy * s,
                OnScreen = false,
                Angle = Math.Atan2(dy, dx) * 180 / Math.PI,
            };
        }
    }
}
