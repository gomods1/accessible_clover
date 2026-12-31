using System.Collections.Generic;
using CloverPitAccess.Core;
using CloverPitAccess.Game;
using CloverPitAccess.Nav;
using CloverPitAccess.Patches;
using CloverPitAccess.Speech;
using Panik;
using UnityEngine;
using Act = Panik.Controls.InputAction;

namespace CloverPitAccess.GameScreens
{
    /// <summary>What a run came to: the numbers, the charms, the phone calls, a word of advice.</summary>
    internal sealed class StatsScreen : ModScreen
    {
        public StatsScreen() { Nav.LetterSearch = false; }
        public override string Id => "stats";
        public override int Priority => 45;
        private static StatsScript S => StatsScript.instance;
        private List<string> _lines = new List<string>();
        private bool _leave;
        private float _next;
        public override string Name => _lines.Count > 0 ? _lines[0] : "";
        public override bool IsActive() => StatsScript.IsEnabled() && S.statsScaler.gameObject.activeSelf;
        protected override bool ReadyToAnnounce() => Time.unscaledTime - EnteredAt > 0.3f;
        protected override void OnEnter() { _lines = TextClean.Lines(S.textAnimator_StatsText.tmproText.text); _leave = false; }

        protected override List<NavSection> BuildSections()
        {
            if (_lines.Count == 0) _lines = TextClean.Lines(S.textAnimator_StatsText.tmproText.text);
            var s = new NavSection("stats", () => Name);
            for (int i = 1; i < _lines.Count; i++) { string t = _lines[i]; s.Add(NavItem.Text("stat" + i, () => t)); }
            var c = new NavSection("charms", () => TextClean.Clean(Translation.Get("END_GAME_STATS_TITLE_CHARMS")));
            var all = new List<PowerupScript>(PowerupScript.list_EquippedNormal);
            all.AddRange(PowerupScript.list_EquippedSkeleton);
            all.AddRange(PowerupScript.array_InDrawer);
            foreach (var x in all) if (x != null) { var p = x; c.Add(new NavItem("charm_" + p.identifier, () => Charm.Name(p)) { Details = () => Charm.Details(p) }); }
            if (c.Items.Count == 0) c.Add(NavItem.Text("no_charms", () => TextClean.Clean(Translation.Get("END_GAME_STATS_NO_CHARMS"))));
            var ph = new NavSection("phone", () => TextClean.Clean(Translation.Get("END_GAME_STATS_TITLE_PHONE")));
            var h = GameplayData.Instance.phoneAbilitiesPickHistory;
            for (int n = 0; n < h.Count; n++) { var a = AbilityScript.AbilityGet(h[n]); if (a != null) ph.Add(NavItem.Text("call" + n, () => Room.Call(a))); }
            if (ph.Items.Count == 0) ph.Add(NavItem.Text("no_calls", () => TextClean.Clean(Translation.Get("END_GAME_STATS_NO_PHONE_ABILITIES"))));
            var e = new NavSection("continue", () => Loc.T("sec_more"));
            string tip = S.tooltipTextAnimator.gameObject.activeSelf ? TextClean.Clean(S.tooltipTextAnimator.tmproText.text) : "";
            if (!string.IsNullOrEmpty(tip)) e.Add(NavItem.Text("tip", () => tip));
            e.Add(new NavItem("continue", () => TextClean.Clean(Translation.Get("UI_PROMPT_CONTINUE"))) { Activate = Leave });
            // As in the game: Enter goes on, wherever one reads.
            foreach (var sec in new[] { s, c, ph, e }) foreach (var it in sec.Items) it.Activate = Leave;
            return new List<NavSection> { s, c, ph, e };
        }

        private string Leave() { _leave = true; return null; }

        protected override void OnUpdate()
        {
            // The page comes in three steps, each with its own wait: keep asking until it is gone.
            if (!_leave || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            GameInput.Press(Act.menuSelect);
        }

        protected override string Hint() => Loc.T("hint_stats");

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            Leave();
            return true;
        }
    }

    /// <summary>
    /// Outside, after the door: a long way, and one thing to use at its end. The game lets one walk there; here Enter walks, with the game's own
    /// steps, and what comes into view is told on the way. At the end Enter uses the thing.
    /// </summary>
    internal sealed class OutsideScreen : ModScreen
    {
        public OutsideScreen() { Nav.LetterSearch = false; }
        public override string Id => "outside";
        public override int Priority => 20;
        public override string Name => Loc.T("scr_outside");
        public override bool IsActive() => G.InGame && G.Phase == GameplayMaster.GamePhase.endingWithoutDeath && GameplayMaster.EndingFreeRoaming;
        protected override string Message() => ModConfig.Cinematic ? Loc.T("outside_start") : null;
        protected override string Context => "outside" + GameplayMaster.instance.GetInstanceID();
        private static bool Good => EndingAreaScript.instance != null && EndingAreaScript.instance.planciaObj.activeInHierarchy;
        private const float Near = 9f;
        private bool _walking;
        private float _whole, _best, _bestAt;
        private int _told;

        protected override void OnEnter() { _walking = false; _told = 0; _whole = Distance(); }
        protected override void OnExit() { InputPatches.Aim = null; _walking = false; }

