using System;
using System.Linq;

namespace NOPings.Core
{
    [Flags]
    public enum Modifiers
    {
        None = 0,
        Alt = 1,
        Ctrl = 2,
        Shift = 4,
    }

    public enum TriggerKind
    {
        /// <summary>One of the game's own input actions (Rewired), e.g. "Select": follows the player's game bindings.</summary>
        GameAction,
        /// <summary>A keyboard key (a Unity KeyCode name, e.g. "P" or "F5").</summary>
        Key,
        /// <summary>A mouse button: "Mouse0" (left) to "Mouse6".</summary>
        Mouse,
    }

    /// <summary>
    /// A binding as the config writes it: modifiers and one trigger, joined by '+'.
    /// "Alt+Select" (game action), "Ctrl+P" (key), "Alt+Mouse2" (mouse button).
    /// Gerry (2026-12-19): the default is a modifier plus the game's select/deselect actions, and a keyboard
    /// key or a mouse button must work as well.
    /// </summary>
    public sealed class Binding
    {
        public Modifiers Modifiers { get; }
        public TriggerKind Kind { get; }
        /// <summary>The action name, the KeyCode name or the mouse button number as text.</summary>
        public string Trigger { get; }

        private Binding(Modifiers modifiers, TriggerKind kind, string trigger)
        {
            Modifiers = modifiers;
            Kind = kind;
            Trigger = trigger;
        }

        public int MouseButton => Kind == TriggerKind.Mouse ? int.Parse(Trigger.Substring(5)) : -1;

        /// <summary>
        /// Parses "Alt+Select". <paramref name="isKeyName"/> tells keyboard keys apart from game actions (in the
        /// game: whether UnityEngine.KeyCode has that name). Returns null for an empty or malformed text.
        /// </summary>
        public static Binding Parse(string text, Func<string, bool> isKeyName)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string[] parts = text.Split('+').Select(p => p.Trim()).ToArray();
            if (parts.Any(p => p.Length == 0)) return null;
            var modifiers = Modifiers.None;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                Modifiers m = ModifierOf(parts[i]);
                if (m == Modifiers.None) return null;
                modifiers |= m;
            }
            string trigger = parts[parts.Length - 1];
            if (ModifierOf(trigger) != Modifiers.None) return null;
            if (IsMouse(trigger)) return new Binding(modifiers, TriggerKind.Mouse, "Mouse" + trigger.Substring(5));
            if (isKeyName != null && isKeyName(trigger)) return new Binding(modifiers, TriggerKind.Key, trigger);
            return new Binding(modifiers, TriggerKind.GameAction, trigger);
        }

        /// <summary>True when exactly these modifiers are held: Alt+Select must not fire on Ctrl+Alt+Select.</summary>
        public bool ModifiersMatch(Modifiers held) => held == Modifiers;

        public override string ToString()
        {
            string mods = string.Concat(new[] { Modifiers.Alt, Modifiers.Ctrl, Modifiers.Shift }
                .Where(m => (Modifiers & m) != 0).Select(m => m + "+"));
            return mods + Trigger;
        }

        private static Modifiers ModifierOf(string part)
        {
            switch (part.ToLowerInvariant())
            {
                case "alt": return Modifiers.Alt;
                case "ctrl": case "control": return Modifiers.Ctrl;
                case "shift": return Modifiers.Shift;
                default: return Modifiers.None;
            }
        }

        private static bool IsMouse(string part) =>
            part.Length == 6 && part.StartsWith("Mouse", StringComparison.OrdinalIgnoreCase) && part[5] >= '0' && part[5] <= '6';
    }
}
