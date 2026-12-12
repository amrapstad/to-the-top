using Game.Core;
using Game.EditorTools.SceneBuilding;
using Game.Unity;
using UnityEngine;

namespace Game.EditorTools.SceneBuilders
{
    /// <summary>
    /// Builds the #7 scenes: MainMenu (title, Play, Leaderboard), Game and Leaderboard (Back button).
    /// Run: Unity -batchmode -quit -projectPath . -executeMethod Game.EditorTools.SceneBuilders.MainMenuScenesBuilder.Build
    /// Existing scenes are skipped, so re-running never overwrites Editor polish.
    /// </summary>
    public static class MainMenuScenesBuilder
    {
        private const string Folder = "Assets/Scenes/";
        /// <summary>The scenes Build() makes, for Tools > Rebuild Scene.</summary>
        public static readonly string[] ScenePaths =
            { Path(SceneNames.MainMenu), Path(SceneNames.Game), Path(SceneNames.Leaderboard) };

        private static readonly Vector2 MenuButtonSize = new Vector2(420f, 100f);
        private static readonly Vector2 BackButtonSize = new Vector2(220f, 80f);

        public static void Build()
        {
            SceneBuilderKit.BuildSceneIfMissing(Path(SceneNames.MainMenu), BuildMainMenu);
            SceneBuilderKit.BuildSceneIfMissing(Path(SceneNames.Game), () => BuildBackScene("Game", null));
            SceneBuilderKit.BuildSceneIfMissing(Path(SceneNames.Leaderboard),
                                                () => BuildBackScene("Leaderboard", "Coming soon"));

            // Right after Login, which LoginSceneBuilder keeps at 0 as the start scene.
            SceneBuilderKit.AddToBuildSettings(Path(SceneNames.MainMenu), 1);
            SceneBuilderKit.AddToBuildSettings(Path(SceneNames.Game), 2);
            SceneBuilderKit.AddToBuildSettings(Path(SceneNames.Leaderboard), 3);
        }

        private static string Path(string sceneName) => Folder + sceneName + ".unity";

        private static void BuildMainMenu()
        {
            SceneBuilderKit.AddCamera();
            SceneBuilderKit.AddEventSystem();
            var canvas = SceneBuilderKit.AddCanvas().transform;

            SceneBuilderKit.AddText(canvas, "Title", GameInfo.Title, 110,
                                    new Vector2(0f, 260f), new Vector2(1400f, 180f));
            AddMenuButton(canvas, "PlayButton", "Play", MenuOption.Play, new Vector2(0f, 20f));
            AddMenuButton(canvas, "LeaderboardButton", "Leaderboard", MenuOption.Leaderboard,
                          new Vector2(0f, -110f));
        }

        private static void AddMenuButton(Transform canvas, string name, string label,
                                          MenuOption option, Vector2 position)
        {
            var button = SceneBuilderKit.AddButton(canvas, name, label, position, MenuButtonSize);
            var menuButton = button.gameObject.AddComponent<MenuButton>();
            SceneBuilderKit.SetSerializedField(menuButton, "_option", (int)option);
        }

        private static void BuildBackScene(string heading, string subtitle)
        {
            SceneBuilderKit.AddCamera();
            SceneBuilderKit.AddEventSystem();
            var loader = new GameObject("SceneLoader").AddComponent<SceneLoader>();
            var canvas = SceneBuilderKit.AddCanvas().transform;

            SceneBuilderKit.AddText(canvas, "Heading", heading, 90,
                                    new Vector2(0f, 300f), new Vector2(1200f, 150f));
            if (subtitle != null)
                SceneBuilderKit.AddText(canvas, "Subtitle", subtitle, 56,
                                        Vector2.zero, new Vector2(1200f, 120f));

            var back = SceneBuilderKit.AddButton(canvas, "BackButton", "Back",
                                                 new Vector2(-800f, 440f), BackButtonSize);
            SceneBuilderKit.AddClick(back, loader.LoadMenu);
        }
    }
}
