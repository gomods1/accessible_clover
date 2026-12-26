using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CloverPitAccess.Core;

namespace CloverPitAccess.Speech
{
    /// <summary>
    /// The game writes its facts with pictures inside the text (a coin, a clover ticket, a lemon, the bars of a battery). Mostly the picture
    /// follows the word it stands for ("your coins [coin]"), so it is spoken only where it says something: next to a number, or where no
    /// word before it names the same thing.
    /// </summary>
    internal static class Icons
    {
        private const char Open = '\uE000', Close = '\uE001';
        private static readonly Regex Sprite = new Regex("<sprite(?: name)?=\"?([^\">]+)\"?[^>]*>", RegexOptions.IgnoreCase);
        private static readonly Regex Battery = new Regex("\uE000BS_Init(?:Red)?\uE001((?:\uE000BS_(?:Charge|Empty)\\w*\uE001)*)\uE000BS_End(?:Red)?\uE001(?:\uE000(?:Charge|BatteryRecharging)\uE001)?");

        private static readonly Dictionary<string, string> Units = new Dictionary<string, string>
        {
            { "CoinSymbolOrange32", "u_coins" }, { "CoinSymbolOrange64", "u_coins" }, { "CoinSymbolWhite32", "u_coins" }, { "CoinSymbolWhite64", "u_coins" },
            { "Coin32", "u_coins" }, { "CoinWhite32", "u_coins" }, { "Coin64", "u_coins" }, { "CloverTicket", "u_tickets" }, { "CloverTicketSaturated", "u_tickets" },
            { "SpinSymbol32", "u_spins" }, { "Charge", "u_charges" }, { "CardSymb_Victory", "u_victories" }, { "CardSymb_Copies", "u_copies" },
        };
        private static readonly Dictionary<string, SymbolScript.Kind> Symbols = new Dictionary<string, SymbolScript.Kind>
        {
            { "S_Lemon", SymbolScript.Kind.lemon }, { "S_Cherry", SymbolScript.Kind.cherry }, { "S_Clover", SymbolScript.Kind.clover }, { "S_Bell", SymbolScript.Kind.bell },
            { "S_Diamond", SymbolScript.Kind.diamond }, { "S_Coins", SymbolScript.Kind.coins }, { "S_Seven", SymbolScript.Kind.seven },
        };
        private static readonly Dictionary<string, PatternScript.Kind> Patterns = new Dictionary<string, PatternScript.Kind>
        {
            { "Pt2H", PatternScript.Kind.horizontal2 }, { "Pt3H", PatternScript.Kind.horizontal3 }, { "Pt4H", PatternScript.Kind.horizontal4 }, { "Pt5H", PatternScript.Kind.horizontal5 },
            { "Pt2V", PatternScript.Kind.vertical2 }, { "Pt3V", PatternScript.Kind.vertical3 }, { "Pt2D", PatternScript.Kind.diagonal2 }, { "Pt3D", PatternScript.Kind.diagonal3 },
            { "PtP", PatternScript.Kind.pyramid }, { "PtPU", PatternScript.Kind.pyramidInverted }, { "PtT", PatternScript.Kind.triangle }, { "PtTU", PatternScript.Kind.triangleInverted },
            { "PtSnkUpDown", PatternScript.Kind.snakeUpDown }, { "PtSnkDownUp", PatternScript.Kind.snakeDownUp }, { "PtEye", PatternScript.Kind.eye }, { "PtJ", PatternScript.Kind.jackpot },
        };
        private static readonly Dictionary<string, string> Mods = new Dictionary<string, string>
        {
            { "ModInstantReward", "mod_instantReward" }, { "ModTicket", "mod_cloverTicket" }, { "ModGold", "mod_golden" }, { "ModRepetition", "mod_repetition" }, { "ModBattery", "mod_battery" },
            { "ModChain", "mod_chain" }, { "ModRevenge", "mod_Revenge" }, { "ModMult", "mod_SMult" }, { "ModInt", "mod_Interest" }, { "ModCopy", "mod_Copy" },
        };

