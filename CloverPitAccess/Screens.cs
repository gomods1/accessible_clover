using CloverPitAccess.GameScreens;
using CloverPitAccess.Nav;

namespace CloverPitAccess
{
    /// <summary>Every screen handler, registered once at startup.</summary>
    internal static class Screens
    {
        public static void Register()
        {
            ModScreen[] all =
            {
                new Menus.SettingsScreen(), new LoadingScreen(), new DialogScreen(), new ChoiceScreen(), new SeedScreen(), new MainMenuPage(), new BootScreen(), new TitleScreen(), new FusionEndingScreen(), new CreditsScreen(),
                new StatsScreen(), new LeaderboardScreen(), new CardsScreen(), new PackScreen(), new PhoneScreen(), new VoiceMailScreen(), new TerminalScreen(), new SurgeryScreen(), new MagazineScreen(), new OutsideScreen(),
                new RoomScreen(), new SlotScreen(), new BusyScreen(),
            };
            foreach (var s in all) ScreenRouter.Register(s);
        }
    }
}
