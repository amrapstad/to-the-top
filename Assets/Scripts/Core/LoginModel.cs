using System;
using System.Threading.Tasks;

namespace Game.Core
{
    public sealed class LoginModel
    {
        private readonly IAuthService _authService;

        public LoginState State { get; private set; }
        public string ErrorMessage { get; private set; }
        public string PlayerName { get; private set; }
        public event Action Changed;
        public bool CanSubmit => State != LoginState.Busy;

        public LoginModel(IAuthService authService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            State = LoginState.Idle;
            ErrorMessage = "";
            PlayerName = null;
        }

        public async Task SignInAsync(string username, string password)
        {
            await RunAsync(username, password, signUp: false);
        }

        public async Task SignUpAsync(string username, string password)
        {
            await RunAsync(username, password, signUp: true);
        }

        public async Task TryRestoreAsync()
        {
            if (State == LoginState.Busy)
                return;

            State = LoginState.Busy;
            Changed?.Invoke();

            var result = await _authService.TryRestoreSessionAsync();

            if (result.Success)
            {
                State = LoginState.SignedIn;
                PlayerName = result.PlayerName;
            }
            else
            {
                State = LoginState.Idle;
                ErrorMessage = "";
            }

            Changed?.Invoke();
        }

        private async Task RunAsync(string username, string password, bool signUp)
        {
            // While busy, ignore additional submits (return completed task immediately).
            if (State == LoginState.Busy)
            {
                return;
            }

            // Validate first before calling the service.
            var userError = CredentialValidator.ValidateUsername(username);
            if (userError != null)
            {
                State = LoginState.Error;
                ErrorMessage = userError;
                Changed?.Invoke();
                return;
            }

            string passError = null;
            if (signUp)
            {
                passError = CredentialValidator.ValidatePassword(password);
            }
            else
            {
                // Sign-in: reject only a missing password.
                if (string.IsNullOrEmpty(password))
                    passError = "Enter a password.";
            }

            if (passError != null)
            {
                State = LoginState.Error;
                ErrorMessage = passError;
                Changed?.Invoke();
                return;
            }

            // Now call the service.
            State = LoginState.Busy;
            ErrorMessage = "";
            Changed?.Invoke();

            AuthResult result;
            try
            {
                if (signUp)
                    result = await _authService.SignUpAsync(username, password);
                else
                    result = await _authService.SignInAsync(username, password);
            }
            catch
            {
                result = AuthResult.Fail(AuthError.Unknown);
            }

            if (result.Success)
            {
                State = LoginState.SignedIn;
                PlayerName = result.PlayerName;
            }
            else
            {
                State = LoginState.Error;
                ErrorMessage = AuthMessages.For(result.Error);
            }

            Changed?.Invoke();
        }
    }
}
