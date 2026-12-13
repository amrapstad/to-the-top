namespace Game.Core
{
    /// <summary>
    /// One tree in the camp forest. X, Y are the feet position (higher Y = farther, drawn behind);
    /// Variant 0..4 selects SwampTree, SwampTree2, SwampTree3, SwampTreeTall or SwampTreeShort;
    /// Scale is a fraction of the art (never above 1: floor-tier art is shown at scale 1 and only
    /// downscaling happens in the tinted tiers); Mirror flips the sprite; Tier, Order and the tint
    /// give the tree its depth (.agent/guides/layering.md section 2).
    /// </summary>
    public readonly struct TreePlacement
    {
        public float X { get; }
        public float Y { get; }
        public int Variant { get; }
        public float Scale { get; }
        public bool Mirror { get; }
        public TreeTier Tier { get; }
        public int Order { get; }
        public float TintR { get; }
        public float TintG { get; }
        public float TintB { get; }

        public TreePlacement(float x, float y, int variant, float scale, bool mirror, TreeTier tier,
            int order, float tintR, float tintG, float tintB)
        {
            X = x;
            Y = y;
            Variant = variant;
            Scale = scale;
            Mirror = mirror;
            Tier = tier;
            Order = order;
            TintR = tintR;
            TintG = tintG;
            TintB = tintB;
        }
    }
}
