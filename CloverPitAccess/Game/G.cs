using System;
using System.Collections.Generic;
using System.Numerics;
using CloverPitAccess.Core;
using CloverPitAccess.Speech;
using Panik;
using UnityEngine;
using Phase = GameplayMaster.GamePhase;
using Guide = PromptGuideScript.GuideType;

namespace CloverPitAccess.Game
{
    /// <summary>Typed readings of the game's state, and the names of its things. Reads only; the screens act.</summary>
    internal static class G
    {
        /// <summary>The room exists and has its data (not the boot scene, not a scene that is being loaded).</summary>
        public static bool InGame => GameplayMaster.instance != null && GameplayData.Instance != null && CameraController.instance != null && DialogueScript.instance != null
            && ScreenMenuScript.instance != null && SlotMachineScript.instance != null && AimCrossScript.instance != null;
        public static Phase Phase => GameplayMaster.GetGamePhase();

        public static string Symbol(SymbolScript.Kind k) => Loc.T("sym_" + k);
        /// <summary>The game's own name of a pattern ("Double Diagonal").</summary>
        public static string Pattern(PatternScript.Kind k) => TextClean.Clean(PatternScript.GetPatterTranslatedName(k));

        /// <summary>The game's way to write a sum, without separators (from a trillion on it uses powers of ten).</summary>
        public static string Num(BigInteger n) => BigInteger.Abs(n) < 1000000000000 ? n.ToString() : n.ToStringSmart();
        private static string Count(string key, BigInteger n) => Num(n) + " " + Loc.T(BigInteger.Abs(n) < 1000000000 ? Loc.Form(key, (long)n) : key);
        public static string Coins(BigInteger n) => Count("u_coins", n);
        public static string Tickets(BigInteger n) => Count("u_tickets", n);
        public static string Spins(BigInteger n) => Count("u_spins", n);

        /// <summary>Money as it is kept: "12 coins, 4 tickets".</summary>
        public static string Money() => Coins(GameplayData.CoinsGet()) + ", " + Tickets(GameplayData.CloverTicketsGet());

        public static string RoundsLeft() => Loc.N("rounds_left", Math.Max(0, GameplayData.RoundsLeftToDeadline()));

        public static string Deadline() => Loc.T("deadline_n", Num(GameplayData.DebtIndexGet() + 1));

        /// <summary>What is still to be deposited.</summary>
        public static BigInteger Missing() => BigInteger.Max(0, GameplayData.DebtGet() - GameplayData.DepositGet());

        public static string Debt()
        {
            var m = Missing();
            return Deadline() + ". " + Loc.T("debt_line", Coins(GameplayData.DebtGet()), Num(GameplayData.DepositGet()), Num(m)) + " " + RoundsLeft() + ".";
        }

        /// <summary>The lines of the review buffer "Status": everything the wall screens show.</summary>
        public static List<string> StatusLines()
        {
            var l = new List<string>();
            if (!InGame || GeneralUiScript.instance.IsShowingTitleScreen()) return l;
            l.Add(Money() + ".");
            l.Add(Debt());
            if (Phase == Phase.gambling) l.Add(Loc.N("spins_left", GameplayData.SpinsLeftGet()));
            l.Add(Loc.T("interest_line", Loc.Dec(GameplayData.InterestRateGet()), Coins(GameplayData.InterestEarnedHypotetically())));
            if (GameplayData.InterestEarnedGet() > 0) l.Add(Loc.T("interest_waiting", Coins(GameplayData.InterestEarnedGet())));
            l.Add(Bonus());
            l.Add(Loc.T("charms_room", PowerupScript.list_EquippedNormal.Count, GameplayData.MaxEquippablePowerupsGet(true)));
            if (GameplayData.DebtIndexGet() >= GameplayData.SixSixSix_GetMinimumDebtIndex()) l.Add(Chance666());
            if (GameplayData.RewardTimeToShowAmmount() && !RewardBoxScript.IsOpened()) l.Add(GameScreens.Room.RewardLabel());
            if (GameplayData.RunModifier_AlreadyPicked() && DeckBoxScript.IsEnabled()) l.Add(Loc.T("card_active", Card.Title(GameplayData.RunModifier_GetCurrent()) + Card.Hard(GameplayData.RunModifier_GetCurrent())));
            l.Add(GameScreens.Room.Completion());
            if (GameplayMaster.IsCustomSeed()) l.Add(Translation.Get("MENU_LABEL_SEED_DOUBLE_DOT") + " " + GameplayData.SeedGetAsString());
            return l;
        }

        public static string Chance666() => Loc.T("chance_666", Loc.Dec(GameplayData.SixSixSix_ChanceGet_AsPercentage(true)));

        /// <summary>What finishing the deadline now brings (the screen "Deadline bonus").</summary>
        public static string Bonus()
        {
            long t = GameplayData.DeadlineReward_CloverTickets(Math.Max(0, GameplayData.RoundsLeftToDeadline())) + GameplayData.DeadlineReward_CloverTickets_Extras(false);
            return Loc.T("bonus_line", Coins(GameplayData.DeadlineReward_CoinsGet(GameplayData.DebtIndexGet())), Tickets(t));
        }

        /// <summary>The poster of the symbols: value and chance of each.</summary>
        public static List<string> SymbolLines()
        {
            var l = new List<string>();
            if (!InGame) return l;
            foreach (var k in GameplayData.SymbolsAvailable_GetAll(false))
                l.Add(Loc.T("symbol_line", Symbol(k), Num(GameplayData.Symbol_CoinsOverallValue_Get(k)), Loc.Dec(GameplayData.Symbol_Chance_GetAsPercentage(k, true, true))));
            l.Add(Loc.T("symbols_mult", Num(GameplayData.AllSymbolsMultiplierGet(true))));
            return l;
        }

