namespace Game.Core
{
    public static class CampLayout
    {
        public const float MinX = -7.5f;
        public const float MaxX = 7.5f;
        public const float MinY = -3.5f;
        public const float MaxY = 3.5f;

        public const float SectionHalfWidth = 1.0f;
        public const float SectionHalfDepth = 0.5f;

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
    }
}