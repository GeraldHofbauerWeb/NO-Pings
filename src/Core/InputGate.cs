using System;
using System.Collections.Generic;

namespace NOPings.Core
{
    /// <summary>Where a binding press counts (Gerry, 2026-12-20: not map-only any more).</summary>
    public enum InputContext
    {
        None,
        /// <summary>The maximized map, cursor on the map itself: pings what is under the cursor.</summary>
        Map,
        /// <summary>Flying with the map closed: pings what the game's own target select would pick.</summary>
        Cockpit,
    }

    /// <summary>What the game side reads each time a binding is pressed.</summary>
    public struct InputState
    {
        public bool MapMaximized;
        public bool HasMap;
        public bool CursorInMap;
        /// <summary>The topmost UI element under the cursor belongs to the map, not to a side panel above it.</summary>
        public bool CursorOnMapUi;
        public bool Typing;
        public bool ChatOpen;
        public bool MenuOpen;
        /// <summary>The local player flies an aircraft that is alive and is the one the combat HUD shows.</summary>
        public bool Flying;
        /// <summary>The game's GameManager.flightControlsEnabled: off while the pause or join menu or a dialogue is up.</summary>
        public bool FlightControls;
    }

    public static class InputGate
    {
        /// <summary>The context a press counts in, or <see cref="InputContext.None"/> with the reason in
        /// <paramref name="block"/>.</summary>
        public static InputContext Resolve(InputState s, out string block)
        {
            block = null;
            if (s.Typing) { block = "typing in a text field"; return InputContext.None; }
            if (s.ChatOpen) { block = "chat open"; return InputContext.None; }
            if (s.MenuOpen) { block = "game menu open"; return InputContext.None; }
            if (s.MapMaximized)
            {
                if (!s.HasMap) { block = "map: no map"; return InputContext.None; }
                if (!s.CursorInMap) { block = "map: cursor outside the map"; return InputContext.None; }
                if (!s.CursorOnMapUi) { block = "map: cursor over a panel above the map"; return InputContext.None; }
                return InputContext.Map;
            }
            if (!s.Flying) { block = "cockpit: map closed and not flying an aircraft"; return InputContext.None; }
            if (!s.FlightControls) { block = "cockpit: flight controls off (menu or dialogue)"; return InputContext.None; }
            return InputContext.Cockpit;
        }
    }

    /// <summary>A unit the cockpit pick may choose: where its HUD marker is on the screen, and how the game rates it.</summary>
    public struct PickCandidate<T>
    {
        public T Item;
        public double ScreenX;
        public double ScreenY;
        public double Priority;
    }

    /// <summary>
    /// The cockpit pick, as the game's CombatHUD.TargetSelect does it (0.35 IL): candidates are HUD markers within
    /// 100 px of the target designator (FastMath.InRange, a strict "less than"), and the one with the highest
    /// CombatHUD.AssessUnitPriority wins.
    /// </summary>
    public static class CockpitPickRules
    {
        /// <summary>The game's Target Select radius in screen pixels (CombatHUD.TargetSelect, FastMath.InRange 100).</summary>
        public const double Radius = 100;

        /// <summary>
        /// A ping snaps onto a unit only this close to the aim point, as a share of the screen height (Seb's bug 2,
        /// 2026-12-20: with the game's 100 px a ping near a spotted unit always marked the unit, a ground ping beside it was
        /// impossible). 2 % is about a HUD marker: 29 px at 1440p, 22 px at 1080p; never below 12 px.
        /// </summary>
        public const double PingSnapShare = 0.02, MinPingSnapPixels = 12;

        public static double PingSnapRadius(double screenHeight) => Math.Max(MinPingSnapPixels, screenHeight * PingSnapShare);
        /// <summary>A ground ping in view only up to this distance along the view ray.</summary>
        public const double MaxGroundRange = 40000;

        public static bool InRange(double ax, double ay, double bx, double by, double radius = Radius)
        {
            double dx = ax - bx, dy = ay - by;
            return dx * dx + dy * dy < radius * radius;
        }

        /// <summary>The best candidate within <paramref name="radius"/> of the designator (the game's
        /// <see cref="Radius"/> unless given), or false when there is none. Ties keep the earlier candidate.</summary>
        public static bool TryBest<T>(IEnumerable<PickCandidate<T>> candidates, double designatorX, double designatorY, out T best,
            double radius = Radius)
        {
            best = default;
            bool found = false;
            double bestPriority = double.NegativeInfinity;
            foreach (PickCandidate<T> c in candidates)
            {
                if (!InRange(designatorX, designatorY, c.ScreenX, c.ScreenY, radius)) continue;
                if (found && !(c.Priority > bestPriority)) continue;
                best = c.Item;
                bestPriority = c.Priority;
                found = true;
            }
            return found;
        }

        /// <summary>
        /// The game's priority without a weapon station (CombatHUD.AssessUnitPriority, 0.35): 0.1 divided by the
        /// world distance and the squared screen distance to the designator, each at least 1. With a weapon station
        /// the game weighs enemies by opportunity and threat; the mod calls the game's own method for that and uses
        /// this only when that call is not possible.
        /// </summary>
        public static double FallbackPriority(double worldDistance, double screenDistanceSquared) =>
            0.1 / (Math.Max(worldDistance, 1) * Math.Max(screenDistanceSquared, 1));

        /// <summary>
        /// How far along the view ray the ground is: the nearer of the terrain hit and the sea surface (water is not a
        /// collider, so a ray over the sea would hit the sea floor), capped at <paramref name="maxRange"/>. Null when the
        /// ray meets neither within range (looking at the sky).
        /// </summary>
        public static double? GroundDistance(double? terrainHit, double originY, double directionY, double seaLevelY, double maxRange = MaxGroundRange)
        {
            double? sea = null;
            if (directionY < -1e-9)
            {
                double t = (seaLevelY - originY) / directionY;
                if (t >= 0) sea = t;
            }
            double? best = terrainHit.HasValue && terrainHit.Value >= 0 ? terrainHit : null;
            if (sea.HasValue && (!best.HasValue || sea.Value < best.Value)) best = sea;
            return best.HasValue && best.Value <= maxRange ? best : null;
        }
    }
}
