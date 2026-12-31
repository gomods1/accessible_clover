#if DEV
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using CloverPitAccess.Nav;
using Panik;
using UnityEngine;

namespace CloverPitAccess.Core
{
    /// <summary>
    /// Development builds only: tools/dev.py writes dev-cmd.txt, the mod runs its lines in order (one per frame) and writes dev-done.txt with the
    /// first line's id when the last one has finished. Works without window focus. Commands:
    /// key ctrl+up | pad plug | pad rsup [MS], pad lt+up (virtual gamepad, Core/DevPad.cs) | pad list | deal [0] (0 stops the ATM's ticking button) | wait MS | screen ID [SECONDS] | until idle|spun|room [SECONDS] | focus ID-PREFIX | state | elements | dump NAME | shot NAME | speed N | lang N |
    /// coins N | tickets N | spins N | rounds N | debt INDEX | deposit N | luck N | give CHARM | store CHARM | drawer CHARM | unlock CHARM/all | drawers N | force SYMBOL (next spin all luck) | 666 | sparks |
    /// phase | wins N (door opened N times) | cards (one of each) | win (deadline reward now) | key door | call normal/evil/good | die | reset | tutorial 0/1 | egg N KIND |
    /// where | look X Y | stand X Z | sounds | steps (counters behind the unlocks) | has CHARM... | relock CHARM... | ignored N (evil calls let pass) | goodends N | decor N | cardwin CARD [hard] | toilet gold/clean | repeat N COMMAND
    /// </summary>
    internal static class Dev
    {
        private static readonly Queue<string> Queue = new Queue<string>();
        private static string _id, _screen, _until;
        private static float _end, _focusEnd, _speed = 1f, _bootAt;

        private static string At(string f) => Path.Combine(Plugin.Dir, f);

        public static void Tick()
        {
            Application.runInBackground = true;
            // The game takes the whole display by itself; a test must not.
            if (Screen.fullScreen) Screen.SetResolution(1280, 720, false);
            Keys.Injected.Clear();
            DevPad.Tick();
            if (_speed != 1f && Time.timeScale == 1f) Time.timeScale = _speed;
            // Tests do not sit through the company films; the file "slowboot" beside the mod keeps them.
            if (IntroScript.instance != null && !IntroScript.instance.popupAnswerPrompt_Yes.enabled && Time.unscaledTime > _bootAt && !File.Exists(At("slowboot"))) { _bootAt = Time.unscaledTime + 0.4f; Patches.GameInput.Press(Controls.InputAction.menuSelect); }
            if (_id == null) Load();
            if (_id == null) return;
            if (_screen != null)
            {
                if (ScreenRouter.Active?.Id == _screen) { _screen = null; _end = 0f; }
                else if (Time.unscaledTime < _end) return;
                else { Log.Speech("dev", "TIMEOUT waiting for screen " + _screen + ", now " + (ScreenRouter.Active?.Id ?? "none")); _screen = null; Queue.Clear(); }
            }
            if (_until != null)
            {
                if (Until(_until)) { _until = null; _end = 0f; }
                else if (Time.unscaledTime < _end) return;
                else { Log.Speech("dev", "TIMEOUT until " + _until + "; " + State()); _until = null; Queue.Clear(); }
            }
            if (Time.unscaledTime < _end) return;
            if (Queue.Count == 0) { File.WriteAllText(At("dev-done.txt"), _id); _id = null; return; }
            string line = Queue.Dequeue();
            try { Run(line); }
            catch (Exception ex) { Log.Speech("dev", "FAILED " + line + ": " + (ex.InnerException ?? ex).Message); Log.Error("dev " + line + ": " + ex); }
        }

        private static bool Until(string u)
        {
            switch (u)
            {
                case "idle": return SlotMachineScript.StateGet() == SlotMachineScript.State.idle;
                case "spun": return SlotMachineScript.StateGet() != SlotMachineScript.State.spinning;
                case "game": return Game.G.InGame && Game.G.Phase != GameplayMaster.GamePhase.intro;
                default: return false;
            }
        }

        private static void Load()
        {
            string p = At("dev-cmd.txt");
            if (!File.Exists(p)) return;
            string[] lines;
            try { lines = File.ReadAllLines(p); File.Delete(p); } catch (IOException) { return; }
            if (lines.Length == 0) return;
            _id = lines[0];
            for (int i = 1; i < lines.Length; i++) if (lines[i].Trim().Length > 0) Queue.Enqueue(lines[i].Trim());
        }

