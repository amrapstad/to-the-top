using System;
using System.Threading.Tasks;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class RunSelectModelTests
    {
        private RunSelectModel _model;
        private FakeSaveService _fake;

        [SetUp]
        public void SetUp()
        {
            _fake = new FakeSaveService();
            _model = new RunSelectModel(_fake);
            SelectedRun.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            SelectedRun.Clear();
        }

        // 0. Constructor_StateIsLoading_BeforeLoadAsync
        [Test]
        public void Constructor_StateIsLoading_BeforeLoadAsync()
        {
            Assert.AreEqual(RunSelectState.Loading, _model.State);
            Assert.IsNull(_model.Slots.Get(0));
            Assert.IsNull(_model.Slots.Get(1));
            Assert.IsNull(_model.Slots.Get(2));
            Assert.AreEqual(0, _model.Slots.Count);
            Assert.AreEqual("", _model.Message);
        }

        // 1. Load_Empty_ShowsSlotsAndCanEdit
        [Test]
        public async Task Load_Empty_ShowsSlotsAndCanEdit()
        {
            await _model.LoadAsync();

            Assert.AreEqual(RunSelectState.Slots, _model.State);
            Assert.IsTrue(_model.CanEdit);
            Assert.AreEqual(0, _model.Slots.Count);
        }

        // 2. Load_Fails_CannotEdit
        [Test]
        public async Task Load_Fails_CannotEdit()
        {
            _fake.FailLoad = true;
            await _model.LoadAsync();

            Assert.AreEqual(RunSelectState.Slots, _model.State);
            Assert.IsFalse(_model.CanEdit);
            Assert.AreEqual("Could not load your runs.", _model.Message);

            // BeginCreate should be ignored when CanEdit is false
            _model.BeginCreate(0);
            Assert.AreEqual(RunSelectState.Slots, _model.State);
        }

        // 3. Load_ExistingRuns
        [Test]
        public async Task Load_ExistingRuns()
        {
            var slots = new RunSlots();
            slots.Create(0, "Ann", "PLACEHOLDER");

            _fake.Data["runs"] = slots.ToJson();
            await _model.LoadAsync();

            Assert.AreEqual(RunSelectState.Slots, _model.State);
            Assert.IsTrue(_model.CanEdit);
            Assert.AreEqual("Ann", _model.Slots.Get(0).Name);
        }

        // 4. BeginCreate_EmptySlot
        [Test]
        public async Task BeginCreate_EmptySlot()
        {
            await _model.LoadAsync();

            _model.BeginCreate(1);

            Assert.AreEqual(RunSelectState.Create, _model.State);
            Assert.AreEqual(1, _model.ActiveSlot);
            Assert.AreEqual("PLACEHOLDER", _model.SelectedClassId);
        }

        // 5. ConfirmCreate_Valid_SavesAndStarts
        [Test]
        public async Task ConfirmCreate_Valid_SavesAndStarts()
        {
            await _model.LoadAsync();
            _model.BeginCreate(0);

            await _model.ConfirmCreateAsync("Bob");

            Assert.AreEqual(RunSelectState.Starting, _model.State);
            Assert.AreEqual("Bob", SelectedRun.Name);
            Assert.AreEqual("PLACEHOLDER", SelectedRun.ClassId);

            // Verify the fake saved the run
            var json = _fake.Data["runs"];
            var loadedSlots = RunSlots.FromJson(json);
            Assert.AreEqual("Bob", loadedSlots.Get(0).Name);
        }

        // 6. ConfirmCreate_EmptyName_StaysInCreate
        [Test]
        public async Task ConfirmCreate_EmptyName_StaysInCreate()
        {
            await _model.LoadAsync();
            _model.BeginCreate(0);

            await _model.ConfirmCreateAsync("  ");

            Assert.AreEqual(RunSelectState.Create, _model.State);
            Assert.AreEqual("Enter a name.", _model.Message);
            Assert.AreEqual(0, _model.Slots.Count);
        }

        // 7. ConfirmCreate_UnknownClass
        [Test]
        public async Task ConfirmCreate_UnknownClass()
        {
            await _model.LoadAsync();
            _model.BeginCreate(0);

            _model.SelectClass("WIZARD");
            await _model.ConfirmCreateAsync("Bob");

            Assert.AreEqual(RunSelectState.Create, _model.State);
            Assert.AreEqual("Pick a class.", _model.Message);
        }

        // 8. ConfirmCreate_SaveFails_RollsBack
        [Test]
        public async Task ConfirmCreate_SaveFails_RollsBack()
        {
            await _model.LoadAsync();
            _fake.FailSave = true;
            _model.BeginCreate(0);

            await _model.ConfirmCreateAsync("Bob");

            Assert.AreEqual(RunSelectState.Create, _model.State);
            Assert.AreEqual(0, _model.Slots.Count);
            Assert.AreEqual("Could not save. Try again.", _model.Message);
        }

        // 9. BeginCreate_WhenFull_Refused
        [Test]
        public async Task BeginCreate_WhenFull_Refused()
        {
            var slots = new RunSlots();
            slots.Create(0, "A", "PLACEHOLDER");
            slots.Create(1, "B", "PLACEHOLDER");
            slots.Create(2, "C", "PLACEHOLDER");

            _fake.Data["runs"] = slots.ToJson();
            await _model.LoadAsync();

            _model.BeginCreate(0);

            Assert.AreEqual(RunSelectState.Slots, _model.State);
            Assert.AreEqual("All 3 slots are used. Delete a run first.", _model.Message);
        }

        // 10. StartRun_Filled
        [Test]
        public async Task StartRun_Filled()
        {
            var slots = new RunSlots();
            slots.Create(2, "Zed", "PLACEHOLDER");

            _fake.Data["runs"] = slots.ToJson();
            await _model.LoadAsync();

            _model.StartRun(2);

            Assert.AreEqual(RunSelectState.Starting, _model.State);
            Assert.AreEqual("Zed", SelectedRun.Name);
        }

        // 11. StartRun_Empty_Ignored
        [Test]
        public async Task StartRun_Empty_Ignored()
        {
            await _model.LoadAsync();

            _model.StartRun(0);

            Assert.AreEqual(RunSelectState.Slots, _model.State);
        }

        // 12. Delete_Confirmed_FreesSlot
        [Test]
        public async Task Delete_Confirmed_FreesSlot()
        {
            var slots = new RunSlots();
            slots.Create(0, "Deleted", "PLACEHOLDER");

            _fake.Data["runs"] = slots.ToJson();
            await _model.LoadAsync();

            _model.BeginDelete(0);
            Assert.AreEqual(RunSelectState.ConfirmDelete, _model.State);

            await _model.ConfirmDeleteAsync();

            Assert.AreEqual(RunSelectState.Slots, _model.State);
            Assert.IsNull(_model.Slots.Get(0));

            // Verify saved JSON has Count 0
            var json = _fake.Data["runs"];
            var loadedSlots = RunSlots.FromJson(json);
            Assert.AreEqual(0, loadedSlots.Count);
        }

        // 13. Delete_Cancel_Keeps
        [Test]
        public async Task Delete_Cancel_Keeps()
        {
            var slots = new RunSlots();
            slots.Create(0, "Kept", "PLACEHOLDER");

            _fake.Data["runs"] = slots.ToJson();
            await _model.LoadAsync();

            _model.BeginDelete(0);
            _model.Cancel();

            Assert.AreEqual(RunSelectState.Slots, _model.State);
            Assert.IsNotNull(_model.Slots.Get(0));
        }

        // 14. Delete_SaveFails_RestoresRun
        [Test]
        public async Task Delete_SaveFails_RestoresRun()
        {
            var slots = new RunSlots();
            slots.Create(0, "Saved", "PLACEHOLDER");

            _fake.Data["runs"] = slots.ToJson();
            await _model.LoadAsync();

            _fake.FailSave = true;
            _model.BeginDelete(0);
            await _model.ConfirmDeleteAsync();

            Assert.AreEqual("Could not save. Try again.", _model.Message);
            Assert.IsNotNull(_model.Slots.Get(0));
            Assert.AreEqual("Saved", _model.Slots.Get(0).Name);
        }
    }
}
