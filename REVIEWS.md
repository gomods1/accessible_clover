# Independent reviews

## 2026-12-26: whole mod, by an agent that did not build it (code against the decompiled game, nothing run)
Every finding was checked in the code. "Replayed" = fixed and then seen working in the running game.

| # | Finding | State |
|---|---|---|
| 1 | Escape right after the last spin opened the menu while the machine switched off: the run hung for good | fixed, replayed (five Escapes in that moment) |
| 2 | "Delete Data": the second question did not say its answers and an extra Enter erased the save | fixed, replayed; both questions start on "No" |
| 3 | Terminal: details computed with the previous charm's charges | fixed, replayed (Ancient Coin) |
| 4 | Phone: a paid reroll was silent when the caller used the same words | fixed; five rerolls replayed, none happened to repeat the words |
| 5 | Two-line questions swallowed the first Enter | fixed, replayed (memory pack) |
| 6 | M, D and R blocked letter search in menus and lists | fixed, replayed (main menu) |
| 7 | Start label ignored extra spins | fixed, replayed (9 spins with Cat Treats) |
| 8 | Red button: activated charms not told | fixed, replayed (Ancient Coin, "active, 1 spin") |
| 9 | Hard mode never spoken | fixed, replayed (card box, statistics) |
| 10 | Phone: Enter lost in the first half second | fixed, replayed |
| 10b | Surgery machine: banned charm only gives the error sound | fixed in code, **not replayed** (no fusion was banned in the tests) |

Found by the translators and replayed: icon names said twice after quotes and plurals, counters without noun in Chinese, "0" said as "1" in French, "runs out" for a charm that only weakens.
