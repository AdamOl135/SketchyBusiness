using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.UI
{
    /// <summary>One line of the controls list: what it does and which input actions (or fixed key names) say what to press.</summary>
    public sealed class ControlSpec
    {
        public readonly string GroupKey;
        public readonly string LabelKey;
        /// <summary>"Map/Action" names in the project's input actions; their bindings are listed (empty for the menu keys the game handles in code).</summary>
        public readonly string[] Actions;
        /// <summary>Key names written by hand instead of read from the actions (null = read them).</summary>
        public readonly string[] Keyboard;
        public readonly string[] Gamepad;

        public ControlSpec(string groupKey, string labelKey, string[] actions, string[] keyboard = null, string[] gamepad = null)
        {
            GroupKey = groupKey;
            LabelKey = labelKey;
            Actions = actions;
            Keyboard = keyboard;
            Gamepad = gamepad;
        }
    }

    /// <summary>
    /// What the Settings Controls page lists under the sliders: the rows in order, and how an input binding path such as
    /// <c>&lt;Keyboard&gt;/leftShift</c> is written for the player. Pure (strings in, strings out) so it is unit-testable;
    /// <see cref="ControlsListView"/> reads the bindings from the input actions and draws it.
    /// </summary>
    public static class ControlsGuide
    {
        private const string Moving = "ControlsGroupMove";
        private const string Drawing = "ControlsGroupDraw";
        private const string Items = "ControlsGroupItems";
        private const string Menus = "ControlsGroupMenus";

        private static string[] A(params string[] actions) => actions;

        /// <summary>Every row, grouped (a new group starts where <see cref="ControlSpec.GroupKey"/> changes). The Debug and pointer-position actions are left out on purpose.</summary>
        public static readonly IReadOnlyList<ControlSpec> Rows = new[]
        {
            new ControlSpec(Moving, "ControlMove", A("Player/Move"), keyboard: A("W", "A", "S", "D")),
            new ControlSpec(Moving, "ControlLook", A("Player/Look")),
            new ControlSpec(Moving, "ControlJump", A("Player/Jump")),
            new ControlSpec(Moving, "ControlSprint", A("Player/Sprint")),
            new ControlSpec(Moving, "ControlZoom", A("Player/Zoom")),
            new ControlSpec(Moving, "ControlCursor", A("Player/ToggleCursor")),
            new ControlSpec(Moving, "ControlChat", A("Player/FocusChat")),
            new ControlSpec(Moving, "ControlEmote", A("Player/Emote")),
            new ControlSpec(Moving, "ControlPause", A("Player/Pause")),
            new ControlSpec(Moving, "ControlHelp", A("Player/Help")),

            new ControlSpec(Drawing, "ControlDraw", A("Drawing/Draw")),
            new ControlSpec(Drawing, "ControlEraser", A("Drawing/ToggleEraser")),
            new ControlSpec(Drawing, "ControlFill", A("Drawing/ToggleFill")),
            new ControlSpec(Drawing, "ControlBrush", A("Drawing/BrushSizeDown", "Drawing/BrushSizeUp")),
            new ControlSpec(Drawing, "ControlCursorMove", A("Drawing/CursorMove")),

            new ControlSpec(Items, "ControlAim", A("Sabotage/Aim")),
            new ControlSpec(Items, "ControlThrow", A("Sabotage/Throw")),
            new ControlSpec(Items, "ControlPickUp", A("Sabotage/PickUp")),
            new ControlSpec(Items, "ControlWipe", A("Sabotage/Wipe")),
            new ControlSpec(Items, "ControlDrop", A("Sabotage/DropItem")),

            // The menu keys are handled in code (SettingsPanel, UiWindow, LobbyPanel), not by input actions.
            new ControlSpec(Menus, "ControlPage", A(), keyboard: A("Q", "E"), gamepad: A("LB", "RB")),
            new ControlSpec(Menus, "ControlBack", A(), keyboard: A("Esc"), gamepad: A("B")),
            new ControlSpec(Menus, "ControlOpenLobby", A(), keyboard: A("L"), gamepad: A("@KeyDpadDown"))
        };

        /// <summary>Input actions deliberately not listed (the pointer position and the debug keys).</summary>
        public static readonly string[] Unlisted = { "Drawing/Point", "Debug/ToggleOverlay", "Debug/PassDrawerRole" };

        /// <summary>The key of the heading's, label's text in the string table.</summary>
        public static string Text(string key) => Loc.Get(key);

        /// <summary>Every string table key the list uses (headings, labels, column titles and localized key names), for the tests.</summary>
        public static IEnumerable<string> TextKeys()
        {
            foreach (string key in new[] { "ControlsGroupMove", "ControlsGroupDraw", "ControlsGroupItems", "ControlsGroupMenus", "ControlsColumnKeyboard", "ControlsColumnGamepad" })
                yield return key;
            foreach (ControlSpec row in Rows)
                yield return row.LabelKey;
            foreach (string key in new[]
            {
                "KeySpace", "KeyShift", "KeyEnter", "KeyLeftClick", "KeyRightClick", "KeyMiddleClick", "KeyMouse", "KeyMouseWheel",
                "KeyLeftStick", "KeyRightStick", "KeyStart", "KeyView", "KeyDpad", "KeyDpadUp", "KeyDpadDown", "KeyDpadLeft", "KeyDpadRight"
            })
                yield return key;
        }

        /// <summary>
        /// A key name for the list, or null for devices the list does not show (pen...). Names starting with "@" in the fixed rows are string
        /// table keys.
        /// </summary>
        public static string KeyName(string bindingPath)
        {
            if (string.IsNullOrEmpty(bindingPath))
                return null;
            int slash = bindingPath.IndexOf('/');
            if (slash < 0)
                return null;
            string device = bindingPath.Substring(0, slash);
            string control = bindingPath.Substring(slash + 1);
            switch (device)
            {
                case "<Keyboard>": return KeyboardName(control);
                case "<Mouse>": return MouseName(control);
                case "<Pointer>": return control == "position" ? Loc.Get("KeyMouse") : null;
                case "<Gamepad>": return GamepadName(control);
                default: return null;
            }
        }

        /// <summary>True when the binding is shown in the gamepad column (everything else on a keyboard or mouse goes to the other column).</summary>
        public static bool IsGamepad(string bindingPath) => bindingPath != null && bindingPath.StartsWith("<Gamepad>");

        /// <summary>A hand-written name: plain text, or "@Key" for a string table entry.</summary>
        public static string Fixed(string name) => name.StartsWith("@") ? Loc.Get(name.Substring(1)) : name;

        private static string KeyboardName(string control)
        {
            switch (control)
            {
                case "space": return Loc.Get("KeySpace");
                case "leftShift":
                case "rightShift": return Loc.Get("KeyShift");
                case "enter":
                case "numpadEnter": return Loc.Get("KeyEnter");
                case "escape": return "Esc";
                case "tab": return "Tab";
                case "leftBracket": return "[";
                case "rightBracket": return "]";
                case "leftCtrl":
                case "rightCtrl": return "Ctrl";
                case "leftAlt":
                case "rightAlt": return "Alt";
            }
            if (control.Length == 1 || (control.Length <= 3 && control[0] == 'f' && char.IsDigit(control[1])))
                return control.ToUpperInvariant();
            return char.ToUpperInvariant(control[0]) + control.Substring(1);
        }

        private static string MouseName(string control)
        {
            switch (control)
            {
                case "leftButton": return Loc.Get("KeyLeftClick");
                case "rightButton": return Loc.Get("KeyRightClick");
                case "middleButton": return Loc.Get("KeyMiddleClick");
                case "scroll":
                case "scroll/y": return Loc.Get("KeyMouseWheel");
                case "delta":
                case "position": return Loc.Get("KeyMouse");
                default: return null;
            }
        }

        private static string GamepadName(string control)
        {
            switch (control)
            {
                case "buttonSouth": return "A";
                case "buttonEast": return "B";
                case "buttonWest": return "X";
                case "buttonNorth": return "Y";
                case "leftShoulder": return "LB";
                case "rightShoulder": return "RB";
                case "leftTrigger": return "LT";
                case "rightTrigger": return "RT";
                case "leftStick": return Loc.Get("KeyLeftStick");
                case "rightStick": return Loc.Get("KeyRightStick");
                case "leftStickPress": return "L3";
                case "rightStickPress": return "R3";
                case "start": return Loc.Get("KeyStart");
                case "select": return Loc.Get("KeyView");
                case "dpad": return Loc.Get("KeyDpad");
                case "dpad/up": return Loc.Get("KeyDpadUp");
                case "dpad/down": return Loc.Get("KeyDpadDown");
                case "dpad/left": return Loc.Get("KeyDpadLeft");
                case "dpad/right": return Loc.Get("KeyDpadRight");
                default: return null;
            }
        }
    }
}
