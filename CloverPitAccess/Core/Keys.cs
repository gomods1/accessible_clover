using System.Collections.Generic;
using Panik;
using UnityEngine;

namespace CloverPitAccess.Core
{
    /// <summary>
    /// The mod's reading of keyboard and gamepad. The game's own reading is switched off while the mod drives (Patches/InputPatches);
    /// a gamepad's buttons are read as the keys they stand for: D-pad and left stick = arrows, A = Enter, B = Backspace,
    /// bumpers = Shift+Tab and Tab, left trigger held = Ctrl (review buffers), Start = Escape, View/Select = F1,
    /// X = M (money), Y = R (reels), right trigger = D (debt).
    /// </summary>
    internal static class Keys
    {
#if DEV
        /// <summary>Keys pressed by the dev command channel for exactly one frame.</summary>
        public static readonly HashSet<KeyCode> Injected = new HashSet<KeyCode>();
#endif
        private static readonly Dictionary<KeyCode, Controls.JoystickElement> Pad = new Dictionary<KeyCode, Controls.JoystickElement>
        {
            { KeyCode.UpArrow, Controls.JoystickElement.DPadUp }, { KeyCode.DownArrow, Controls.JoystickElement.DPadDown },
            { KeyCode.LeftArrow, Controls.JoystickElement.DPadLeft }, { KeyCode.RightArrow, Controls.JoystickElement.DPadRight },
            { KeyCode.Return, Controls.JoystickElement.ButtonDown }, { KeyCode.Backspace, Controls.JoystickElement.ButtonRight },
            { KeyCode.Tab, Controls.JoystickElement.RightShoulder }, { KeyCode.Escape, Controls.JoystickElement.Start },
            { KeyCode.F1, Controls.JoystickElement.Select }, { KeyCode.M, Controls.JoystickElement.ButtonLeft }, { KeyCode.R, Controls.JoystickElement.ButtonUp },
        };
        private static readonly HashSet<KeyCode> PadDown = new HashSet<KeyCode>();
        private static readonly HashSet<KeyCode> StickHeld = new HashSet<KeyCode>();
        private static bool _padCtrl, _padShift, _padD;
        private static int _padFrame = -1;

        /// <summary>Reads the gamepad once per frame. Without one, or with one the game does not support, nothing happens.</summary>
        private static void ReadPad()
        {
            if (_padFrame == Time.frameCount) return;
            _padFrame = Time.frameCount;
            PadDown.Clear();
            _padCtrl = _padShift = false;
            try
            {
                var p = Controls.GetPlayerByIndex(0);
                if (p == null || p.rePlayer == null || p.rePlayer.controllers.joystickCount == 0 || p.lastUsedJoystickTemplate == null) return;
                foreach (var kv in Pad) if (Controls.JoystickButton_PressedGet(p, kv.Value)) PadDown.Add(kv.Key);
                if (Controls.JoystickButton_PressedGet(p, Controls.JoystickElement.LeftShoulder)) { PadDown.Add(KeyCode.Tab); _padShift = true; }
                _padCtrl = Controls.JoystickAxis_ValueGet(p, Controls.JoystickElement.LeftTrigger) > 0.5f;
                bool d = Controls.JoystickAxis_ValueGet(p, Controls.JoystickElement.RightTrigger) > 0.5f;
                if (d && !_padD) PadDown.Add(KeyCode.D);
                _padD = d;
                Stick(KeyCode.RightArrow, KeyCode.LeftArrow, Controls.JoystickAxis_ValueGet(p, Controls.JoystickElement.LeftStickX));
                Stick(KeyCode.UpArrow, KeyCode.DownArrow, Controls.JoystickAxis_ValueGet(p, Controls.JoystickElement.LeftStickY));
                if (PadDown.Count > 0) LastWasPad = true;
            }
            catch (System.Exception ex) { if (Time.frameCount % 600 == 0) Log.Warn("Gamepad: " + ex.Message); }
        }

        private static void Stick(KeyCode plus, KeyCode minus, float v)
        {
            Edge(plus, v > 0.6f, v < 0.4f);
            Edge(minus, v < -0.6f, v > -0.4f);
        }

        private static void Edge(KeyCode k, bool on, bool off)
        {
            if (on && StickHeld.Add(k)) PadDown.Add(k);
            else if (off) StickHeld.Remove(k);
        }

        public static bool Down(KeyCode k)
        {
#if DEV
            if (Injected.Contains(k)) return true;
#endif
            if (Input.GetKeyDown(k)) { LastWasPad = false; return true; }
            ReadPad();
            return PadDown.Contains(k);
        }

        public static bool Held(KeyCode k)
        {
#if DEV
            if (Injected.Contains(k)) return true;
#endif
            return Input.GetKey(k);
        }

        /// <summary>The last navigation came from a gamepad: help speaks its buttons first.</summary>
        public static bool LastWasPad;

        public static bool Ctrl { get { ReadPad(); return _padCtrl || Held(KeyCode.LeftControl) || Held(KeyCode.RightControl); } }
        public static bool Shift { get { ReadPad(); return _padShift || Held(KeyCode.LeftShift) || Held(KeyCode.RightShift); } }
        public static bool Alt => Held(KeyCode.LeftAlt) || Held(KeyCode.RightAlt);

        /// <summary>Enter, the number pad's Enter, Space or the gamepad's A.</summary>
        public static bool Submit => Down(KeyCode.Return) || Down(KeyCode.KeypadEnter) || Down(KeyCode.Space);
        /// <summary>Escape, Backspace or the gamepad's B: leave what is open.</summary>
        public static bool Back => Down(KeyCode.Escape) || Down(KeyCode.Backspace);

        /// <summary>Key pressed with exactly the given modifiers.</summary>
        public static bool Pressed(KeyCode k, bool ctrl = false, bool shift = false, bool alt = false) =>
            Down(k) && Ctrl == ctrl && Shift == shift && Alt == alt;

        /// <summary>A mod modal (help, settings) is open or closed this frame.</summary>
        public static int ModalFrame = -10;
        public static bool ModalActive => Time.frameCount - ModalFrame <= 1;
    }
}
