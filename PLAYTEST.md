# Playtests

All sessions: keys injected inside the mod (`tools/t.sh`), Debug build, spoken lines read from the log. Nobody has played with real keys yet.

## 2026-12-26, session 1
- **Fresh save, no cheats**: language, demo question, warning, films, title, intro with tutorial, two charms bought, first round of nine spins (reels checked against the wins), interest, ticket, deposits.
- **With test commands**: debts paid, deadline bonus, memory pack with three cards, card choice and difficulty, drawers, reward box, toilet, magazine, phone (normal, evil, rerolls, hanging up), toy phone, terminal,
  seeded run, natural death and forced death, statistics, both endings with the walk outside and the credits, 666, 999 (doubled 200 coins), jackpots, red button, mod settings.
- **Languages**: all 220 charm, call and card texts in each of the ten languages scanned (`tools/scan.py`): no markup left, no name said twice. Room lines heard in all ten.

## 2026-12-26, session 2: the add-on "Unholy Fusion"
- Found by hearing and seeing it for the first time, all fixed and replayed: every unknown fusion was just "Unknown" (now with its parts); secret parts were unspeakable question marks; the focus did not start on what can be made;
  silence during the surgery; the machine in the cell was not described; the ending's description missed the window that shows the cell from above; "Surgery charm:" at every trigger; Rising and Investor were called
  multiplier and interest; "Null", "Multiplierx2", "-Münzen", "Base price: 0 tickets".
- Texts of its 41 charms and 8 cards and calls scanned in ten languages.
- With a full table even Apocalypse goes into a drawer; the ending comes once it is put on the table (the game's rule).

## 2026-12-26, session 2: the user's answers
- Spins tell the three best outcomes and "and N more": heard with one win, three, five or more, a jackpot and 999. French with "vous": spin, round end, room, help heard.

## 2026-12-31, session 3: everything that unlocks
By the mod's keys, the unlock or its counter seen each time: both uses of the toilet, fewer spins, buying (peppers, pictures, horseshoe), throwing away, more room for charms, 30 restocks, rerolls and picks on the phone, hanging up
until the deadline, skipped rounds, red button, a piece in a drawer opened and put on, all memory cards, a surgery, a secret charm from a call, both endings and what the next run brings, foil and holographic cards. New: a tap on the
machine's screen (counted by the game exactly as clicks are, the lever stays still), looking up and down (the game answers by itself), the disk and the phone through a whole run.
Not played for: what comes by spinning alone (jackpots, modified symbols, 666 and so on); it needs nothing but the lever, and its code has no other condition.

## 2026-12-31, session 4: gamepad
Virtual gamepad (`pad` commands, `Core/DevPad.cs`: Rewired gets it from XInput inside the game, so the whole way of a real one is tested). A player reported that the review buffers could not be reached.
- 1.0.0: left trigger with the D-pad did reach them, but only the README said so. Now the right stick does it too, and help (View) begins with the gamepad's buttons; the first line of the game names the help button when a gamepad is there.
- Right stick: details of a charm to the end and back to its name, other lists, in the cell, the terminal and while the reels turn. A long hold, a crooked push: one step. A half push: nothing.
- Found and fixed: in the menu and the long lists X, Y and the right trigger were letters to search for, so Y put the focus on "Restart". They now say coins, reels and debt everywhere. B did not close help.
- A round with the gamepad only: number of spins, lever, results. The new texts heard in all ten languages.

## Not reached
- A banned fusion, the call "Alexithymia". Leaderboard rows. A gamepad from PlayStation or Nintendo (their button names in help). The mouse setting. Twitch votes (left out on purpose).
- Buying at the terminal: the game has the feature, but no charm of this version has a price there.
