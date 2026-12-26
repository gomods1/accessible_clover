using CloverPitAccess.Core;
using CloverPitAccess.Game;
using CloverPitAccess.GameScreens;
using CloverPitAccess.Speech;
using HarmonyLib;
using Kind = PowerupTriggerAnimController.AnimationCapsule.AnimationKind;

namespace CloverPitAccess.Patches
{
    /// <summary>What the game shows by itself, said at the moment it shows it.</summary>
    internal static class EventPatches
    {
        private static void Apply(Harmony h)
        {
            var t = typeof(EventPatches);
            PatchRegistry.TryPatch(h, "DialogueScript", "NextDialogue", t, postfix: nameof(Dialogue));
            PatchRegistry.TryPatch(h, "PowerupTriggerAnimController", "_AnimationPlay", t, nameof(AnimPre), nameof(Anim));
            PatchRegistry.TryPatch(h, "MemoScript", "SetMessage", t, postfix: nameof(Memo));
            PatchRegistry.TryPatch(h, "GameplayMaster", "OnDeathCountdown_Tick", t, postfix: nameof(DeathTick));
            PatchRegistry.TryPatch(h, "GameplayMaster", "DieTry", t, postfix: nameof(Death));
            PatchRegistry.TryPatch(h, "GameplayData", "CloverTicketsAdd", t, postfix: nameof(Tickets));
            PatchRegistry.TryPatch(h, "SlotMachineScript", "Spin", t, nameof(SpinStart));
            PatchRegistry.TryPatch(h, "SlotMachineScript", "EffectPlay_LeverSparks", t, postfix: nameof(Sparks));
            PatchRegistry.TryPatch(h, "SlotMachineScript", "Set_NoMoreSpins", t, postfix: nameof(NoMoreSpins));
            PatchRegistry.TryPatch(h, "RewardBoxScript", "Pick", t, postfix: nameof(RewardPicked));
            PatchRegistry.TryPatch(h, "DrawersScript", "Unlock", t, postfix: nameof(DrawerUnlocked));
        }

        private static void Dialogue() => Say.Story(DialogScreen.Line);

        private static void AnimPre(PowerupTriggerAnimController __instance, ref bool __state) => __state = __instance.animationPlaying;

        private static void Anim(PowerupTriggerAnimController __instance, bool __state)
        {
            var c = __instance.currentlyAnimatedCapsule;
            if (__state || c == null || PowerupTriggerAnimController.ShouldHide()) return;
            string name = c.powerup != null ? Charm.Called(c.powerup) : c.runModifierCard != RunModifierScript.Identifier.undefined ? Card.Title(c.runModifierCard) : null;
            if (string.IsNullOrEmpty(name)) return;
            switch (c.animationKind)
            {
                case Kind.unlock:
                    // The first run after a new drawer brings a dozen at once: one line for all that follow each other.
                    Unlocked.Add(name);
                    if (__instance.inLineAnimations.Exists(x => x.animationKind == Kind.unlock)) break;
                    Say.Event(Loc.T(Unlocked.Count == 1 ? "charm_unlocked" : "charms_unlocked", string.Join(", ", Unlocked.ToArray())));
                    Unlocked.Clear();
                    break;
                case Kind.discard: Say.Event(Loc.T("charm_discarded", name)); break;
                case Kind.recharge_RedButton: if (ModConfig.ReadCharms) Say.Event(Loc.T("charm_recharged", name)); break;
                case Kind.powerDown: if (ModConfig.ReadCharms) Say.Event(Loc.T("charm_down", name)); break;
                default: if (ModConfig.ReadCharms) Say.Event(name + "!"); break;
            }
        }

        private static readonly System.Collections.Generic.List<string> Unlocked = new System.Collections.Generic.List<string>();

        private static void Memo(MemoScript.Message message) { if (message == MemoScript.Message.roundsLeft) Say.Event(G.RoundsLeft() + "."); }
        private static void DeathTick(bool finalTick) { if (!finalTick) Say.Event(GameplayMaster.DeathCountdownGet().ToString()); }
        private static void Death(bool __result) { if (__result && ModConfig.Cinematic) Say.Event(Loc.T(GameplayMaster.restartQuickDeath ? "death_quick" : "death")); }
        private static void Tickets(long value) => Watch.TicketsAdded(value);
        private static void SpinStart(SlotMachineScript __instance) { if (SlotMachineScript.StateGet() == SlotMachineScript.State.idle) Spin.Started(); }
        private static void Sparks() => Say.Event(Loc.T("sparks"));
        private static void NoMoreSpins() => Spin.RoundOver();
        private static void RewardPicked() => Say.Event(Loc.T(RewardBoxScript.GetRewardKind() == RewardBoxScript.RewardKind.DoorKey ? "got_door_key" : "got_drawer_key"));
        private static void DrawerUnlocked(int index) => Say.Event(Loc.T("drawer_unlocked", index + 1));
    }

#if DEV
    /// <summary>Tests use made-up states: their results must never reach the Steam leaderboards of the account.</summary>
    internal static class DevPatches
    {
        private static void Apply(Harmony h)
        {
            var t = typeof(DevPatches);
            bool a = PatchRegistry.TryPatch(h, "Panik.PlatformAPI", "Leaderboards_PlayerHighcoreSet_Try", t, nameof(NoScore));
            bool b = PatchRegistry.TryPatch(h, "Panik.PlatformAPI", "LeaderboardsSync", t, nameof(NoUpload));
            if (!a || !b) { Log.Error("Leaderboard block missing: test build stops here."); UnityEngine.Application.Quit(); }
        }

        private static bool NoScore(ref bool __result) { __result = false; return false; }
        private static void NoUpload(ref bool uploadPlayerScore) => uploadPlayerScore = false;
    }
#endif
}
