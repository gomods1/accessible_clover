using System;
using System.Collections.Generic;
using System.Numerics;
using CloverPitAccess.Core;
using CloverPitAccess.Game;
using CloverPitAccess.Nav;
using CloverPitAccess.Patches;
using CloverPitAccess.Speech;
using Panik;
using UnityEngine;
using Guide = PromptGuideScript.GuideType;
using Phase = GameplayMaster.GamePhase;
using Vector3 = UnityEngine.Vector3;

namespace CloverPitAccess.GameScreens
{
    /// <summary>
    /// The cell between two rounds. The game lets one walk and look with the mouse; here everything that can be used is in lists by what it is for:
    /// playing and paying, the store, the charms on the table, the drawers, the other things in the room, the posters. The camera turns to what has the focus.
    /// </summary>
    internal sealed class RoomScreen : ModScreen
    {
        public override string Id => "room";
        public override string Name => Loc.T("scr_room");
        public override bool IsActive() => G.InGame && G.Phase == Phase.preparation && !PhoneScript.IsOn() && !ToyPhoneUIScript.IsEnabled() && !MagazineUiScript.IsEnabled() && !WCScript.IsPerformingAction()
            && !MemoryPackDealUI.IsDealRunnning() && !DeckBoxUI.IsEnabled() && !SurgeryMachine.IsEnabled() && !PowerupTriggerAnimController.HasAnimations() && !ATMScript.DebtClearCutsceneIsPlaying()
            && !DrawersScript.IsKeyAnimationPlaying() && !DrawersScript.IsAnyDrawerOpened() && !MainMenuScript.IsEnabled();
        // One visit lasts until the next round: closing a window or a dialogue is a return.
        protected override string Context => "room" + GameplayData.RoundsReallyPlayedGet() + "." + GameplayData.DebtIndexGet() + "." + GameplayMaster.instance.GetInstanceID();
        protected override float Grace => 0.15f;

        public RoomScreen() { Nav.LetterSearch = false; }

        protected override string Message() => G.Deadline() + ", " + Loc.T("missing_line", G.Coins(G.Missing())) + ", " + G.RoundsLeft();
        protected override string Hint() => Loc.T("hint_room");

        protected override void Announce()
        {
            if (!_back) { base.Announce(); return; }
            Nav.AnnounceCurrent();
        }

        protected override void OnExit() => InputPatches.Aim = null;

