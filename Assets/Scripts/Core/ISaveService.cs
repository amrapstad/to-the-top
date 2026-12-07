using System.Threading.Tasks;

namespace Game.Core
{
    public interface ISaveService
    {
        Task<string> LoadAsync(string key);
        Task SaveAsync(string key, string json);
    }
}
