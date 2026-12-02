using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class GameInfoTests
    {
        [Test]
        public void Title_IsToTheTop()
        {
            Assert.AreEqual("To the top", GameInfo.Title);
        }
    }
}