        private static float Num(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        private static PowerupScript.Identifier Ch(string n) => (PowerupScript.Identifier)Enum.Parse(typeof(PowerupScript.Identifier), Enum.GetNames(typeof(PowerupScript.Identifier)).First(x => x.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0));

        private static void Run(string line)
        {
            string[] a = line.Split(' ');
            switch (a[0])
            {
                case "key":
                    foreach (var n in a[1].Split('+')) Keys.Injected.Add(Code(n));
                    Log.Speech("key", a[1]);
                    _end = Time.unscaledTime + 0.06f;
                    break;
                case "pad":
                    // pad plug | pad rsup [MS] | pad lt+up [MS] | pad list: the virtual gamepad (Core/DevPad.cs); pressed, then let go.
                    if (a[1] == "plug") { DevPad.Plug(); break; }
                    if (a[1] == "list") { var rp = Controls.GetPlayerByIndex(0).rePlayer.controllers; Log.Speech("dev", rp.joystickCount + " gamepads: " + string.Join(", ", rp.Joysticks.Select(j => j.name + " / " + j.hardwareName).ToArray())); break; }
                    DevPad.Hold(a[1]);
                    if (a[1] == "-") { _end = Time.unscaledTime + 0.1f; break; }
                    Log.Speech("pad", a[1]);
                    _end = Time.unscaledTime + (a.Length > 2 ? float.Parse(a[2]) / 1000f : 0.1f);
                    { var rest = Queue.ToArray(); Queue.Clear(); Queue.Enqueue("pad -"); foreach (var r in rest) Queue.Enqueue(r); }
                    break;
                case "wait": _end = Time.unscaledTime + float.Parse(a[1]) / 1000f; break;
                case "screen": _screen = a[1]; _end = Time.unscaledTime + (a.Length > 2 ? float.Parse(a[2]) : 15f); break;
                case "until": _until = a[1]; _end = Time.unscaledTime + (a.Length > 2 ? float.Parse(a[2]) : 20f); break;
                case "focus":
                    if (_focusEnd == 0f) _focusEnd = Time.unscaledTime + 3f;
                    if (ScreenRouter.Active != null && ScreenRouter.Active.Nav.FocusPrefix(line.Substring(6))) { _focusEnd = 0f; break; }
                    if (Time.unscaledTime > _focusEnd) { _focusEnd = 0f; Log.Speech("dev", "no item " + a[1]); break; }
                    { var rest = Queue.ToArray(); Queue.Clear(); Queue.Enqueue(line); foreach (var r in rest) Queue.Enqueue(r); }
                    break;
                case "goto":
                {
                    // Presses on through titles, menus (their first choice) and dialogues until this screen is there.
                    string id = ScreenRouter.Active?.Id;
                    if (_focusEnd == 0f) _focusEnd = Time.unscaledTime + 9f;
                    if (id == a[1] || Time.unscaledTime > _focusEnd) { if (id != a[1]) Log.Speech("dev", "goto " + a[1] + " failed; " + State()); _focusEnd = 0f; break; }
                    // The first start asks about importing a demo's data: "Yes" fails here, there is no demo. So the answer is "No".
                    if (id == "boot" && IntroScript.instance != null && IntroScript.instance.popupAnswerPrompt_Yes.enabled) { ScreenRouter.Active.Nav.FocusId("no"); ScreenRouter.Active.Nav.ActivateCurrent(); }
                    else if (id != "slot" && id != "room") Keys.Injected.Add(KeyCode.Return);
                    _end = Time.unscaledTime + 0.3f;
                    { var rest = Queue.ToArray(); Queue.Clear(); Queue.Enqueue(line); foreach (var r in rest) Queue.Enqueue(r); }
                    break;
                }
                case "state": Log.Speech("dev", State()); break;
                case "elements": foreach (var m in DiegeticMenuController.all) foreach (var e in m.elements) if (e != null) Log.Speech("dev", m.name + " | " + e.name + " | " + e.promptGuideType + " | " + (Game.G.Usable(e) ? "usable" : "off") + " | " + e.transform.position); break;
                case "dump": File.WriteAllText(At("dump_" + a[1] + ".txt"), Texts(), Encoding.UTF8); break;
                case "shot": ScreenCapture.CaptureScreenshot(At("shot_" + a[1] + ".png")); _end = Time.unscaledTime + 0.4f; break;
                case "speed": _speed = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); Time.timeScale = _speed; break;
                case "lang": Translation.LanguageSet((Translation.Language)Enum.Parse(typeof(Translation.Language), a[1])); break;
                case "coins": GameplayData.CoinsSet(BigInteger.Parse(a[1])); break;
                case "tickets": GameplayData.CloverTicketsSet(long.Parse(a[1])); break;
                case "spins": GameplayData.SpinsLeftSet(int.Parse(a[1])); break;
                case "rounds": GameplayData.DeadlineRoundsIncrement_Manual(int.Parse(a[1])); break;
                case "debt": GameplayData.DebtIndexSet(int.Parse(a[1])); break;
                case "deposit": GameplayData.DepositSet(BigInteger.Parse(a[1])); break;
                case "luck": SlotMachineScript.instance.ForceNextLuck_Set(int.Parse(a[1])); break;
                case "give": PowerupScript.Equip(Ch(a[1]), false, false); PowerupScript.RefreshPlacementAll(); break;
                case "drawer": PowerupScript.PutInDrawer(Ch(a[1]), false); PowerupScript.RefreshPlacementAll(); break;
                case "store": StoreCapsuleScript.storePowerups[int.Parse(a[2])] = PowerupScript.GetPowerup_Quick(Ch(a[1])); StoreCapsuleScript.RefreshCostTextAll(); PowerupScript.RefreshPlacementAll(); break;
                case "unlock":
                    if (a[1] == "all") foreach (PowerupScript.Identifier i in Enum.GetValues(typeof(PowerupScript.Identifier))) { if (i != PowerupScript.Identifier.undefined && i != PowerupScript.Identifier.count && PowerupScript.GetPowerup_Quick(i) != null) PowerupScript.UnlockExt(i, false, false); }
                    else PowerupScript.Unlock(Ch(a[1]));
                    break;
                case "drawers": for (int i = 0; i < 4; i++) { DrawersScript.instance.drawerIsUnlocked[i] = i < int.Parse(a[1]); Data.game.drawersUnlocked[i] = i < int.Parse(a[1]); } DrawersScript.instance.KeysInit(); break;
                case "666": GameplayData.SixSixSix_BookedSpinSet(GameplayData.SpinsLeftGet() - 1); break;
                case "sparks": SlotMachineScript.EffectPlay_LeverSparks(); break;
                case "wins": Data.game.doorOpenedCounter = int.Parse(a[1]); break;
                case "cards": for (int i = 0; i < RunModifierScript.AllCardsCount(); i++) { var c = (RunModifierScript.Identifier)i; Data.game.RunModifier_OwnedCount_Set(c, 1); Data.game.RunModifier_UnlockedTimes_Set(c, 1); } break;
                case "recipes": foreach (var f in PowerupScript.list_FusionCharms_All) Log.Speech("dev", f.identifier + " = " + string.Join(" + ", f.GetRecepyCharms().Select(r => r == PowerupScript.Identifier.undefined ? "any" : r.ToString()).ToArray()) + (PowerupScript.IsUnlocked(f.identifier) ? "" : " (locked)")); break;
                case "strip": foreach (var q in PowerupScript.list_EquippedNormal.ToArray()) PowerupScript.ThrowAway(q.identifier, true); PowerupScript.RefreshPlacementAll(); break;
                case "recipe":
                    foreach (var d in PowerupScript.array_InDrawer.Where(d => d != null).ToArray()) PowerupScript.ThrowAway(d.identifier, true);
                    foreach (var r in PowerupScript.GetRecepyCharms(Ch(a[1]))) PowerupScript.PutInDrawer(r == PowerupScript.Identifier.undefined ? PowerupScript.Identifier.HorseShoe : r, false);
                    PowerupScript.RefreshPlacementAll(); break;
                case "hard": Data.game.RunModifier_HardcoreMode_Set(GameplayData.RunModifier_GetCurrent(), a[1] == "1"); break;
                case "deal": if (a.Length > 1 && a[1] == "0") { GameplayData.RunModifier_DealIsAvailable_Set(false); break; } GameplayData.RunModifier_DealIsAvailable_Set(true); ATMScript.Button_SetDeal(); break;
                case "skeleton": foreach (var n in new[] { "Skeleton_Arm1", "Skeleton_Arm2", "Skeleton_Leg1", "Skeleton_Leg2", "Skeleton_Head" }) PowerupScript.Equip(Ch(n), false, false); PowerupScript.RefreshPlacementAll(); break;
                case "holy": GameplayData.Instance._phone_SpecialCalls_Counter = 9; GameplayData.Instance._phone_EvilCallsPicked_Counter = 0; break;
                case "openbox": RewardBoxScript.Open(); break;
                case "reward": RewardBoxScript.instance.rewardKind = GameplayData.RewardKind = (RewardBoxScript.RewardKind)Enum.Parse(typeof(RewardBoxScript.RewardKind), a[1]); RewardBoxScript.Initialize(false); break;
                case "call": GameplayData.Instance._phone_abilityAlreadyPickedUp = false; GameplayData.Instance._phone_pickedUpOnceLastDeadline = false; GameplayData.Instance._phone_bookSpecialCall = a[1] == "evil"; break;
                case "die": GameplayMaster.instance.DieTry(GameplayMaster.DeathStep.lookAtTrapdoor, false); break;
                case "tutorial": Data.game.tutorialQuestionEnabled = a[1] == "1"; break;
                case "egg": DrawersScript.SetEasterEgg(true, (DrawersScript.EasterEgg)Enum.Parse(typeof(DrawersScript.EasterEgg), a[2]), int.Parse(a[1])); break;
                case "transition": Data.settings.transitionSpeed = int.Parse(a[1]); break;
                case "save": Data.SaveGame(Data.GameSavingReason.debug); break;
                case "where":
                    Log.Speech("dev", "player " + PlayerScript.instanceP1.transform.position + ", camera " + CameraGame.firstInstance.transform.position + " " + CameraGame.firstInstance.transform.eulerAngles + ", free " + CameraController.GetFreeCameraRotation());
                    foreach (var x in UnityEngine.Object.FindObjectsByType<SoundAreaPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Log.Speech("dev", "area " + x.name + " " + x.transform.position + " " + (x.clip != null ? x.clip.name : "-") + " " + x.gameObject.activeInHierarchy);
                    foreach (var x in UnityEngine.Object.FindObjectsByType<SoundFilterInfluencer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Log.Speech("dev", "reverb " + x.name + " " + x.transform.position + " " + x.gameObject.activeInHierarchy);
                    break;
                case "look": CameraController.SetFreeCameraRotation(new UnityEngine.Vector3(Num(a[1]), Num(a[2]), 0f)); break;
                case "stand": PlayerScript.instanceP1.transform.position = new UnityEngine.Vector3(Num(a[1]), PlayerScript.instanceP1.transform.position.y, Num(a[2])); break;
                case "sounds": Log.Speech("dev", "playing: " + string.Join(", ", UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(x => x.isPlaying && x.clip != null).Select(x => x.clip.name).Distinct().ToArray())); break;
                case "steps":
                    Log.Speech("dev", "steps: " + string.Join(", ", typeof(Data.GameData).GetProperties().Where(x => x.Name.StartsWith("UnlockSteps_") && x.CanRead).Select(x => x.Name.Substring(12) + " " + x.GetValue(Data.game, null)).Where(x => !x.EndsWith(" 0")).ToArray())
                        + "; luck " + SlotMachineScript.instance.forcedLuckNext + "; ends " + Data.game.goodEndingCounter + "/" + Data.game.badEndingCounter + "; calls " + GameplayData.Instance._phone_SpecialCalls_Counter + "/" + GameplayData.Instance._phone_EvilCallsPicked_Counter + "/" + GameplayData.Phone_Ignored666CallsLevel_JustGet());
                    break;
                case "has": foreach (var x in a.Skip(1)) Log.Speech("dev", Ch(x) + " unlocked " + PowerupScript.IsUnlocked(Ch(x)) + ", equipped " + PowerupScript.IsEquipped_Quick(Ch(x)) + ", drawer " + PowerupScript.IsInDrawer(Ch(x))); break;
                case "relock": foreach (var x in a.Skip(1)) { Data.game.unlockedPowerups.Remove(Ch(x)); Data.game.LockedPowerups_GetList(); PowerupScript.dict_IsLocked[Ch(x)] = true; } break;
                case "ignored": GameplayData.Instance._phone_EvilCallsPicked_Counter = 0; GameplayData.Instance._phone_SpecialCalls_Counter = GameplayData.Instance._phone_EvilCallsIgnored_Counter = int.Parse(a[1]); FloppySlotScript.SixSixSixTextureUpdateToIgnoredCallsLevel(true); break;
                case "decor": { var d = UnityEngine.Object.FindFirstObjectByType<RoomScript>().movableDecroationsHolders; for (int i = 0; i < d.Length; i++) d[i].SetActive(i == int.Parse(a[1])); Log.Speech("dev", "decor of " + d.Length); break; }
                case "cardwin": { var c = (RunModifierScript.Identifier)Enum.Parse(typeof(RunModifierScript.Identifier), a[1]); Data.game.RunModifier_WonTimes_Set(c, 1); if (a.Length > 2) Data.game.RunModifier_WonTimesHARDCORE_Set(c, 1); break; }
                case "goodends": Data.game.goodEndingCounter = int.Parse(a[1]); break;
                case "toilet": if (a[1] == "gold") WCScript.instance.wcRenderer.sharedMaterial = WCScript.instance.matGoldenWc; else { WCScript.instance.cleanWc.SetActive(true); WCScript.instance.wcRenderer.enabled = false; } break;
                case "repeat":
                {
                    // repeat N COMMAND: the command N times.
                    string what = line.Substring(a[0].Length + a[1].Length + 2);
                    var rest = Queue.ToArray(); Queue.Clear();
                    for (int i = 0; i < int.Parse(a[1]); i++) Queue.Enqueue(what);
                    foreach (var r in rest) Queue.Enqueue(r);
                    break;
                }
                case "clean": foreach (var l in File.ReadAllLines(At(a[1]))) Log.Speech("clean", Speech.TextClean.Clean(l)); break;
                case "charms": File.WriteAllLines(At("dump_charms_" + Loc.LangCode + ".txt"), PowerupScript.all.Select(p => p.identifier + "\t" + Game.Charm.Name(p) + "\t" + string.Join(" | ", Game.Charm.Details(p, true).ToArray())).ToArray(), Encoding.UTF8); break;
                case "abilities": File.WriteAllLines(At("dump_abilities_" + Loc.LangCode + ".txt"), AbilityScript.list_All.Select(p => p.IdentifierGet() + "\t" + Speech.TextClean.Clean(p.NameGetTranslated()) + "\t" + Speech.TextClean.Clean(p.DescriptionGetTranslated())).Concat(Enumerable.Range(0, RunModifierScript.AllCardsCount()).Select(i => (RunModifierScript.Identifier)i + "\t" + Game.Card.Title((RunModifierScript.Identifier)i) + "\t" + string.Join(" | ", Game.Card.Details((RunModifierScript.Identifier)i).ToArray()))).ToArray(), Encoding.UTF8); break;
                default: Log.Speech("dev", "unknown command " + a[0]); break;
            }
        }

        private static KeyCode Code(string n)
        {
            switch (n)
            {
                case "up": return KeyCode.UpArrow; case "down": return KeyCode.DownArrow; case "left": return KeyCode.LeftArrow; case "right": return KeyCode.RightArrow;
                case "enter": return KeyCode.Return; case "esc": return KeyCode.Escape; case "ctrl": return KeyCode.LeftControl; case "shift": return KeyCode.LeftShift; case "alt": return KeyCode.LeftAlt;
                case "back": return KeyCode.Backspace; case "tab": return KeyCode.Tab; case "space": return KeyCode.Space; case "home": return KeyCode.Home; case "end": return KeyCode.End;
            }
            if (n.Length == 1 && char.IsDigit(n[0])) return KeyCode.Alpha0 + (n[0] - '0');
            return (KeyCode)Enum.Parse(typeof(KeyCode), n, true);
        }

        private static string State()
        {
            string s = "screen " + (ScreenRouter.Active?.Id ?? "none") + ", dlc " + (PlatformAPI.instance != null && PlatformAPI.instance.OwnsDlc1_UnholyFusion());
            if (!Game.G.InGame) return s + ", not in game";
            return s + ", phase " + Game.G.Phase + ", camera " + CameraController.GetPositionKind() + ", slot " + SlotMachineScript.StateGet() + ", coins " + GameplayData.CoinsGet() + ", tickets " + GameplayData.CloverTicketsGet() + ", spins " + GameplayData.SpinsLeftGet()
                + ", rounds " + GameplayData.RoundsLeftToDeadline() + ", debt " + GameplayData.DebtIndexGet() + "/" + GameplayData.DebtGet() + ", deposit " + GameplayData.DepositGet() + ", interest " + GameplayData.InterestEarnedGet() + ", animations " + PowerupTriggerAnimController.HasAnimations()
                + ", menu running " + (DiegeticMenuController.ActiveMenu != null ? DiegeticMenuController.ActiveMenu.name + " " + DiegeticMenuController.ActiveMenu.IsRunning() : "-") + ", drawers " + DrawersScript.GetDrawersUnlockedNum() + ", reward " + RewardBoxScript.GetRewardKind();
        }

        /// <summary>Every visible text with its place in the hierarchy.</summary>
        private static string Texts()
        {
            var sb = new StringBuilder();
            foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                string p = t.name;
                for (var x = t.transform.parent; x != null; x = x.parent) p = x.name + "/" + p;
                sb.Append(p).Append(t.isActiveAndEnabled ? " | " : " (off) | ").Append((t.text ?? "").Replace("\n", "\\n")).Append('\n');
            }
            return sb.ToString();
        }
    }
}
#endif
