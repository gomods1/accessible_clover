# Translating CloverPit Access

The mod speaks through a screen reader to blind players of the game CloverPit (a slot machine in a grim cell: earn coins, pay a debt at the ATM before the
rounds run out, buy lucky charms with clover tickets). Source: `CloverPitAccess/Lang/en.txt`. One file per language, `CloverPitAccess/Lang/<code>.txt`, codes:
de, fr, it, es (Spain), pt-br, ru, zh-hans, ja, ko. UTF-8 without BOM, LF line ends, the same keys in the same order as English, `key = text`.
The files already hold about 46 general lines (nav_, buf_, ui_, set_, help_) that are finished: keep their wording.

- Everything is heard, never seen. Short and natural beats literal. Address the player informally, as the game's own texts do in that language.
- **Use the game's own words.** `re/loc/<code>.tsv` (key, tab, text; English in `en.tsv`) holds the game's official texts; look the English word up in `en.tsv`, then
  the same key in the language. Look up at least: lucky charm, clover ticket, coins, debt, deposit, deadline, round, spin, interest, restock, drawer, terminal, memory card, memory
  pack, toy phone (TOY_PHONE_LABEL), red button, patterns, symbols, symbols multiplier, patterns multiplier, jackpot, luck, surgery machine, throw away, the
  symbols (lemon, cherry, clover, bell, diamond, treasure = the `coins` symbol, seven: see POWERUP_DESCR_BOARDGAME_C_* and ABILITY_DESCR_CHANCES_*), and the symbol
  modifiers `mod_*` (see POWERUP_EXPLANATION_SYMBOL_MODIFIER_*: Token, Ticket, Golden, Repetition, Battery, Chain, Revenge, Rising/multiplier, Investor/interest, Copy).
  "Zig" and "Zag" in `shape_triangle*` are the game's short names SLOT_COMBO_TEXT_SHORT_PYRAMID and ..._PYRAMID_REVERSED.
- Symbol names `sym_*` are single words in the singular, small first letter (German nouns capital).
- Placeholders `{0}`, `{1}`, `{2}`, `{3}` stay, each exactly as often as in English; their order may change. `\n` (backslash n) stays, as often as in English.
- `{0}` is often a finished amount such as "5 coins" or a name of unknown gender and number. Word the line so that nothing has to agree with it ("Deposit 5 coins" may
  become "Deposit: 5 coins"). Languages with cases: put amounts where the nominative or an uninflected form is right.
- Units: `u_coins` follows a number ("5 coins"). Keys ending in `_1` are used for exactly 1. **Russian also needs `_few`** (2, 3, 4, 22...; "2 монеты"), and there the key without
  ending is the form for 5 and more ("5 монет"); write `u_coins_1`, `u_coins_few`, `u_coins` and so on for every key that has a `_1` in English. In Russian `_1` is also
  used for 21, 31...: use `{0}` in those lines instead of a written-out "1". In languages without a plural, give `_1` the same text.
- Lines with a small first letter are parts that get joined with commas; keep them small. The mod adds full stops between sentences where a line has none.
- Key names as screen readers in that language say them (Enter, Escape, Tab, Space, Backspace, arrows, Ctrl). F1, F2 and the letters M, D, R, B never change.
- Descriptions (`look_room*`, `title_look`, `egg_*`, `outside_*`, `credits_sky`, `fusion_look`, `death*`, `knock`, `pack_closed`, `sparks`) are audio description: present tense,
  calm, vivid, only what is said in English. No additions.
- Company and product names (Panik Arcade, Future Friends Games, CloverPit) stay. `CloverPit Access` is the mod's name.

Check: `python tools/check_lang.py` must show 0 missing and 0 placeholder mismatches for the language, and nothing under "still English" that is not truly the same word.
