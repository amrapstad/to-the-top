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
