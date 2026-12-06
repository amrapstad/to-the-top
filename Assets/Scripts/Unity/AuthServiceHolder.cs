using Game.Core;
using Game.Services;

namespace Game.Unity
{
    public static class AuthServiceHolder
    {
        private static IAuthService _current;

        public static IAuthService Current => _current ??= new UgsAuthService();

        public static void Set(IAuthService service) => _current = service;
    }
}
