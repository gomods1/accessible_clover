using System.Collections.Generic;
using System.Numerics;
using CloverPitAccess.Core;
using CloverPitAccess.Speech;
using UnityEngine;

namespace CloverPitAccess.Game
{
    /// <summary>
    /// Tells a spin: at the first pattern that lights up the whole list is final, so it is said in one line, equal ones counted together, and the
    /// result with the spins left at the end. The game's own sounds tell the rest: the wheels, every pattern, the jackpot.
    /// </summary>
    internal static class Spin
    {
        public static readonly List<string> LastResults = new List<string>();
        private static SlotMachineScript _seen;
        private static bool _told;
        private static BigInteger _before;
        private static readonly string[] Rows = { "row_top", "row_middle", "row_bottom" };

        /// <summary>Hears the machine of this scene; every run has a new one.</summary>
        public static void Tick()
        {
            var m = SlotMachineScript.instance;
            if (m == _seen) return;
            _seen = m;
            LastResults.Clear();
            if (m == null) return;
            m.OnPatternEvaluationStart += p => { if (!_told) Tell(); };
            m.OnScoreEvaluationEnd += () => { if (!_told) Tell(); };
            m.OnSpinEnd += End;
        }

        public static void Started() { _told = false; _before = GameplayData.RoundEarnedCoinsGet(); LastResults.Clear(); }

        private static string Sym(int x, int y)
        {
            var m = SlotMachineScript.instance;
            string s = G.Symbol(m.Symbol_GetAtPosition(x, y));
            var i = m.Symbol_GetInstanceAtPosition(x, y);
            var mod = i != null ? i.ModifierGet() : SymbolScript.Modifier.none;
            return mod == SymbolScript.Modifier.none ? s : Loc.T("sym_with", s, Loc.T("mod_" + mod));
        }

        /// <summary>One line of the window, left to right.</summary>
        public static string Line(int y)
        {
            if (SlotMachineScript.IsSpinning() && !_told) return Loc.T("spinning");
            var l = new string[5];
            for (int x = 0; x < 5; x++) l[x] = Sym(x, y);
            return Loc.T(Rows[y]) + ": " + string.Join(", ", l);
        }

        public static List<string> LineDetails(int y)
        {
            var l = new List<string>();
            if (SlotMachineScript.IsSpinning() && !_told) return l;
            for (int x = 0; x < 5; x++) l.Add(Loc.T("reel_n", x + 1, Sym(x, y)));
            return l;
        }

        public static List<string> Reels()
        {
            var l = new List<string>();
            if (!G.InGame) return l;
            for (int y = 0; y < 3; y++) l.Add(Line(y));
            l.AddRange(LastResults);
            return l;
        }

        private sealed class Group { public PatternScript.Kind Pattern; public SymbolScript.Kind Symbol; public int Times; public BigInteger Coins; public readonly List<SymbolScript.Modifier> Mods = new List<SymbolScript.Modifier>(); }

        private static void Tell()
        {
            _told = true;
            var m = SlotMachineScript.instance;
            if (ModConfig.ReadReels) for (int y = 0; y < 3; y++) Say.Event(Line(y));
            var groups = new List<Group>();
            foreach (var p in m.GetPatternsEnabled())
            {
                var g = groups.Find(x => x.Pattern == p.patternKind && x.Symbol == p.symbolKind);
                if (g == null) groups.Add(g = new Group { Pattern = p.patternKind, Symbol = p.symbolKind });
                g.Times++;
                g.Coins += p.coins;
                foreach (var at in p.positions)
                {
                    var s = SymbolScript.GetSymbolScript_ByScoringPosition(at);
                    if (s != null && s.ModifierGet() != SymbolScript.Modifier.none && !g.Mods.Contains(s.ModifierGet())) g.Mods.Add(s.ModifierGet());
                }
            }
            // The best first: what 666 and 999 do to the round, then jackpots, then by coins.
            groups.Sort((a, b) => Rank(b) != Rank(a) ? Rank(b).CompareTo(Rank(a)) : b.Coins.CompareTo(a.Coins));
            foreach (var g in groups)
            {
                if (g.Symbol == SymbolScript.Kind.six) { LastResults.Add(Loc.T("won_666")); continue; }
                if (g.Symbol == SymbolScript.Kind.nine) { LastResults.Add(Loc.T("won_999")); continue; }
                string t = Loc.T(g.Times > 1 ? "won_times" : "won_one", G.Pattern(g.Pattern), G.Symbol(g.Symbol), G.Num(g.Coins), g.Times);
                foreach (var mod in g.Mods) t += ", " + Loc.T("mod_" + mod);
                LastResults.Add(t);
            }
            if (groups.Count > 0) Say.Event(TextClean.Sentences(Best(groups)));
        }

        private static int Rank(Group g) => g.Symbol == SymbolScript.Kind.six || g.Symbol == SymbolScript.Kind.nine ? 2 : g.Pattern == PatternScript.Kind.jackpot ? 1 : 0;

        /// <summary>
        /// The three best outcomes and how many patterns there were besides (user, 2026-12-26: not all fifteen symbols, "maybe read the best outcomes").
        /// The reels' section and buffer keep them all.
        /// </summary>
        private static List<string> Best(List<Group> groups)
        {
            const int Most = 3;
            int told = Most, more = 0;
            while (told < groups.Count && Rank(groups[told]) > 0) told++;
            if (groups.Count <= told) return LastResults;
            for (int i = told; i < groups.Count; i++) more += groups[i].Times;
            var l = LastResults.GetRange(0, told);
            l.Add(Loc.N("won_more", more));
            return l;
        }

        private static void End()
        {
            BigInteger won = GameplayData.RoundEarnedCoinsGet() - _before;
            string r = won > 0 ? Loc.T("spin_won", G.Coins(won)) : won < 0 ? Loc.T("spin_lost", G.Coins(-won)) : LastResults.Count > 0 ? Loc.T("spin_zero") : Loc.T("spin_nothing");
            Say.Event(TextClean.Sentences(new[] { r, Loc.N("spins_left", GameplayData.SpinsLeftGet()) }));
        }

        public static void RoundOver() => Say.Event(Loc.T("round_over", G.Coins(GameplayData.RoundEarnedCoinsGet()), G.Coins(GameplayData.CoinsGet())));
    }
}
