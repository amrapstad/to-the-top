using System;

namespace Game.Core {
    public static class MainMenuModel {
        public static string Resolve(MenuOption option) {
            switch (option) {
                case MenuOption.Play:
                    return SceneNames.RunSelect;
                case MenuOption.Leaderboard:
                    return SceneNames.Leaderboard;
                default:
                    throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown menu option");
            }
        }
    }
}