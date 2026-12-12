using System;

namespace Game.Core
{
    public static class CampModel
    {
        public const string ComingSoon = "Coming soon";

        public static string Resolve(CampSection section)
        {
            switch (section)
            {
                case CampSection.Blacksmith:
                case CampSection.Storage:
                case CampSection.Kitchen:
                case CampSection.Barracks:
                case CampSection.ClimbTower:
                    return ComingSoon;
                default:
                    throw new ArgumentOutOfRangeException(nameof(section), section, "Unknown camp section");
            }
        }

        public static string Name(CampSection section)
        {
            switch (section)
            {
                case CampSection.Blacksmith:
                    return "Blacksmith";
                case CampSection.Storage:
                    return "Storage";
                case CampSection.Kitchen:
                    return "Kitchen";
                case CampSection.Barracks:
                    return "Barracks";
                case CampSection.ClimbTower:
                    return "Climb tower";
                default:
                    throw new ArgumentOutOfRangeException(nameof(section), section, "Unknown camp section");
            }
        }
    }
}