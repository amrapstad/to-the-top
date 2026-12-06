namespace Game.Core
{
    /// <summary>Validates usernames and passwords against UGS Username/Password rules.</summary>
    public static class CredentialValidator
    {
        public static string ValidateUsername(string username)
        {
            if (string.IsNullOrEmpty(username))
                return "Enter a username.";

            if (username.Length < 3 || username.Length > 20)
                return "Username must be 3-20 characters.";

            for (int i = 0; i < username.Length; i++)
            {
                char c = username[i];
                bool ok = (c >= 'a' && c <= 'z')
                       || (c >= 'A' && c <= 'Z')
                       || (c >= '0' && c <= '9')
                       || c == '.' || c == '-' || c == '_' || c == '@';
                if (!ok)
                    return "Username may only use letters, digits and . - _ @";
            }

            return null;
        }

        public static string ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                return "Enter a password.";

            if (password.Length < 8 || password.Length > 30)
                return "Password must be 8-30 characters.";

            bool hasUpper = false;
            bool hasLower = false;
            bool hasDigit = false;
            bool hasSymbol = false;

            for (int i = 0; i < password.Length; i++)
            {
                char c = password[i];
                if (char.IsUpper(c)) hasUpper = true;
                else if (char.IsLower(c)) hasLower = true;
                else if (char.IsDigit(c)) hasDigit = true;
                else hasSymbol = true;
            }

            if (!hasUpper)
                return "Password needs an uppercase letter.";
            if (!hasLower)
                return "Password needs a lowercase letter.";
            if (!hasDigit)
                return "Password needs a digit.";
            if (!hasSymbol)
                return "Password needs a symbol.";

            return null;
        }
    }
}