        protected override List<NavSection> BuildSections()
        {
            var l = new List<NavSection>();
            var play = new NavSection("play", () => Loc.T("sec_play"));
            play.Add(Thing(Guide.slot_Play, "start", Room.StartLabel, Room.StartDetails));
            play.Add(Thing(Guide.atm_insertCoin, "deposit", Room.DepositLabel, Room.AtmDetails, Room.Deposit));
            play.Add(Thing(Guide.atm_GetRevenue, "interest", Room.InterestLabel, Room.AtmDetails, Room.TakeInterest));
            play.Add(Thing(Guide.pickupPhone, "phone", Room.PhoneLabel, () => Room.PhoneIsWhite() ? new List<string> { Loc.T("phone_white") } : null));
            l.Add(play);

            var store = new NavSection("store", () => Loc.T("sec_store", G.Tickets(GameplayData.CloverTicketsGet())));
            foreach (var c in StoreCapsuleScript.list) if (c != null && !c.isRefreshButton && c.IsEnabled()) store.Add(Room.StoreItem(c, this));
            foreach (var c in StoreCapsuleScript.list) if (c != null && c.isRefreshButton) store.Add(Room.StoreItem(c, this));
            l.Add(store);

            var table = new NavSection("charms", () => Loc.T("sec_charms", PowerupScript.list_EquippedNormal.Count, GameplayData.MaxEquippablePowerupsGet(true)));
            foreach (var p in PowerupScript.list_EquippedNormal) if (p != null) table.Add(CharmItem(p));
            foreach (var p in PowerupScript.list_EquippedSkeleton) if (p != null) table.Add(CharmItem(p));
            if (table.Items.Count == 0) table.Add(NavItem.Text("no_charms", () => Loc.T("no_charms")));
            l.Add(table);

            var drawers = new NavSection("drawers", () => Loc.T("sec_drawers"));
            for (int i = 0; i < 4; i++) { int n = i; drawers.Add(Thing(Guide.drawer0 + n, "drawer" + n, () => Room.DrawerLabel(n), () => Charm.Details(PowerupScript.array_InDrawer[n]))); }
            l.Add(drawers);

            var room = new NavSection("room", () => Loc.T("sec_room"));
            room.Add(Thing(Guide.rewardBox, "reward", Room.RewardLabel, Room.RewardDetails));
            room.Add(Thing(Guide.door_Lock, "door", () => Loc.T(DoorScript.IsInConditionToUnlock() ? "door_can" : "door_locked")));
            room.Add(Thing(Guide.terminal, "terminal", Room.TerminalLabel));
            room.Add(Thing(Guide.deckBoxAltar, "deckbox", () => Loc.T("deckbox")));
            room.Add(Thing(Guide.surgeryMachine, "surgery", () => Loc.T("surgery"), () => ModConfig.Cinematic ? new List<string> { Loc.T("look_surgery") } : null));
            room.Add(Thing(Guide.toyPhone, "toyphone", () => Loc.T("toyphone")));
            room.Add(Thing(Guide.magazineRead, "magazine", () => Loc.T("magazine")));
            room.Add(Thing(Guide.wcInspect, "wc", Room.WcLabel, () => new List<string> { Room.Completion() }));
            if (ModConfig.Cinematic) room.Add(new NavItem("look", () => Loc.T("look")) { Activate = () => TextClean.Sentences(Room.Look()), Details = Room.Look });
            room.Add(new NavItem("look_up", () => Loc.T("look_up")) { Activate = () => LookAlong(true) });
            room.Add(new NavItem("look_down", () => Loc.T("look_down")) { Activate = () => LookAlong(false) });
            if (Room.Disk() != null) room.Add(NavItem.Text("disk", Room.Disk));
            room.Add(new NavItem("wall_number", () => Loc.T("wall_number", Data.game.goodEndingCounter.ToString("00"))) { Details = () => new List<string> { Loc.T("wall_number_where") } });
            if (Room.RarityPoster() != null) room.Add(NavItem.Text("rarity", Room.RarityPoster));
            AddUnknown(room);
            l.Add(room);

            var posters = new NavSection("posters", () => Loc.T("sec_posters"));
            foreach (var s in Lines("symbol", G.SymbolLines())) posters.Add(s);
            l.Add(posters);
            var patterns = new NavSection("patterns", () => Loc.T("sec_patterns"));
            foreach (var s in Lines("pattern", G.PatternLines())) patterns.Add(s);
            l.Add(patterns);

            var menu = new NavSection("menu", () => Loc.T("sec_menu"));
            menu.Add(Thing(Guide.menuDrawer_Menu, "menu", () => TextClean.Clean(Translation.Get("MENU_TITLE_MAIN"))));
            l.Add(menu);
            return l;
        }

        private static IEnumerable<NavItem> Lines(string id, List<string> lines)
        {
            for (int i = 0; i < lines.Count; i++) { string t = lines[i]; yield return NavItem.Text(id + i, () => t); }
        }

        private static readonly HashSet<Guide> Known = new HashSet<Guide>
        {
            Guide.slot_Play, Guide.atm_insertCoin, Guide.atm_GetRevenue, Guide.pickupPhone, Guide.store_box0, Guide.store_box1, Guide.store_box2, Guide.store_speedyBox0, Guide.store_speedyBox1, Guide.store_speedyBox2,
            Guide.store_refresh, Guide.drawer0, Guide.drawer1, Guide.drawer2, Guide.drawer3, Guide.powerup, Guide.rewardBox, Guide.door_Lock, Guide.terminal, Guide.deckBoxAltar, Guide.surgeryMachine, Guide.toyPhone,
            Guide.magazineRead, Guide.wcInspect, Guide.menuDrawer_Menu, Guide.twitchVote, Guide.menuDrawer_PowerupInfos,
        };

