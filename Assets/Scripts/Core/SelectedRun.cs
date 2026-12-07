namespace Game.Core
{
    public static class SelectedRun
    {
        public static RunData Current { get; private set; }

        public static bool HasRun => Current != null;

        public static string Name => Current?.Name;

        public static string ClassId => Current?.ClassId;

        public static void Set(RunData run)
        {
            if (run == null)
            {
                throw new System.ArgumentNullException(nameof(run));
            }
            Current = run;
        }

        public static void Clear()
        {
            Current = null;
        }
    }
}
