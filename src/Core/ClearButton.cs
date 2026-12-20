using System.Globalization;

namespace NOPings.Core
{
    /// <summary>What the WP tab's clear button shows.</summary>
    public enum ClearButtonMode
    {
        /// <summary>No own waypoints: greyed, does nothing.</summary>
        Disabled,
        /// <summary>Some own waypoints are done: one click removes those.</summary>
        ClearDone,
        /// <summary>Own waypoints, none done: the first click asks for a second one.</summary>
        ClearAll,
        /// <summary>Asked: a second click within <see cref="ClearButton.ConfirmSeconds"/> removes all own waypoints.</summary>
        ConfirmAll,
    }

    /// <summary>What a click on the clear button does.</summary>
    public enum ClearClick
    {
        Nothing,
        RemoveDone,
        /// <summary>The first click of "clear all": the button now asks for confirmation.</summary>
        Armed,
        RemoveAll,
    }

    /// <summary>
    /// The WP tab's clear button (Gerry, 2026-12-20): with done waypoints one click removes the own done ones; without,
    /// it removes all own waypoints after a second click within 3 s; without own waypoints it is disabled. Counts are of
    /// the player's own waypoints only (not the follow waypoint, not the wingmen's).
    /// </summary>
    public sealed class ClearButton
    {
        public const double ConfirmSeconds = 3;

        private double? armedAt;

        public ClearButtonMode Mode(int ownDone, int ownTotal, double now)
        {
            if (ownTotal <= 0)
            {
                armedAt = null;
                return ClearButtonMode.Disabled;
            }
            if (ownDone > 0)
            {
                armedAt = null;
                return ClearButtonMode.ClearDone;
            }
            if (armedAt.HasValue && now - armedAt.Value <= ConfirmSeconds && now >= armedAt.Value) return ClearButtonMode.ConfirmAll;
            armedAt = null;
            return ClearButtonMode.ClearAll;
        }

        public ClearClick Click(int ownDone, int ownTotal, double now)
        {
            switch (Mode(ownDone, ownTotal, now))
            {
                case ClearButtonMode.ClearDone:
                    return ClearClick.RemoveDone;
                case ClearButtonMode.ClearAll:
                    armedAt = now;
                    return ClearClick.Armed;
                case ClearButtonMode.ConfirmAll:
                    armedAt = null;
                    return ClearClick.RemoveAll;
                default:
                    return ClearClick.Nothing;
            }
        }

        /// <summary>"Clear done (2)", "Clear all (3)", "Click again to clear all", "Clear waypoints" (disabled).</summary>
        public string Label(int ownDone, int ownTotal, double now)
        {
            switch (Mode(ownDone, ownTotal, now))
            {
                case ClearButtonMode.ClearDone:
                    return "Clear done (" + ownDone.ToString(CultureInfo.InvariantCulture) + ")";
                case ClearButtonMode.ClearAll:
                    return "Clear all (" + ownTotal.ToString(CultureInfo.InvariantCulture) + ")";
                case ClearButtonMode.ConfirmAll:
                    return "Click again to clear all";
                default:
                    return "Clear waypoints";
            }
        }
    }
}
