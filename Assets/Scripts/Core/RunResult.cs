namespace Game.Core
{
    public sealed class RunResult
    {
        public bool Success { get; }
        public RunError Error { get; }
        public string Message { get; }
        public RunData Run { get; }

        private RunResult(bool success, RunError error, string message, RunData run)
        {
            Success = success;
            Error = error;
            Message = message;
            Run = run;
        }

        public static RunResult Ok(RunData run)
        {
            return new RunResult(true, RunError.None, "", run);
        }

        public static RunResult Fail(RunError error)
        {
            if (error == RunError.None)
                throw new System.ArgumentException("Cannot create a fail result with RunError.None");

            string message = error switch
            {
                RunError.Full => "All 3 slots are used. Delete a run first.",
                RunError.InvalidSlot => "Invalid slot.",
                RunError.SlotTaken => "That slot is already used.",
                RunError.SlotEmpty => "That slot is empty.",
                RunError.NameEmpty => "Enter a name.",
                RunError.NameTooLong => "Name can be at most 16 characters.",
                RunError.NameInvalidChars => "Use only letters, numbers and spaces.",
                RunError.UnknownClass => "Pick a class.",
                _ => ""
            };

            return new RunResult(false, error, message, null);
        }
    }
}
