# CloverPit Access

A screen reader mod for **CloverPit** by Panik Arcade. The whole game by keyboard and speech: the cell and everything in it, the slot machine, the store, the phone,
the terminal, memory cards, the endings, and the add-on "Unholy Fusion" with its surgery machine. It also describes what is only seen. It speaks through your screen reader (NVDA, JAWS and others) or, without one, through the
Windows voices, in every language of the game: English, Italian, French, German, Spanish, Brazilian Portuguese, Russian, Simplified Chinese, Japanese and Korean.

## Install

1. Close the game.
2. Download `CloverPitAccessibilityInstaller.exe` from the [latest release](https://github.com/gomods1/accessible_clover/releases/latest) and run it.
   It finds the game through Steam, installs the mod and updates it later. It works with a screen reader.
3. Start the game from Steam as always. After a few seconds you hear "CloverPit Access", the version and "loaded".

Without the installer: unpack the zip of the same release into the game folder, the one that holds `CloverPit.exe`. In Steam: Manage, Browse local files.

To remove the mod, run the installer again and choose Uninstall, or delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and the folder `BepInEx` from the game folder.
Your saves do not depend on the mod. If you have other BepInEx mods, delete only `BepInEx\plugins\CloverPitAccess`: they need the rest.
The game shows a small turning gear in a corner while any mod is installed. That is all it does about it.

## Keys

Everywhere:

- Tab and Shift+Tab: next and previous section. Up and Down: items. Left and Right: change a value, otherwise like Up and Down. Home and End.
- Enter: activate. Backspace or Escape: back.
- Ctrl+Up: more about the focused thing, line by line; Ctrl+Down goes back. Ctrl+Left and Ctrl+Right: other lists (events, story, status, reels, symbols, patterns).
- F1: help for the current screen. F2: repeat the last line.
- M: your coins and tickets. D: the debt and the rounds left. R: the reels. In the menu and in long lists (terminal, card collection) letters jump to an item instead.

In the cell the sections are: slot machine, ATM and phone; the store; your lucky charms; the drawers; other things (reward box, door, terminal, toilet...); the two posters;
the menu. Escape opens the menu.

At the slot machine: Space pulls the lever from anywhere. B presses the red button. Escape opens the menu.

On a gamepad:

- D-pad or left stick: move. A: activate. B: back. Shoulder buttons: previous and next section.
- Right stick up: more about the focused thing, line by line; down goes back. Right stick left and right: the other lists. One push is one step. The left trigger held with the D-pad does the same.
- X: your coins and tickets. Y: the reels. Right trigger: the debt and the rounds left.
- Start: the menu. View: help, which begins with these buttons when you play with the gamepad.

## Good to know

- After a spin you hear the three best wins, how many more there were, then the sum and the spins left. The reels section keeps the whole list. If you want all fifteen symbols every time, switch that on in the settings.
- "Sparks fly from the lever" means what it means on screen: the machine is in a good mood for this spin.
- The mod's settings are in the game's menu, under Settings, "Accessibility settings": descriptions, hints, braille, language, reading of reels and charms, the mouse.
- The mouse does nothing while the mod is active, so that touching it never takes the game away from you. A sighted helper can have it back in the settings.
- The game restarts a run when R is held in the cell. The mod switches that off, because R reads the reels; "Restart" is in the menu.
- The mod only reads and presses what the game offers. It does not change the rules, the odds or the speed. Scores go to the leaderboards as they do without the mod.
- Chat votes on Twitch are not covered. The add-on "Unholy Fusion" is covered.
- At the surgery machine a charm you have never made is called "Unknown" with the parts it needs, and what you can make now comes first. The parts must lie in drawers.
- Something is wrong? The files `CloverPitAccess-speech.log` in `BepInEx\plugins\CloverPitAccess` and `LogOutput.log` in `BepInEx` show what happened.

## Thanks

Speech: [Prism](https://github.com/ethindp/prism). Loader: [BepInEx](https://github.com/BepInEx/BepInEx). CloverPit is by Panik Arcade; this mod is not affiliated with its makers.
