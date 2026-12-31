using System.Collections.Generic;
using CloverPitAccess.Core;
using HarmonyLib;
using Panik;
using UnityEngine;
using Act = Panik.Controls.InputAction;

namespace CloverPitAccess.Patches
{
    /// <summary>
    /// The gate between the player's keys and the game. While <see cref="Owned"/>, every script of the game that asks for an action
    /// (all of them go through Controls.ActionButton_* / ActionAxis_GetValue with a player) hears only what the mod presses through
    /// <see cref="Press"/>, and the mouse is not there. So one key never does two things, and the game's own routines still do the work.
    /// </summary>
    internal static class GameInput
    {
        public static bool Owned;
        private static readonly Dictionary<Act, int> At = new Dictionary<Act, int>();
        private static readonly Dictionary<Act, int> Now = new Dictionary<Act, int>();
        private static int _joystickFrame = -10;

        /// <summary>The game sees this action pressed during the whole next frame, whatever order its scripts run in.</summary>
        public static void Press(Act a)
        {
            // Pressed on two frames in a row (walking): this frame's press must survive until every script has seen it.
            if (At.TryGetValue(a, out int f) && f == Time.frameCount) Now[a] = f;
            At[a] = Time.frameCount + 1;
        }

        /// <summary>The same as from a gamepad: the terminal sells only to gamepads and the mouse.</summary>
        public static void PressAsJoystick(Act a) { Press(a); _joystickFrame = Time.frameCount + 1; }

        /// <summary>
        /// A tap on the glass of the slot machine. The game takes it from the mouse only; the script behind the glass is the only one that hears it,
        /// so the lever does not move with it. Not kept when nobody listens (charms being shown, machine off).
        /// </summary>
        public static void TapGlass() => TapUntil = Time.frameCount + 1;
        public static int TapUntil = -1;

        public static bool IsPressed(Act a) => (At.TryGetValue(a, out int f) && f == Time.frameCount) || (Now.TryGetValue(a, out int n) && n == Time.frameCount);
        public static bool Pending(Act a) => At.TryGetValue(a, out int f) && f >= Time.frameCount;

        /// <summary>Every frame, before the game's scripts: decides who has the input.</summary>
        public static void Tick()
        {
            var p = Controls.GetPlayerByIndex(0);
            bool mouse = ModConfig.Mouse && p != null && p.lastInputKindUsed == Controls.InputKind.Mouse;
            Owned = !mouse;
            // The game shows and hides things by what was used last; a mouse that was only touched must not count.
            if (Owned && p != null) p.lastInputKindUsed = Time.frameCount == _joystickFrame || Time.frameCount + 1 == _joystickFrame ? Controls.InputKind.Joystick : Controls.InputKind.Keyboard;
        }
    }

    internal static class InputPatches
    {
        /// <summary>The room's element the mod's focus is on: the game's aim cross points at it, and at nothing else.</summary>
        public static DiegeticMenuElement Aim;

        private static void Apply(Harmony h)
        {
            var btn = new[] { typeof(Controls.PlayerExt), typeof(Act), typeof(bool) };
            var mouse = new[] { typeof(Controls.PlayerExt), typeof(Controls.MouseElement) };
            var t = typeof(InputPatches);
            PatchRegistry.TryPatch(h, "Panik.Controls", "ActionButton_PressedGet", t, nameof(Button), args: btn);
            PatchRegistry.TryPatch(h, "Panik.Controls", "ActionButton_HoldGet", t, nameof(Button), args: btn);
            PatchRegistry.TryPatch(h, "Panik.Controls", "ActionAxis_GetValue", t, nameof(Axis), args: btn);
            PatchRegistry.TryPatch(h, "Panik.Controls", "MouseButton_PressedGet", t, nameof(MouseButton), args: mouse);
            PatchRegistry.TryPatch(h, "Panik.Controls", "MouseButton_HoldGet", t, nameof(MouseButton), args: mouse);
            // Read past the actions: holding R in the room restarts the run at once, and R is a reading key here. The menu has "Restart".
            var key = new[] { typeof(Controls.PlayerExt), typeof(Controls.KeyboardElement) };
            PatchRegistry.TryPatch(h, "Panik.Controls", "KeyboardButton_HoldGet", t, nameof(MouseButton), args: key);
            PatchRegistry.TryPatch(h, "Panik.Controls", "KeyboardButton_PressedGet", t, nameof(MouseButton), args: key);
            PatchRegistry.TryPatch(h, "ConsolePrompt", "Update", t, nameof(Console));
            PatchRegistry.TryPatch(h, "Panik.VirtualCursors", "IsCursorVisible", t, nameof(Cursor));
            PatchRegistry.TryPatch(h, "DiegeticMenuElement", "IsMouseOver", t, nameof(MouseOver));
            PatchRegistry.TryPatch(h, "ScreenColliderController", "Update", t, nameof(GlassBefore), nameof(GlassAfter));
            PatchRegistry.TryPatch(h, "ScreenColliderController", "IsMouseOver", t, nameof(GlassOver));
        }

        private static bool Button(Act action, ref bool __result)
        {
            if (!GameInput.Owned) return true;
            __result = GameInput.IsPressed(action) || (_tapping && action == Act.menuSelect);
            return false;
        }

        /// <summary>True only while the script behind the slot machine's glass runs.</summary>
        private static bool _tapping;

        private static void GlassBefore() { _tapping = GameInput.TapUntil >= Time.frameCount; if (_tapping) GameInput.TapUntil = -1; }
        private static void GlassAfter() => _tapping = false;

        private static bool GlassOver(ScreenColliderController __instance, ref bool __result)
        {
            if (!GameInput.Owned) return true;
            __result = _tapping;
            var c = __instance.GetComponent<Collider>();
            if (_tapping && c != null) __instance._mouseOverPosition = c.bounds.center;
            return false;
        }

        private static bool Axis(Act action, ref float __result)
        {
            if (!GameInput.Owned) return true;
            __result = 0f;
            if (GameInput.IsPressed(action))
                __result = action == Act.menuMoveDown || action == Act.menuMoveLeft || action == Act.scrollDown || action == Act.menuTabLeft || action == Act.moveDown || action == Act.moveLeft ? -1f : 1f;
            return false;
        }

        private static bool MouseButton(ref bool __result)
        {
            if (!GameInput.Owned) return true;
            __result = false;
            return false;
        }

        /// <summary>The makers' console opens on Ctrl+Tab and takes every key: it stays shut while the mod drives. Once open (it can open itself to show an error) it works as ever.</summary>
        private static bool Console() => !GameInput.Owned || ConsolePrompt.ConsoleIsEnabled();

        private static bool Cursor(ref bool __result)
        {
            if (!GameInput.Owned) return true;
            __result = false;
            return false;
        }

        private static bool MouseOver(DiegeticMenuElement __instance, ref bool __result)
        {
            if (!GameInput.Owned) return true;
            __result = Aim != null && __instance == Aim;
            return false;
        }
    }
}
