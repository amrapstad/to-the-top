using System.Threading.Tasks;

namespace Game.Core
{
    public interface IAuthService
    {
        Task<AuthResult> SignUpAsync(string username, string password);
        Task<AuthResult> SignInAsync(string username, string password);
        Task<AuthResult> TryRestoreSessionAsync();
        void SignOut();
        bool IsSignedIn { get; }
        string PlayerName { get; }
    }
}
