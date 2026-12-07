using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Core;

namespace Game.Tests.EditMode
{
    public class FakeSaveService : ISaveService
    {
        public Dictionary<string, string> Data = new Dictionary<string, string>();
        public bool FailLoad;
        public bool FailSave;

        public Task<string> LoadAsync(string key)
        {
            if (FailLoad) return Task.FromException<string>(new InvalidOperationException("fail"));
            if (Data.TryGetValue(key, out var value)) return Task.FromResult(value);
            return Task.FromResult<string>(null);
        }

        public Task SaveAsync(string key, string json)
        {
            if (FailSave) throw new InvalidOperationException("fail");
            Data[key] = json;
            return Task.CompletedTask;
        }
    }
}
