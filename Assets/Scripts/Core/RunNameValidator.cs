namespace Game.Core
{
    public static class RunNameValidator
    {
        public const int MaxLength = 16;

        /// <summary>
        /// Validates a run name. Returns None when the name is valid.
        /// </summary>
        /// <param name="raw">Raw string from the input field.</param>
        /// <param name="trimmed">The trimmed name, if validation succeeds.</param>
        public static RunError Validate(string raw, out string trimmed)
        {
            trimmed = raw?.Trim() ?? "";

            if (trimmed.Length == 0)
                return RunError.NameEmpty;

            if (trimmed.Length > MaxLength)
                return RunError.NameTooLong;

            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (!char.IsLetterOrDigit(c) && c != ' ')
                    return RunError.NameInvalidChars;
            }

            return RunError.None;
        }
    }
}
