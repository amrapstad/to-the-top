using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class RunSlotsTests
    {
        [Test]
        public void Create_Valid_Stores()
        {
            var slots = new RunSlots();
            var result = slots.Create(0, "  Bob  ", "PLACEHOLDER");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("Bob", result.Run.Name);
            Assert.AreEqual("PLACEHOLDER", result.Run.ClassId);
            Assert.AreEqual("Bob", slots.Get(0).Name);
            Assert.AreEqual("PLACEHOLDER", slots.Get(0).ClassId);
            Assert.AreEqual(1, slots.Count);
        }

        [Test]
        public void Create_FourthRejected()
        {
            var slots = new RunSlots();
            slots.Create(0, "A", "PLACEHOLDER");
            slots.Create(1, "B", "PLACEHOLDER");
            slots.Create(2, "C", "PLACEHOLDER");

            Assert.IsTrue(slots.IsFull);
            Assert.AreEqual(3, slots.Count);

            var result = slots.Create(0, "D", "PLACEHOLDER");
            Assert.IsFalse(result.Success);
            Assert.AreEqual(RunError.Full, result.Error);
            Assert.IsTrue(slots.IsFull);
            Assert.AreEqual(3, slots.Count);
        }

        [Test]
        public void Create_SlotTaken()
        {
            var slots = new RunSlots();
            slots.Create(1, "A", "PLACEHOLDER");

            var result = slots.Create(1, "B", "PLACEHOLDER");
            Assert.IsFalse(result.Success);
            Assert.AreEqual(RunError.SlotTaken, result.Error);
            Assert.AreEqual("A", slots.Get(1).Name);
        }

        [Test]
        public void Create_InvalidSlot()
        {
            var slots = new RunSlots();

            var result = slots.Create(3, "A", "PLACEHOLDER");
            Assert.IsFalse(result.Success);
            Assert.AreEqual(RunError.InvalidSlot, result.Error);

            var result2 = slots.Create(-1, "A", "PLACEHOLDER");
            Assert.IsFalse(result2.Success);
            Assert.AreEqual(RunError.InvalidSlot, result2.Error);
        }

        [Test]
        public void Create_EmptyName()
        {
            var slots = new RunSlots();
            var result = slots.Create(0, "   ", "PLACEHOLDER");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(RunError.NameEmpty, result.Error);
            Assert.AreEqual(0, slots.Count);
        }

        [Test]
        public void Create_NameTooLong()
        {
            var slots = new RunSlots();
            var longName = "ABCDEFGHIJKLMNO12"; // 17 characters
            var result = slots.Create(0, longName, "PLACEHOLDER");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(RunError.NameTooLong, result.Error);
        }

        [Test]
        public void Create_UnknownClass()
        {
            var slots = new RunSlots();
            var result = slots.Create(0, "Bob", "WIZARD");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(RunError.UnknownClass, result.Error);
            Assert.AreEqual(0, slots.Count);
        }

        [Test]
        public void Delete_FreesSlot()
        {
            var slots = new RunSlots();
            slots.Create(0, "A", "PLACEHOLDER");
            slots.Create(1, "B", "PLACEHOLDER");
            slots.Create(2, "C", "PLACEHOLDER");

            var result = slots.Delete(1);
            Assert.IsTrue(result.Success);
            Assert.IsNull(slots.Get(1));
            Assert.IsFalse(slots.IsFull);
            Assert.AreEqual(1, slots.FirstFreeSlot());

            var createResult = slots.Create(1, "New", "PLACEHOLDER");
            Assert.IsTrue(createResult.Success);
        }

        [Test]
        public void Delete_Empty()
        {
            var slots = new RunSlots();
            var result = slots.Delete(0);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(RunError.SlotEmpty, result.Error);
        }

        [Test]
        public void RoundTrip_Unchanged()
        {
            var slots = new RunSlots();
            slots.Create(0, "A", "PLACEHOLDER");
            slots.Create(2, "B B", "PLACEHOLDER");

            string json = slots.ToJson();
            var r = RunSlots.FromJson(json);

            Assert.AreEqual("A", r.Get(0).Name);
            Assert.IsNull(r.Get(1));
            Assert.AreEqual("B B", r.Get(2).Name);
            Assert.AreEqual("PLACEHOLDER", r.Get(2).ClassId);
            Assert.AreEqual(2, r.Get(2).SlotIndex);
            Assert.AreEqual(2, r.Count);
        }

        [Test]
        public void FromJson_BadInput_Empty()
        {
            var r1 = RunSlots.FromJson(null);
            Assert.AreEqual(0, r1.Count);

            var r2 = RunSlots.FromJson("");
            Assert.AreEqual(0, r2.Count);

            var r3 = RunSlots.FromJson("not json");
            Assert.AreEqual(0, r3.Count);
        }
    }
}
