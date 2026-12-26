using System;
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
    /// <summary>Holds one wish of the player until the game listens: most screens ignore keys for half a second after they open.</summary>
    internal sealed class Wish
    {
        private Action _act;
        private Func<bool> _ready;
        private float _end;
        public bool Waiting => _act != null;

        public void Set(Func<bool> ready, Action act, float timeout = 3f) { _ready = ready; _act = act; _end = Time.unscaledTime + timeout; }
        public void Clear() => _act = null;

        public void Tick()
        {
            if (_act == null) return;
            if (Time.unscaledTime > _end) { _act = null; return; }
            if (!_ready()) return;
            var a = _act;
            _act = null;
            a();
        }
    }

    /// <summary>
    /// The voice's lines. Each is spoken when the game shows it (Patches/EventPatches), so this screen only answers keys: Enter goes on,
    /// also while the letters are still being written, and a question has its two answers.
    /// </summary>
    internal sealed class DialogScreen : ModScreen
    {
        public DialogScreen() { Nav.LetterSearch = false; }
        public override string Id => "dialog";
        public override int Priority => 90;
        public override string Name => Loc.T("scr_dialog");
        protected override bool Silent => true;
        protected override float Grace => 0.05f;
        protected override float RebuildInterval => 0.1f;
        private readonly Wish _wish = new Wish();
        private string _askedFor;

        private static DialogueScript D => DialogueScript.instance;
        public override bool IsActive() => D != null && D.holder != null && D.holder.activeSelf;

        public static string Line => D == null || string.IsNullOrEmpty(D.currentDialogueString_Translated) ? "" : TextClean.Clean(Strings.Sanitize(Strings.SantizationKind.ui, D.currentDialogueString_Translated));
        private static bool Question => (D.onYes != null || D.onNo != null) && D.dialogueIndex >= DialogueScript.dialogueKeys.Count - 1;
        private static bool Written => D.textAnimatorPlayer.textAnimator.allLettersShown;

        protected override void OnEnter() { _wish.Clear(); _askedFor = null; }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("dialog", () => Name);
            if (Question)
            {
                if (D.onYes != null) s.Add(Answer("yes", "MENU_OPTION_YES", DialogueScript.QuestionAnswer.yes));
                if (D.onNo != null) s.Add(Answer("no", "MENU_OPTION_NO", DialogueScript.QuestionAnswer.no));
            }
            else s.Add(new NavItem("line" + D.dialogueIndex, () => Line) { Activate = () => { Go(DialogueScript.QuestionAnswer.undefined); return null; } });
            return new List<NavSection> { s };
        }

        private NavItem Answer(string id, string key, DialogueScript.QuestionAnswer a) => new NavItem(id, () => TextClean.Clean(Translation.Get(key)))
        {
            OnFocus = () => D.questionAnswer = a,
            Activate = () => { Go(a); return null; },
            Details = () => new List<string> { Line },
        };

        private void Go(DialogueScript.QuestionAnswer a)
        {
            if (!Written) D.textAnimatorPlayer.textAnimator.ShowAllCharacters(true);
            // On an earlier line of a question the game's first press would only choose "yes": choose it here, so that one Enter goes on.
            bool asks = D.onYes != null || D.onNo != null;
            if (a == DialogueScript.QuestionAnswer.undefined && asks) a = D.onYes != null ? DialogueScript.QuestionAnswer.yes : DialogueScript.QuestionAnswer.no;
            _wish.Set(() => IsActive() && Written && D.allDialoguesInputDelay <= 0f && (!Question || D.questionDelay <= 0f), () =>
            {
                if (a != DialogueScript.QuestionAnswer.undefined) D.questionAnswer = a;
                GameInput.Press(Act.menuSelect);
            });
        }

        protected override void OnUpdate()
        {
            if (Question && _askedFor != D.currentDialogueString_Translated)
            {
                // The answers come with the last line: say which one the focus is on. A second question can follow the first at once ("Delete all data"),
                // so it goes by the text; an Enter meant for the first must not answer it, and what erases everything starts on "No".
                if (_askedFor != null) _wish.Clear();
                _askedFor = D.currentDialogueString_Translated;
                Rebuild(false);
                if (DialogueScript.dialogueKeys[D.dialogueIndex].Contains("RESET_DATA")) Nav.FocusId("no"); else Nav.FocusId("yes");
                Nav.AnnounceCurrent();
            }
            _wish.Tick();
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            // Backspace on a question is "no"; on a plain line it goes on, as every key does for somebody who wants to leave.
            if (Question && D.onNo != null) { Nav.FocusId("no"); Go(DialogueScript.QuestionAnswer.no); }
            else if (!Question) Go(DialogueScript.QuestionAnswer.undefined);
            return true;
        }
    }

    /// <summary>
    /// Every small list of choices the game opens: how many spins, what to do with a charm or a drawer, the menu before a run, a card's difficulty.
    /// When a charm is being inspected its text belongs to the opening.
    /// </summary>
    internal sealed class ChoiceScreen : ModScreen
    {
        public ChoiceScreen() { Nav.LetterSearch = false; }
        public override string Id => "choice";
        public override int Priority => 80;
        private static ScreenMenuScript M => ScreenMenuScript.instance;
        public override string Name => PowerupScript.inspectedPowerup != null ? Charm.Name(PowerupScript.inspectedPowerup) : TextClean.Clean(M.titleText.text);
        public override bool IsActive() => M != null && M.menuHolder != null && M.menuHolder.activeSelf;
        protected override float RebuildInterval => 0.2f;
        private readonly Wish _wish = new Wish();

        protected override void OnEnter() => _wish.Clear();

        protected override string Message()
        {
            if (PowerupScript.inspectedPowerup != null) return Charm.Text(PowerupScript.inspectedPowerup);
            return Room.OpenedDrawer();
        }

        private static string Text(int i)
        {
            var t = M.optionsTextArray[i];
            var a = t.GetComponent<Febucci.UI.TextAnimator>();
            string s = a != null && !string.IsNullOrEmpty(a.text) ? a.text : t.text;
            return TextClean.Clean(s);
        }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("choice", () => Name);
            for (int n = 0; n < M.optionsCount; n++)
            {
                int i = n;
                s.Add(new NavItem("option" + i, () => Text(i))
                {
                    OnFocus = () => M.optionsIndex = i,
                    Activate = () => { Choose(i); return null; },
                    Details = () => PowerupScript.inspectedPowerup != null ? Charm.Details(PowerupScript.inspectedPowerup) : null,
                });
            }
            return new List<NavSection> { s };
        }

        private void Choose(int i) => _wish.Set(
            () => IsActive() && M.inputDelay <= 0f && M.holderHider.activeSelf && !DialogueScript.IsEnabled(),
            () => { M.optionsIndex = i; M._SelectOption(i); }, 6f);

        protected override void OnUpdate() => _wish.Tick();

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            if (M.cancelOptionIndex >= 0) Choose(M.cancelOptionIndex);
            else Say.Text(Loc.T("nav_top_level"));
            return true;
        }
    }

    /// <summary>The game's main menu (the drawer under the slot machine) and its settings pages, with the mod's settings among them.</summary>
    internal sealed class MainMenuPage : ModScreen
    {
        public override string Id => "main_menu";
        public override int Priority => 60;
        private static MainMenuScript M => MainMenuScript.instance;
        public override string Name => TextClean.Clean(M.titleText.text);
        public override bool IsActive() => MainMenuScript.IsEnabled() && M.dataErasureCoroutine == null;
        protected override float RebuildInterval => 0.3f;
        private readonly Wish _wish = new Wish();
        private MainMenuScript.MenuIndex _page = MainMenuScript.MenuIndex.undefined;

        protected override void OnEnter() { _wish.Clear(); _page = M.menuIndex; }

        private static int Count
        {
            get { int n = 0; foreach (var e in M.menuElements) if (e != null && M.menuController.elements.Contains(e)) n++; return n; }
        }

        private static bool IsValue(int i)
        {
            switch (M.menuIndex)
            {
                case MainMenuScript.MenuIndex.settingsAccessiblity: case MainMenuScript.MenuIndex.settingsVideoAndAudio: case MainMenuScript.MenuIndex.settingsOthers: return i < Count - 1;
                default: return false;
            }
        }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("menu", () => Name);
            int count = Count;
            for (int n = 0; n < count; n++)
            {
                int i = n;
                bool last = i == count - 1;
                if (last && M.menuIndex == MainMenuScript.MenuIndex.settings) s.Add(Menus.SettingsScreen.EntryItem());
                var it = new NavItem(M.menuIndex + "_" + i, () => TextClean.Clean(M.optionTexts[i].text)) { OnFocus = () => M.menuController.HoveredElement = M.menuElements[i] };
                if (IsValue(i)) it.Adjust = dir => { Do(i, dir); return null; };
                else it.Activate = () => { Do(i, 0); return null; };
                s.Add(it);
            }
            if (M.menuIndex == MainMenuScript.MenuIndex.mainMenu)
            {
                // Two advertisements beside the menu; both leave the game for a web or store page.
                if (Master.instance.MobileAdEnabled()) s.Add(new NavItem("ad_mobile", () => Loc.T("ui_web", TextClean.Clean(Translation.Get("VARIOUS_MAGAZINE_PLAY_MOBILE_VERSION")))) { Activate = () => { MagazineUiScript.AdLinkOpen(); return null; } });
                if (Master.instance.DLC_AdEnabled()) s.Add(new NavItem("ad_dlc", () => Loc.T("ui_web", Loc.T("ad_dlc"))) { Activate = () => { MagazineUiScript.SteamLinkOpen_CloverPit(true); return null; } });
            }
            return new List<NavSection> { s };
        }

        private void Do(int i, int dir) => _wish.Set(() => IsActive() && M.CanMenuPerform(true), () =>
        {
            string before = M.optionTexts[i].text;
            var page = M.menuIndex;
            M.rightNavigationPress = dir > 0;
            M.leftNavigationPress = dir < 0;
            M.Select(M.menuIndex, i);
            M.rightNavigationPress = M.leftNavigationPress = false;
            if (!IsActive() || DialogueScript.IsEnabled() || page != M.menuIndex) return;
            if (dir != 0 || M.optionTexts[i].text != before) { Rebuild(true); Nav.AnnounceCurrent(); }
        });

        protected override void OnUpdate()
        {
            _wish.Tick();
            if (_page == M.menuIndex) return;
            bool up = _page != MainMenuScript.MenuIndex.undefined && M.menuIndex < _page;
            var from = _page;
            _page = M.menuIndex;
            Rebuild(false);
            // Coming back from a page: stand on the entry that led there.
            if (up) Nav.FocusId(M.menuIndex + "_" + (M.menuIndex == MainMenuScript.MenuIndex.mainMenu ? 2 : Mathf.Max(0, (int)from - (int)MainMenuScript.MenuIndex.settingsAccessiblity)));
            Say.Text(TextClean.Sentences(new[] { Name, Nav.CurrentLabel() }));
            Nav.FillCurrentBuffer();
            Nav.SyncFocus();
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            if (M.menuIndex == MainMenuScript.MenuIndex.mainMenu) Do(0, 0);
            else Do(Count - 1, 0);
            return true;
        }
    }

    /// <summary>Title screen: the game waits for one key.</summary>
    internal sealed class TitleScreen : ModScreen
    {
        public override string Id => "title";
        public override int Priority => 40;
        public override string Name => "CloverPit";
        protected override float Grace => 0f;
        public override bool IsActive() => GeneralUiScript.instance != null && GeneralUiScript.instance.IsShowingTitleScreen() && GeneralUiScript.instance.titleScreenHolder.activeSelf;
        protected override bool ReadyToAnnounce() => GeneralUiScript.instance.fadeImage.color.a < 0.4f;
        protected override string Message() => ModConfig.Cinematic ? Loc.T("title_look") : null;

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("title", () => Name);
            s.Add(new NavItem("start", () => Loc.T("title_start")) { Activate = () => { GameInput.Press(Act.menuSelect); return null; } });
            return new List<NavSection> { s };
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            Say.Text(Loc.T("nav_top_level"));
            return true;
        }
    }

    /// <summary>Before the game proper: choice of language, warnings and questions, the two company films.</summary>
    internal sealed class BootScreen : ModScreen
    {
        public override string Id => "boot";
        public override int Priority => 50;
        private static IntroScript I => IntroScript.instance;
        public BootScreen() { Nav.EmptyKey = "wait"; }
        private enum Kind { None, Language, Popup, Question, Autosave, Film }
        private Kind _kind;
        private string _text;
        private int _wanted = -1;
        private float _pressAt;

        private static Kind Now
        {
            get
            {
                if (I == null) return Kind.None;
                if (I.languageSelectionHolder.gameObject.activeSelf) return Kind.Language;
                if (I.popUpHolder.activeSelf) return I.popupAnswerPrompt_Yes.enabled ? Kind.Question : Kind.Popup;
                if (I.autosaveWarningHolder.activeSelf) return Kind.Autosave;
                if (I.developerIntroHolder.activeSelf || I.publisherIntroHolder.activeSelf) return Kind.Film;
                return Kind.None;
            }
        }

        private static string TextNow()
        {
            switch (Now)
            {
                case Kind.Language: return TextClean.Clean(I.languageTitle.text);
                case Kind.Popup: case Kind.Question: return TextClean.Sentences(new[] { TextClean.Clean(I.popupTitle.text), TextClean.Para(I.popupDescr.text) });
                case Kind.Autosave: return TextClean.Sentences(new[] { TextClean.Clean(I.autosaveWarningTitle.text), TextClean.Para(I.autosaveWarningBody.text) });
                case Kind.Film: return I.developerIntroHolder.activeSelf ? Loc.T("film_developer") : Loc.T("film_publisher");
            }
            return null;
        }

        public override string Name => "";
        public override bool IsActive() => Loc.Ready && Now != Kind.None;
        protected override string Message() => TextNow();
        protected override bool ReadyToAnnounce() => !string.IsNullOrEmpty(TextNow());
        protected override void OnEnter() { _kind = Now; _text = TextNow(); _wanted = -1; }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("boot", () => "");
            switch (Now)
            {
                case Kind.Language:
                    for (int n = 0; n < Translation.LanguagesInOrder.Length; n++)
                    {
                        int i = n;
                        s.Add(new NavItem("lang" + i, () => I.languagesButtons[i].text) { OnFocus = () => _wanted = i, Activate = () => { _wanted = i; _press = true; return null; } });
                    }
                    break;
                case Kind.Question:
                    s.Add(new NavItem("yes", () => TextClean.Clean(I.popupAnswerPrompt_Yes.text)) { OnFocus = () => _wanted = 0, Activate = () => { _wanted = 0; _press = true; return null; } });
                    s.Add(new NavItem("no", () => TextClean.Clean(I.popupAnswerPrompt_No.text)) { OnFocus = () => _wanted = 1, Activate = () => { _wanted = 1; _press = true; return null; } });
                    break;
                case Kind.Popup:
                    // Nothing to press while the game makes one read: Enter is kept until the prompt appears.
                    if (I.popupPrompt.enabled) s.Add(new NavItem("continue", () => TextClean.Clean(Translation.Get("UI_PROMPT_CONTINUE"))) { Activate = () => { GameInput.Press(Act.menuSelect); return null; } });
                    break;
                default:
                    s.Add(new NavItem("continue", () => Now == Kind.Film ? Loc.T("film_skip") : TextClean.Clean(Translation.Get("UI_PROMPT_CONTINUE"))) { Activate = () => { GameInput.Press(Act.menuSelect); return null; } });
                    break;
            }
            return new List<NavSection> { s };
        }

        private bool _press;

        /// <summary>Where the game's own highlight is (it lives in a local variable; the brightness shows it).</summary>
        private static int Shown()
        {
            if (Now == Kind.Language)
            {
                for (int i = 0; i < I.languagesButtons.Length; i++) if (I.languagesButtons[i].alpha > 0.9f && !string.IsNullOrEmpty(I.languagesButtons[i].text)) return i;
                return -1;
            }
            return I.popupAnswerPrompt_Yes.color == Color.white ? 0 : I.popupAnswerPrompt_No.color == Color.white ? 1 : -1;
        }

        protected override void OnUpdate()
        {
            var k = Now; string t = TextNow();
            if (k == Kind.Question && _kind == Kind.Popup && t == _text) { _kind = k; Rebuild(false); Nav.AnnounceCurrent(); return; }  // the text was said, now its answers are there
            if (k != _kind || t != _text) { ScreenRouter.Reset(); return; }
            if (_wanted < 0 || (k != Kind.Language && k != Kind.Question) || Time.unscaledTime < _pressAt) return;
            // Walks the game's highlight to the focused choice, one step at a time, and presses there.
            int at = Shown();
            if (at == _wanted && _press) { _press = false; GameInput.Press(Act.menuSelect); _pressAt = Time.unscaledTime + 0.3f; }
            else if (at != _wanted)
            {
                if (k == Kind.Language) GameInput.Press(at < _wanted ? Act.menuMoveDown : Act.menuMoveUp);
                else GameInput.Press(_wanted == 0 ? Act.menuMoveLeft : Act.menuMoveRight);
                _pressAt = Time.unscaledTime + 0.08f;
            }
        }
    }

    /// <summary>The messages between two runs, on the black loading screen.</summary>
    internal sealed class LoadingScreen : ModScreen
    {
        public override string Id => "loading";
        public override int Priority => 95;
        public override string Name => "";
        public override bool IsActive() => LoadingScreenNotifications.IsEnabled();
        protected override string Message() => TextClean.Para(LoadingScreenNotifications.instance.notifText.text);

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("loading", () => "");
            s.Add(new NavItem("continue", () => TextClean.Clean(Translation.Get("UI_PROMPT_CONTINUE"))) { Activate = () => { GameInput.Press(Act.menuSelect); return null; } });
            return new List<NavSection> { s };
        }
    }

    /// <summary>A new run from a number.</summary>
    internal sealed class SeedScreen : ModScreen
    {
        public override string Id => "seed";
        public override int Priority => 70;
        private static SeedMenuScript S => SeedMenuScript.instance;
        public override string Name => TextClean.Clean(Translation.Get("MENU_SEED_INPUT_TITLE"));
        public override bool IsActive() => G.InGame && SeedMenuScript.IsEnabled() && S.holder.activeInHierarchy;
        protected override string Message() => TextClean.Para(Translation.Get("MENU_SEED_INPUT_DESCRIPTION"));
        protected override string Hint() => Loc.T("hint_seed");
        private uint _old;

        protected override void OnEnter() => _old = S.seedInputNum;

        private static void Set(uint n)
        {
            S.seedInputNum = n;
            foreach (var b in S.cypherButtonsInDecimalOrder) b.SetNumber((uint)(n / b.decimalPlaceN % 10));
        }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("seed", () => Name);
            s.Add(new NavItem("number", () => Loc.T("ui_selector", TextClean.Clean(Translation.Get("MENU_LABEL_SEED")), S.seedInputNum)) { Adjust = d => { long n = (long)S.seedInputNum + d; if (n >= 0 && n <= uint.MaxValue) Set((uint)n); _old = S.seedInputNum; return S.seedInputNum.ToString(); } });
            s.Add(new NavItem("ok", () => TextClean.Clean(Translation.Get("MENU_SEED_INPUT_OK_BUTTON"))) { Activate = () => { S.ConfirmSeed(); return null; } });
            s.Add(new NavItem("back", () => TextClean.Clean(Translation.Get("MENU_OPTION_BACK"))) { Activate = () => { Leave(); return null; } });
            return new List<NavSection> { s };
        }

        private static void Leave() { S.currentSeedMenuButton = S.backButton; GameInput.Press(Act.menuSelect); }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt) return false;
            if (Keys.Down(KeyCode.Escape)) { Leave(); return true; }
            if (Keys.Down(KeyCode.Backspace)) { Set(S.seedInputNum / 10); Say.Text(S.seedInputNum.ToString()); _old = S.seedInputNum; return true; }
            for (int d = 0; d <= 9; d++)
            {
                if (!Keys.Down(KeyCode.Alpha0 + d) && !Keys.Down(KeyCode.Keypad0 + d)) continue;
                long n = (long)_old * 10 + d;
                if (n > uint.MaxValue) { Say.Text(Loc.T("seed_max")); Set(_old); }
                else { _old = (uint)n; Deferred.Run(() => Set(_old)); Say.Text(d.ToString()); Nav.FocusId("number"); }
                return true;
            }
            return false;
        }
    }
}