        private static DiegeticMenuElement Thing()
        {
            foreach (var x in DiegeticMenuController.MainMenu.elements) if (G.Usable(x) && RoomScreen.Outside(x)) return x;
            return null;
        }

        private static float Distance()
        {
            var e = Thing();
            if (e == null || PlayerScript.instanceP1 == null) return 0f;
            var d = e.transform.position - PlayerScript.instanceP1.transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        /// <summary>The number on the pillar straight ahead.</summary>
        private static string Number()
        {
            foreach (var p in UnityEngine.Object.FindObjectsByType<PillarScript>(FindObjectsSortMode.None)) if (p.index == 2 && p.numberText != null && p.numberText.enabled) return p.numberText.text;
            return null;
        }

        private static string What => Loc.T(Good ? "outside_panel" : "outside_slot");

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("outside", () => Name);
            var e = Thing();
            if (e != null) s.Add(new NavItem("thing", () => Distance() > Near ? Loc.T("outside_walk") : What) { OnFocus = () => RoomScreen.LookAt(e), Activate = Go });
            return new List<NavSection> { s };
        }

        private string Go()
        {
            if (Distance() <= Near) { var e = Thing(); if (e != null) G.Press(e, () => { if (ModConfig.Cinematic) Say.Event(Loc.T("outside_dark")); }); return null; }
            _walking = !_walking;
            Log.Info("Outside: distance " + Distance());
            _best = float.MaxValue; _bestAt = Time.unscaledTime;
            return Loc.T(_walking ? "outside_walking" : "outside_stop");
        }

        protected override void OnUpdate()
        {
            if (!_walking) return;
            float d = Distance();
            if (d < _best - 0.5f) { _best = d; _bestAt = Time.unscaledTime; }
            if (d <= Near || Time.unscaledTime - _bestAt > 3f)
            {
                _walking = false;
                if (d > Near) { Log.Warn("Outside: stuck at " + d); PlayerScript.instanceP1.transform.position = Thing().transform.position + (PlayerScript.instanceP1.transform.position - Thing().transform.position).normalized * (Near - 1f); }
                Rebuild(true);
                Say.Event(ModConfig.Cinematic ? Loc.T(Good ? "outside_good" : "outside_bad") : What);
                Nav.FillCurrentBuffer();
                return;
            }
            RoomScreen.LookAt(Thing());
            GameInput.Press(Act.moveUp);
            if (ModConfig.Cinematic && _told == 0 && d < _whole * 0.55f) { _told = 1; string n = Number(); Say.Event(TextClean.Sentences(new[] { Loc.T("outside_middle"), n != null ? Loc.T("outside_number", n) : "" })); }
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            if (_walking) { _walking = false; Say.Text(Loc.T("outside_stop")); }
            else Say.Text(Nav.CurrentLabel());
            return true;
        }
    }

    /// <summary>The credits after an ending; readable line by line while they roll.</summary>
    internal sealed class CreditsScreen : ModScreen
    {
        public override string Id => "credits";
        public override int Priority => 46;
        private static EndingCreditsScript C => EndingCreditsScript.instance;
        public override string Name => TextClean.Clean(C.titleText.text);
        public override bool IsActive() => EndingCreditsScript.IsEnabled();
        protected override string Message() => ModConfig.Cinematic && C.goodEndingBackgrounds.Length > 0 && C.goodEndingBackgrounds[0].enabled ? Loc.T("credits_sky") : null;
        protected override string Hint() => C.skippable ? Loc.T("hint_skip") : null;

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("credits", () => Name);
            foreach (var line in TextClean.Lines(C.creditsBodyText.text)) { string t = line; s.Add(NavItem.Text("credit" + s.Items.Count, () => t)); }
            return new List<NavSection> { s };
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt) return false;
            if (!Keys.Back && !Keys.Submit) return false;
            if (C.skippable) GameInput.Press(Act.menuSelect);
            else Say.Text(Loc.T("credits_wait"));
            return true;
        }
    }

    /// <summary>The ending of the add-on: a report that types itself on a computer by a window to the sea.</summary>
    internal sealed class FusionEndingScreen : ModScreen
    {
        public override string Id => "fusion_ending";
        public override int Priority => 47;
        private static FusionEndingScript F => FusionEndingScript.instance;
        public override string Name => TextClean.Clean(F.pcText_Top.text);
        public override bool IsActive() => FusionEndingScript.IsEnabled();
        protected override bool ReadyToAnnounce() => F.cameraWindow.activeSelf;
        protected override float MaxWait => 8f;
        protected override string Message() => ModConfig.Cinematic ? Loc.T("fusion_look") : null;

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("report", () => Name);
            // One item: the text is told as a whole when the screen opens, and line by line on request.
            var lines = TextClean.Lines(F.bodyStr);
            s.Add(new NavItem("log", () => TextClean.Sentences(lines)) { Details = () => new List<string>(lines) });
            return new List<NavSection> { s };
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || (!Keys.Back && !Keys.Submit)) return false;
            GameInput.Press(Act.menuSelect);
            return true;
        }
    }
}