        /// <summary>A thing a later version of the game adds is still there, under the game's own prompt.</summary>
        private void AddUnknown(NavSection s)
        {
            foreach (var e in DiegeticMenuController.MainMenu.elements)
            {
                if (!G.Usable(e) || Known.Contains(e.promptGuideType) || e.GetComponentInParent<PowerupScript>() != null || Outside(e)) continue;
                var el = e;
                s.Add(Item("other_" + e.name, el, () => Loc.T("other_thing", el.name), null, null));
            }
        }

        /// <summary>The control panel of the ending stands far outside, but in the same list.</summary>
        internal static bool Outside(DiegeticMenuElement e) => e.transform.position.sqrMagnitude > 10000f;

        private NavItem Thing(Guide g, string id, Func<string> label, Func<List<string>> details = null, Func<DiegeticMenuElement, string> act = null)
        {
            var e = G.Element(g);
            return e == null ? null : Item(id, e, label, details, act);
        }

        internal static NavItem Item(string id, DiegeticMenuElement e, Func<string> label, Func<List<string>> details, Func<DiegeticMenuElement, string> act) => new NavItem(id, label)
        {
            Details = details,
            OnFocus = () => LookAt(e),
            Activate = () => { LookAt(e); if (act != null) return act(e); G.Press(e); return null; },
        };

        private static NavItem CharmItem(PowerupScript p) => Item("charm_" + p.identifier, p.DiegeticMenuElement_Get(), () => Charm.Name(p), () => Charm.Details(p), null);

        /// <summary>Turns the eyes to a thing, so that the aim cross is on it, the game marks it, and somebody watching can follow.</summary>
        internal static void LookAt(DiegeticMenuElement e)
        {
            InputPatches.Aim = e;
            if (e == null || CameraController.GetPositionKind() != CameraController.PositionKind.Free || CameraController.HasDisabledReasons()) return;
            var col = e.GetComponent<Collider>();
            Vector3 to = (col != null ? col.bounds.center : e.transform.position) - CameraController.instance.freeCamTransform.position;
            if (to.sqrMagnitude < 0.0001f) return;
            var r = UnityEngine.Quaternion.LookRotation(to).eulerAngles;
            float x = Mathf.DeltaAngle(0f, r.x), y = Mathf.DeltaAngle(0f, r.y);
            // Beyond 65 degrees down or up the game plays its frights; those stay for who looks there on purpose.
            CameraController.SetFreeCameraRotation(new Vector3(Mathf.Clamp(x, -60f, 60f), y, 0f));
        }

        /// <summary>
        /// Straight up or down, further than any thing lies: what the game does there it does by itself, as for everybody who looks.
        /// The eyes stay there until the focus moves on to a thing.
        /// </summary>
        private static string LookAlong(bool up)
        {
            if (CameraController.GetPositionKind() != CameraController.PositionKind.Free || CameraController.HasDisabledReasons()) return Loc.T("not_now");
            InputPatches.Aim = null;
            CameraController.SetFreeCameraRotation(new Vector3(up ? -80f : 80f, CameraController.GetFreeCameraRotation().y, 0f));
            return Loc.T(up ? "look_up_sees" : "look_down_sees");
        }

        protected override bool HandleScreenKeys()
        {
            if (Keys.Ctrl || Keys.Alt || !Keys.Back) return false;
            var e = G.Element(Guide.menuDrawer_Menu);
            if (e != null) G.Press(e);
            return true;
        }
    }

    /// <summary>The labels and actions of the room's things.</summary>
    internal static class Room
    {
        public static string StartLabel()
        {
            if (GameplayData.RoundsLeftToDeadline() <= 0) return Loc.T("start_no");
            int max = GameplayData.GetHypotehticalMaxSpinsBuyable();
            int extra = GameplayData.ExtraSpinsGet(true);
            if (max <= 0) return extra <= 0 ? Loc.T("start_free") : Loc.T("start", G.Spins(1 + extra), G.Coins(0));
            return Loc.T("start", G.Spins(Mathf.Max(max + extra, 1)), G.Coins(GameplayData.SpinCostMax_Get()));
        }

