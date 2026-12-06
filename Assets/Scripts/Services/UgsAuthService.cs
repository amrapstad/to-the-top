using System;
using System.Threading.Tasks;
using Game.Core;
using Unity.Services.Authentication;
using Unity.Services.Core;

namespace Game.Services
{
    public sealed class UgsAuthService : IAuthService
    {
        public Task<AuthResult> SignUpAsync(string username, string password)
        {
            return RunAsync(username, () =>
                AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(username, password));
        }

        public Task<AuthResult> SignInAsync(string username, string password)
        {
            return RunAsync(username, () =>
                AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password));
        }

        public async Task<AuthResult> TryRestoreSessionAsync()
        {
            try
            {
                await EnsureInitializedAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    return AuthResult.Fail(AuthError.Unknown);
                return AuthResult.Ok(PlayerName);
            }
            catch (RequestFailedException ex)
            {
                return AuthResult.Fail(AuthErrorMapper.Map(ex.Message, IsNetwork(ex)));
            }
            catch (Exception)
            {
                return AuthResult.Fail(AuthError.Unknown);
            }
        }

        public void SignOut()
        {
            AuthenticationService.Instance.SignOut(true);
        }

        public bool IsSignedIn => AuthenticationService.Instance.IsSignedIn;

        public string PlayerName
        {
            get
            {
                var name = AuthenticationService.Instance.PlayerName ?? "";
                var hashIndex = name.IndexOf('#');
                return hashIndex >= 0 ? name.Substring(0, hashIndex) : name;
            }
        }

        private static async Task<AuthResult> RunAsync(string username, Func<Task> call)
        {
            try
            {
                await EnsureInitializedAsync();
                if (AuthenticationService.Instance.IsSignedIn)
                    AuthenticationService.Instance.SignOut(true);

                await call();
                return AuthResult.Ok(username);
            }
            catch (RequestFailedException ex)
            {
                return AuthResult.Fail(AuthErrorMapper.Map(ex.Message, IsNetwork(ex)));
            }
            catch (Exception)
            {
                return AuthResult.Fail(AuthError.Unknown);
            }
        }

        private static bool IsNetwork(RequestFailedException ex)
        {
            return ex.ErrorCode == CommonErrorCodes.TransportError
                || ex.ErrorCode == CommonErrorCodes.Timeout;
        }

        private static async Task EnsureInitializedAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();
        }
    }
}
