using System.Collections.Generic;
using CloverPitAccess.Core;
using CloverPitAccess.Game;
using CloverPitAccess.Nav;
using CloverPitAccess.Patches;
using CloverPitAccess.Speech;
using UnityEngine;
using Act = Panik.Controls.InputAction;
using Guide = PromptGuideScript.GuideType;
using Phase = GameplayMaster.GamePhase;

namespace CloverPitAccess.GameScreens
{
    /// <summary>At the slot machine: the lever and the red button; then the reels, the charms, the two posters.</summary>
    internal sealed class SlotScreen : ModScreen
    {
        public override string Id => "slot";
        public override string Name => Loc.T("scr_slot");
        public override bool IsActive() => G.InGame && G.Phase == Phase.gambling && SlotMachineScript.IsTurnedOn() && !MainMenuScript.IsEnabled() && !DeckBoxUI.IsEnabled() && !ToyPhoneUIScript.IsEnabled();
        protected override string Context => "slot" + GameplayData.RoundsReallyPlayedGet() + "." + GameplayMaster.instance.GetInstanceID();
        protected override bool ReadyToAnnounce() => SlotMachineScript.StateGet() == SlotMachineScript.State.idle;
        protected override float Grace => 0f;
        private float _pullAt;

        public SlotScreen() { Nav.LetterSearch = false; }

        protected override string Message() => Loc.N("spins_left", GameplayData.SpinsLeftGet());
        protected override string Hint() => Loc.T("hint_slot");
        protected override string FirstFocus => "lever";

        protected override void Announce() { if (_back) Nav.AnnounceCurrent(); else base.Announce(); }

        private static DiegeticMenuController Menu => DiegeticMenuController.SlotMenu;

        protected override List<NavSection> BuildSections()
        {
            var l = new List<NavSection>();
            var s = new NavSection("machine", () => Name);
            s.Add(new NavItem("lever", () => Loc.T("lever") + ", " + Loc.N("spins_left", GameplayData.SpinsLeftGet())) { Activate = Pull, OnFocus = () => Hover(SlotMachineScript.instance.leverMenuElement) });
            s.Add(new NavItem("red", RedLabel) { Activate = Red, Details = RedDetails, OnFocus = () => Hover(SlotMachineScript.instance.redButtonElement) });
            var exit = G.Element(Guide.slot_Exit, Menu);
            if (exit != null) s.Add(new NavItem("exit", () => TextClean.Clean(Panik.Translation.Get("SCREEN_PROMPT_TEXT_SLOT_EXIT"))) { Activate = () => { G.Press(exit); return null; } });
            var deck = G.Element(Guide.deckBoxAltar, Menu);
            if (deck != null) s.Add(new NavItem("deckbox", () => Loc.T("deckbox")) { Activate = () => { G.Press(deck); return null; } });
            var toy = G.Element(Guide.toyPhone, Menu);
            if (toy != null) s.Add(new NavItem("toyphone", () => Loc.T("toyphone")) { Activate = () => { G.Press(toy); return null; } });
            s.Add(new NavItem("glass", () => Loc.T("glass")) { Activate = () => { GameInput.TapGlass(); return null; } });
            if (Room.Disk() != null) s.Add(NavItem.Text("disk", Room.Disk));
            l.Add(s);

            var reels = new NavSection("reels", () => Loc.T("sec_reels"));
            for (int y = 0; y < 3; y++) { int n = y; reels.Add(new NavItem("line" + n, () => Spin.Line(n)) { Details = () => Spin.LineDetails(n) }); }
            foreach (var t in Spin.LastResults) { string r = t; reels.Add(NavItem.Text("won_" + reels.Items.Count, () => r)); }
            l.Add(reels);

            var charms = new NavSection("charms", () => Loc.T("sec_charms", PowerupScript.list_EquippedNormal.Count, GameplayData.MaxEquippablePowerupsGet(true)));
            foreach (var p in PowerupScript.list_EquippedNormal) if (p != null) { var c = p; charms.Add(new NavItem("charm_" + p.identifier, () => Charm.Name(c)) { Details = () => Charm.Details(c) }); }
            foreach (var p in PowerupScript.list_EquippedSkeleton) if (p != null) { var c = p; charms.Add(new NavItem("charm_" + p.identifier, () => Charm.Name(c)) { Details = () => Charm.Details(c) }); }
            l.Add(charms);

            var symbols = new NavSection("symbols", () => Loc.T("sec_posters"));
            foreach (var t in G.SymbolLines()) { string x = t; symbols.Add(NavItem.Text("symbol" + symbols.Items.Count, () => x)); }
            l.Add(symbols);
            var patterns = new NavSection("patterns", () => Loc.T("sec_patterns"));
            foreach (var t in G.PatternLines()) { string x = t; patterns.Add(NavItem.Text("pattern" + patterns.Items.Count, () => x)); }
            l.Add(patterns);
            return l;
        }

