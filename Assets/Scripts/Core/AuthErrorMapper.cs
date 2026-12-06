namespace Game.Core
{
    public static class AuthErrorMapper
    {
        public static AuthError Map(string message, bool isNetworkError)
        {
            if (isNetworkError)
                return AuthError.NoNetwork;

            var lower = (message ?? "").ToLowerInvariant();

            if (lower.Contains("wrong_username_password") || lower.Contains("wrong username"))
                return AuthError.InvalidCredentials;

            if (lower.Contains("username_already") || lower.Contains("already_exists")
                || lower.Contains("entity_exists") || lower.Contains("already exists"))
                return AuthError.NameTaken;

            return AuthError.Unknown;
        }
    }
}
