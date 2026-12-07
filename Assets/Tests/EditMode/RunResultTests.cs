using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class RunResultTests
    {
        [Test]
        public void Ok_HasRunAndNoError()
        {
            var run = new RunData { Name = "A" };
            var result = RunResult.Ok(run);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(RunError.None, result.Error);
            Assert.AreEqual("", result.Message);
            Assert.AreEqual("A", result.Run.Name);
        }

        [Test]
        public void Fail_Full_Message()
        {
            var result = RunResult.Fail(RunError.Full);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(null, result.Run);
            Assert.AreEqual("All 3 slots are used. Delete a run first.", result.Message);
        }

        [Test]
        public void Fail_NameEmpty_Message()
        {
            var result = RunResult.Fail(RunError.NameEmpty);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(null, result.Run);
            Assert.AreEqual("Enter a name.", result.Message);
        }

        [Test]
        public void Fail_UnknownClass_Message()
        {
            var result = RunResult.Fail(RunError.UnknownClass);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(null, result.Run);
            Assert.AreEqual("Pick a class.", result.Message);
        }

        [Test]
        public void Fail_None_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => RunResult.Fail(RunError.None));
        }

        [Test]
        public void RunData_DefaultVersion()
        {
            var run = new RunData();
            Assert.AreEqual(1, run.Version);
        }
    }
}
