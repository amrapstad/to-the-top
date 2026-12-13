namespace Game.Core
{
    /// <summary>
    /// The four depth tiers of the cave forest, back to front. See .agent/guides/layering.md section 2:
    /// each tier is smaller, darker and bluer, and its feet are veiled.
    /// </summary>
    public enum TreeTier
    {
        Deep,
        Far,
        Middle,
        Near
    }
}