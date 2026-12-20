using System;
using System.Collections.Generic;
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
        /// <summary>
        /// "Mod": the NO-Pings modifier, an action in the game's own controls settings (Rewired, default Left or
        /// Right Alt), so players bind it where they bind everything else (Gerry, 2026-12-20).
        /// </summary>
        Mod = 8,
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
    /// A binding as the config writes it: modifiers and one trigger, joined by '+', optionally ":hold".
    /// "Alt+Select" (game action), "Ctrl+P" (key), "Alt+Mouse2" (mouse button), "Alt+Cancel:hold" (held for the
    /// player's press delay, like the game's own "deselect all" on a held Cancel).
    /// Gerry (2026-12-19): the default is a modifier plus the game's select/deselect actions, and a keyboard
    /// key or a mouse button must work as well.
    /// </summary>
    public sealed class Binding
    {
        public Modifiers Modifiers { get; }
        public TriggerKind Kind { get; }
        /// <summary>The action name, the KeyCode name or the mouse button number as text.</summary>
        public string Trigger { get; }
        /// <summary>Fires when held for the press delay; otherwise on a short press (on release).</summary>
        public bool Hold { get; }

        /// <summary>A game action that fires by itself, whatever modifier keys are held: the mod's own actions in the
        /// game's controls settings, where Rewired already handles any modifier keys of the player's binding.</summary>
        public bool AnyModifiers { get; }

        private Binding(Modifiers modifiers, TriggerKind kind, string trigger, bool hold, bool anyModifiers = false)
        {
            Modifiers = modifiers;
            Kind = kind;
            Trigger = trigger;
            Hold = hold;
            AnyModifiers = anyModifiers;
        }

        /// <summary>A game action as a binding of its own (see <see cref="AnyModifiers"/>).</summary>
        public static Binding Direct(string actionName, bool hold = false)
        {
            if (string.IsNullOrWhiteSpace(actionName)) throw new ArgumentException("needs an action name");
            return new Binding(Modifiers.None, TriggerKind.GameAction, actionName.Trim(), hold, anyModifiers: true);
        }

        public int MouseButton => Kind == TriggerKind.Mouse ? int.Parse(Trigger.Substring(5)) : -1;

        /// <summary>The same binding on a mouse button: the config fallback of a click action that is not in the game's
        /// controls (Mod+NOPingsMapClick becomes Mod+Mouse0).</summary>
        public Binding OnMouse(int button)
        {
            if (button < 0 || button > 6) throw new ArgumentOutOfRangeException(nameof(button));
            return new Binding(Modifiers, TriggerKind.Mouse, "Mouse" + button, Hold);
        }

        /// <summary>
        /// Parses "Alt+Select". <paramref name="isKeyName"/> tells keyboard keys apart from game actions (in the
        /// game: whether UnityEngine.KeyCode has that name). Returns null for an empty or malformed text.
        /// </summary>
        public static Binding Parse(string text, Func<string, bool> isKeyName)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            bool hold = false;
            int colon = text.LastIndexOf(':');
            if (colon >= 0)
            {
                if (!text.Substring(colon + 1).Trim().Equals("hold", StringComparison.OrdinalIgnoreCase)) return null;
                hold = true;
                text = text.Substring(0, colon);
            }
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
            if (IsMouse(trigger)) return new Binding(modifiers, TriggerKind.Mouse, "Mouse" + trigger.Substring(5), hold);
            if (isKeyName != null && isKeyName(trigger)) return new Binding(modifiers, TriggerKind.Key, trigger, hold);
            return new Binding(modifiers, TriggerKind.GameAction, trigger, hold);
        }

        /// <summary>
        /// Parses a config text that may list several bindings separated by ',', e.g. "Alt+Select, Alt+Mouse0".
        /// Empty entries are skipped; entries that do not parse go to <paramref name="invalid"/> and the others still count.
        /// </summary>
        public static List<Binding> ParseList(string text, Func<string, bool> isKeyName, List<string> invalid = null)
        {
            var result = new List<Binding>();
            if (string.IsNullOrWhiteSpace(text)) return result;
            foreach (string part in text.Split(','))
            {
                if (string.IsNullOrWhiteSpace(part)) continue;
                Binding b = Parse(part, isKeyName);
                if (b != null) result.Add(b);
                else invalid?.Add(part.Trim());
            }
            return result;
        }

        /// <summary>
        /// Keys: exactly these modifier keys are held, so Alt+Select does not fire on Ctrl+Alt+Select. With "Mod": the
        /// NO-Pings modifier and the keys written with it are held. A direct action matches always.
        /// </summary>
        public bool ModifiersMatch(Modifiers held)
        {
            if (AnyModifiers) return true;
            const Modifiers keys = Modifiers.Alt | Modifiers.Ctrl | Modifiers.Shift;
            // With "Mod" the NO-Pings modifier must be held, plus any keys written next to it; other keys do not matter,
            // because the modifier is itself usually one of them (Left Alt).
            if ((Modifiers & Modifiers.Mod) != 0) return (held & Modifiers) == Modifiers;
            return (held & keys) == Modifiers;
        }

        /// <summary>
        /// Gerry (2026-12-20): the left and right mouse buttons are Fire and Free Look in the cockpit, so bindings on
        /// them act on the map only. Game actions, keys and the other mouse buttons work in both places.
        /// </summary>
        public bool WorksIn(InputContext context)
        {
            if (context == InputContext.None) return false;
            if (context == InputContext.Map) return true;
            if (Kind == TriggerKind.GameAction && ClickActions.IsMapOnly(Trigger)) return false;
            return !(Kind == TriggerKind.Mouse && (MouseButton == 0 || MouseButton == 1));
        }

        public override string ToString()
        {
            string mods = string.Concat(new[] { Modifiers.Mod, Modifiers.Alt, Modifiers.Ctrl, Modifiers.Shift }
                .Where(m => (Modifiers & m) != 0).Select(m => m + "+"));
            return mods + Trigger + (Hold ? ":hold" : "");
        }

        private static Modifiers ModifierOf(string part)
        {
            switch (part.ToLowerInvariant())
            {
                case "alt": return Modifiers.Alt;
                case "ctrl": case "control": return Modifiers.Ctrl;
                case "shift": return Modifiers.Shift;
                case "mod": return Modifiers.Mod;
                default: return Modifiers.None;
            }
        }

        private static bool IsMouse(string part) =>
            part.Length == 6 && part.StartsWith("Mouse", StringComparison.OrdinalIgnoreCase) && part[5] >= '0' && part[5] <= '6';
    }
}
