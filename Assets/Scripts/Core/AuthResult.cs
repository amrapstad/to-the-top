namespace Game.Core
{
    public sealed class AuthResult
    {
        public bool Success { get; }
        public AuthError Error { get; }
        public string PlayerName { get; }

        private AuthResult(bool success, AuthError error, string playerName)
        {
            Success = success;
            Error = error;
            PlayerName = playerName;
        }

        public static AuthResult Ok(string playerName)
        {
            return new AuthResult(true, AuthError.None, playerName);
        }

        public static AuthResult Fail(AuthError error)
        {
            return new AuthResult(false, error, null);
        }
    }
}