        /// <summary>The poster of the patterns: what each multiplies by, and its shape for who has never seen it.</summary>
        public static List<string> PatternLines()
        {
            var l = new List<string>();
            if (!InGame) return l;
            foreach (var k in GameplayData.PatternsAvailable_GetAll())
                l.Add(Loc.T("pattern_line", Pattern(k), Loc.Dec(GameplayData.Pattern_ValueOverall_Get(k, true), "0.##"), Shape(k)));
            l.Add(Loc.T("patterns_mult", Num(GameplayData.AllPatternsMultiplierGet(true))));
            return l;
        }

        /// <summary>The shape in words. The triangles are told by "Zig" and "Zag", the poster's short names; here those patterns have their full names.</summary>
        private static string Shape(PatternScript.Kind k)
        {
            string s = Loc.T("shape_" + k);
            foreach (var z in new[] { PatternScript.Kind.pyramidInverted, PatternScript.Kind.pyramid })
            {
                string zig = TextClean.Clean(PatternScript.GetPatterTranslatedName_Short(z));
                if ((k == PatternScript.Kind.triangle || k == PatternScript.Kind.triangleInverted) && !string.IsNullOrEmpty(zig)) s = s.Replace(zig, Pattern(z));
            }
            return s;
        }

        /// <summary>The room's thing of this kind, if it is there now.</summary>
        public static DiegeticMenuElement Element(Guide g, DiegeticMenuController menu = null)
        {
            menu = menu ?? DiegeticMenuController.MainMenu;
            if (menu == null) return null;
            foreach (var e in menu.elements) if (e != null && e.promptGuideType == g && Usable(e)) return e;
            return null;
        }

        public static bool Usable(DiegeticMenuElement e) => e != null && e.enabled && e.gameObject.activeInHierarchy;

        /// <summary>
        /// Presses a thing of the room or of the slot machine the way the game does, as soon as its menu takes input
        /// (it waits half a second after every dialogue). False: it never did.
        /// </summary>
        public static void Press(DiegeticMenuElement e, Action then = null)
        {
            float end = Time.unscaledTime + 1.5f;
            Action go = null;
            go = () =>
            {
                if (e == null) return;
                var m = e.myController;
                if (m != null && m.IsRunning())
                {
                    m.HoveredElement = e;
                    e.Select(m);
                    m.onSelect?.Invoke();
                    then?.Invoke();
                }
                else if (Time.unscaledTime < end) Deferred.Run(go);
                else Say.Text(Loc.T("not_now"));
            };
            go();
        }
    }

    /// <summary>Lucky charms in words.</summary>
    internal static class Charm
    {
        public static string Name(PowerupScript p) => p == null ? "" : TextClean.Clean(p.NameGet(true, true, true));
        /// <summary>For events, which come often: without the sign that it was made by surgery.</summary>
        public static string Called(PowerupScript p) => p == null ? "" : TextClean.Clean(p.NameGet(true, false, true));

        /// <summary>Everything the inspector shows: the text, what a modifier adds, rarity, charges, resale value.</summary>
        public static List<string> Details(PowerupScript p, bool cost = false)
        {
            var l = new List<string>();
            if (p == null) return l;
            Strings.SetTemporaryInspectedPowerup(p);
            l.AddRange(TextClean.Lines(p.DescriptionGet(false, false, false, 1f)));
            string mod = p.ModifierDescriptionGet();
            if (!string.IsNullOrEmpty(mod)) l.Add(Loc.T("charm_mod", TextClean.Clean(Strings.Sanitize(Strings.SantizationKind.ui, mod))));
            l.Add(TextClean.Clean(Strings.GetPowerupRarity_StringKey(p)));
            if (cost && p.StartingPriceGet(false, false) > 0) l.Add(Loc.T("charm_base_price", G.Tickets(Math.Max(0, p.StartingPriceGet(false, false)))));
            long sell = p.ResellValueGet();
            if (sell > 0) l.Add(Loc.T("charm_sell", G.Tickets(sell)));
            return l;
        }

        /// <summary>Its text in one breath: what the inspector's window says when it opens.</summary>
        public static string Text(PowerupScript p)
        {
            var d = Details(p);
            return TextClean.Sentences(d);
        }
    }

    /// <summary>Memory cards in words.</summary>
    internal static class Card
    {
        public static string Title(RunModifierScript.Identifier i) => TextClean.Clean(RunModifierScript.TitleGet(i));

        /// <summary>The skull behind the card in use: hard mode, and how much higher the debt is because of it.</summary>
        public static string Hard(RunModifierScript.Identifier i) => !Data.game.RunModifier_HardcoreMode_Get(i) ? "" : ", " + HardWord() + ", +" + GameplayData.HardcoreMode_GetDebtIncreasePercentage() + "%";
        public static string HardWord() => System.Text.RegularExpressions.Regex.Replace(Translation.Get("SCREEN_MENU_CARD_OPTION_HARDCORE"), @"\[SKULL\]|<[^>]*>", "").Trim();

        public static List<string> Details(RunModifierScript.Identifier i)
        {
            Strings.SetTemporaryFlag_Sanitize666And999(1);
            var l = new List<string>(TextClean.Lines(RunModifierScript.DescriptionGet(i)));
            l.Add(Loc.T("card_rarity_" + RunModifierScript.RarityGet(i)));
            return l;
        }
    }
}
