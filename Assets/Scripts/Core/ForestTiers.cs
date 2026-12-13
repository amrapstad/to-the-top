using System;

namespace Game.Core
{
    /// <summary>
    /// How one forest tier looks: how many trees, where their feet sit, how big they are (and how big the
    /// 1-in-5 "tall" ones are), which sorting order they use and which tint gives them their depth.
    /// </summary>
    public readonly struct TierSpec
    {
        public int Count { get; }
        public float MinY { get; }
        public float MaxY { get; }
        public float MinScale { get; }
        public float MaxScale { get; }
        public float TallScale { get; }
        public int Order { get; }
        public float TintR { get; }
        public float TintG { get; }
        public float TintB { get; }

        public TierSpec(int count, float minY, float maxY, float minScale, float maxScale,
            float tallScale, int order, float tintR, float tintG, float tintB)
        {
            Count = count;
            MinY = minY;
            MaxY = maxY;
            MinScale = minScale;
            MaxScale = maxScale;
            TallScale = tallScale;
            Order = order;
            TintR = tintR;
            TintG = tintG;
            TintB = tintB;
        }
    }

    /// <summary>
    /// The tier table for the cave forest's swamp trees (.agent/guides/layering.md section 2). Orders come
    /// from SortingOrders, never from loose numbers. Sizes are fractions of the art: floor-tier (near) trees
    /// are always scale 1 and are never upscaled.
    /// </summary>
    public static class ForestTiers
    {
        /// <summary>Deep 24 + Far 20 + Middle 11 + Near 4.</summary>
        public const int TotalCount = 59;

        /// <summary>X range every tier spreads across.</summary>
        public const float MinX = -9.8f;
        public const float MaxX = 9.8f;

        // Near trees stand at fixed floor-tier spots, in order of tree number.
        public static readonly float[] NearX = { -9.4f, -8.5f, 8.4f, 9.3f };
        public static readonly float[] NearY = { -3.2f, -1.9f, -3.0f, -1.8f };
        /// <summary>Variant index per near tree: Tall, SwampTree, Short, SwampTree2.</summary>
        public static readonly int[] NearVariant = { 3, 0, 4, 1 };
        public static readonly bool[] NearMirror = { false, true, false, true };

        public static TierSpec Get(TreeTier tier)
        {
            switch (tier)
            {
                case TreeTier.Deep:
                    return new TierSpec(24, -0.05f, 0.25f, 0.25f, 0.43f, 0.60f,
                        SortingOrders.DeepTrees, 0.28f, 0.31f, 0.52f);
                case TreeTier.Far:
                    return new TierSpec(20, -0.6f, -0.25f, 0.38f, 0.58f, 0.78f,
                        SortingOrders.FarTrees, 0.40f, 0.43f, 0.66f);
                case TreeTier.Middle:
                    return new TierSpec(11, -1.3f, -1.1f, 0.58f, 0.80f, 1.0f,
                        SortingOrders.MiddleTrees, 0.60f, 0.62f, 0.80f);
                case TreeTier.Near:
                    return new TierSpec(4, -3.2f, -1.8f, 1f, 1f, 1f,
                        SortingOrders.Props, 1f, 1f, 1f);
                default:
                    throw new ArgumentOutOfRangeException(nameof(tier), tier, "unknown tree tier");
            }
        }
    }
}