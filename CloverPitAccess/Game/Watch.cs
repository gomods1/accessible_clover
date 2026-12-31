using System.Numerics;
using CloverPitAccess.Core;
using CloverPitAccess.Speech;
using Panik;
using UnityEngine;

namespace CloverPitAccess.Game
{
    /// <summary>Changes nobody asked for: what the round paid, tickets and coins that charms and calls bring, the phone, the terminal's mail.</summary>
    internal static class Watch
    {
        private static BigInteger _interest;
        private static long _tickets;
        private static float _ticketsAt;
        private static bool _ring, _mail, _knock, _ready, _surgery, _machine;
        private static string _disk;
        private static bool _white;
        private static GameplayMaster _run;

        public static void TicketsAdded(long n)
        {
            if (n <= 0 || !_ready) return;
            _tickets += n;
            _ticketsAt = Time.unscaledTime + 0.2f;
        }

        public static void Tick()
        {
            if (!G.InGame || G.Phase == GameplayMaster.GamePhase.intro) { _ready = false; _tickets = 0; return; }
            if (!_ready || _run != GameplayMaster.instance) { _run = GameplayMaster.instance; _ready = true; _interest = GameplayData.InterestEarnedGet(); _tickets = 0; _ring = _mail = false; _disk = GameScreens.Room.DiskKey(); _white = GameScreens.Room.PhoneIsWhite(); return; }
            var i = GameplayData.InterestEarnedGet();
            if (i > _interest) Say.Event(Loc.T("interest_added", G.Coins(i - _interest), G.Coins(i)));
            _interest = i;
            if (_tickets > 0 && Time.unscaledTime >= _ticketsAt)
            {
                Say.Event(Loc.T("tickets_added", G.Tickets(_tickets), G.Tickets(GameplayData.CloverTicketsGet())));
                _tickets = 0;
            }
            bool surgery = SurgeryMachine.instance != null && SurgeryMachine.instance.surgeryIsInProgress;
            if (surgery && !_surgery) Say.Event(TextClean.Sentences(new[] { TextClean.Clean(Translation.Get("SURGERY_MACHINE_SURGERY_IN_PROGRESS")), ModConfig.Cinematic ? Loc.T("surgery_run") : "" }));
            _surgery = surgery;
            bool machine = SurgeryMachine.IsEnabled();
            if (machine && !_machine) GameScreens.SurgeryScreen.Visit++;
            _machine = machine;
            // Things that change before the player's eyes (they glow, shake and glitter): said once, when it happens.
            string disk = GameScreens.Room.DiskKey();
            if (disk != null && disk != _disk) Say.Event(Loc.T(disk) + ".");
            _disk = disk;
            bool white = GameScreens.Room.PhoneIsWhite();
            if (white && !_white) Say.Event(Loc.T("phone_white"));
            _white = white;
            bool ring = Sound.IsPlaying("SoundPhoneRing");
            if (ring && !_ring) Say.Event(Loc.T("phone_rings"));
            _ring = ring;
            bool knock = ModConfig.Cinematic && Sound.IsPlaying("SoundDoorKnock");
            if (knock && !_knock) Say.Event(Loc.T("knock"));
            _knock = knock;
            bool mail = TerminalScript.instance != null && TerminalScript.instance.state == TerminalScript.State.turnedOff_Email && TerminalScript.instance.youGotMailTimer <= 0f;
            if (mail && !_mail) Say.Event(Loc.T("mail"));
            _mail = mail;
        }
    }
}
