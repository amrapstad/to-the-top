namespace Game.Core
{
    /// <summary>
    /// The depth stack: every sprite and particle sorting order in the game, back to front, on the one
    /// sorting layer (Default). Builders and layouts use these names, never loose numbers.
    /// See .agent/guides/layering.md for what belongs in each slot and how depth looks in each tier.
    /// </summary>
    public static class SortingOrders
    {
        // ---- the cave backdrop and the depth tiers behind the floor (tinted, downscaling allowed)

        /// <summary>The opaque dark void at the very back (CaveLayer1Void).</summary>
        public const int Void = -14;
        /// <summary>Deep trees: smallest, darkest tint, veiled by the deep smoke.</summary>
        public const int DeepTrees = -13;
        /// <summary>The deep smoke band that veils the deep trees.</summary>
        public const int DeepSmoke = -12;
        /// <summary>Far trees: veiled by the cave's fog layer.</summary>
        public const int FarTrees = -11;
        /// <summary>The cave's misty glow (CaveLayer2Fog).</summary>
        public const int FogLayer = -10;
        /// <summary>Far, hazy pillars and ceiling (CaveLayer3BackPillars).</summary>
        public const int BackPillars = -9;
        /// <summary>Middle trees: the front pillars pass in front of them.</summary>
        public const int MiddleTrees = -8;
        /// <summary>The middle smoke band over the middle trees' roots.</summary>
        public const int MiddleSmoke = -7;
        /// <summary>Near dark pillars, ceiling and ledges (CaveLayer4FrontPillars).</summary>
        public const int FrontPillars = -6;
        /// <summary>Magic wisps drifting in front of the pillars, behind the cave glows.</summary>
        public const int BackWisps = -5;
        /// <summary>Cave glows (unlit FxGlow sprites), their spores and the stalactite drips.</summary>
        public const int CaveGlows = -4;

        // ---- the floor tier: full colour, scale 1, lit and shadowed

        /// <summary>The ground sprite the camp stands on.</summary>
        public const int Floor = 0;
        /// <summary>Everything standing on the floor (props, sections, near trees, characters), Y-sorted
        /// by the pivot at their feet: lower on screen is drawn in front.</summary>
        public const int Props = 1;

        // ---- effects in front of the floor tier

        /// <summary>Low ground mist drifting over the floor.</summary>
        public const int GroundMist = 3;
        /// <summary>Fire smoke and dust motes in the light.</summary>
        public const int FrontSmoke = 4;
        /// <summary>Wisps at the screen's sides, in front of the props.</summary>
        public const int SideWisps = 5;
        /// <summary>Fire embers and sparks: the front-most looping effects.</summary>
        public const int Sparks = 6;
        /// <summary>One-shot burst effects spawned during play (AnimationBuilderKit.BuildBurstEffectIfMissing).</summary>
        public const int Bursts = 10;

        /// <summary>Inside a SortingGroup (e.g. a camp section): the hover outline behind the art.</summary>
        public const int GroupOutline = 0;
        /// <summary>Inside a SortingGroup: the object's own art.</summary>
        public const int GroupArt = 1;
    }
}