        public static List<string> StartDetails()
        {
            var l = new List<string> { G.RoundsLeft() + "." };
            int mid = GameplayData.GetHypotehticalMidSpinsBuyable(), max = GameplayData.GetHypotehticalMaxSpinsBuyable();
            if (max > 1) l.Add(Loc.T("start_mid", G.Spins(Mathf.Max(mid + GameplayData.ExtraSpinsGet(true), 1)), G.Coins(GameplayData.SpinCostMid_Get())));
            l.Add(Loc.T("round_tickets", G.Tickets(GameplayData.CloverTickets_BonusLittleBet_Get(true)), G.Tickets(GameplayData.CloverTickets_BonusBigBet_Get(true))));
            if (GameplayData.DebtIndexGet() >= GameplayData.SixSixSix_GetMinimumDebtIndex()) l.Add(G.Chance666());
            return l;
        }

        /// <summary>The same two questions GameplayMaster.FCall_DepositTry asks before the button opens the memory pack deal instead of taking coins.</summary>
        private static bool DealWaits() => DeckBoxScript.ItsMemoryCardTime() && GameplayData.RunModifier_DealIsAvailable_Get();

        public static string DepositLabel()
        {
            if (DealWaits()) return Loc.T("deposit_deal");
            if (RunModifierScript.MFunc_LivingOnTheEdge_DontAllowDeposit()) return Loc.T("deposit_no", TextClean.Clean(Translation.Get("SCREEN_PROMPT_ATM_DEPOSIT_NOT_NOW")));
            BigInteger next = GameplayData.NextDepositAmmountGet(), coins = GameplayData.CoinsGet();
            if (coins < next) return Loc.T("deposit_poor", G.Coins(next));
            string s = Loc.T("deposit", G.Coins(next));
            if (next >= G.Missing()) s += ", " + Loc.T("deposit_all");
            else if (GameplayData.RoundsLeftToDeadline() > 0 && coins - next < GameplayData.SpinCostMax_Get()) s += ", " + Loc.T("deposit_warn");
            return s;
        }

        public static List<string> AtmDetails()
        {
            return new List<string>
            {
                G.Debt(), G.Money() + ".",
                Loc.T("interest_line", Loc.Dec(GameplayData.InterestRateGet()), G.Coins(GameplayData.InterestEarnedHypotetically())),
                G.Bonus(),
            };
        }

        public static string Deposit(DiegeticMenuElement e)
        {
            BigInteger before = GameplayData.DepositGet();
            bool deal = DealWaits();
            G.Press(e, () => Deferred.Run(() =>
            {
                if (deal || DialogueScript.IsEnabled()) return;
                BigInteger d = GameplayData.DepositGet() - before;
                if (d > 0) Say.Event(Loc.T(G.Missing() > 0 ? "deposited" : "deposited_all", G.Coins(d), G.Coins(G.Missing()), G.Coins(GameplayData.CoinsGet())));
                else Say.Text(GameplayData.CoinsGet() < GameplayData.NextDepositAmmountGet() ? DepositLabel() : Loc.T("not_now"));
            }));
            return null;
        }

        public static string InterestLabel() => GameplayData.InterestEarnedGet() > 0 ? Loc.T("interest_take", G.Coins(GameplayData.InterestEarnedGet())) : Loc.T("interest_none");

        public static string TakeInterest(DiegeticMenuElement e)
        {
            BigInteger n = GameplayData.InterestEarnedGet();
            if (n <= 0) { G.Press(e); return InterestLabel(); }
            G.Press(e, () => Deferred.Run(() => Say.Event(Loc.T("interest_taken", G.Coins(n), G.Coins(GameplayData.CoinsGet())))));
            return null;
        }

        /// <summary>An answer on the phone and what it does.</summary>
        public static string Call(AbilityScript a) => TextClean.Sentences(new[] { TextClean.Clean(a.NameGetTranslated()), TextClean.Clean(a.DescriptionGetTranslated()) });

        public static string Completion() => Loc.T("completion", Data.GameData.GameCompletitionPercentage_Get());

