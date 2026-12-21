using System;
using UnityEngine;

namespace NOPings.Game
{
    // The mod's frame loop on its own persistent GameObject.
    // Update runs early, so a press of a binding is usually owned before the game's scripts read the same input in this
    // frame (PingInput.OwnsAction checks the press live as well, for when Rewired or the game run first).
    [DefaultExecutionOrder(-1000)]
    internal sealed class EarlyDriver : MonoBehaviour
    {
        private bool bindingsChecked;

        private void Update()
        {
            // The server half (phase 4) runs on dedicated servers and hosts; on a headless server nothing else does.
            Guard.Run("server path", NOPings.Server.ServerHub.Tick);
            if (Plugin.Headless) return;
            double now = PingService.Now;
            Guard.Run("ping service", PingService.Tick);
            Guard.Run("colours", ColourStore.Tick);
            if (!bindingsChecked && Rewired.ReInput.isReady)
            {
                // At load Rewired was not up yet, so the game action names could not be checked.
                bindingsChecked = true;
                Guard.Run("bindings", PingInput.Rebuild);
            }
            Guard.Run("steam transport", () => SteamTransport.Tick(now));
            Guard.Run("server path (client)", () => ServerClient.Tick(now));
            Guard.Run("controls", RewiredActions.Tick);
            Guard.Run("input", () => PingInput.Tick(now));
            Guard.Run("wingmen", () => Wingmen.Tick(now));
            Guard.Run("waypoints", () => Waypoints.Tick(now));
            Guard.Run("pings tab", PingsTab.Tick);
            Guard.Run("wing tab", WingTab.Tick);
            Guard.Run("waypoint tab", WaypointTab.Tick);
            Guard.Run("wingman units", WingmanUnits.Tick);
            Guard.Run("runtime dump", () => RuntimeDump.Tick(this));
        }
    }

    // LateUpdate runs late, after the camera has moved, so the cockpit markers sit where the frame draws the world.
    [DefaultExecutionOrder(30000)]
    internal sealed class LateDriver : MonoBehaviour
    {
        private void LateUpdate()
        {
            if (Plugin.Headless) return;
            double now = PingService.Now;
            Guard.Run("map layer", () => MapLayer.LateTick(now));
            Guard.Run("waypoint map", () => WaypointMap.LateTick(now));
            Guard.Run("wingman info", WingmanTips.LateTick);
            Guard.Run("wingman names", WingmanNames.LateTick);
            Guard.Run("ping lock look", PingLocks.LateTick);
            Guard.Run("cockpit overlay", () => CockpitOverlay.LateTick(now));
        }
    }

    /// <summary>Catches a part's errors so one broken part does not stop the others, and logs each part's first few.</summary>
    internal static class Guard
    {
        private static readonly System.Collections.Generic.Dictionary<string, int> counts = new System.Collections.Generic.Dictionary<string, int>();

        internal static void Run(string part, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                counts.TryGetValue(part, out int n);
                counts[part] = ++n;
                if (n <= 3) Plugin.Log.LogError("NO-Pings " + part + ": " + e);
                else if (n == 4) Plugin.Log.LogError("NO-Pings " + part + ": more errors, no longer logged.");
            }
        }
    }
}
