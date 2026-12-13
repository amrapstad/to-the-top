namespace Game.Core
{
    /// <summary>
    /// One tree in the camp forest's back strip. X, Y are the feet position (higher Y = farther, drawn
    /// behind); Variant 0..2 selects SwampTree, SwampTree2 or SwampTree3; Scale runs from 0.6 (far) to
    /// 1.0 (near); Mirror flips the sprite; Detail is 0 (farthest) to 1 (nearest) and drives the tint.
    /// </summary>
    public readonly struct TreePlacement
    {
        public float X { get; }
        public float Y { get; }
        public int Variant { get; }
        public float Scale { get; }
        public bool Mirror { get; }
        public float Detail { get; }

        public TreePlacement(float x, float y, int variant, float scale, bool mirror, float detail)
        {
            X = x;
            Y = y;
            Variant = variant;
            Scale = scale;
            Mirror = mirror;
            Detail = detail;
        }
    }
}