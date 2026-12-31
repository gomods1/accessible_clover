#if DEV
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using MonoMod.RuntimeDetour;

namespace CloverPitAccess.Core
{
    /// <summary>
    /// Development builds only: an Xbox gamepad that exists inside the game's process and nowhere else. Rewired asks XInput for the first pad and gets the state
    /// set here, so a test goes the whole way of a real one (Rewired, the game's template, Keys). No driver, and no other program sees a button.
    /// </summary>
    internal static class DevPad
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Pad { public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
        [StructLayout(LayoutKind.Sequential)]
        private struct State { public uint Packet; public Pad Pad; }
        [StructLayout(LayoutKind.Sequential)]
        private struct Caps { public byte Type, SubType; public ushort Flags; public Pad Pad; public ushort Left, Right; }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetStateFn(int i, IntPtr s);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetCapsFn(int i, int flags, IntPtr c);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetStateFn(int i, IntPtr v);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadLibraryW(string n);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] private static extern IntPtr GetProcAddress(IntPtr m, string n);

        private const int NotConnected = 1167;
        private static readonly Dictionary<string, ushort> Buttons = new Dictionary<string, ushort>
        {
            { "up", 1 }, { "down", 2 }, { "left", 4 }, { "right", 8 }, { "start", 0x10 }, { "view", 0x20 }, { "ls", 0x40 }, { "rs", 0x80 },
            { "lb", 0x100 }, { "rb", 0x200 }, { "a", 0x1000 }, { "b", 0x2000 }, { "x", 0x4000 }, { "y", 0x8000 },
        };
        private static readonly GetStateFn GetState = OnGetState;
        private static readonly GetCapsFn GetCaps = OnGetCaps;
        private static readonly SetStateFn SetState = (i, v) => i == 0 ? 0 : NotConnected;
        private static readonly List<NativeDetour> Detours = new List<NativeDetour>();
        private static readonly object Lock = new object();
        private static State _now;

        /// <summary>Plugs the pad in; it stays until the game closes.</summary>
        public static void Plug()
        {
            if (Detours.Count > 0) return;
            IntPtr m = LoadLibraryW("xinput1_4.dll");
            foreach (var kv in new Dictionary<string, Delegate> { { "XInputGetState", GetState }, { "XInputGetCapabilities", GetCaps }, { "XInputSetState", SetState } })
                Detours.Add(new NativeDetour(GetProcAddress(m, kv.Key), Marshal.GetFunctionPointerForDelegate(kv.Value)));
        }

        /// <summary>CLOVER_PAD=1 tools/start.sh: there before the game starts to look for gamepads, as a real one that was plugged in before.</summary>
        public static void AtStart() { if (Environment.GetEnvironmentVariable("CLOVER_PAD") == "1") Plug(); }

        /// <summary>The tests run behind other windows, where Rewired would hold its tongue.</summary>
        public static void Tick()
        {
            if (Detours.Count > 0 && Rewired.ReInput.isReady && Rewired.ReInput.configuration.ignoreInputWhenAppNotInFocus) Rewired.ReInput.configuration.ignoreInputWhenAppNotInFocus = false;
        }

        /// <summary>Everything held at once: buttons by name, lt, rt, and the sticks as lsup, rsleft... with a deflection in percent after a colon (rsup:70). "-" lets go.</summary>
        public static void Hold(string what)
        {
            var p = new Pad();
            foreach (var part in what.Split('+'))
            {
                var n = part.Split(':');
                float d = n.Length > 1 ? int.Parse(n[1]) / 100f : 1f;
                short v = (short)(32767 * d);
                if (Buttons.TryGetValue(n[0], out ushort b)) p.Buttons |= b;
                else switch (n[0])
                {
                    case "-": break;
                    case "lt": p.LT = (byte)(255 * d); break;
                    case "rt": p.RT = (byte)(255 * d); break;
                    case "lsup": p.LY = v; break; case "lsdown": p.LY = (short)-v; break; case "lsright": p.LX = v; break; case "lsleft": p.LX = (short)-v; break;
                    case "rsup": p.RY = v; break; case "rsdown": p.RY = (short)-v; break; case "rsright": p.RX = v; break; case "rsleft": p.RX = (short)-v; break;
                    default: throw new ArgumentException("no such button: " + n[0]);
                }
            }
            lock (Lock) { _now.Pad = p; _now.Packet++; }
        }

        private static int OnGetState(int i, IntPtr s)
        {
            if (i != 0) return NotConnected;
            lock (Lock) Marshal.StructureToPtr(_now, s, false);
            return 0;
        }

        private static int OnGetCaps(int i, int flags, IntPtr c)
        {
            if (i != 0) return NotConnected;
            Marshal.StructureToPtr(new Caps { Type = 1, SubType = 1, Pad = new Pad { Buttons = 0xF3FF, LT = 255, RT = 255, LX = 32767, LY = 32767, RX = 32767, RY = 32767 }, Left = 65535, Right = 65535 }, c, false);
            return 0;
        }
    }
}
#endif
