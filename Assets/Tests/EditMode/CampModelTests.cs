using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public class CampModelTests
    {
        [Test]
        public void Resolve_Blacksmith_ReturnsComingSoon()
        {
            Assert.AreEqual("Coming soon", CampModel.Resolve(CampSection.Blacksmith));
        }

        [Test]
        public void Resolve_Storage_ReturnsComingSoon()
        {
            Assert.AreEqual("Coming soon", CampModel.Resolve(CampSection.Storage));
        }

        [Test]
        public void Resolve_Kitchen_ReturnsComingSoon()
        {
            Assert.AreEqual("Coming soon", CampModel.Resolve(CampSection.Kitchen));
        }

        [Test]
        public void Resolve_Barracks_ReturnsComingSoon()
        {
            Assert.AreEqual("Coming soon", CampModel.Resolve(CampSection.Barracks));
        }

        [Test]
        public void Resolve_ClimbTower_ReturnsComingSoon()
        {
            Assert.AreEqual("Coming soon", CampModel.Resolve(CampSection.ClimbTower));
        }

        [Test]
        public void Resolve_Undefined_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CampModel.Resolve((CampSection)99));
        }

        [Test]
        public void Name_AllSections()
        {
            Assert.AreEqual("Blacksmith", CampModel.Name(CampSection.Blacksmith));
            Assert.AreEqual("Storage", CampModel.Name(CampSection.Storage));
            Assert.AreEqual("Kitchen", CampModel.Name(CampSection.Kitchen));
            Assert.AreEqual("Barracks", CampModel.Name(CampSection.Barracks));
            Assert.AreEqual("Climb tower", CampModel.Name(CampSection.ClimbTower));
        }

        [Test]
        public void Name_Undefined_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CampModel.Name((CampSection)99));
        }
    }
}