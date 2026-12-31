# Hook targets (verified on build 22785177, game version 1.4.11)

Installed by name through `PatchRegistry.TryPatch`; a missing target is logged and switches off one feature. "Pre" and "post" are Harmony prefix and postfix.

| Target | Hook | For |
|---|---|---|
| Panik.Controls.ActionButton_PressedGet / ActionButton_HoldGet / ActionAxis_GetValue (PlayerExt, InputAction, bool) | pre | the gate: the game hears only what the mod presses (`GameInput.Press`) |
| Panik.Controls.MouseButton_PressedGet / MouseButton_HoldGet (PlayerExt, MouseElement) | pre | no mouse while the mod drives |
| Panik.Controls.KeyboardButton_PressedGet / KeyboardButton_HoldGet (PlayerExt, KeyboardElement) | pre | **holding R in the room restarts the run** (QuickRestartUiScript); R is a reading key here |
| ConsolePrompt.Update | pre | the makers' console must not open on Ctrl+Tab |
| Panik.VirtualCursors.IsCursorVisible(int, bool) | pre | no cursor: every screen of the game then takes its keyboard path |
| DiegeticMenuElement.IsMouseOver | pre | the aim cross is on the thing the mod's focus is on: outline, prompt and hover sound follow |
| ScreenColliderController.Update | pre+post | a tap on the slot machine's glass; the game takes it from the mouse only |
| ScreenColliderController.IsMouseOver | pre | the same: over the glass only while that tap is handed on |
| DialogueScript.NextDialogue | post | every line of the voice |
| PowerupTriggerAnimController._AnimationPlay | pre+post | charms: triggered, new, thrown away, recharged, run out; memory cards |
| MemoScript.SetMessage | post | rounds left |
| GameplayMaster.OnDeathCountdown_Tick, DieTry | post | countdown and fall |
| GameplayData.CloverTicketsAdd | post | tickets that come by themselves |
| SlotMachineScript.Spin | pre | a spin starts |
| SlotMachineScript.EffectPlay_LeverSparks, Set_NoMoreSpins | post | lucky spin, end of the round |
| RewardBoxScript.Pick, DrawersScript.Unlock | post | keys |
| Panik.PlatformAPI.Leaderboards_PlayerHighcoreSet_Try, LeaderboardsSync | pre | **Debug builds only: no test result may reach the Steam leaderboards** |

Events of the game (no patch): `SlotMachineScript.OnPatternEvaluationStart`, `OnScoreEvaluationEnd`, `OnSpinEnd` (Game/Spin.cs, joined again for every new scene).
