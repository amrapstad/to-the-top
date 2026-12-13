namespace Game.Core
{
    /// <summary>
    /// Where things stand in the base camp (flat 2D, front view). The view is 640 x 360 px of art at
    /// 32 px per unit: x from -10 to 10, y from -5.625 to 5.625. The camp's ground is the patch
    /// MinX..MaxX, MinY..MaxY near the bottom; everything stands on it by its feet, and lower
    /// on screen means nearer (drawn in front).
    /// </summary>
    public static class CampLayout
    {
        public const float MinX = -7.5f;
        public const float MaxX = 7.5f;
        public const float MinY = -5.5f;
        public const float MaxY = -1.5f;

        /// <summary>A section's footprint on the ground, around its feet.</summary>
        public const float SectionHalfWidth = 1.0f;
        public const float SectionHalfDepth = 0.5f;

        public const float FireX = 0f;
        public const float FireY = -3.40625f;
        public const float FireRadius = 1.0f;

        public const float LanternY = -2.3f;
        public const float LanternLeftX = -2.2f;
        public const float LanternRightX = 2.2f;
        public const float LanternRadius = 0.5f;

        public static bool Contains(float x, float y)
        {
            return MinX <= x && x <= MaxX && MinY <= y && y <= MaxY;
        }

        public static bool Contains(float x, float y, float halfWidth, float halfDepth)
        {
            return Contains(x - halfWidth, y - halfDepth)
                && Contains(x + halfWidth, y - halfDepth)
                && Contains(x - halfWidth, y + halfDepth)
                && Contains(x + halfWidth, y + halfDepth);
        }

        /// <summary>Feet position of each section: Blacksmith and Storage at the back, Kitchen and
        /// Barracks at the front, clear of the Climb button in the bottom-right corner.</summary>
        public static (float x, float y) SectionPosition(CampSection section)
        {
            switch (section)
            {
                case CampSection.Blacksmith: return (-4.5f, -2.0f);
                case CampSection.Storage: return (4.5f, -2.0f);
                case CampSection.Kitchen: return (-2.5f, -4.6875f);
                case CampSection.Barracks: return (2.5f, -4.6875f);
                default: throw new System.ArgumentOutOfRangeException(nameof(section), section, "not a camp building");
            }
        }
    }
}