        /// <summary>Puts every picture into a mark that the removal of markup leaves alone.</summary>
        public static string Mark(string s) => Sprite.Replace(s, m => Open + m.Groups[1].Value.Trim() + Close);

        public static string Resolve(string s)
        {
            if (s.IndexOf(Open) < 0) return s;
            s = Battery.Replace(s, m =>
            {
                int full = Regex.Matches(m.Groups[1].Value, "BS_Charge").Count, all = Regex.Matches(m.Groups[1].Value, "BS_").Count;
                return " " + Loc.T(full == all ? "charge_full" : "charge_part", full, all) + " ";
            });
            var sb = new StringBuilder();
            int i = 0;
            while (i < s.Length)
            {
                if (s[i] != Open) { sb.Append(s[i++]); continue; }
                int end = s.IndexOf(Close, i);
                if (end < 0) break;
                string name = s.Substring(i + 1, end - i - 1);
                i = end + 1;
                string rest = s.Substring(i);
                string w = Word(name, sb, rest, out int eaten);
                i += eaten;
                if (string.IsNullOrEmpty(w)) continue;
                if (sb.Length > 0 && !char.IsWhiteSpace(sb[sb.Length - 1]) && "([".IndexOf(sb[sb.Length - 1]) < 0) sb.Append(EndsWithIconWord(sb) ? ", " : " ");
                sb.Append(w);
                _lastEnd = sb.Length;
                if (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == Open)) sb.Append(s[i] == Open ? "" : " ");
            }
            _lastEnd = -1;
            return sb.ToString();
        }

        private static int _lastEnd = -1;
        private static bool EndsWithIconWord(StringBuilder sb) => _lastEnd == sb.Length;

        private static readonly Regex NumberBefore = new Regex("(\\d[\\d.,']*)\\s*([KMBT]|e\\+?\\d+)?\\s*$");
        private static readonly Regex NumberAfter = new Regex("^\\s*([+\\-xX]?\\s?\\d[\\d.,]*%?)");

        private static string Word(string name, StringBuilder before, string after, out int eaten)
        {
            eaten = 0;
            string b = Tail(before);
            if (Units.TryGetValue(name, out string key))
            {
                if (Noun(key) is string noun) return EastAsianUnit(key, noun, b, after);
                var m = NumberBefore.Match(b);
                if (m.Success) return Unit(key, m.Groups[1].Value, m.Groups[2].Success);
                m = NumberAfter.Match(after);
                if (m.Success) { eaten = m.Length; return m.Groups[1].Value.Replace(" ", "") + " " + Unit(key, m.Groups[1].Value.TrimStart('+', '-', 'x', 'X'), false); }
                return EndsInWord(b) || Follows(after, Loc.T(key)) ? null : Loc.T(key);
            }
            if (Symbols.TryGetValue(name, out var k)) { string w = Game.G.Symbol(k); return (k == SymbolScript.Kind.seven && b.TrimEnd().EndsWith("7")) || Names(b, w) || Follows(after, w) ? null : w; }
            if (Patterns.TryGetValue(name, out var p)) { string w = Game.G.Pattern(p); return Names(b, w) || Follows(after, w) ? null : w; }
            if (Mods.TryGetValue(name, out string mod))
            {
                string w = Loc.T(mod);
                if (Noun("u_coins") == null) return EndsInWord(b) ? null : w;
                return Near(b.Length > 12 ? b.Substring(b.Length - 12) : b, w) || Near(after.Length > 12 ? after.Substring(0, 12) : after, w) ? null : w;
            }
            if (name.StartsWith("Rarity_")) return Panik.Translation.Get("RARITY_POSTER_LEVEL_" + Math.Max(0, Array.IndexOf(new[] { "Rarity_Mild", "Rarity_Spicy", "Rarity_Hot", "Rarity_Hell" }, name)));
            switch (name)
            {
                case "Infinite": return Loc.T("spr_infinite");
                case "RedLock": return Loc.T("spr_locked");
                case "MemoryCard": return EndsInWord(b) ? null : Loc.T("spr_card");
                case "SkullSymbolOrange64":
                    string hard = Game.Card.HardWord();
                    return hard.Length == 0 || Fold(b).Contains(Fold(hard).Substring(0, Math.Min(4, Fold(hard).Length))) ? null : ", " + hard;
                case "FusionSymb": return Loc.T("spr_fusion");
                case "Dice": return EndsInWord(b) ? null : Loc.T("spr_chance");
            }
            return null;  // decoration, and pictures of keys
        }

