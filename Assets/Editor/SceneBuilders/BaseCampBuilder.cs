using System.Collections.Generic;
using Game.Core;
using Game.EditorTools.AssetBuilding;
using Game.EditorTools.SceneBuilding;
using Game.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Game.EditorTools.SceneBuilders
{
    /// <summary>
    /// Builds the BaseCamp scene (#40): the camp on the cave floor, lit by a flickering fire and lanterns with shadows, particles and post-processing (#50). CampScreen finds UI children by exact name, so names here must not change.
    /// Run: Unity -batchmode -quit -projectPath . -executeMethod Game.EditorTools.SceneBuilders.BaseCampBuilder.Build
    /// </summary>
    public static class BaseCampBuilder
    {
        public const string ScenePath = "Assets/Scenes/" + SceneNames.BaseCamp + ".unity";
        private const string ArtFolder = "Assets/Art/Props/";

        private static readonly string[] SectionNames = { "Blacksmith", "Storage", "Kitchen", "Barracks" };

        /// <summary>Creates Assets/Animation/Camp/&lt;name&gt;.controller if missing (also when the scene already exists).</summary>
        private static RuntimeAnimatorController EnsureSectionController(string name)
        {
            var path = ArtFolder + name + ".aseprite";
            AnimationBuilderKit.ImportAseprite(path);
            var clips = AnimationBuilderKit.LoadClips(path);
            return AnimationBuilderKit.CreateControllerIfMissing(
                "Assets/Animation/Camp/" + name + ".controller",
                new AnimationBuilderKit.AnimatorSpec
                {
                    DefaultState = "idle",
                    States = { { "idle", AnimationBuilderKit.Clip(clips, "idle") } }
                });
        }

        public static void Build()
        {
            SortByYAxis();
            foreach (var section in SectionNames) EnsureSectionController(section);
            SceneBuilderKit.BuildSceneIfMissing(ScenePath, Populate);
            SceneBuilderKit.AddToBuildSettings(ScenePath);
        }

        private const string Renderer2DPath = "Assets/Settings/Renderer2D.asset";

        /// <summary>Isometric draw order: the 2D renderer sorts sprites along the Y axis, so a sprite
        /// lower on screen is drawn in front. Set on the renderer asset through Unity.</summary>
        private static void SortByYAxis()
        {
            var renderer = AssetDatabase.LoadMainAssetAtPath(Renderer2DPath);
            if (renderer == null)
            {
                Debug.LogError("BaseCampBuilder: " + Renderer2DPath + " not found; isometric sorting not set.");
                return;
            }
            var so = new SerializedObject(renderer);
            so.FindProperty("m_TransparencySortMode").intValue = (int)TransparencySortMode.CustomAxis;
            so.FindProperty("m_TransparencySortAxis").vector3Value = Vector3.up;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        // Pixel-exact view: 640 x 360 px of art at 32 px per unit (x3 at 1920 x 1080); all art at scale 1.
        private const float ViewHalfHeight = 5.625f;

        // Sorting: every order comes from Game.Core.SortingOrders (the depth stack in
        // .agent/guides/layering.md). Props and sections share SortingOrders.Props and are drawn back
        // to front by their feet (Renderer2D sorts along Y, so lower is in front).

        private const string VolumePath = "Assets/Settings/BaseCampVolume.asset";
        private const string FxFolder = "Assets/Art/Effects/";

        private static readonly Color CaveLight = new Color(0.42f, 0.42f, 0.72f);
        private static readonly Color FireLight = new Color(1f, 0.6f, 0.3f);
        private static readonly Color LanternLight = new Color(1f, 0.76f, 0.42f);
        private static readonly Color GlowTeal = new Color(0.3f, 0.8f, 0.85f);
        private static readonly Color GlowViolet = new Color(0.58f, 0.42f, 0.95f);

        // Lantern lamps hang about 0.7 units above the lantern's feet.
        private static readonly Vector2[] Lanterns =
        {
            new Vector2(CampLayout.LanternLeftX, CampLayout.LanternY),
            new Vector2(CampLayout.LanternRightX, CampLayout.LanternY)
        };

        private const int ForestSeed = 7;

        // The five swamp tree designs, index = TreePlacement.Variant.
        private static readonly string[] TreeSprites = { "SwampTree", "SwampTree2", "SwampTree3", "SwampTreeTall", "SwampTreeShort" };

        // Faint cold glows deep in the cave, between the pillars: (position, colour, pulse phase).
        private static readonly (Vector2 pos, bool teal, float phase)[] CaveGlows =
        {
            (new Vector2(-8.6f, 1.6f), true, 0.0f),
            (new Vector2(-5.4f, 0.4f), false, 0.3f),
            (new Vector2(-1.6f, 1.9f), true, 0.55f),
            (new Vector2(1.9f, 0.6f), false, 0.8f),
            (new Vector2(5.3f, 1.7f), true, 0.15f),
            (new Vector2(8.7f, 0.3f), false, 0.65f),
        };

        // Water drips from stalactite tips onto the cave floor (tip position, floor height).
        private static readonly (Vector2 tip, float floorY)[] Drips =
        {
            (new Vector2(-4.9f, 3.1f), -1.9f),
            (new Vector2(3.4f, 2.6f), -1.9f),
            (new Vector2(7.6f, 3.4f), -2.1f),
        };

        private static void Populate()
        {
            var cam = SceneBuilderKit.AddCamera();
            cam.orthographicSize = ViewHalfHeight;
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.06f);
            cam.gameObject.AddComponent<Physics2DRaycaster>();
            SceneBuilderKit.AddEventSystem();
            var loader = new GameObject("SceneLoader").AddComponent<SceneLoader>();

            // Cave (#51): four full-screen layers, back to front.
            var cave = new GameObject("Cave").transform;
            AddBackdrop(cave, "CaveLayer1Void", SortingOrders.Void);
            AddBackdrop(cave, "CaveLayer2Fog", SortingOrders.FogLayer);
            AddBackdrop(cave, "CaveLayer3BackPillars", SortingOrders.BackPillars);
            AddBackdrop(cave, "CaveLayer4FrontPillars", SortingOrders.FrontPillars);

            // Ground: a worn patch of the cave's own floor, fading into the backdrop at its edges.
            var ground = new GameObject("Ground").transform;
            var floor = new GameObject("Floor");
            floor.transform.SetParent(ground, false);
            floor.transform.position = new Vector3(0f, -ViewHalfHeight, 0f);
            var floorRenderer = floor.AddComponent<SpriteRenderer>();
            floorRenderer.sprite = LoadFeet("CampCaveFloor");
            floorRenderer.sortingOrder = SortingOrders.Floor;

            var props = new GameObject("Props").transform;
            props.SetParent(ground, false);
            AddProp(props, "Campfire", CampLayout.FireX, CampLayout.FireY, castShadow: false);
            foreach (var lantern in Lanterns) AddProp(props, "Lantern", lantern.x, lantern.y);
            AddProp(props, "Banner", -7.0f, -2.6f);
            AddProp(props, "Banner", 7.0f, -2.6f);
            AddProp(props, "Rock", -6.3f, -4.7f);
            AddProp(props, "Rock", 6.2f, -3.9f);
            AddProp(props, "Rock", -0.6f, -5.3f);

            AddSection(props, "Blacksmith", CampSection.Blacksmith);
            AddSection(props, "Storage", CampSection.Storage);
            AddSection(props, "Kitchen", CampSection.Kitchen);
            AddSection(props, "Barracks", CampSection.Barracks);

            BuildForest(ground);
            BuildLights();
            BuildEffects();
            AtmosphereKit.AddPostProcessing(cam, VolumePath, bloom: 0.9f, vignette: 0.28f,
                                            shadowTint: new Color(0.35f, 0.4f, 0.75f),
                                            highlightTint: new Color(1f, 0.72f, 0.45f));
            BuildUi(loader);
        }

        /// <summary>The cave forest in four depth tiers (Deep 24, Far 20, Middle 11, Near 4) from
        /// ForestLayout: each tier's sorting order, tint and scale come from ForestTiers; only the near
        /// trees stand on the floor and cast shadows.</summary>
        private static void BuildForest(Transform ground)
        {
            var forest = new GameObject("Forest");
            forest.transform.SetParent(ground, false);
            var tierParents = new Dictionary<TreeTier, Transform>();
            foreach (var tier in new[] { TreeTier.Deep, TreeTier.Far, TreeTier.Middle, TreeTier.Near })
            {
                var parent = new GameObject(tier.ToString()).transform;
                parent.SetParent(forest.transform, false);
                tierParents[tier] = parent;
            }
            var soft = LoadFx("FxSoft");
            foreach (var t in ForestLayout.Generate(ForestSeed))
            {
                var go = new GameObject(TreeSprites[t.Variant]);
                go.transform.SetParent(tierParents[t.Tier], false);
                go.transform.position = new Vector3(t.X, t.Y, 0f);
                go.transform.localScale = new Vector3(t.Scale, t.Scale, 1f);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = LoadFeet(TreeSprites[t.Variant]);
                renderer.flipX = t.Mirror;
                renderer.sortingOrder = t.Order;
                renderer.spriteSortPoint = SpriteSortPoint.Pivot;
                renderer.color = new Color(t.TintR, t.TintG, t.TintB);
                if (t.Tier == TreeTier.Near)
                    AtmosphereKit.AddShadowCaster(go);
                if (t.Tier == TreeTier.Middle)
                    AtmosphereKit.AddGroundShadow(renderer, soft, 1.5f * t.Scale, 0.35f);
                else if (t.Tier == TreeTier.Near)
                    AtmosphereKit.AddGroundShadow(renderer, soft, 1.5f * t.Scale, 0.6f);
            }
        }

        /// <summary>The cave is eerie dark but never black; the campfire is the main light and with
        /// the lanterns it flickers and throws shadows; faint cold glows breathe deep in the cave.</summary>
        private static void BuildLights()
        {
            var lights = new GameObject("Lights").transform;
            AtmosphereKit.AddGlobalLight(lights, "CaveLight", CaveLight, 0.34f);

            var fire = AtmosphereKit.AddPointLight(lights, "FireLight",
                new Vector2(CampLayout.FireX, CampLayout.FireY + 0.35f), FireLight, 2.3f, 8.5f, 0.5f);
            AtmosphereKit.CastShadows(fire, 0.85f, 0.55f);
            AtmosphereKit.AddFlicker(fire, seed: 1, speed: 6f, intensityAmount: 0.2f, radiusAmount: 0.06f, sway: 0.05f);

            for (var i = 0; i < Lanterns.Length; i++)
            {
                var lamp = AtmosphereKit.AddPointLight(lights, "LanternLight",
                    Lanterns[i] + new Vector2(0f, 0.7f), LanternLight, 1.4f, 3.8f, 0.55f);
                AtmosphereKit.CastShadows(lamp, 0.7f, 0.5f);
                AtmosphereKit.AddFlicker(lamp, seed: 20 + i * 13, speed: 3.5f, intensityAmount: 0.1f,
                                         radiusAmount: 0.03f, sway: 0f);
            }

            var glows = new GameObject("CaveGlows").transform;
            glows.SetParent(lights, false);
            foreach (var (pos, teal, phase) in CaveGlows)
            {
                var colour = teal ? GlowTeal : GlowViolet;
                var period = 7f + phase * 3f;
                var glow = AtmosphereKit.AddPointLight(glows, "CaveGlow", pos, colour, 0.8f, 3.6f, 0.7f);
                AtmosphereKit.AddPulse(glow, period, phase, min: 0.5f, max: 1.1f);
                AddGlowSprite(glow.transform, colour, period, phase);
            }
        }

        /// <summary>The visible glow itself: a soft dithered disc that glows by itself (unlit, so it
        /// shows on the dark cave wall) and breathes in step with its light.</summary>
        private static void AddGlowSprite(Transform light, Color colour, float period, float phase)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(light, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadFx("FxGlow");
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            renderer.color = new Color(colour.r, colour.g, colour.b, 0.3f);
            renderer.sortingOrder = SortingOrders.CaveGlows;

            var pulse = go.AddComponent<GlowPulseBehaviour>();
            var so = new SerializedObject(pulse);
            so.FindProperty("_halo").objectReferenceValue = renderer;
            so.FindProperty("_phase").floatValue = phase;
            so.FindProperty("_period").floatValue = period;
            so.FindProperty("_min").floatValue = 0.15f;
            so.FindProperty("_max").floatValue = 0.4f;
            so.FindProperty("_scaleBoost").floatValue = 0f; // keep the pixels crisp: only brightness breathes
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Fire embers, spark bursts and smoke; dust in the light; low mist; spores near the
        /// cave glows; water dripping from stalactites; forest smoke bands and magic wisps.</summary>
        private static void BuildEffects()
        {
            var fx = new GameObject("Effects").transform;
            var pixel = LoadFx("FxPixel");
            var fireTop = new Vector2(CampLayout.FireX, CampLayout.FireY + 0.35f);

            var embers = AtmosphereKit.NewParticles(fx, "Embers", fireTop, LoadFx("FxSoft"), lit: false, sortingOrder: SortingOrders.Sparks, maxParticles: 60);
            var em = embers.main;
            em.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            em.startSize = new ParticleSystem.MinMaxCurve(AtmosphereKit.Pixel * 1f, AtmosphereKit.Pixel * 2f);
            em.startColor = new Color(3f, 1.9f, 0.8f);
            var ee = embers.emission; ee.rateOverTime = 10f;
            AtmosphereKit.Box(embers, new Vector2(0.6f, 0.1f));
            AtmosphereKit.Velocity(embers, new Vector2(-0.15f, 0.7f), new Vector2(0.15f, 1.5f));
            AtmosphereKit.Wander(embers, 0.35f, 0.6f);
            AtmosphereKit.FadeInOut(embers, 0.08f, 0.6f, Color.white, new Color(1f, 0.35f, 0.2f));

            var sparks = AtmosphereKit.NewParticles(fx, "Sparks", fireTop, pixel, lit: false, sortingOrder: SortingOrders.Sparks, maxParticles: 40);
            var sm = sparks.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            sm.gravityModifier = 0.5f;
            sm.startColor = new Color(4f, 3f, 1.4f);
            var se = sparks.emission;
            se.SetBursts(new[] { new ParticleSystem.Burst(1.5f, new ParticleSystem.MinMaxCurve(5, 10), 0, 3.7f) { probability = 0.85f } });
            AtmosphereKit.ConeUp(sparks, 30f, 0.1f);
            AtmosphereKit.FadeInOut(sparks, 0.02f, 0.5f, Color.white, new Color(1f, 0.5f, 0.2f));

            var smoke = AtmosphereKit.NewParticles(fx, "Smoke", fireTop + new Vector2(0f, 0.3f), LoadFx("FxSmoke"), lit: true, sortingOrder: SortingOrders.FrontSmoke, maxParticles: 30);
            var km = smoke.main;
            km.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 6.5f);
            km.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            km.startColor = new Color(0.62f, 0.58f, 0.66f);
            var ke = smoke.emission; ke.rateOverTime = 2.5f;
            AtmosphereKit.Velocity(smoke, new Vector2(-0.08f, 0.35f), new Vector2(0.12f, 0.6f));
            AtmosphereKit.Wander(smoke, 0.25f, 0.3f);
            AtmosphereKit.Grow(smoke, 0.6f, 2.2f);
            AtmosphereKit.FadeInOut(smoke, 0.15f, 0.5f, Color.white, Color.white, 0.6f);
            AtmosphereKit.RandomFlip(smoke); // mirrored, never rotated, so the pixels stay crisp

            var dust = AtmosphereKit.NewParticles(fx, "Dust", new Vector2(0f, -3.2f), pixel, lit: true, sortingOrder: SortingOrders.FrontSmoke, maxParticles: 80);
            var dm = dust.main;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(8f, 13f);
            dm.startColor = new Color(0.95f, 0.9f, 0.8f);
            var de = dust.emission; de.rateOverTime = 5f;
            AtmosphereKit.Box(dust, new Vector2(15f, 4f));
            AtmosphereKit.Velocity(dust, new Vector2(-0.05f, -0.03f), new Vector2(0.05f, 0.05f));
            AtmosphereKit.Wander(dust, 0.12f, 0.2f);
            AtmosphereKit.FadeInOut(dust, 0.2f, 0.8f, Color.white, Color.white, 0.9f);

            var mist = AtmosphereKit.NewParticles(fx, "Mist", new Vector2(0f, -4.6f), LoadFx("FxMist"), lit: true, sortingOrder: SortingOrders.GroundMist, maxParticles: 24);
            var mm = mist.main;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(14f, 20f);
            mm.startSize = new ParticleSystem.MinMaxCurve(3f, 5f);
            mm.startColor = new Color(0.72f, 0.72f, 0.88f);
            var me = mist.emission; me.rateOverTime = 0.9f;
            AtmosphereKit.Box(mist, new Vector2(22f, 1.2f));
            AtmosphereKit.Velocity(mist, new Vector2(0.06f, 0f), new Vector2(0.16f, 0.02f));
            AtmosphereKit.FadeInOut(mist, 0.25f, 0.7f, Color.white, Color.white, 0.3f);

            foreach (var (pos, teal, _) in CaveGlows)
            {
                var spores = AtmosphereKit.NewParticles(fx, "Spores", pos, pixel, lit: false, sortingOrder: SortingOrders.CaveGlows, maxParticles: 12);
                var pm = spores.main;
                pm.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
                pm.startColor = (teal ? GlowTeal : GlowViolet) * 1.6f;
                var pe = spores.emission; pe.rateOverTime = 0.6f;
                var shape = spores.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 1.4f;
                AtmosphereKit.Velocity(spores, new Vector2(-0.04f, 0.02f), new Vector2(0.04f, 0.08f));
                AtmosphereKit.Wander(spores, 0.1f, 0.25f);
                AtmosphereKit.FadeInOut(spores, 0.3f, 0.6f, Color.white, Color.white, 0.9f);
            }

            foreach (var (tip, floorY) in Drips)
                AddDrip(fx, pixel, tip, floorY);

            // Forest atmosphere (presets only): lit smoke veils the deep and middle trees,
            // unlit teal/violet/green wisps drift across the back and at both sides.
            var smokeSprite = LoadFx("FxSmoke");
            var softSprite = LoadFx("FxSoft");
            AtmosphereKit.SmokeBand(fx, "DeepSmoke", -0.05f, SortingOrders.DeepSmoke, smokeSprite, new Color(0.5f, 0.55f, 0.85f), 0.22f);
            AtmosphereKit.SmokeBand(fx, "MiddleSmoke", -1.1f, SortingOrders.MiddleSmoke, smokeSprite, new Color(0.55f, 0.6f, 0.85f), 0.2f);
            AtmosphereKit.Wisps(fx, "BackWisps", new Vector2(0f, 0.2f), new Vector2(19f, 2.4f), 28, SortingOrders.BackWisps, softSprite);
            AtmosphereKit.Wisps(fx, "SideWispsLeft", new Vector2(-8.7f, -1.6f), new Vector2(2.4f, 2.6f), 5, SortingOrders.SideWisps, softSprite, 5, 9);
            AtmosphereKit.Wisps(fx, "SideWispsRight", new Vector2(8.7f, -1.6f), new Vector2(2.4f, 2.6f), 5, SortingOrders.SideWisps, softSprite, 5, 9);
        }

        /// <summary>A drop now and then from a stalactite tip, with a tiny splash where it lands.</summary>
        private static void AddDrip(Transform parent, Sprite pixel, Vector2 tip, float floorY)
        {
            const float gravity = 1.2f;
            var fallTime = Mathf.Sqrt(2f * (tip.y - floorY) / (9.81f * gravity));
            var water = new Color(0.7f, 0.85f, 1f) * 1.2f;

            var drip = AtmosphereKit.NewParticles(parent, "Drip", tip, pixel, lit: false, sortingOrder: SortingOrders.CaveGlows, maxParticles: 4);
            var main = drip.main;
            main.startLifetime = fallTime;
            main.gravityModifier = gravity;
            main.startColor = water;
            var emission = drip.emission; emission.rateOverTime = 0.22f;

            var splash = AtmosphereKit.NewParticles(drip.transform, "Splash", tip, pixel, lit: false, sortingOrder: SortingOrders.CaveGlows, maxParticles: 12);
            var sm = splash.main;
            sm.loop = false;
            sm.prewarm = false;
            sm.playOnAwake = false;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.35f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            sm.gravityModifier = 1f;
            sm.startColor = water;
            var spe = splash.emission;
            spe.SetBursts(new[] { new ParticleSystem.Burst(0f, 3) });
            AtmosphereKit.ConeUp(splash, 60f, 0.02f);

            var subs = drip.subEmitters;
            subs.enabled = true;
            subs.AddSubEmitter(splash, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing);
        }

        private static Sprite LoadFx(string name)
        {
            return AnimationBuilderKit.ImportStaticSprite(FxFolder + name + ".aseprite", SpriteAlignment.Center);
        }

        private static Sprite Load(string name)
        {
            return AnimationBuilderKit.ImportStaticSprite(ArtFolder + name + ".aseprite", SpriteAlignment.Center);
        }

        private static Sprite LoadFeet(string name)
        {
            return AnimationBuilderKit.ImportStaticSprite(ArtFolder + name + ".aseprite", SpriteAlignment.BottomCenter);
        }

        private static void AddBackdrop(Transform parent, string artName, int order)
        {
            var go = new GameObject(artName);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(artName);
            renderer.sortingOrder = order;
        }

        /// <summary>A prop standing with its feet at (x, y).</summary>
        private static void AddProp(Transform parent, string artName, float x, float y, bool castShadow = true)
        {
            if (!CampLayout.Contains(x, y))
                Debug.LogError("BaseCampBuilder: prop " + artName + " is outside the camp patch.");
            var go = new GameObject(artName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadFeet(artName);
            renderer.sortingOrder = SortingOrders.Props;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            if (castShadow) AtmosphereKit.AddShadowCaster(go);
        }

        private static void AddSection(Transform parent, string name, CampSection section)
        {
            var (x, y) = CampLayout.SectionPosition(section);
            if (!CampLayout.Contains(x, y, CampLayout.SectionHalfWidth, CampLayout.SectionHalfDepth))
                Debug.LogError("BaseCampBuilder: section " + name + " is outside the camp patch.");

            var path = ArtFolder + name + ".aseprite";
            var controller = EnsureSectionController(name);
            var sprite = AnimationBuilderKit.LoadSprite(path);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(x, y, 0f);
            // One sorting unit at the section's feet, so the outline stays right behind the building.
            var group = root.AddComponent<SortingGroup>();
            group.sortingOrder = SortingOrders.Props;

            var box = root.AddComponent<BoxCollider2D>();
            box.size = sprite.bounds.size;
            box.offset = new Vector2(0f, sprite.bounds.size.y / 2f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var visualRenderer = visual.AddComponent<SpriteRenderer>();
            visualRenderer.sprite = sprite;
            visualRenderer.sortingOrder = SortingOrders.GroupArt;
            AtmosphereKit.AddShadowCaster(visual);
            visual.AddComponent<Animator>().runtimeAnimatorController = controller;

            // Four copies offset by 2 px (0.0625 units at 32 PPU) make a thicker outline; each animates too.
            var outline = new GameObject("Outline");
            outline.transform.SetParent(root.transform, false);
            var offsets = new[]
            {
                new Vector2(-0.0625f, 0f), new Vector2(0.0625f, 0f),
                new Vector2(0f, -0.0625f), new Vector2(0f, 0.0625f)
            };
            foreach (var offset in offsets)
            {
                var copy = new GameObject("OutlineCopy");
                copy.transform.SetParent(outline.transform, false);
                copy.transform.localPosition = offset;
                var copyRenderer = copy.AddComponent<SpriteRenderer>();
                copyRenderer.sprite = sprite;
                copyRenderer.color = new Color(1f, 0.95f, 0.6f);
                copyRenderer.sortingOrder = SortingOrders.GroupOutline;
                copy.AddComponent<Animator>().runtimeAnimatorController = controller;
            }
            outline.SetActive(false);

            var hover = root.AddComponent<SectionHover>();
            var serialized = new SerializedObject(hover);
            serialized.FindProperty("_section").enumValueIndex = (int)section;
            serialized.FindProperty("_outline").objectReferenceValue = outline;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildUi(SceneLoader loader)
        {
            var canvas = SceneBuilderKit.AddCanvas();
            canvas.gameObject.AddComponent<CampScreen>();
            var root = canvas.transform;

            SceneBuilderKit.AddButton(root, "ClimbButton", "Climb tower",
                                      new Vector2(700f, -480f), new Vector2(400f, 100f));
            var back = SceneBuilderKit.AddButton(root, "BackButton", "Back to menu",
                                                 new Vector2(-780f, 480f), new Vector2(300f, 80f));
            SceneBuilderKit.AddClick(back, loader.LoadMenu);

            var panelGo = new GameObject("InfoPanel", typeof(RectTransform));
            var rect = (RectTransform)panelGo.transform;
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            panelGo.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);

            SceneBuilderKit.AddText(rect, "NameText", "", 80, new Vector2(0f, 100f), new Vector2(1200f, 120f));
            SceneBuilderKit.AddText(rect, "SoonText", "", 50, new Vector2(0f, 0f), new Vector2(1200f, 80f));
            SceneBuilderKit.AddButton(rect, "CloseButton", "Close", new Vector2(0f, -150f), new Vector2(300f, 90f));
            panelGo.SetActive(false);
        }
    }
}
