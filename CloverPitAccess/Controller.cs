using System;
using CloverPitAccess.Core;
using CloverPitAccess.Help;
using CloverPitAccess.Nav;
using CloverPitAccess.Patches;
using CloverPitAccess.Speech;
using UnityEngine;

namespace CloverPitAccess
{
    /// <summary>The mod's per-frame driver on a persistent GameObject. Everything that touches the game runs here.</summary>
    internal sealed class Controller : MonoBehaviour
    {
        private bool _greeted;
        private float _readyAt = -1f;

        private void Start()
        {
            Screens.Register();
            Buffers.Status.Refresher = Game.G.StatusLines;
            Buffers.Reels.Refresher = Game.Spin.Reels;
            Buffers.Symbols.Refresher = Game.G.SymbolLines;
            Buffers.Patterns.Refresher = Game.G.PatternLines;
        }

        private void Update()
        {
            try
            {
#if DEV
                Dev.Tick();
#endif
                if (Loc.Ready) GameInput.Tick();
                if (!_greeted)
                {
                    // The language is known only once the game has loaded its options.
                    if (!Loc.Ready) return;
                    if (_readyAt < 0f) _readyAt = Time.unscaledTime;
                    if (Time.unscaledTime - _readyAt < 0.5f) return;
                    _greeted = true;
                    Say.Event(Keys.HasPad ? Loc.T("mod_loaded_pad", Plugin.Version, Keys.PadName(KeyCode.F1)) : Loc.T("mod_loaded", Plugin.Version));
                    if (!BuildCheck.Known) Say.Event(Loc.T("mod_unknown_build"));
                }
                Game.Spin.Tick();
                Game.Watch.Tick();
                if (HelpMode.Open || Menus.SettingsScreen.Open) Keys.ModalFrame = Time.frameCount;
                if (HelpMode.HandleKeys() || GlobalKeys()) ScreenRouter.UpdateNoInput();
                else ScreenRouter.Update();

                Deferred.Tick();
                Say.Tick();
            }
            catch (Exception ex)
            {
                Log.Error("Controller.Update: " + ex);
            }
        }

        /// <summary>Keys that work everywhere. Returns true when one was used this frame.</summary>
        private static bool GlobalKeys()
        {
            if (Keys.Ctrl)
            {
                if (Keys.Down(KeyCode.UpArrow)) { Buffers.Deeper(); return true; }
                if (Keys.Down(KeyCode.DownArrow)) { Buffers.TowardTop(); return true; }
                if (Keys.Down(KeyCode.LeftArrow)) { Buffers.Switch(-1); return true; }
                if (Keys.Down(KeyCode.RightArrow)) { Buffers.Switch(1); return true; }
                return false;
            }
            if (Keys.Pressed(KeyCode.F1)) { HelpMode.Toggle(); return true; }
            if (Keys.Pressed(KeyCode.F2)) { Say.Text(Say.Last); return true; }
            if (Keys.Alt || Keys.Shift || !Game.G.InGame) return false;
            // In menus and long lists letters jump to an item. The gamepad's buttons for the same three always say what they are for.
            bool pad = Keys.FromPad(KeyCode.M) || Keys.FromPad(KeyCode.D) || Keys.FromPad(KeyCode.R);
            if (!pad && (SeedMenuScript.IsEnabled() || TerminalScript.IsLoggedIn() || (ScreenRouter.Active != null && ScreenRouter.Active.Nav.LetterSearch))) return false;
            if (Keys.Pressed(KeyCode.M)) { Say.Text(Game.G.Money() + "."); return true; }
            if (Keys.Pressed(KeyCode.D)) { Say.Text(Game.G.Debt()); return true; }
            if (Keys.Pressed(KeyCode.R)) { for (int y = 0; y < 3; y++) Say.Text(Game.Spin.Line(y)); return true; }
            return false;
        }

        private void OnApplicationQuit()
        {
            Say.Shutdown();
            Log.Close();
        }
    }
}
