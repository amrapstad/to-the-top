using System;
using System.Threading.Tasks;

namespace Game.Core
{
    public sealed class RunSelectModel
    {
        private readonly RunSlotsStore _store;

        public RunSelectState State { get; private set; } = RunSelectState.Loading;
        public string Message { get; private set; } = "";
        public RunSlots Slots { get; private set; } = new RunSlots();
        public int ActiveSlot { get; private set; } = -1;
        public string SelectedClassId { get; private set; } = null;
        public bool CanEdit { get; private set; }

        public event Action Changed;

        public RunSelectModel(ISaveService save)
        {
            _store = new RunSlotsStore(save);
        }

        public async Task LoadAsync()
        {
            try
            {
                var loaded = await _store.LoadAsync();
                Slots = loaded;
                CanEdit = true;
            }
            catch
            {
                Slots = new RunSlots();
                CanEdit = false;
                Message = "Could not load your runs.";
            }

            State = RunSelectState.Slots;
            Changed?.Invoke();
        }

        public void BeginCreate(int slot)
        {
            if (!CanEdit || State != RunSelectState.Slots) return;
            if (Slots.IsFull)
            {
                Message = RunResult.Fail(RunError.Full).Message;
                return;
            }
            if (Slots.Get(slot) != null) return;

            ActiveSlot = slot;
            SelectedClassId = ClassCatalog.All[0].Id;
            State = RunSelectState.Create;
            Message = "";
            Changed?.Invoke();
        }

        public void SelectClass(string id)
        {
            if (State != RunSelectState.Create) return;
            SelectedClassId = id;
            Changed?.Invoke();
        }

        public async Task ConfirmCreateAsync(string name)
        {
            if (State != RunSelectState.Create) return;

            var result = Slots.Create(ActiveSlot, name, SelectedClassId);
            if (!result.Success)
            {
                Message = result.Message;
                Changed?.Invoke();
                return;
            }

            try
            {
                await _store.SaveAsync(Slots);
            }
            catch
            {
                Slots.Delete(ActiveSlot);
                Message = "Could not save. Try again.";
                Changed?.Invoke();
                return;
            }

            SelectedRun.Set(result.Run);
            State = RunSelectState.Starting;
            Message = "";
            Changed?.Invoke();
        }

        public void StartRun(int slot)
        {
            if (State != RunSelectState.Slots || Slots.Get(slot) == null) return;

            SelectedRun.Set(Slots.Get(slot));
            State = RunSelectState.Starting;
            Changed?.Invoke();
        }

        public void BeginDelete(int slot)
        {
            if (State != RunSelectState.Slots || !CanEdit || Slots.Get(slot) == null) return;

            ActiveSlot = slot;
            State = RunSelectState.ConfirmDelete;
            Changed?.Invoke();
        }

        public async Task ConfirmDeleteAsync()
        {
            if (State != RunSelectState.ConfirmDelete) return;

            var removed = Slots.Get(ActiveSlot);
            Slots.Delete(ActiveSlot);

            try
            {
                await _store.SaveAsync(Slots);
            }
            catch
            {
                if (removed != null)
                {
                    Slots.Create(removed.SlotIndex, removed.Name, removed.ClassId);
                }
                Message = "Could not save. Try again.";
                State = RunSelectState.Slots;
                ActiveSlot = -1;
                Changed?.Invoke();
                return;
            }

            State = RunSelectState.Slots;
            ActiveSlot = -1;
            Changed?.Invoke();
        }

        public void Cancel()
        {
            if (State != RunSelectState.Create && State != RunSelectState.ConfirmDelete) return;

            State = RunSelectState.Slots;
            ActiveSlot = -1;
            Message = "";
            Changed?.Invoke();
        }
    }
}
