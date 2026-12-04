using System;

namespace Game.Core {
    public static class MainMenuModel {
        public static string Resolve(MenuOption option) {
            switch (option) {
                case MenuOption.Play:
                    return SceneNames.Game;
                case MenuOption.Leaderboard:
                    return SceneNames.Leaderboard;
                default:
                    throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown menu option");
            }
        }
    }
}