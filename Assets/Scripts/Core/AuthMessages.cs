namespace Game.Core
{
    public static class AuthMessages
    {
        public static string For(AuthError error)
        {
            switch (error)
            {
                case AuthError.InvalidCredentials: return "Wrong username or password.";
                case AuthError.NameTaken:          return "That username is already taken.";
                case AuthError.NoNetwork:          return "No connection. Check your internet and try again.";
                case AuthError.Unknown:            return "Something went wrong. Please try again.";
                case AuthError.None:               return "";
                default:                           return "";
            }
        }
    }
}
