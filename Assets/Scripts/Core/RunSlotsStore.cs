using System.Threading.Tasks;

namespace Game.Core
{
    public sealed class RunSlotsStore
    {
        public const string Key = "runs";

        private readonly ISaveService _save;

        public RunSlotsStore(ISaveService save)
        {
            _save = save;
        }

        public async Task<RunSlots> LoadAsync()
        {
            var json = await _save.LoadAsync(Key);
            return RunSlots.FromJson(json);
        }

        public async Task SaveAsync(RunSlots slots)
        {
            await _save.SaveAsync(Key, slots.ToJson());
        }
    }
}
