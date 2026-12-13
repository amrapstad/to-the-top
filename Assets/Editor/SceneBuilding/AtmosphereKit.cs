using Game.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.EditorTools.SceneBuilding
{
    /// <summary>
    /// Mood for 2D scenes, built by scene builders: URP 2D lights (with flicker, pulse and shadows),
    /// pixel particle effects and post-processing (bloom, vignette, colour grading).
    /// Particles use 32 px per unit sizes, so 1 px = 1/32 unit.
    /// </summary>
    public static class AtmosphereKit
    {
        public const float Pixel = 1f / 32f;

        private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // ------------------------------------------------------------------ lights

        public static Light2D AddGlobalLight(Transform parent, string name, Color color, float intensity)
        {
            var light = NewLight(parent, name, Vector2.zero);
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        public static Light2D AddPointLight(Transform parent, string name, Vector2 position, Color color,
                                            float intensity, float radius, float falloff = 0.6f)
        {
            var light = NewLight(parent, name, position);
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = radius * 0.1f;
            light.pointLightOuterRadius = radius;
            light.falloffIntensity = falloff;
            return light;
        }

        /// <summary>Lets the light cast shadows from every ShadowCaster2D it reaches.</summary>
        public static void CastShadows(Light2D light, float strength, float softness)
        {
            light.shadowsEnabled = true;
            light.shadowIntensity = strength;
            light.shadowSoftness = softness;
        }

        public static void AddFlicker(Light2D light, int seed, float speed, float intensityAmount,
                                      float radiusAmount, float sway)
        {
            var flicker = light.gameObject.AddComponent<LightFlicker>();
            var so = new SerializedObject(flicker);
            so.FindProperty("_seed").intValue = seed;
            so.FindProperty("_speed").floatValue = speed;
            so.FindProperty("_intensityAmount").floatValue = intensityAmount;
            so.FindProperty("_radiusAmount").floatValue = radiusAmount;
            so.FindProperty("_sway").floatValue = sway;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void AddPulse(Light2D light, float period, float phase, float min, float max)
        {
            var pulse = light.gameObject.AddComponent<LightPulse>();
            var so = new SerializedObject(pulse);
            so.FindProperty("_period").floatValue = period;
            so.FindProperty("_phase").floatValue = phase;
            so.FindProperty("_min").floatValue = min;
            so.FindProperty("_max").floatValue = max;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The object's sprite blocks light and casts a shadow; the sprite itself stays lit.
        /// Add it after the SpriteRenderer: its shape is taken from the sprite.</summary>
        public static ShadowCaster2D AddShadowCaster(GameObject spriteObject)
        {
            var caster = spriteObject.AddComponent<ShadowCaster2D>();
            caster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
            caster.castsShadows = true;
            return caster;
        }

        private static Light2D NewLight(Transform parent, string name, Vector2 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go.AddComponent<Light2D>();
        }

        // ------------------------------------------------------------------ particles

        /// <summary>A looping particle system with pixel sprites, prewarmed so the scene opens with it
        /// already running. lit: shown only where 2D lights reach (smoke, dust, mist); unlit: glows
        /// by itself (embers, sparks, spores).</summary>
        public static ParticleSystem NewParticles(Transform parent, string name, Vector2 position, Sprite sprite,
                                                  bool lit, int sortingOrder, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.startSize = Pixel;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            if (sheet.spriteCount > 0) sheet.SetSprite(0, sprite);
            else sheet.AddSprite(sprite);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(lit ? LitMaterialPath : UnlitMaterialPath);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingOrder = sortingOrder;
            return ps;
        }

        public static void Box(ParticleSystem ps, Vector2 size, Vector2 offset = default)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size.x, size.y, 0f);
            shape.position = offset;
        }

        public static void ConeUp(ParticleSystem ps, float angle, float radius)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);
        }

        public static void Velocity(ParticleSystem ps, Vector2 min, Vector2 max)
        {
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(min.x, max.x);
            v.y = new ParticleSystem.MinMaxCurve(min.y, max.y);
            v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        public static void Wander(ParticleSystem ps, float strength, float frequency)
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.scrollSpeed = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
        }

        /// <summary>Colour over the particle's life, multiplied with its start colour: fade in, hold, fade out.</summary>
        public static void FadeInOut(ParticleSystem ps, float fadeIn, float fadeOutStart, Color startTint, Color endTint, float peakAlpha = 1f)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(startTint, 0f), new GradientColorKey(endTint, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, fadeIn),
                        new GradientAlphaKey(peakAlpha, fadeOutStart), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        public static void Grow(ParticleSystem ps, float from, float to)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        /// <summary>Half the particles are mirrored left-right. Use this for variety instead of rotation:
        /// a rotated pixel sprite loses its crisp square pixels.</summary>
        public static void RandomFlip(ParticleSystem ps)
        {
            var main = ps.main;
            main.startRotation = 0f;
            ps.GetComponent<ParticleSystemRenderer>().flip = new Vector3(0.5f, 0f, 0f);
        }

        // ------------------------------------------------------------------ presets
        // Tested looks from the cave camp (#65). Reuse them instead of copying numbers; see
        // .agent/guides/particles.md for the budgets behind them.

        /// <summary>Highest HDR channel value for an effect that must keep its hue through the bloom
        /// (threshold 0.85). Only white-hot fire (embers, sparks) goes above it.</summary>
        public const float MaxHueHdr = 1.4f;

        /// <summary>Smoke band density: puffs per second and most particles alive, per 24 units of width.</summary>
        public const float SmokeBandRatePer24 = 3.6f;
        public const int SmokeBandMaxPer24 = 54;

        /// <summary>
        /// A slow band of lit FxSmoke puffs that veils a depth tier: box width x 0.5 units centred at y,
        /// 12-18 s lifetime, 1.0-1.9 units growing to 1.5x, drifting right, mirrored at random, never
        /// rotated. Density scales with the width. Deep band: order DeepSmoke, tint (0.5, 0.55, 0.85),
        /// peak 0.22; middle band: MiddleSmoke, (0.55, 0.6, 0.85), 0.2.
        /// </summary>
        public static ParticleSystem SmokeBand(Transform parent, string name, float y, int sortingOrder,
                                               Sprite smoke, Color tint, float peakAlpha, float width = 24f)
        {
            var share = width / 24f;
            var ps = NewParticles(parent, name, new Vector2(0f, y), smoke, lit: true, sortingOrder: sortingOrder,
                                  maxParticles: Mathf.CeilToInt(SmokeBandMaxPer24 * share));
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(12f, 18f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.9f);
            main.startColor = tint;
            var emission = ps.emission;
            emission.rateOverTime = SmokeBandRatePer24 * share;
            Box(ps, new Vector2(width, 0.5f));
            Velocity(ps, new Vector2(0.05f, -0.01f), new Vector2(0.15f, 0.02f));
            Wander(ps, 0.06f, 0.2f);
            Grow(ps, 1f, 1.5f);
            FadeInOut(ps, 0.25f, 0.7f, Color.white, Color.white, peakAlpha);
            RandomFlip(ps);
            return ps;
        }

        /// <summary>The wisp colours, picked per particle: teal 60 %, violet 30 %, green 10 % (the rare one).</summary>
        public static Gradient WispColours()
        {
            var g = new Gradient { mode = GradientMode.Fixed };
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.25f, 1.25f, 1.1f), 0.6f),
                    new GradientColorKey(new Color(0.95f, 0.5f, 1.4f), 0.9f),
                    new GradientColorKey(new Color(0.6f, 1.35f, 0.4f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        /// <summary>
        /// Magic wisps: unlit FxSoft motes (4-8 px across by default) that glow by themselves, drift
        /// and wander, 5-9 s each, fading in and out, in the WispColours mix. About maxParticles are
        /// alive at once. Back wisps: around (0, 0.2), box 19 x 2.4, 28, order BackWisps; side wisps:
        /// around (+-8.7, -1.6), box 2.4 x 2.6, 5 each, 5-9 px, order SideWisps.
        /// </summary>
        public static ParticleSystem Wisps(Transform parent, string name, Vector2 centre, Vector2 box, int maxParticles,
                                           int sortingOrder, Sprite soft, int minPixels = 4, int maxPixels = 8)
        {
            var ps = NewParticles(parent, name, centre, soft, lit: false, sortingOrder: sortingOrder,
                                  maxParticles: maxParticles);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(Pixel * minPixels, Pixel * maxPixels);
            var colours = WispColours();
            main.startColor = new ParticleSystem.MinMaxGradient(colours) { mode = ParticleSystemGradientMode.RandomColor };
            var emission = ps.emission;
            emission.rateOverTime = maxParticles / 7f; // average lifetime 7 s, so about maxParticles alive
            Box(ps, box);
            Velocity(ps, new Vector2(-0.12f, -0.04f), new Vector2(0.12f, 0.12f));
            Wander(ps, 0.4f, 0.3f);
            FadeInOut(ps, 0.2f, 0.7f, Color.white, Color.white);
            return ps;
        }

        /// <summary>
        /// A soft dark shadow under an object's feet (FxSoft, flattened), so it sits on its ground
        /// instead of floating. Same sorting order as the object, a hair behind it (the 2D renderer
        /// sorts along Y). Middle tier: alpha 0.35; floor tier: 0.6.
        /// </summary>
        public static SpriteRenderer AddGroundShadow(SpriteRenderer owner, Sprite soft, float widthUnits, float alpha)
        {
            var go = new GameObject("GroundShadow");
            go.transform.SetParent(owner.transform.parent, false);
            go.transform.position = owner.transform.position + new Vector3(0f, 0.001f, 0f);
            var size = soft.bounds.size;
            go.transform.localScale = new Vector3(widthUnits / size.x, widthUnits * 0.25f / size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = soft;
            renderer.color = new Color(0.02f, 0.02f, 0.06f, alpha);
            renderer.sortingOrder = owner.sortingOrder;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            return renderer;
        }

        // ------------------------------------------------------------------ post-processing

        /// <summary>A global Volume with bloom, vignette and colour grading; the profile is an asset
        /// at profilePath (created once, its values set on every build).</summary>
        public static void AddPostProcessing(Camera camera, string profilePath, float bloom, float vignette,
                                             Color shadowTint, Color highlightTint)
        {
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            var b = Ensure<Bloom>(profile);
            b.threshold.Override(0.85f);
            b.intensity.Override(bloom);
            b.scatter.Override(0.65f);

            var v = Ensure<Vignette>(profile);
            v.color.Override(Color.black);
            v.intensity.Override(vignette);
            v.smoothness.Override(0.45f);

            var split = Ensure<SplitToning>(profile);
            split.shadows.Override(shadowTint);
            split.highlights.Override(highlightTint);
            split.balance.Override(-15f);

            var adjust = Ensure<ColorAdjustments>(profile);
            adjust.saturation.Override(-8f);
            adjust.contrast.Override(8f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("PostProcessing");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static T Ensure<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var existing)) return existing;
            var component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }
    }
}
