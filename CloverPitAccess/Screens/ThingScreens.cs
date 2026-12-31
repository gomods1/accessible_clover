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
    /// <summary>The phone: a question, the answers with what each does, a paid new set of answers, hanging up.</summary>
    internal sealed class PhoneScreen : ModScreen
    {
        public PhoneScreen() { Nav.LetterSearch = false; }
        public override string Id => "phone";
        public override int Priority => 30;
        private static PhoneUiScript P => PhoneUiScript.instance;
        public override string Name => Loc.T("phone");
        public override bool IsActive() => PhoneUiScript.IsEnabled();
        protected override string Message() => PhoneScript.HasNoDialogue() && !Choosing && !_replied ? TextClean.Clean(Translation.Get("PHONE_NO_LINE")) : TextClean.Clean(P.phoneDialogueTextAnimator.tmproText.text);
        protected override bool ReadyToAnnounce() => P.uiHolder.activeSelf || (PhoneScript.HasNoDialogue() && Sound.IsPlaying("SoundPhoneNoLine"));
        private bool _replied;
        private float _openAt;
        private long _rerolls;
        private string _line;
        private readonly Wish _wish = new Wish();

        private static bool Choosing => P.uiHolder.activeSelf && !GameplayData.Instance._phone_abilityAlreadyPickedUp;
        protected override void OnEnter() { _replied = false; _line = null; _openAt = 0f; _rerolls = GameplayData.PhoneRerollPerformed_Get(); _wish.Clear(); }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("phone", () => Name);
            if (!Choosing)
            {
                s.Add(new NavItem("continue", () => TextClean.Clean(Translation.Get("UI_PROMPT_CONTINUE"))) { Activate = () => { GameInput.Press(Act.menuSelect); return null; } });
                return new List<NavSection> { s };
            }
            var pick = GameplayData.Instance._phone_AbilitiesToPick;
            for (int n = 0; n < GameplayData.PhoneAbilitiesNumber_Get() && n < pick.Count; n++)
            {
                var a = AbilityScript.AbilityGet(pick[n]);
                if (a != null) s.Add(Button(n + 2, "answer" + n, () => Room.Call(a)));
            }
            s.Add(Button(1, "reroll", () => Loc.T(GameplayData.PhoneRerollCostGet() > GameplayData.CloverTicketsGet() ? "phone_reroll_poor" : "phone_reroll", G.Tickets(GameplayData.PhoneRerollCostGet()))));
            s.Add(Button(0, "back", () => Loc.T("phone_back", TextClean.Clean(P.backButtonText.text))));
            return new List<NavSection> { s };
        }

        private NavItem Button(int index, string id, Func<string> label) => new NavItem(id, label)
        {
            OnFocus = () => Highlight(index),
            Activate = () => { _wish.Set(() => IsActive() && Choosing && _openAt > 0f && Time.unscaledTime - _openAt > 0.6f, () => { Highlight(index); GameInput.Press(Act.menuSelect); }); return null; },
        };

        private static void Highlight(int i)
        {
            if (P.selectionIndex == i) return;
            P.selectionIndex = i;
            foreach (var b in PhoneUiButton.allButtons) b.HighlightOff();
            if (i >= 0 && i < PhoneUiButton.allButtons.Count) PhoneUiButton.allButtons[i].Highlight(true);
        }

        protected override void OnUpdate()
        {
            if (_openAt == 0f && P.uiHolder.activeSelf) _openAt = Time.unscaledTime;
            _wish.Tick();
            if (!P.uiHolder.activeSelf) return;
            string t = TextClean.Clean(P.phoneDialogueTextAnimator.tmproText.text);
            if (_line == null) { _line = t; return; }
            // A new question after a reroll (one time in five it has the same words), or the reply to what was chosen.
            long rerolls = GameplayData.PhoneRerollPerformed_Get();
            if (t == _line && rerolls == _rerolls) return;
            _line = t;
            _rerolls = rerolls;
            _replied = GameplayData.Instance._phone_abilityAlreadyPickedUp;
            Rebuild(false);
            Say.Story(t);
            if (!_replied) { Nav.AnnounceCurrent(); }
            else Nav.FillCurrentBuffer();
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            GameInput.Press(Act.menuBack);
            return true;
        }
    }

    /// <summary>The toy phone: everything that was answered on the phone in this run, without pages.</summary>
    internal sealed class VoiceMailScreen : ModScreen
    {
        public VoiceMailScreen() { Nav.LetterSearch = false; }
        public override string Id => "voicemail";
        public override int Priority => 30;
        public override string Name => TextClean.Clean(Translation.Get("TOY_PHONE_LABEL"));
        public override bool IsActive() => ToyPhoneUIScript.IsEnabled();
        protected override bool ReadyToAnnounce() => ToyPhoneUIScript.instance.visualsAndButtonnsHolder.activeSelf;
        protected override string Message() => TextClean.Clean(Strings.Sanitize(Strings.SantizationKind.ui, Translation.Get("TOY_PHONE_EXPLANATION_1")));

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("mail", () => Name);
            var h = GameplayData.Instance.phoneAbilitiesPickHistory;
            for (int n = 0; n < h.Count; n++)
            {
                var a = AbilityScript.AbilityGet(h[n]);
                if (a != null) s.Add(NavItem.Text("call" + n, () => Room.Call(a)));
            }
            if (s.Items.Count == 0) s.Add(NavItem.Text("none", () => TextClean.Clean(Translation.Get("END_GAME_STATS_NO_PHONE_ABILITIES"))));
            s.Add(new NavItem("back", () => TextClean.Clean(Translation.Get("TOY_PHONE_BUTTON_BACK"))) { Activate = () => { GameInput.Press(Act.menuBack); return null; } });
            return new List<NavSection> { s };
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            GameInput.Press(Act.menuBack);
            return true;
        }
    }

    /// <summary>The terminal: every lucky charm there is, found or not, one that can be bought for coins, and messages about new ones.</summary>
    internal sealed class TerminalScreen : ModScreen
    {
        public override string Id => "terminal";
        public override int Priority => 30;
        private static TerminalScript T => TerminalScript.instance;
        private TerminalScript.State _state;
        private string _note;
        public override string Name => T.state == TerminalScript.State.navigation ? TextClean.Clean(T.collectionTitleText.text) : Loc.T("terminal");
        public override bool IsActive() => TerminalScript.IsLoggedIn() && G.Phase == GameplayMaster.GamePhase.terminal;
        protected override float RebuildInterval => 1f;
        protected override bool ReadyToAnnounce() => T.state == TerminalScript.State.navigation ? T.navigationHolder.activeSelf : NoteText() != null;
        protected override string Message() => NoteText();
        protected override void OnEnter() { _state = T.state; _note = NoteText(); }

        private static string NoteText()
        {
            if (T.notificationsHolder.activeSelf) return TextClean.Sentences(new[] { TextClean.Clean(T.notificationTitle.text), TextClean.Clean(T.notificationBody.text) });
            if (T.offerNotificationHolder.activeSelf) return TextClean.Sentences(new[] { TextClean.Clean(T.offerNotification_TitleText.text), TextClean.Clean(T.offerNotification_PriceText.text) });
            return null;
        }

        private static bool Secret(PowerupScript p, TerminalScript.TerminalPowerupState s) => Data.GameData.IsPowerupSecret(p.identifier) && (s == TerminalScript.TerminalPowerupState.locked || s == TerminalScript.TerminalPowerupState.outOfStock);

        private static string Label(PowerupScript p)
        {
            var s = T.PowerupState_Get(p);
            string name = Secret(p, s) ? Loc.T("unknown") : TextClean.Clean(p.NameGet(false, true, true));
            switch (s)
            {
                case TerminalScript.TerminalPowerupState.offered: return Loc.T(p.UnlockPriceGet() > GameplayData.CoinsGet() ? "offer_poor" : "offer", name, G.Coins(p.UnlockPriceGet()));
                case TerminalScript.TerminalPowerupState.justUnlocked: name += ", " + TextClean.Clean(Translation.Get("TERMINAL_POWERUP_STATE_JUST_UNLOCKED")); break;
                case TerminalScript.TerminalPowerupState.locked: name += ", " + TextClean.Clean(Translation.Get("TERMINAL_POWERUP_STATE_LOCKED")); break;
                case TerminalScript.TerminalPowerupState.outOfStock: name += ", " + TextClean.Clean(Translation.Get("TERMINAL_POWERUP_STATE_OUT_OF_STOCK")); break;
            }
            if (PowerupScript.IsBanned(p.identifier, p.archetype)) name += ", " + TextClean.Clean(Translation.Get("TEXT_BANNED_PROMPT"));
            return name;
        }

        private static List<string> Details(PowerupScript p)
        {
            // The game puts numbers and charges of the charm under its cursor into the texts, and the cursor follows a frame later.
            T.hoveredPowerup = p;
            var s = T.PowerupState_Get(p);
            var l = new List<string>();
            if (s == TerminalScript.TerminalPowerupState.outOfStock || Secret(p, s)) { l.Add(Loc.T("terminal_hidden")); return l; }
            l.AddRange(Charm.Details(p, true));
            Strings.SetTemporaryInspectedPowerup(p);
            string mission = TextClean.Clean(p.UnlockMissionGet());
            if (!string.IsNullOrEmpty(mission)) l.Add(Loc.T(s == TerminalScript.TerminalPowerupState.owned || s == TerminalScript.TerminalPowerupState.justUnlocked ? "unlock_done" : "unlock_todo", mission));
            return l;
        }

        protected override List<NavSection> BuildSections()
        {
            if (T.state != TerminalScript.State.navigation || NoteText() != null)
            {
                var n = new NavSection("note", () => Name);
                n.Add(new NavItem("continue", () => TextClean.Clean(Translation.Get("UI_PROMPT_CONTINUE"))) { Activate = () => { GameInput.Press(Act.menuSelect); return null; } });
                return new List<NavSection> { n };
            }
            var offer = new NavSection("offer", () => Loc.T("sec_offer"));
            var found = new NavSection("found", () => Loc.T("sec_found"));
            var missing = new NavSection("missing", () => Loc.T("sec_missing"));
            for (int n = 0; n < T.allPowerups.Count; n++)
            {
                int i = n; var p = T.allPowerups[n];
                var s = T.PowerupState_Get(p);
                var it = new NavItem("charm_" + p.identifier, () => Label(p)) { Details = () => Details(p), OnFocus = () => { T.pageIndex = i / T.navigationButtons_PowerupNodes.Length; T.nodeIndex = i % T.navigationButtons_PowerupNodes.Length; } };
                if (s == TerminalScript.TerminalPowerupState.offered) { it.Activate = () => Buy(p); offer.Add(it); }
                else if (s == TerminalScript.TerminalPowerupState.owned || s == TerminalScript.TerminalPowerupState.justUnlocked) found.Add(it);
                else missing.Add(it);
            }
            var exit = new NavSection("exit", () => Loc.T("sec_exit"));
            exit.Add(new NavItem("logout", () => TextClean.Clean(Translation.Get("TEXT_PROMPT_CLOSE"))) { Activate = () => { GameInput.Press(Act.menuBack); return null; } });
            return new List<NavSection> { offer, found, missing, exit };
        }

        private string Buy(PowerupScript p)
        {
            string name = TextClean.Clean(p.NameGet(false, true, true));
            if (p.UnlockPriceGet() > GameplayData.CoinsGet()) { GameInput.PressAsJoystick(Act.menuSelect); return Label(p); }
            GameInput.PressAsJoystick(Act.menuSelect);
            Deferred.Run(() => { if (PowerupScript.IsUnlocked(p.identifier)) { Say.Event(Loc.T("offer_bought", name, G.Coins(GameplayData.CoinsGet()))); Rebuild(true); } }, 0.3f);
            return null;
        }

        protected override void OnUpdate()
        {
            string note = NoteText();
            if (T.state == _state && note == _note) return;
            _state = T.state; _note = note;
            if (T.state == TerminalScript.State.navigation || note != null) ScreenRouter.Reset();
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            GameInput.Press(Act.menuBack);
            return true;
        }
    }

    /// <summary>The box of memory cards: choose the one that rules the run, or look through the collection.</summary>
    internal sealed class CardsScreen : ModScreen
    {
        public override string Id => "cards";
        public override int Priority => 35;
        private static DeckBoxUI D => DeckBoxUI.instance;
        private static bool Picking => D.uiKindOpenedTo == DeckBoxUI.UiKind.pickCardForTheRun;
        public override string Name => Loc.T("deckbox");
        public override bool IsActive() => DeckBoxUI.IsEnabled() && !LeaderboardsUIScript.IsEnabled();
        protected override bool ReadyToAnnounce() => D._cardsList.Count > 0 && Time.unscaledTime - EnteredAt > 0.6f && !CardScript.IsAnyCardFoiling();
        protected override string Message() => TextClean.Clean(D.textInstructions.text);
        protected override string FirstFocus => D._cardsList.Count > D.cardNavigationIndex ? "card_" + D._cardsList[D.cardNavigationIndex].identifier : null;
        protected override string Context => "cards" + Picking + GameplayMaster.instance.GetInstanceID();

        private static string Label(CardScript c)
        {
            if (c.IsFaceDown()) return TextClean.Clean(Translation.Get("CARDS_INSPECTOR_TITLE__UNDISCOVERED"));
            string s = Card.Title(c.identifier);
            int own = Data.game.RunModifier_OwnedCount_Get(c.identifier);
            bool holo = Data.game.DesiredFoilLevelGet(c.identifier) >= 2 || Data.game.RunModifier_FoilLevel_Get(c.identifier) >= 2;
            if (GameplayData.RunModifier_GetCurrent() == c.identifier && !Picking) s += ", " + TextClean.Clean(Translation.Get("CARD_PICKED")) + Card.Hard(c.identifier);
            if (own >= 0 && !holo) s += ", " + Loc.N("card_copies", own);
            return s;
        }

        private static List<string> Details(CardScript c)
        {
            if (c.IsFaceDown()) return new List<string> { TextClean.Clean(Translation.Get("CARDS_INSPECTOR_DESCRIPTION__UNDISCOVERED")) };
            var l = Card.Details(c.identifier);
            int wins = Data.game.RunModifier_WonTimes_Get(c.identifier);
            if (wins > 0) l.Add(Loc.N("card_wins", wins));
            int foil = Data.game.RunModifier_FoilLevel_Get(c.identifier);
            if (foil > 0) l.Add(Loc.T(foil >= 2 ? "card_holo" : "card_foil"));
            return l;
        }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("cards", () => Name);
            for (int n = 0; n < D._cardsList.Count; n++)
            {
                int i = n; var c = D._cardsList[n];
                s.Add(new NavItem("card_" + c.identifier, () => Label(c))
                {
                    OnFocus = () => { if (D.cardNavigationIndex != i) { D.cardNavigationIndex = i; Sound.Play("SoundCardChange"); } },
                    Details = () => Details(c),
                    Activate = () => { if (!Picking) return TextClean.Sentences(Details(c)); if (!Choose(i)) return Loc.T("card_no"); return null; },
                });
            }
            var o = new NavSection("other", () => Loc.T("sec_more"));
            foreach (var line in TextClean.Lines(D.textCompletedCards.text)) { string t = line; o.Add(NavItem.Text("done" + o.Items.Count, () => t)); }
            o.Add(new NavItem("leaderboards", () => TextClean.Clean(Translation.Get("VARIOUS_LEADERBOARD_PROMPT"))) { Activate = () => { GameInput.Press(Act.menuSocialButton); return null; } });
            if (!Picking) o.Add(new NavItem("back", () => TextClean.Clean(Translation.Get("DECKBOX_BUTTON_BACK"))) { Activate = () => { Press(2); return null; } });
            return new List<NavSection> { s, o };
        }

        private RunModifierScript.Identifier _shown = RunModifierScript.Identifier.undefined;
        private int _foil;

        /// <summary>A card that has won turns to foil, or holographic, in front of one's eyes when it is looked at for the first time after that.</summary>
        protected override void OnUpdate()
        {
            if (D.cardNavigationIndex < 0 || D.cardNavigationIndex >= D._cardsList.Count) return;
            var c = D._cardsList[D.cardNavigationIndex].identifier;
            int foil = Data.game.RunModifier_FoilLevel_Get(c);
            if (c == _shown && foil > _foil) { Say.Event(Card.Title(c) + ": " + Loc.T(foil >= 2 ? "card_holo" : "card_foil") + "."); Nav.FillCurrentBuffer(); }
            _shown = c; _foil = foil;
        }

        private static bool Choose(int i)
        {
            D.cardNavigationIndex = i;
            Press(2);
            return D.CanPickCard();
        }

        /// <summary>The first press only moves the game's highlight to the button below the cards, the second one presses it.</summary>
        private static void Press(int times)
        {
            if (D.buttonActionCursor.enabled) times = 1;
            GameInput.Press(Act.menuSelect);
            if (times > 1) Deferred.Run(() => { if (DeckBoxUI.IsEnabled() && !ScreenMenuScript.IsEnabled() && D.buttonActionCursor.enabled) GameInput.Press(Act.menuSelect); }, 0.12f);
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            if (Picking) Say.Text(TextClean.Clean(D.textInstructions.text));
            else Press(2);
            return true;
        }
    }

    /// <summary>A memory pack: open it, turn its three cards.</summary>
    internal sealed class PackScreen : ModScreen
    {
        public PackScreen() { Nav.LetterSearch = false; }
        public override string Id => "pack";
        public override int Priority => 34;
        private static MemoryPackDealUI M => MemoryPackDealUI.instance;
        public override string Name => Loc.T("pack");
        private static bool Cards => M.showCards && CardsInspectorScript.IsEnabled();
        private static bool Closed => M.packHolder.activeSelf && !M.showCards && M.packCenterer.localScale.x > 400f;
        public override bool IsActive() => MemoryPackDealUI.IsDealRunnning() && (Cards || Closed) && !DialogueScript.IsEnabled();
        protected override string Message() => Cards ? TextClean.Clean(Translation.Get("CARDS_INSPECTOR_DESCRIPTION__PACK_OPENED")) : Loc.T("pack_closed");
        protected override string Context => Cards ? "cards" : "closed";
        private bool _cards;
        private int _wanted = -1;
        private bool _press;
        private float _next;
        private readonly bool[] _open = new bool[3];

        protected override void OnEnter() { _cards = Cards; _wanted = -1; _press = false; for (int i = 0; i < 3; i++) _open[i] = false; }

        private static CardScript[] Three() { return M.cardsHolder.GetComponentsInChildren<CardScript>(); }

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("pack", () => Name);
            if (!Cards) { s.Add(new NavItem("open", () => Loc.T("pack_open")) { Activate = () => { GameInput.Press(Act.menuSelect); return null; } }); return new List<NavSection> { s }; }
            var c = Three();
            bool all = c.Length > 0;
            for (int n = 0; n < c.Length; n++)
            {
                int i = n; var card = c[n];
                if (card.IsFaceDown()) all = false;
                s.Add(new NavItem("card" + i, () => card.IsFaceDown() ? Loc.T("pack_card", i + 1) : Card.Title(card.identifier))
                {
                    OnFocus = () => _wanted = i,
                    Details = () => card.IsFaceDown() ? null : Card.Details(card.identifier),
                    Activate = () =>
                    {
                        if (card.IsFaceDown()) { _wanted = i; _press = true; return null; }
                        // Turned over and told already: Enter goes to the next card that lies face down, and on when there is none.
                        int down = Array.FindIndex(c, x => x.IsFaceDown());
                        if (down >= 0) { Nav.FocusId("card" + down); Nav.AnnounceCurrent(); return null; }
                        GameInput.Press(Act.menuBack);
                        return null;
                    },
                });
            }
            if (all) s.Add(new NavItem("continue", () => TextClean.Clean(Translation.Get("UI_PROMPT_CONTINUE"))) { Activate = () => { GameInput.Press(Act.menuBack); return null; } });
            return new List<NavSection> { s };
        }

        protected override void OnUpdate()
        {
            if (Cards != _cards) { ScreenRouter.Reset(); return; }
            if (!Cards) return;
            var c = Three();
            for (int i = 0; i < c.Length && i < 3; i++)
            {
                bool up = !c[i].IsFaceDown();
                if (up && !_open[i])
                {
                    Rebuild(true);
                    Say.Event(TextClean.Sentences(new[] { Card.Title(c[i].identifier), TextClean.Sentences(Card.Details(c[i].identifier)) }));
                    Nav.FillCurrentBuffer();
                }
                _open[i] = up;
            }
            if (_wanted < 0 || _wanted >= c.Length || Time.unscaledTime < _next) return;
            int at = Array.IndexOf(c, CardsInspectorScript.InspectedCard_Get());
            if (at == _wanted) { if (_press) { _press = false; GameInput.Press(Act.menuSelect); _next = Time.unscaledTime + 0.3f; } return; }
            GameInput.Press(at < _wanted ? Act.menuMoveRight : Act.menuMoveLeft);
            _next = Time.unscaledTime + 0.08f;
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            Say.Text(Nav.CurrentLabel());
            return true;
        }
    }

    /// <summary>The surgery machine of the add-on "Unholy Fusion": which charms can be fused and what they need.</summary>
    internal sealed class SurgeryScreen : ModScreen
    {
        public SurgeryScreen() { Nav.LetterSearch = false; }
        public override string Id => "surgery";
        public override int Priority => 30;
        private static SurgeryMachine S => SurgeryMachine.instance;
        public override string Name => Loc.T("surgery");
        public override bool IsActive() => SurgeryMachine.IsEnabled() && !S.surgeryIsInProgress;
        // The game first goes to something that can be made now: start there too.
        protected override bool ReadyToAnnounce() => Time.unscaledTime - EnteredAt > 0.2f;
        protected override string FirstFocus => "fusion_" + PowerupScript.list_FusionCharms_All[S.charmsNavigationIndex].identifier;
        protected override string Message() => TextClean.Clean(S.text_DescrPrompt.text);
        /// <summary>Counts the visits (Game/Watch): after a surgery one comes back to the same visit, otherwise it is a new one.</summary>
        public static int Visit;
        protected override string Context => "surgery" + Visit;

        private static string At(int i, Func<string> read)
        {
            if (S.charmsNavigationIndex != i) { S.charmsNavigationIndex = i; S.TextAndMatsUpdate(); }
            return TextClean.Clean(read());
        }

        /// <summary>One needed part as the screen shows it: "any", a charm, or question marks for a secret one.</summary>
        private static string Material(PowerupScript.Identifier m)
        {
            if (m == PowerupScript.Identifier.undefined) return TextClean.Clean(Translation.Get("SURGERY_MACHINE_ANY_MATERIAL"));
            return !PowerupScript.IsUnlocked(m) && Data.GameData.IsPowerupSecret(m) ? Loc.T("unknown") : TextClean.Clean(PowerupScript.GetPowerup_Quick(m).NameGet(false, false, true));
        }

        /// <summary>What was never made has no name yet: its parts tell it from the others.</summary>
        private static string Label(PowerupScript p)
        {
            string s = PowerupScript.IsUnlocked(p.identifier) ? TextClean.Clean(p.NameGet(false, false, true))
                : Loc.T("unknown") + ": " + string.Join(", ", p.GetRecepyCharms().ConvertAll(Material).ToArray());
            if (p.FusionIsAlreadyCreated()) return s + ", " + TextClean.Clean(Translation.Get("SURGERY_MACHINE_PROMPT_ALREADY_CREATED"));
            if (PowerupScript.IsBanned(p.identifier, p.archetype)) return s + ", " + TextClean.Clean(Translation.Get("SURGERY_MACHINE_PROMPT_BANNED"));
            return p.IsRecepyReady() ? s + ", " + Loc.T("fusion_ready") + ", " + G.Coins(GameplayData.FusionCost) : s;
        }

        private static bool Possible(PowerupScript p) => p.IsRecepyReady() && !p.FusionIsAlreadyCreated() && !PowerupScript.IsBanned(p.identifier, p.archetype);

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("surgery", () => Name);
            // What can be made now comes first.
            foreach (bool possible in new[] { true, false })
                for (int n = 0; n < PowerupScript.list_FusionCharms_All.Count; n++)
                {
                    int i = n; var p = PowerupScript.list_FusionCharms_All[n];
                    if (p == null || Possible(p) != possible) continue;
                    s.Add(new NavItem("fusion_" + p.identifier, () => Label(p))
                    {
                        OnFocus = () => { At(i, () => S.text_ButtonText.text); Sound.Play("SoundTerminalSelectionChange"); },
                        Details = () =>
                        {
                            var l = new List<string> { At(i, () => S.text_ButtonText.text), At(i, () => S.text_CharmDescr.text) };
                            var parts = p.GetRecepyCharms();
                            for (int k = 0; k < parts.Count && k < S.text_ReceiptNames.Length; k++) l.Add(Loc.T(S.text_ReceiptNames[k].color == Color.red ? "material_missing" : "material_here", Material(parts[k])));
                            return l;
                        },
                        Activate = () => { string b = At(i, () => S.text_ButtonText.text); GameInput.Press(Act.menuSelectNoMouse); return Possible(p) && GameplayData.CoinsGet() >= GameplayData.FusionCost ? null : b; },
                    });
                }
            return new List<NavSection> { s };
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            GameInput.Press(Act.menuBack);
            return true;
        }
    }

    /// <summary>The magazine by the toilet: the credits, and an advertisement.</summary>
    internal sealed class MagazineScreen : ModScreen
    {
        public override string Id => "magazine";
        public override int Priority => 30;
        public override string Name => Loc.T("magazine");
        public override bool IsActive() => MagazineUiScript.IsEnabled();

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("credits", () => TextClean.Clean(Translation.Get("VARIOUS_MAGAZINE_CREDITS_TITLE")));
            foreach (var line in TextClean.Lines(MagazineUiScript.GetCreditsString())) { string t = line; s.Add(NavItem.Text("credit" + s.Items.Count, () => t)); }
            var o = new NavSection("other", () => Loc.T("sec_more"));
            o.Add(new NavItem("ad", () => Loc.T("ui_web", TextClean.Clean(MagazineUiScript.instance.adPromptText.text))) { Activate = () => { MagazineUiScript.AdLinkOpen(); return null; } });
            o.Add(new NavItem("back", () => TextClean.Clean(Translation.Get("TEXT_PROMPT_CLOSE"))) { Activate = () => { GameInput.Press(Act.menuBack); return null; } });
            return new List<NavSection> { s, o };
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            GameInput.Press(Act.menuBack);
            return true;
        }
    }

    /// <summary>The four online tables of the best runs, one line per player.</summary>
    internal sealed class LeaderboardScreen : ModScreen
    {
        public override string Id => "leaderboards";
        public override int Priority => 40;
        private static LeaderboardsUIScript L => LeaderboardsUIScript.instance;
        public override string Name => TextClean.Clean(L.textTitle.text);
        public override bool IsActive() => LeaderboardsUIScript.IsEnabled();
        protected override string Message() => TextClean.Clean(L.textDescription.text);
        protected override float RebuildInterval => 1f;
        private string _title;
        protected override void OnEnter() => _title = L.textTitle.text;

        protected override List<NavSection> BuildSections()
        {
            var s = new NavSection("rows", () => Name);
            string sync = L.textScores_Syncing.isActiveAndEnabled ? TextClean.Clean(L.textScores_Syncing.text) : "";
            if (!string.IsNullOrEmpty(sync)) s.Add(NavItem.Text("sync", () => sync));
            else
            {
                var cols = new[] { Split(L.textScores_Positions), Split(L.textScores_PlayerNames), Split(L.textScores_Deadline), Split(L.textScores_MemCards), Split(L.textScores_Seed) };
                for (int r = 0; r < cols[1].Length; r++)
                {
                    var parts = new List<string>();
                    foreach (var c in cols) if (r < c.Length) { string t = TextClean.Clean(c[r]); if (!string.IsNullOrEmpty(t)) parts.Add(t); }
                    if (parts.Count > 1) { string line = string.Join(", ", parts.ToArray()); s.Add(NavItem.Text("row" + r, () => line)); }
                }
            }
            var o = new NavSection("other", () => Loc.T("sec_more"));
            o.Add(new NavItem("next", () => TextClean.Clean(Translation.Get("VARIOUS_LEADERBOARD_PROMPT_SEE_OTHERS"))) { Activate = () => { GameInput.Press(Act.menuMoveRight); return null; } });
            o.Add(new NavItem("back", () => TextClean.Clean(Translation.Get("MENU_OPTION_BACK"))) { Activate = () => { GameInput.Press(Act.menuBack); return null; } });
            return new List<NavSection> { s, o };
        }

        private static string[] Split(TMPro.TextMeshProUGUI t) => (t.text ?? "").Split('\n');

        protected override void OnUpdate()
        {
            if (L.textTitle.text == _title) return;
            _title = L.textTitle.text;
            Rebuild(false);
            Say.Text(TextClean.Sentences(new[] { Name, Nav.CurrentLabel() }));
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            GameInput.Press(Act.menuBack);
            return true;
        }
    }
}