        public static List<string> Look()
        {
            var l = new List<string> { Loc.T("look_room"), Loc.T("look_room2"), Loc.T("look_room3"), Loc.T("look_room4") };
            if (PlatformAPI.instance.OwnsDlc1_UnholyFusion()) l.Insert(3, Loc.T("look_surgery"));
            if (WcIsClean()) l.Add(Loc.T("look_wc_clean")); else if (WcIsGold()) l.Add(Loc.T("look_wc_gold"));
            if (PhoneIsWhite()) l.Add(Loc.T("phone_white"));
            if (Disk() != null) l.Add(Disk() + ".");
            return l;
        }

        // What changes its looks as the game goes on. Told as it is seen, without what it means: finding that out is the game.
        private static bool WcIsClean() => WCScript.instance != null && WCScript.instance.cleanWc.activeSelf;
        private static bool WcIsGold() => WCScript.instance != null && WCScript.instance.wcRenderer.sharedMaterial == WCScript.instance.matGoldenWc;
        public static string WcLabel() => Loc.T("wc") + (WcIsClean() ? ", " + Loc.T("wc_clean") : WcIsGold() ? ", " + Loc.T("wc_gold") : "");
        public static bool PhoneIsWhite() => PhoneScript.instance != null && PhoneScript.instance.meshRendererWithCornetta.sharedMaterial == PhoneScript.instance.material_999;

        /// <summary>The disk that sticks in the slot machine, from the deadline on where the game puts it there. Null: none yet.</summary>
        public static string DiskKey()
        {
            var f = FloppySlotScript.instance;
            if (f == null || !f.meshRenderer.enabled) return null;
            var m = f.meshRenderer.sharedMaterial;
            return m == f.material_999 ? "disk_white" : m == f.material_666_Ignored1 ? "disk_cut1" : m == f.material_666_Ignored2 ? "disk_cut2" : m == f.material_666_Ignored3 ? "disk_cut3" : "disk";
        }
        public static string Disk() { string k = DiskKey(); return k == null ? null : Loc.T(k); }

        /// <summary>The poster of the rarities; it hangs only where the add-on's machine does not.</summary>
        public static string RarityPoster()
        {
            var r = RarityPosterScript.instance;
            return r == null || !r.gameObject.activeInHierarchy ? null : TextClean.Clean(r.titleText.text) + ": " + string.Join(", ", TextClean.Lines(r.bodyText.text).ToArray());
        }

        public static string PhoneLabel()
        {
            var d = GameplayData.Instance;
            return Loc.T(PhoneScript.IsPhoneRinging() ? "phone_ringing" : d._phone_abilityAlreadyPickedUp ? "phone_silent" : d._phone_pickedUpOnceLastDeadline ? "phone_waiting" : "phone_call");
        }

        public static NavItem StoreItem(StoreCapsuleScript c, ModScreen screen)
        {
            var guides = new[] { Guide.store_box0, Guide.store_box1, Guide.store_box2, Guide.store_speedyBox0, Guide.store_refresh };
            var e = c.id < guides.Length ? G.Element(guides[c.id]) : null;
            if (e == null) return null;
            if (c.isRefreshButton)
            {
                return RoomScreen.Item("store_refresh", e, () =>
                {
                    long free = GameplayData.StoreFreeRestocksGet();
                    BigInteger cost = c.GetCapsuleCost();
                    if (free > 0) return Loc.N("restock_free", free);
                    return Loc.T(cost > GameplayData.CoinsGet() ? "restock_poor" : "restock", G.Coins(cost)) + (cost <= GameplayData.CoinsGet() && GameplayData.RoundsLeftToDeadline() > 0 && GameplayData.CoinsGet() - cost < GameplayData.SpinCostMax_Get() ? ", " + Loc.T("deposit_warn") : "");
                }, null, el =>
                {
                    long before = GameplayData.Stats_RestocksPerformedGet();
                    G.Press(el, () => Deferred.Run(() =>
                    {
                        if (GameplayData.Stats_RestocksPerformedGet() == before) { Say.Text(screen.Nav.CurrentLabel()); return; }
                        var names = new List<string>();
                        foreach (var o in StoreCapsuleScript.list) if (o != null && !o.isRefreshButton && StoreCapsuleScript.storePowerups[o.id] != null) names.Add(StoreLabel(o));
                        Say.Event(Loc.T("restocked", string.Join(". ", names.ToArray())));
                    }));
                    return null;
                });
            }
            return RoomScreen.Item("store" + c.id, e, () => StoreLabel(c), () => Charm.Details(StoreCapsuleScript.storePowerups[c.id]), el =>
            {
                var p = StoreCapsuleScript.storePowerups[c.id];
                if (p == null) { G.Press(el); return StoreLabel(c); }
                string name = Charm.Name(p);
                int before = GameplayData.Powerup_BoughtTimes_Get(p.identifier);
                G.Press(el, () => Deferred.Run(() =>
                {
                    if (GameplayData.Powerup_BoughtTimes_Get(p.identifier) > before) Say.Event(Loc.T("bought", name, G.Tickets(GameplayData.CloverTicketsGet())));
                    else if (!DialogueScript.IsEnabled()) Say.Text(StoreLabel(c));
                }));
                return null;
            });
        }

