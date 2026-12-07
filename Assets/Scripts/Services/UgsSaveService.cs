using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Core;
using Unity.Services.CloudSave;

namespace Game.Services
{
    public sealed class UgsSaveService : ISaveService
    {
        public async Task<string> LoadAsync(string key)
        {
            var result = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { key });

            if (!result.TryGetValue(key, out var item))
                return null;

            return item.Value.GetAs<string>();
        }

        public async Task SaveAsync(string key, string json)
        {
            var data = new Dictionary<string, object> { { key, json } };
            await CloudSaveService.Instance.Data.Player.SaveAsync(data);
        }
    }
}
