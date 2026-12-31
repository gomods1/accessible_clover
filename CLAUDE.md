# CloverPit Access: instructions for agents

Screen reader mod for **CloverPit** (Panik Arcade). Goal: a blind player starts the game, plays runs to every ending and uses every
screen without sighted help. Read `STATUS.md` first in every session, then `ROADMAP.md`.

Playbook: the game-mod-* skills (game-mod-core first); genre: game-mod-roguelike. Tier: [managed]; navigation tier C: the room is
first person and the **camera has no keyboard binding**, so the mod brings its own navigation (order by meaning, never by position).
Scaffold (Core, Nav, Speech, Help) came from `../slots_and_access`; a fix to those shared files is worth porting there.

## Game and environment (verified 2026-12-26)
- Install: `C:\Program Files (x86)\Steam\steamapps\common\CloverPit`, Steam app 3314790, build 22785177. Unity 6000.2.6f2, Mono, x64. Facepunch.Steamworks, Rewired, I2 Localization, Febucci TextAnimator, TextMeshPro.
- **The game folder holds a real save** (since 2026-12-26). Before any test: `tools/saves.sh test NAME`, afterwards `tools/saves.sh back`. Steam Cloud is off for the game.
- Reference material, never committed: `re/decompiled/`, `re/loc/`, `re/dumps/`, `shots/`.
- Languages (10, `Panik.Translation.LanguagesInOrder`): English, ChineseSimplified, PortugueseBrazil, Japanese, Spanish, Korean, French, German, Russian, Italian.
- `Panik.Master.IsModded()` looks for BepInEx/Harmony assemblies and only shows a turning gear icon. It blocks nothing.
- DLC "Unholy Fusion" (app 4341120): surgery machine, fusion charms, fusion ending; gated by `PlatformAPI.instance.OwnsDlc1_UnholyFusion()`; owned here since 2026-12-26 (`state` in the test tools says `dlc True`). Test commands: `recipes`, `recipe _Fusion_X` (puts the parts in the drawers), `strip`. The machine needs all four drawers; Apocalypse on the table kills, then FusionEndingScript runs after the statistics page.

## Online: what the mod must never do
- At the end of every run `StatsScript` uploads a **Steam leaderboard score**. Debug builds block it (`Patches/DevPatches.cs`), because test runs use
  made-up states. Never test with a build that lets it through, and never remove that patch. The shipped mod does not touch leaderboards.
- Twitch voting is online: the mod leaves it alone.

## How the game works (read in the code)
- `GameplayMaster.GetGamePhase()`: intro (title, run menu), cutscene (dialogues, interest and tickets after a round, debt cleared), preparation (free roam in the room),
  gambling (at the slot machine), terminal, death, endingWithoutDeath, closingGame.
- Room objects are `DiegeticMenuElement`s in `DiegeticMenuController.MainMenu.elements`; at the slot machine it is `SlotMenu`. What an element is: `promptGuideType`, or a `PowerupScript` on it.
  Activation = `element.Select(controller)`. Hover = `IsMouseOver()` by ray from the aim cross; hovering fills the prompt guide text (`PromptGuideScript.text`).
- `ScreenMenuScript` = every small option menu (bet size, charm actions, drawers, run menu, toilet, card difficulty). Input is ignored for 0.5 s after opening, and while a dialogue is open.
- `DialogueScript` = every spoken line of the voice; `dialogueKeys` + `dialogueIndex`; question when `onYes`/`onNo` is set (0.5 s delay).
- Slot machine: 5 columns x 3 lines, `lines[y][x]`; `GetPatternsEnabled()` is the ordered scoring list, final when `OnPatternEvaluationStart` fires first. Repeats are equal neighbours in it.
  666 on the middle line takes the round's coins (from `SuperSixSixSix_GetMinimumDebtIndex` on: all coins); 999 doubles them. Lever sparks = the game boosted the luck of this spin.
- Charms: `PowerupScript.list_EquippedNormal`, `list_EquippedSkeleton`, `array_InDrawer[4]`, `StoreCapsuleScript.storePowerups[4]`. Names and texts: `NameGet`, `DescriptionGet`.
- Texts are full of icon sprites (`<sprite name="CoinSymbolOrange32">`): each sprite name is a word in `Lang/*.txt` (`spr_*`).
- Keyboard: Space select, Backspace back, WASD + arrows; `Controls.ActionButton_PressedGet(player, action)` is the one place every script asks.
- Read past the action layer, blocked by the mod: holding **R** in the room restarts the run (`QuickRestartUiScript`), Ctrl+Tab opens the makers' console (`ConsolePrompt`).
- The main menu may only open while the slot machine is `idle`: opened later, the machine cannot switch itself off and the run hangs.
- Memory pack deal at the ATM: `DeckBoxScript.ItsMemoryCardTime() && RunModifier_DealIsAvailable_Get()`; cancelled once a round of the deadline was played. The card box is in the room from reward kind DrawerKey2 on.
- Good ending and 999: `GameplayData.NineNineNine_IsTime()` (more than 3 special calls, no evil call accepted).
- Interactions that are no `DiegeticMenuElement`: `ScreenColliderController` (clicks on the slot screen, mouse only) and `CameraController.LookUpDown_ScaryRoutine` (looking beyond 65 degrees). Every other input is an element, a screen or a menu.
- Looks that change with progress: `FloppySlotScript` (material), `PhoneScript.material_999`, `WCScript` (gold, clean), `GiantNumberOnTheWall`, `PillarScript`. The mod says what is seen and never what it means.
- Auto-spin exists in the code, but no button starts it. No charm of this version has a terminal price.
- Texts of the charm under a cursor (`Strings.Sanitize`) use `TerminalScript.HoveredPowerupGet()` or `SetTemporaryInspectedPowerup`: set it before reading.
- Saves: `<game folder>/SaveData/` (GameData, SettingsData, _VD), inside the install folder.

## User's rules
- Defaults of the game-mod skills; see `DECISIONS.md` for what the user decided for this mod (local file, not in the public repository: it quotes the user).

## Release
- Public repository: gomods1/accessible_clover. Commit with the GitHub no-reply address set in this clone, never with a private one.
- Steps: `installer/README.md`. The installer's entry is number 22 in `../installer/src/games.rs`.
