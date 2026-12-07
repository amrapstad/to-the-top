using Game.Core;
using Game.Services;

namespace Game.Unity
{
    public static class SaveServiceHolder
    {
        private static ISaveService _current;

        public static ISaveService Current => _current ??= new UgsSaveService();

        public static void Set(ISaveService service) => _current = service;
    }
}
