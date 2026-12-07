using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode {
    public class MainMenuModelTests {
        [Test]
        public void Resolve_Play_ReturnsRunSelectScene() {
            Assert.AreEqual(SceneNames.RunSelect, MainMenuModel.Resolve(MenuOption.Play));
        }

        [Test]
        public void Resolve_Leaderboard_ReturnsLeaderboardScene() {
            Assert.AreEqual(SceneNames.Leaderboard, MainMenuModel.Resolve(MenuOption.Leaderboard));
        }

        [Test]
        public void Resolve_InvalidOption_Throws() {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => MainMenuModel.Resolve((MenuOption)99));
        }
    }
}