using System.Collections.Generic;
using CloverPitAccess.Core;
using CloverPitAccess.Nav;
using CloverPitAccess.Patches;
using CloverPitAccess.Speech;
using UnityEngine;
using Act = Panik.Controls.InputAction;

namespace CloverPitAccess.GameScreens
{
    /// <summary>
    /// Nothing to choose now: the camera flies, a charm shows what it does, the lift falls. The events tell what happens; Enter hurries the game on where it allows it.
    /// </summary>
    internal sealed class BusyScreen : ModScreen
    {
        public BusyScreen() { Nav.LetterSearch = false; }
        public override string Id => "busy";
        public override int Priority => -100;
        public override string Name => Loc.T("scr_busy");
        protected override bool Silent => true;
        protected override float Grace => 0f;
        public override bool IsActive() => Loc.Ready;
        protected override List<NavSection> BuildSections() => null;

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt) return false;
            if (Keys.Submit || Keys.Back) { GameInput.Press(Act.menuSelect); return true; }
            if (Keys.Down(KeyCode.UpArrow) || Keys.Down(KeyCode.DownArrow) || Keys.Down(KeyCode.Tab)) { Say.Text(Loc.T("wait")); return true; }
            return false;
        }
    }
}