        private static void Hover(DiegeticMenuElement e) { if (!SlotMachineScript.IsSpinning() && Menu != null && Menu.elements.Contains(e)) Menu.HoveredElement = e; }

        private string Pull()
        {
            if (SlotMachineScript.IsSpinning())
            {
                // While it turns, Enter only hurries the charms' animations.
                GameInput.Press(Act.menuSelect);
                return null;
            }
            if (GameplayData.SpinsLeftGet() <= 0) return Loc.N("spins_left", 0);
            if (Time.unscaledTime < _pullAt) return null;
            _pullAt = Time.unscaledTime + 0.4f;
            G.Press(SlotMachineScript.instance.leverMenuElement);
            return null;
        }

        private static string RedLabel()
        {
            var ready = RedButtonScript.RegisteredPowerupsGet_OnlyTriggerables();
            if (ready == null || ready.Count == 0) return Loc.T(RedButtonScript.HasPowerupsRegistered() ? "red_empty" : "red_none");
            var names = new List<string>();
            foreach (var p in ready) names.Add(Charm.Called(p));
            return Loc.T("red_ready", string.Join(", ", names.ToArray()));
        }

        private static List<string> RedDetails()
        {
            var l = new List<string>();
            int times = GameplayData.RedButtonActivationsMultiplierGet(true, false);
            if (times > 1) l.Add(Loc.T("red_times", times));
            var all = RedButtonScript.RegisteredPowerupsGet();
            var active = new List<PowerupScript>(RedButtonScript.RegisteredPowerupsGet_ActivatedOnes() ?? new List<PowerupScript>());
            if (all != null) foreach (var p in new List<PowerupScript>(all))
                l.Add(Charm.Called(p) + ": " + Loc.T(RedButtonScript.IsCharmTriggerableNow(p.identifier) ? "charge_full" : "charge_part",
                    Mathf.Max(0, GameplayData.Powerup_ButtonChargesMax_Get(p.identifier) - GameplayData.Powerup_ButtonChargesUsed_Get(p.identifier)), GameplayData.Powerup_ButtonChargesMax_Get(p.identifier)) + (active.Contains(p) ? ", " + Loc.T("red_active", Running(p.identifier)) : ""));
            return l;
        }

        /// <summary>The counter the game shows beside an activated charm: spins left for two of them, otherwise how often it was activated.</summary>
        private static string Running(PowerupScript.Identifier i)
        {
            if (i == PowerupScript.Identifier.AncientCoin) return G.Spins(GameplayData.Powerup_AncientCoin_SpinsLeftGet());
            if (i == PowerupScript.Identifier.HorseShoeGold) return G.Spins(GameplayData.Powerup_GoldenHorseShoe_SpinsLeftGet());
            return GameplayData.Powerup_ButtonBurnedOut_Get(i).ToString();
        }

        private static string Red()
        {
            if (SlotMachineScript.IsSpinning()) return Loc.T("wait");
            bool any = RedButtonScript.IsAnyTriggerAvailable();
            G.Press(SlotMachineScript.instance.redButtonElement);
            return any ? null : RedLabel();
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt) return false;
            // Space always pulls the lever: the whole round without looking for it.
            if (Keys.Down(KeyCode.Space)) { string r = Pull(); if (r != null) Say.Text(r); return true; }
            if (Keys.Pressed(KeyCode.B)) { string r = Red(); if (r != null) Say.Text(r); return true; }
            if (!Keys.Back) return false;
            // Only an idle machine: with the menu open the machine cannot switch itself off after the last spin, and the run would hang there.
            if (SlotMachineScript.StateGet() != SlotMachineScript.State.idle || GameplayData.SpinsLeftGet() <= 0) Say.Text(Loc.T("wait"));
            else GameplayMaster.instance.FCall_MenuDrawer_MainMenu_OpenTry();
            return true;
        }
    }
}
