using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Seeded placement of the cave forest as a back strip behind the camp (Y 0.8..3.2, never in front of
    /// or between sections), with one tree design varied by scale, mirror and tint. Every candidate must
    /// clear the camp's exclusion zones.
    /// </summary>
    public static class ForestLayout
    {
        public const int VariantCount = 3;

        public const float TreeHalfWidth = 0.6f;
        public const float TreeHalfDepth = 0.3f;

        public const float MinX = -9.4f;
        public const float MaxX = 9.4f;
        public const float MinY = 0.8f;
        public const float MaxY = 3.2f;

        public const float MinScale = 0.6f;
        public const float MaxScale = 1.0f;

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
                int variant = i % VariantCount;

                bool placed = false;
                for (int tryCount = 0; tryCount < MaxTries; tryCount++)
                {
                    float x = MinX + (MaxX - MinX) * (float)rng.NextDouble();
                    float y = MinY + (MaxY - MinY) * (float)rng.NextDouble();
                    if (IsClear(x, y))
                    {
                        float detail = DetailAt(y);
                        bool mirror = rng.Next(2) == 1;
                        placements.Add(new TreePlacement(x, y, variant, ScaleAt(detail), mirror, detail));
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

        /// <summary>MinScale for Detail 0 (farthest), MaxScale for Detail 1 (nearest).</summary>
        public static float ScaleAt(float detail)
        {
            return MinScale + (MaxScale - MinScale) * Math.Min(1f, Math.Max(0f, detail));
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