# Status

## Current state (2026-12-26, session 1)
- Version 0.1.0, released on 2026-12-26: https://github.com/gomods1/accessible_clover/releases/tag/v0.1.0 (zip and installer). Game build 22785177 (1.4.11), BepInEx 5.4.23.5, Prism 0.18.4. The game had no loader and no save before.
- Every screen of the base game was driven through the test channel (SCREENS.md): first start, tutorial, rounds, store, charms, drawers, phone, terminal, cards, packs, seeds, death,
  both endings, credits. One round was played fairly from a fresh start.
- The add-on "Unholy Fusion" is owned since the evening of 2026-12-26 and was played through: unlocking, recipes, five surgeries, full table, Sacrifice and Limbo on the red button, modifiers on the reels, Apocalypse, its ending, the run after it.
- Independently reviewed; ten findings fixed, all but the add-on one replayed in the game (REVIEWS.md).
- All ten languages complete (`tools/check_lang.py`), texts scanned in the game (`tools/scan.py`).
- All input in the tests was injected inside the mod. A first session of ordinary play on the evening of 2026-12-26 left no error in the log. **A gamepad has not been tried.**

- **In the game folder now: the Release build**, installed from `dist/CloverPitAccess-v0.1.0.zip` (`pwsh package.ps1`), started once to its first screen. No save, no test files, window settings reset: the user's first start is fresh.
- Scores only go to Steam when a run ends (StatsScript, QuickRestartUiScript), so starting a Release build to its first screen is safe; playing runs with it in tests is not.
- Test saves: `../clover-saves/` lib_all_unlocked, lib_fair_start, lib_session1_end.

## Not verified
- Gamepad, a whole fair run, how the amount of speech feels at the user's rate.
- Of the add-on: a banned fusion at the surgery machine, and the call "Alexithymia" (an evil charm for all coins; its text is checked).
- The mouse setting.
- Rows of the leaderboards (they only showed "Syncing" in the tests).

## Testing
- `tools/start.sh` builds Debug and starts the game behind the other windows. `tools/t.sh "cmd" ...` drives it (commands: `Core/Dev.cs`). `tools/round.sh` plays one round, `tools/ending.sh [good]` goes to an ending.
- `goto SCREEN` presses on to a screen. On a first start the game asks about importing a demo's data: the answer in tests is "No" ("Yes" asks again for ever, there is no demo here).
- Never press Enter on "Twitch Mode" in tests: it asks Twitch for a login.
- Test saves: `../clover-saves/`. `tools/saves.sh test` before testing, `tools/saves.sh back` after. Afterwards also remove `steam_appid.txt` from the game folder and leave a **Release** build there.

## Next steps
1. The user's first impressions with real keys; the questions in DECISIONS.md.
2. Gamepad.
3. Reports from players (issues of the repository). A new release: `installer/README.md`.
