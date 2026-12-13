namespace Game.Core
{
    /// <summary>
    /// One tree in the camp forest. X, Y are the feet position (lower Y = nearer, drawn in front);
    /// Variant selects CaveTree0..5 (0-1 far, 2-3 mid, 4-5 near); Detail is 0 (farthest) to 1 (nearest)
    /// and drives the tint.
    /// </summary>
    public readonly struct TreePlacement
    {
        public float X { get; }
        public float Y { get; }
        public int Variant { get; }
        public float Detail { get; }

        public TreePlacement(float x, float y, int variant, float detail)
        {
            X = x;
            Y = y;
            Variant = variant;
            Detail = detail;
        }
    }
}