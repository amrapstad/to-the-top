using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class ClassCatalogTests
    {
        [Test]
        public void All_HasPlaceholderOnly()
        {
            Assert.AreEqual(1, ClassCatalog.All.Count);
            Assert.AreEqual("PLACEHOLDER", ClassCatalog.All[0].Id);
        }

        [Test]
        public void Find_Known_ReturnsDefinition()
        {
            var result = ClassCatalog.Find("PLACEHOLDER");
            Assert.IsNotNull(result);
            Assert.AreEqual("PLACEHOLDER", result.DisplayName);
        }

        [Test]
        public void Find_Unknown_ReturnsNull()
        {
            var result = ClassCatalog.Find("WIZARD");
            Assert.IsNull(result);
        }

        [Test]
        public void Find_Null_ReturnsNull()
        {
            var result = ClassCatalog.Find(null);
            Assert.IsNull(result);
        }

        [Test]
        public void Find_WrongCase_ReturnsNull()
        {
            var result = ClassCatalog.Find("placeholder");
            Assert.IsNull(result);
        }

        [Test]
        public void Exists_KnownAndUnknown()
        {
            Assert.IsTrue(ClassCatalog.Exists("PLACEHOLDER"));
            Assert.IsFalse(ClassCatalog.Exists(""));
        }
    }
}
