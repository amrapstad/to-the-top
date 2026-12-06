using System;
using System.Threading.Tasks;
using Game.Core;

namespace Game.Tests.EditMode
{
    public class FakeAuthService : IAuthService
    {
        public AuthResult NextResult = AuthResult.Ok("bob");
        public TaskCompletionSource<AuthResult> Pending;
        public int SignUpCalls;
        public int SignInCalls;
        public int RestoreCalls;
        public int SignOutCalls;
        public string LastUsername;
        public string LastPassword;

        public bool IsSignedIn => false;
        public string PlayerName => null;

        public Task<AuthResult> SignUpAsync(string username, string password)
        {
            SignUpCalls++;
            LastUsername = username;
            LastPassword = password;
            if (Pending != null)
                return Pending.Task;
            return Task.FromResult(NextResult);
        }

        public Task<AuthResult> SignInAsync(string username, string password)
        {
            SignInCalls++;
            LastUsername = username;
            LastPassword = password;
            if (Pending != null)
                return Pending.Task;
            return Task.FromResult(NextResult);
        }

        public Task<AuthResult> TryRestoreSessionAsync()
        {
            RestoreCalls++;
            if (Pending != null)
                return Pending.Task;
            return Task.FromResult(NextResult);
        }

        public void SignOut()
        {
            SignOutCalls++;
        }
    }
}
