using Game.EditorTools.SceneBuilding;
using UnityEditor;

namespace Game.EditorTools.SceneBuilders
{
    /// <summary>
    /// Tools > Rebuild Scene: deletes a builder's scenes and builds them again (backup in SceneBackups/).
    /// Every scene builder has one entry in All and one menu item. The CI check rebuilds All.
    /// </summary>
    public static class RebuildSceneMenu
    {
        private const string Menu = "Tools/Rebuild Scene/";

        public static readonly SceneBuilderEntry[] All =
        {
            new SceneBuilderEntry("Login", new[] { LoginSceneBuilder.ScenePath }, LoginSceneBuilder.Build),
            new SceneBuilderEntry("Main Menu, Game and Leaderboard", MainMenuScenesBuilder.ScenePaths,
                                  MainMenuScenesBuilder.Build),
            new SceneBuilderEntry("Run Select", new[] { RunSelectBuilder.ScenePath }, RunSelectBuilder.Build),
            new SceneBuilderEntry("BaseCamp", new[] { BaseCampBuilder.ScenePath }, BaseCampBuilder.Build),
        };

        [MenuItem(Menu + "Login")] private static void Login() => Rebuild(0);
        [MenuItem(Menu + "Main Menu, Game and Leaderboard")] private static void MainMenu() => Rebuild(1);
        [MenuItem(Menu + "Run Select")] private static void RunSelect() => Rebuild(2);
        [MenuItem(Menu + "BaseCamp")] private static void BaseCamp() => Rebuild(3);

        private static void Rebuild(int index)
        {
            var entry = All[index];
            SceneRebuilder.Rebuild(entry.Label, entry.ScenePaths, entry.Build);
        }
    }
}
