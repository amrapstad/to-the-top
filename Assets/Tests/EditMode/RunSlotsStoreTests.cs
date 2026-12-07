using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class RunSlotsStoreTests
    {
        [Test]
        public void Load_NoData_Empty()
        {
            var fake = new FakeSaveService();
            var store = new RunSlotsStore(fake);

            var slots = store.LoadAsync().GetAwaiter().GetResult();

            Assert.AreEqual(0, slots.Count);
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var fake = new FakeSaveService();
            var store1 = new RunSlotsStore(fake);

            var slots = new RunSlots();
            slots.Create(1, "Ann", "PLACEHOLDER");
            store1.SaveAsync(slots).GetAwaiter().GetResult();

            var store2 = new RunSlotsStore(fake);
            var loaded = store2.LoadAsync().GetAwaiter().GetResult();

            Assert.AreEqual("Ann", loaded.Get(1).Name);
            Assert.AreEqual("PLACEHOLDER", loaded.Get(1).ClassId);
            Assert.AreEqual(1, loaded.Count);
        }

        [Test]
        public void Save_UsesRunsKey()
        {
            var fake = new FakeSaveService();
            var store = new RunSlotsStore(fake);

            var slots = new RunSlots();
            store.SaveAsync(slots).GetAwaiter().GetResult();

            Assert.IsTrue(fake.Data.ContainsKey(RunSlotsStore.Key));
            Assert.IsTrue(fake.Data.ContainsKey("runs"));
        }

        [Test]
        public void Load_ServiceFails_Throws()
        {
            var fake = new FakeSaveService();
            fake.FailLoad = true;
            var store = new RunSlotsStore(fake);

            var ex = Assert.Throws<InvalidOperationException>(() =>
                store.LoadAsync().GetAwaiter().GetResult());
        }

        [Test]
        public void Save_ServiceFails_Throws()
        {
            var fake = new FakeSaveService();
            fake.FailSave = true;
            var store = new RunSlotsStore(fake);

            var slots = new RunSlots();
            var ex = Assert.Throws<InvalidOperationException>(() =>
                store.SaveAsync(slots).GetAwaiter().GetResult());
        }
    }
}