        public static string StoreLabel(StoreCapsuleScript c)
        {
            var p = StoreCapsuleScript.storePowerups[c.id];
            if (p == null) return Loc.T("store_empty");
            BigInteger cost = c.GetCapsuleCost();
            string price = cost <= 0 ? TextClean.Clean(Translation.Get("STORE_TEXT_FREE")) : G.Tickets(cost);
            return Charm.Name(p) + ", " + price + (cost > GameplayData.CloverTicketsGet() ? ", " + Loc.T("too_dear") : "");
        }

        public static string DrawerLabel(int i)
        {
            string s;
            if (!DrawersScript.IsDrawerUnlocked(i)) s = Loc.T(DrawersScript.IsInConditionToUnlock() ? "drawer_can" : "drawer_locked");
            else { var p = PowerupScript.array_InDrawer[i]; s = p != null ? Charm.Name(p) : Loc.T("drawer_empty"); }
            return Loc.T("drawer", i + 1, s);
        }

        /// <summary>What lies in a drawer that holds no charm: a joke of the game for who looks.</summary>
        public static string OpenedDrawer()
        {
            if (!DrawersScript.IsAnyDrawerOpened()) return null;
            int i = DrawersScript.GetLastOpenedDrawer();
            if (i < 0 || PowerupScript.array_InDrawer[i] != null) return null;
            return DrawersScript.HasEasterEgg(i) ? Loc.T("egg_" + DrawersScript.EasterEggGet(i)) : Loc.T("drawer_is_empty");
        }

        public static string RewardLabel()
        {
            string s = Loc.T(!RewardBoxScript.IsOpened() ? "reward_closed" : RewardBoxScript.HasPrize() ? "reward_ready" : "reward_empty");
            if (!RewardBoxScript.IsOpened() && GameplayData.RewardTimeToShowAmmount()) s += ", " + Loc.T("reward_at", G.Coins(GameplayData.GetRewardDeadlineDebt()));
            return s;
        }

        public static List<string> RewardDetails()
        {
            var l = new List<string> { Loc.T(RewardBoxScript.GetRewardKind() == RewardBoxScript.RewardKind.DoorKey ? "reward_door" : "reward_drawer") };
            if (RewardBoxScript.GetRewardKind() == RewardBoxScript.RewardKind.DoorKey) l.Add(Loc.T("reward_bones", PowerupScript.list_EquippedSkeleton.Count));
            return l;
        }

        public static string TerminalLabel()
        {
            string s = Loc.T("terminal");
            if (Data.game.TerminalNotification_HasAny()) s += ", " + Loc.T("terminal_mail");
            else if (TerminalScript.instance != null && TerminalScript.instance.offeredPowerup != null) s += ", " + TextClean.Clean(Translation.Get("TERMINAL_OFFER_NOTIFICATION_TEXT"));
            return s;
        }
    }
}
