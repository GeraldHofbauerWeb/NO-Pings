using HarmonyLib;
using UnityEngine;

namespace NOPings.Game
{
    // Gerry (2026-12-20): pinging and unpinging sound like selecting and deselecting a target. The game keeps those
    // clips on CombatHUD (selectSound, deselectSound, deselectAllSound; 0.35) and plays them as interface one-shots
    // (CombatHUD.DeselectLast -> SoundManager.PlayInterfaceOneShot(deselectSound)), so the pings use the same clips
    // and the same channel, at the player's interface volume.
    internal enum PingSound
    {
        Ping,
        UnpingLast,
        ClearAll,
    }

    internal static class Sounds
    {
        private static readonly AccessTools.FieldRef<CombatHUD, AudioClip> select = AccessTools.FieldRefAccess<CombatHUD, AudioClip>("selectSound");
        private static readonly AccessTools.FieldRef<CombatHUD, AudioClip> deselect = AccessTools.FieldRefAccess<CombatHUD, AudioClip>("deselectSound");
        private static readonly AccessTools.FieldRef<CombatHUD, AudioClip> deselectAll = AccessTools.FieldRefAccess<CombatHUD, AudioClip>("deselectAllSound");

        /// <summary>The game's select sound for units locked by LOCK PINGS: a lock, so the PING SOUNDS switch does not mute it.</summary>
        internal static void PlayLock()
        {
            CombatHUD hud = CombatHUD.i;
            AudioClip clip = hud != null ? select(hud) : null;
            if (clip != null) SoundManager.PlayInterfaceOneShot(clip);
        }

        internal static void Play(PingSound sound)
        {
            if (!Plugin.PingSounds.Value) return;
            CombatHUD hud = CombatHUD.i;
            if (hud == null) return;
            AudioClip clip = sound == PingSound.Ping ? select(hud) : sound == PingSound.UnpingLast ? deselect(hud) : deselectAll(hud);
            if (clip == null)
            {
                Plugin.Debug("sound: no " + sound + " clip on CombatHUD");
                return;
            }
            SoundManager.PlayInterfaceOneShot(clip);
        }
    }
}
