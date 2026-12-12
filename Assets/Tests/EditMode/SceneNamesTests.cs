using System.IO;
using NUnit.Framework;
using Game.Core;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class SceneNamesTests
    {
        [Test]
        public void Names_AreExpected()
        {
            Assert.AreEqual("Login", SceneNames.Login);
            Assert.AreEqual("MainMenu", SceneNames.MainMenu);
            Assert.AreEqual("RunSelect", SceneNames.RunSelect);
            Assert.AreEqual("Game", SceneNames.Game);
            Assert.AreEqual("BaseCamp", SceneNames.BaseCamp);
            Assert.AreEqual("Leaderboard", SceneNames.Leaderboard);
        }

        [Test]
        [Category("RequiresScenes")]
        public void Names_MatchSceneFiles()
        {
            // The owner creates these scenes manually in the Editor (see manual steps).
            // Until the first one exists, report as skipped instead of failing;
            // once any scene exists, every name must have a matching file.
            string[] names = { SceneNames.MainMenu, SceneNames.Game, SceneNames.Leaderboard };
            bool anyExists = false;
            foreach (string name in names)
                anyExists |= File.Exists("Assets/Scenes/" + name + ".unity");
            if (!anyExists)
                Assert.Ignore("Scenes not created yet (manual Editor step).");

            foreach (string name in names)
                Assert.IsTrue(File.Exists("Assets/Scenes/" + name + ".unity"), name + ".unity is missing");
        }
    }
}
