using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Seeded placement of the cave forest around the camp. Trees are sampled in depth bands so the
    /// full variant set always appears, and every candidate must clear the camp's exclusion zones.
    /// </summary>
    public static class ForestLayout
    {
        public const int VariantCount = 6;

        public const float TreeHalfWidth = 0.6f;
        public const float TreeHalfDepth = 0.3f;

        public const float MinX = -9.4f;
        public const float MaxX = 9.4f;
        public const float MinY = -5.2f;
        public const float MaxY = 3.2f;

        public const float DetailTopY = 3.5f;
        public const float DetailHeight = 4.5f;

        private const int MaxTries = 1000;

        public static IReadOnlyList<TreePlacement> Generate(int seed, int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "count must be >= 0");
            }

            var rng = new Random(seed);
            var placements = new List<TreePlacement>(count);
            for (int i = 0; i < count; i++)
            {
                int band = i % 3;
                int variant = band * 2 + (i / 3) % 2;
                GetBandYRange(band, out float yMin, out float yMax);

                bool placed = false;
                for (int tryCount = 0; tryCount < MaxTries; tryCount++)
                {
                    float x = MinX + (MaxX - MinX) * (float)rng.NextDouble();
                    float y = yMin + (yMax - yMin) * (float)rng.NextDouble();
                    if (IsClear(x, y))
                    {
                        placements.Add(new TreePlacement(x, y, variant, DetailAt(y)));
                        placed = true;
                        break;
                    }
                }

                if (!placed)
                {
                    throw new InvalidOperationException("no room for tree");
                }
            }

            return placements;
        }

        /// <summary>0 for the farthest trees (Y = DetailTopY), 1 for the nearest (Y = DetailTopY - DetailHeight).</summary>
        public static float DetailAt(float y)
        {
            float detail = (DetailTopY - y) / DetailHeight;
            return Math.Min(1f, Math.Max(0f, detail));
        }

        /// <summary>False when the tree's footprint overlaps a section, the fire, a lantern or a button.</summary>
        public static bool IsClear(float x, float y)
        {
            foreach (CampSection section in new[] { CampSection.Blacksmith, CampSection.Storage, CampSection.Kitchen, CampSection.Barracks })
            {
                var (sx, sy) = CampLayout.SectionPosition(section);
                if (RectOverlapsRect(x, y, TreeHalfWidth, TreeHalfDepth,
                        sx - CampLayout.SectionHalfWidth, sx + CampLayout.SectionHalfWidth,
                        sy - CampLayout.SectionHalfDepth, sy + CampLayout.SectionHalfDepth))
                {
                    return false;
                }
            }

            if (RectOverlapsCircle(x, y, TreeHalfWidth, TreeHalfDepth, CampLayout.FireX, CampLayout.FireY, CampLayout.FireRadius))
            {
                return false;
            }

            if (RectOverlapsCircle(x, y, TreeHalfWidth, TreeHalfDepth, CampLayout.LanternLeftX, CampLayout.LanternY, CampLayout.LanternRadius))
            {
                return false;
            }

            if (RectOverlapsCircle(x, y, TreeHalfWidth, TreeHalfDepth, CampLayout.LanternRightX, CampLayout.LanternY, CampLayout.LanternRadius))
            {
                return false;
            }

            if (RectOverlapsRect(x, y, TreeHalfWidth, TreeHalfDepth, 6f, 10f, -5.6f, -4f))
            {
                return false;
            }

            if (RectOverlapsRect(x, y, TreeHalfWidth, TreeHalfDepth, -10f, -6f, 4.6f, 5.6f))
            {
                return false;
            }

            return true;
        }

        private static void GetBandYRange(int band, out float yMin, out float yMax)
        {
            switch (band)
            {
                case 0: yMin = 2.0f; yMax = 3.2f; break;
                case 1: yMin = 0.8f; yMax = 1.7f; break;
                default: yMin = MinY; yMax = 0.5f; break;
            }
        }

        private static bool RectOverlapsRect(float cx, float cy, float hw, float hd, float minX, float maxX, float minY, float maxY)
        {
            return Math.Abs(cx - (minX + maxX) * 0.5f) < hw + (maxX - minX) * 0.5f
                && Math.Abs(cy - (minY + maxY) * 0.5f) < hd + (maxY - minY) * 0.5f;
        }

        private static bool RectOverlapsCircle(float cx, float cy, float hw, float hd, float circleX, float circleY, float radius)
        {
            float nearestX = Math.Max(cx - hw, Math.Min(circleX, cx + hw));
            float nearestY = Math.Max(cy - hd, Math.Min(circleY, cy + hd));
            float dx = circleX - nearestX;
            float dy = circleY - nearestY;
            return dx * dx + dy * dy < radius * radius;
        }
    }
}