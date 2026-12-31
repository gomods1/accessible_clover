using System.Collections.Generic;
using Panik;
using UnityEngine;

namespace CloverPitAccess.Core
{
    /// <summary>
    /// The mod's reading of keyboard and gamepad. The game's own reading is switched off while the mod drives (Patches/InputPatches);
    /// a gamepad's buttons are read as the keys they stand for: D-pad and left stick = arrows, A = Enter, B = Backspace,
    /// bumpers = Shift+Tab and Tab, right stick = Ctrl+arrows (review buffers), left trigger held = Ctrl, Start = Escape, View/Select = F1,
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
        private static bool _padCtrl, _padShift, _padD, _flicked;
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
                Flick(Controls.JoystickAxis_ValueGet(p, Controls.JoystickElement.RightStickX), Controls.JoystickAxis_ValueGet(p, Controls.JoystickElement.RightStickY));
                if (PadDown.Count > 0) LastWasPad = true;
            }
            catch (System.Exception ex) { if (Time.frameCount % 600 == 0) Log.Warn("Gamepad: " + ex.Message); }
        }

        /// <summary>
        /// The right stick is Ctrl with an arrow, for one frame. One flick is one step: the direction it leaves the middle in counts, and it has to come back
        /// before it counts again, so a crooked push never reads a line and changes the list at once.
        /// </summary>
        private static void Flick(float x, float y)
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            if (ax < 0.4f && ay < 0.4f) { _flicked = false; return; }
            if (_flicked || (ax < 0.6f && ay < 0.6f)) return;
            _flicked = _padCtrl = true;
            PadDown.Add(ay >= ax ? (y > 0f ? KeyCode.UpArrow : KeyCode.DownArrow) : (x > 0f ? KeyCode.RightArrow : KeyCode.LeftArrow));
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
            if (Injected.Contains(k)) { LastWasPad = false; return true; }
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

        /// <summary>This key comes from the gamepad this frame. Its M, D and R are buttons, never letters to search for.</summary>
        public static bool FromPad(KeyCode k) { ReadPad(); return PadDown.Contains(k); }

        /// <summary>The last navigation came from a gamepad: help speaks its buttons first.</summary>
        public static bool LastWasPad;

        public static bool HasPad
        {
            get
            {
                try { var p = Controls.GetPlayerByIndex(0); return p != null && p.rePlayer != null && p.rePlayer.controllers.joystickCount > 0; }
                catch (System.Exception) { return false; }
            }
        }

        /// <summary>What is printed on the button of the gamepad in the player's hands: "A", or "Cross" in the mod's language.</summary>
        public static string PadName(KeyCode k)
        {
            string n = null;
            try
            {
                var p = Controls.GetPlayerByIndex(0);
                var t = p.lastUsedJoystickTemplate ?? p.rePlayer.controllers.Joysticks[0].GetTemplate<Rewired.IGamepadTemplate>();
                var b = k == KeyCode.Return ? t.actionBottomRow1 : k == KeyCode.Backspace ? t.actionBottomRow2 : k == KeyCode.M ? t.actionTopRow1 : k == KeyCode.R ? t.actionTopRow2
                    : k == KeyCode.Escape ? t.center2 : t.center1;
                n = b.source.target.descriptiveName;
            }
            catch (System.Exception ex) { Log.Warn("Gamepad button name: " + ex.Message); }
            switch (n)
            {
                case null: case "": return k == KeyCode.Return ? "A" : k == KeyCode.Backspace ? "B" : k == KeyCode.M ? "X" : k == KeyCode.R ? "Y" : k == KeyCode.Escape ? "Start" : "View";
                case "Back": return "View";  // its name on every Xbox pad since 2013; XInput still says "Back"
                case "+ Button": return "Plus";
                case "- Button": return "Minus";
                case "Cross": return Loc.T("pad_cross");
                case "Circle": return Loc.T("pad_circle");
                case "Square": return Loc.T("pad_square");
                case "Triangle": return Loc.T("pad_triangle");
                default: return n;
            }
        }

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