        /// <summary>
        /// The bare noun of a unit in the languages without spaces or with counters. There the picture stands behind a counter ("1\u5f20 [ticket]"), before
        /// the noun ("[coin] \ucf54\uc778") or before number and counter ("[ticket] 1\uc7a5"), so letters around it do not mean that it was named.
        /// </summary>
        private static string Noun(string key)
        {
            int l = Array.IndexOf(new[] { "zh-hans", "ja", "ko" }, Loc.LangCode);
            if (l < 0) return null;
            switch (key)
            {
                case "u_coins": return new[] { "\u91d1\u5e01", "\u30b3\u30a4\u30f3", "\ucf54\uc778" }[l];
                case "u_tickets": return new[] { "\u793c\u5238", "\u30c1\u30b1\u30c3\u30c8", "\ud2f0\ucf13" }[l];
                case "u_charges": return new[] { "\u5145\u80fd", "\u30c1\u30e3\u30fc\u30b8", "\ucda9\uc804" }[l];
                default: return Loc.T(key);
            }
        }

        private static string EastAsianUnit(string key, string noun, string before, string after)
        {
            string b = before.TrimEnd(), a = after.TrimStart();
            if (b.EndsWith(noun)) return null;
            // "[ticket] clover ticket": the noun may have one word in front of it.
            int at = a.IndexOf(noun, StringComparison.Ordinal);
            if (at >= 0 && at <= 5 && a.Substring(0, at).IndexOfAny("0123456789.,:()\uff08\uff09\u3002\uff0c".ToCharArray()) < 0) return null;
            var m = NumberBefore.Match(before);
            return m.Success ? Unit(key, m.Groups[1].Value, m.Groups[2].Success) : noun;
        }

        private static bool Near(string text, string word) => word.Length > 0 && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>The word right after the picture is its name.</summary>
        private static bool Follows(string after, string name)
        {
            string a = Fold(after.TrimStart()); name = Fold(name);
            int n = name.Length > 4 ? 4 : name.Length;
            return n > 0 && a.StartsWith(name.Substring(0, n));
        }

        private static string Tail(StringBuilder sb) => sb.Length <= 60 ? sb.ToString() : sb.ToString(sb.Length - 60, 60);

        private static string Unit(string key, string number, bool scaled)
        {
            string digits = Regex.Replace(number, "[^\\d]", "");
            return Loc.T(!scaled && number.IndexOf('.') < 0 && long.TryParse(digits, out long n) ? Loc.Form(key, n) : key);
        }

        private const string Quotes = "\"\u00ab\u00bb\u201c\u201d\u201e\u2018\u2019\u201a";
        private static bool EndsInWord(string b) { b = b.TrimEnd().TrimEnd(Quotes.ToCharArray()).TrimEnd(); return b.Length > 0 && char.IsLetter(b[b.Length - 1]); }

        /// <summary>The word before already is this name, in any form of it ("Lemons" before the picture of a lemon).</summary>
        private static bool Names(string before, string name)
        {
            before = Fold(before.TrimEnd().TrimEnd(Quotes.ToCharArray()).TrimEnd()); name = Fold(name);
            if (before.Length == 0 || name.Length == 0) return false;
            if (before.EndsWith(name)) return true;
            string last = before.Substring(before.LastIndexOfAny((" (\n'" + Quotes).ToCharArray()) + 1);
            int n = name.Length == 5 ? 3 : Math.Min(4, name.Length - 1);  // "limoes" before "limao"
            return n >= 2 && last.Length >= n && last.StartsWith(name.Substring(0, n));
        }

        private static string Fold(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s.ToLowerInvariant().Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }
    }
}
