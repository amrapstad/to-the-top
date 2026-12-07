using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class SelectedRunTests
    {
        [SetUp]
        public void SetUp()
        {
            SelectedRun.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            SelectedRun.Clear();
        }

        [Test]
        public void Initial_HasNoRun()
        {
            Assert.IsFalse(SelectedRun.HasRun);
            Assert.IsNull(SelectedRun.Name);
            Assert.IsNull(SelectedRun.ClassId);
        }

        [Test]
        public void Set_ExposesNameAndClass()
        {
            var run = new RunData { Name = "Bob", ClassId = "PLACEHOLDER" };
            SelectedRun.Set(run);

            Assert.IsTrue(SelectedRun.HasRun);
            Assert.AreEqual("Bob", SelectedRun.Name);
            Assert.AreEqual("PLACEHOLDER", SelectedRun.ClassId);
        }

        [Test]
        public void Clear_Resets()
        {
            var run = new RunData { Name = "Alice", ClassId = "PLACEHOLDER" };
            SelectedRun.Set(run);
            SelectedRun.Clear();

            Assert.IsFalse(SelectedRun.HasRun);
        }

        [Test]
        public void Set_Null_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => SelectedRun.Set(null));
        }
    }
}
