using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Aseprite;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools.AssetBuilding
{
    /// <summary>
    /// Helpers for asset builder scripts (Assets/Editor/AssetBuilders/). The pipeline runs a builder's
    /// static Build() method in Unity batch mode, so Unity itself writes the .controller/.prefab/.meta
    /// files. The art is an .aseprite file, drawn by the owner or generated and approved in the art
    /// stage: one tag per animation (idle, hop, hurt, die...), or one untagged frame for a still image.
    /// Unity's Aseprite importer turns every tag into an AnimationClip and the file into a model
    /// prefab that those clips animate. This kit configures that import, builds an Animator
    /// Controller from the clips, and builds gameplay prefabs around the model.
    ///
    /// Typical Build():
    ///   const string art = "Assets/Art/Slime.aseprite";
    ///   AnimationBuilderKit.ImportAseprite(art);
    ///   var clips = AnimationBuilderKit.LoadClips(art);
    ///   var controller = AnimationBuilderKit.CreateControllerIfMissing("Assets/Animation/Slime.controller",
    ///       new AnimatorSpec { DefaultState = "idle", States = { ["idle"] = clips["idle"], ["hop"] = clips["hop"] },
    ///                          Triggers = { "Hop" }, Transitions = { ... } });
    ///   AnimationBuilderKit.BuildPrefabIfMissing("Assets/Prefabs/Enemies/Slime.prefab", root => {
    ///       AnimationBuilderKit.AddVisual(root, art, controller);
    ///       AnimationBuilderKit.AddBody2D(root);
    ///       root.AddComponent&lt;SlimeView&gt;();
    ///   });
    /// Still images: ImportStaticSprite + AddStaticVisual (world) or Image.sprite (UI).
    /// Art that doesn't exist yet: AddPlaceholderVisual (a tinted square or circle) or PlaceholderSprite.
    /// </summary>
    public static class AnimationBuilderKit
    {
        public const int DefaultPixelsPerUnit = 32;

        // ---------------------------------------------------------------- Aseprite import

        /// <summary>
        /// Sets the import settings this project uses for Aseprite art and reimports if anything changed:
        /// animated sprite with one clip per tag, all layers merged per frame, pixel-art texture settings
        /// (point filter, no mipmaps, no compression), pivot at the bottom center of the canvas so feet
        /// stay put while frames change. Throws if the file does not exist.
        /// </summary>
        public static AsepriteImporter ImportAseprite(string path, int pixelsPerUnit = DefaultPixelsPerUnit)
        {
            return Configure(path, pixelsPerUnit, animated: true, SpriteAlignment.BottomCenter);
        }

        /// <summary>
        /// Imports a single-image .aseprite file (logo, UI frame, background, prop: no tags, one frame)
        /// with the same pixel-art settings and returns its Sprite. Use pivot Center for UI images and
        /// BottomCenter for things standing in the world. Throws if the file does not exist.
        /// </summary>
        public static Sprite ImportStaticSprite(string path, SpriteAlignment pivot = SpriteAlignment.Center,
            int pixelsPerUnit = DefaultPixelsPerUnit)
        {
            Configure(path, pixelsPerUnit, animated: false, pivot);
            return LoadSprite(path);
        }

        /// <summary>The first sprite in an imported art file (the whole image of a static sprite).</summary>
        public static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault()
                ?? throw new InvalidOperationException($"{path} has no sprite. Import it first; the file needs a drawn frame.");
        }

        static AsepriteImporter Configure(string path, int pixelsPerUnit, bool animated, SpriteAlignment pivot)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Art file not found: {path}. The owner adds the .aseprite file.");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as AsepriteImporter
                ?? throw new InvalidOperationException($"{path} is not imported by the Aseprite importer.");

            var changed = false;
            void Set<T>(T current, T wanted, Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(current, wanted)) return;
                apply(wanted);
                changed = true;
            }

            Set(importer.importMode, FileImportModes.AnimatedSprite, v => importer.importMode = v);
            Set(importer.layerImportMode, LayerImportModes.MergeFrame, v => importer.layerImportMode = v);
            Set(importer.generateAnimationClips, animated, v => importer.generateAnimationClips = v);
            Set(importer.generateModelPrefab, animated, v => importer.generateModelPrefab = v);
            Set(importer.spritePixelsPerUnit, (float)pixelsPerUnit, v => importer.spritePixelsPerUnit = v);
            Set(importer.filterMode, FilterMode.Point, v => importer.filterMode = v);
            Set(importer.mipmapEnabled, false, v => importer.mipmapEnabled = v);
            Set(importer.pivotSpace, PivotSpaces.Canvas, v => importer.pivotSpace = v);
            Set(importer.pivotAlignment, pivot, v => importer.pivotAlignment = v);

            var platform = importer.GetImporterPlatformSettings(EditorUserBuildSettings.activeBuildTarget);
            if (platform.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.SetImporterPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "DefaultTexturePlatform",
                    textureCompression = TextureImporterCompression.Uncompressed,
                    maxTextureSize = 2048,
                });
                changed = true;
            }

            if (changed)
            {
                // Some importer properties don't mark it dirty, and SaveAndReimport skips a clean importer.
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                Debug.Log($"[AssetBuilder] Import settings set for {path}.");
            }
            return importer;
        }

        /// <summary>
        /// The clips the importer made from the file's tags, by tag name (exactly as spelled in Aseprite).
        /// A tag set to repeat forever in Aseprite gives a looping clip; a tag with a repeat count plays once.
        /// </summary>
        public static Dictionary<string, AnimationClip> LoadClips(string asepritePath)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(asepritePath).OfType<AnimationClip>()
                .ToDictionary(c => c.name, c => c);
            if (clips.Count == 0)
                throw new InvalidOperationException($"{asepritePath} has no animation clips. Call ImportAseprite first; " +
                                                    "the file needs at least one frame.");
            return clips;
        }

        /// <summary>The clip for one tag, with a clear error listing the tags that exist.</summary>
        public static AnimationClip Clip(Dictionary<string, AnimationClip> clips, string tag)
        {
            if (clips.TryGetValue(tag, out var clip)) return clip;
            throw new KeyNotFoundException($"No Aseprite tag '{tag}'. Tags in the file: {string.Join(", ", clips.Keys)}");
        }

        /// <summary>The model prefab the importer generates: the sprite object the clips animate.</summary>
        public static GameObject LoadModel(string asepritePath)
        {
            return AssetDatabase.LoadMainAssetAtPath(asepritePath) as GameObject
                ?? throw new InvalidOperationException($"{asepritePath} has no model prefab. Call ImportAseprite first.");
        }

        // ---------------------------------------------------------------- Animator Controller

        public enum ParamType { Trigger, Bool, Float, Int }

        public enum Op { If, IfNot, Greater, Less, Equals, NotEqual }

        public class Condition
        {
            public string Parameter;
            public Op Op = Op.If;
            public float Threshold;

            public Condition(string parameter, Op op = Op.If, float threshold = 0f)
            {
                Parameter = parameter;
                Op = op;
                Threshold = threshold;
            }
        }

        public class TransitionSpec
        {
            /// <summary>Source state name, or null for "Any State" (e.g. hurt/die from anywhere).</summary>
            public string From;
            public string To;
            public List<Condition> Conditions = new List<Condition>();
            /// <summary>True: wait for the source clip to finish (e.g. hop -> idle after landing).</summary>
            public bool HasExitTime;
            public float ExitTime = 1f;
            /// <summary>Pixel art wants instant switches, so 0 by default.</summary>
            public float Duration;
            /// <summary>For Any State transitions: false stops a trigger from restarting the target state.</summary>
            public bool CanTransitionToSelf;
        }

        public class AnimatorSpec
        {
            public string DefaultState;
            /// <summary>State name -> clip. State names are what code and transitions refer to.</summary>
            public Dictionary<string, AnimationClip> States = new Dictionary<string, AnimationClip>();
            public Dictionary<string, ParamType> Parameters = new Dictionary<string, ParamType>();
            public List<TransitionSpec> Transitions = new List<TransitionSpec>();

            /// <summary>Shorthand: adds each name as a Trigger parameter.</summary>
            public List<string> Triggers
            {
                set { foreach (var t in value) Parameters[t] = ParamType.Trigger; }
                get => Parameters.Where(p => p.Value == ParamType.Trigger).Select(p => p.Key).ToList();
            }
        }

        /// <summary>
        /// Creates an Animator Controller from <paramref name="spec"/> unless one exists at
        /// <paramref name="path"/> (existing controllers belong to the owner and are returned untouched).
        /// Validates the spec first, so a typo in a state or parameter name fails the build clearly.
        /// </summary>
        public static AnimatorController CreateControllerIfMissing(string path, AnimatorSpec spec)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null)
            {
                Debug.Log($"[AssetBuilder] {path} already exists, skipped.");
                return existing;
            }
            Validate(spec);
            EnsureFolder(Path.GetDirectoryName(path));
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var p in spec.Parameters)
                controller.AddParameter(p.Key, ToUnity(p.Value));

            var machine = controller.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            var i = 0;
            foreach (var s in spec.States)
            {
                var state = machine.AddState(s.Key, new Vector3(300f, 60f * i++, 0f));
                state.motion = s.Value;
                states[s.Key] = state;
            }
            machine.defaultState = states[spec.DefaultState];

            foreach (var t in spec.Transitions)
            {
                var tr = t.From == null ? machine.AddAnyStateTransition(states[t.To]) : states[t.From].AddTransition(states[t.To]);
                tr.hasExitTime = t.HasExitTime;
                tr.exitTime = t.ExitTime;
                tr.duration = t.Duration;
                tr.hasFixedDuration = true;
                if (t.From == null) tr.canTransitionToSelf = t.CanTransitionToSelf;
                foreach (var c in t.Conditions)
                    tr.AddCondition(ToUnity(c.Op), c.Threshold, c.Parameter);
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AssetBuilder] Created {path}.");
            return controller;
        }

        static void Validate(AnimatorSpec spec)
        {
            var problems = new List<string>();
            if (spec.States.Count == 0) problems.Add("no states");
            if (spec.DefaultState == null || !spec.States.ContainsKey(spec.DefaultState))
                problems.Add($"default state '{spec.DefaultState}' is not one of the states");
            foreach (var s in spec.States.Where(s => s.Value == null))
                problems.Add($"state '{s.Key}' has no clip");
            foreach (var t in spec.Transitions)
            {
                if (t.From != null && !spec.States.ContainsKey(t.From)) problems.Add($"transition from unknown state '{t.From}'");
                if (!spec.States.ContainsKey(t.To ?? "")) problems.Add($"transition to unknown state '{t.To}'");
                if (!t.HasExitTime && t.Conditions.Count == 0)
                    problems.Add($"transition {t.From ?? "Any"} -> {t.To} has no condition and no exit time (it would fire every frame)");
                foreach (var c in t.Conditions)
                {
                    if (!spec.Parameters.TryGetValue(c.Parameter ?? "", out var type))
                        problems.Add($"transition {t.From ?? "Any"} -> {t.To} uses unknown parameter '{c.Parameter}'");
                    else if ((type == ParamType.Trigger || type == ParamType.Bool) != (c.Op == Op.If || c.Op == Op.IfNot))
                        problems.Add($"parameter '{c.Parameter}' is {type} but the condition uses {c.Op}");
                }
            }
            if (problems.Count > 0)
                throw new ArgumentException("Animator spec is invalid: " + string.Join("; ", problems));
        }

        static AnimatorControllerParameterType ToUnity(ParamType t)
        {
            switch (t)
            {
                case ParamType.Trigger: return AnimatorControllerParameterType.Trigger;
                case ParamType.Bool: return AnimatorControllerParameterType.Bool;
                case ParamType.Float: return AnimatorControllerParameterType.Float;
                default: return AnimatorControllerParameterType.Int;
            }
        }

        static AnimatorConditionMode ToUnity(Op op)
        {
            switch (op)
            {
                case Op.If: return AnimatorConditionMode.If;
                case Op.IfNot: return AnimatorConditionMode.IfNot;
                case Op.Greater: return AnimatorConditionMode.Greater;
                case Op.Less: return AnimatorConditionMode.Less;
                case Op.Equals: return AnimatorConditionMode.Equals;
                default: return AnimatorConditionMode.NotEqual;
            }
        }

        // ---------------------------------------------------------------- prefabs

        /// <summary>
        /// Creates the prefab at <paramref name="path"/> unless it already exists (existing prefabs belong
        /// to the owner and are never touched). <paramref name="populate"/> gets the empty root object,
        /// named after the file. Returns true if it was created.
        /// </summary>
        public static bool BuildPrefabIfMissing(string path, Action<GameObject> populate)
        {
            if (File.Exists(path))
            {
                Debug.Log($"[AssetBuilder] {path} already exists, skipped.");
                return false;
            }
            EnsureFolder(Path.GetDirectoryName(path));
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                populate(root);
                PrefabUtility.SaveAsPrefabAsset(root, path, out var ok);
                if (!ok) throw new InvalidOperationException($"Could not save prefab {path}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            Debug.Log($"[AssetBuilder] Created {path}.");
            return true;
        }

        /// <summary>
        /// Adds the Aseprite model as a child named "Visual" (a nested prefab, so redrawing the art in
        /// Aseprite updates every prefab that uses it) with an Animator running <paramref name="controller"/>.
        /// Gameplay components go on the root; scripts reach the Animator with GetComponentInChildren.
        /// </summary>
        public static Animator AddVisual(GameObject root, string asepritePath, RuntimeAnimatorController controller,
            int sortingOrder = SortingOrders.Props)
        {
            var model = LoadModel(asepritePath);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            var animator = visual.GetComponent<Animator>() ?? visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            foreach (var r in visual.GetComponentsInChildren<SpriteRenderer>())
                r.sortingOrder = sortingOrder;
            return animator;
        }

        /// <summary>
        /// A Rigidbody2D plus a BoxCollider2D fitted to the first frame's sprite (pivot at the feet).
        /// Rotation is frozen so characters don't tip over.
        /// </summary>
        public static Rigidbody2D AddBody2D(GameObject root, float gravityScale = 3f, bool isTrigger = false,
            RigidbodyType2D bodyType = RigidbodyType2D.Dynamic)
        {
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = bodyType;
            body.gravityScale = gravityScale;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = root.AddComponent<BoxCollider2D>();
            box.isTrigger = isTrigger;
            var renderer = root.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null && renderer.sprite != null)
            {
                var bounds = renderer.sprite.bounds;
                var scale = renderer.transform.lossyScale;
                box.size = new Vector2(bounds.size.x * Mathf.Abs(scale.x), bounds.size.y * Mathf.Abs(scale.y));
                box.offset = root.transform.InverseTransformPoint(renderer.transform.TransformPoint(bounds.center));
            }
            return body;
        }

        /// <summary>
        /// A still image as a child named "Visual" with a SpriteRenderer (props, pickups that don't animate).
        /// Import the art with ImportStaticSprite(path, SpriteAlignment.BottomCenter) first.
        /// </summary>
        public static SpriteRenderer AddStaticVisual(GameObject root, Sprite sprite, int sortingOrder = SortingOrders.Props)
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        // ---------------------------------------------------------------- placeholders

        public enum PlaceholderShape { Square, Circle }

        public const string PlaceholderFolder = "Assets/Art/Placeholders";

        /// <summary>
        /// Stand-in art for an element whose drawing doesn't exist yet ("Needs art" in the spec): a colored
        /// square or circle of <paramref name="sizeInUnits"/> as a child named "Visual", standing on the
        /// root's position like real art does. Replace it later by rebuilding with AddVisual/AddStaticVisual.
        /// </summary>
        public static SpriteRenderer AddPlaceholderVisual(GameObject root, PlaceholderShape shape, Color color,
            Vector2 sizeInUnits, int sortingOrder = SortingOrders.Props)
        {
            var renderer = AddStaticVisual(root, PlaceholderSprite(shape), sortingOrder);
            renderer.gameObject.name = "Visual";
            renderer.color = color;
            renderer.transform.localScale = new Vector3(sizeInUnits.x, sizeInUnits.y, 1f);
            return renderer;
        }

        /// <summary>
        /// A white 32x32 square or circle sprite (1 unit, pivot at the bottom center), created once under
        /// Assets/Art/Placeholders by Unity itself. Tint it with SpriteRenderer.color or Image.color.
        /// </summary>
        public static Sprite PlaceholderSprite(PlaceholderShape shape)
        {
            var path = $"{PlaceholderFolder}/{shape}.png";
            if (!File.Exists(path))
            {
                EnsureFolder(PlaceholderFolder);
                const int size = DefaultPixelsPerUnit;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = x + 0.5f - size / 2f;
                    var dy = y + 0.5f - size / 2f;
                    var inside = shape == PlaceholderShape.Square || dx * dx + dy * dy <= size * size / 4f;
                    texture.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = DefaultPixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? throw new InvalidOperationException($"Could not load placeholder sprite {path}");
        }

        // ---------------------------------------------------------------- effects

        public class BurstSpec
        {
            public Color Color = Color.white;
            public int Count = 12;
            public float Speed = 3f;
            public float Lifetime = 0.5f;
            /// <summary>World units. At 32 pixels per unit, 0.125 is a 4-pixel square.</summary>
            public float Size = 0.125f;
            public float Gravity = 1f;
            /// <summary>Destroy the effect object when it has finished playing.</summary>
            public bool DestroyWhenDone = true;
        }

        /// <summary>
        /// A one-shot particle burst prefab (dust, splat, sparks) that plays once when spawned, with
        /// square pixels that shrink and fade. Spawn it from code with Instantiate(prefab, position, ...).
        /// </summary>
        public static bool BuildBurstEffectIfMissing(string path, BurstSpec spec)
        {
            return BuildPrefabIfMissing(path, root =>
            {
                var ps = root.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = Mathf.Max(spec.Lifetime, 0.1f);
                main.loop = false;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(spec.Lifetime * 0.6f, spec.Lifetime);
                main.startSpeed = new ParticleSystem.MinMaxCurve(spec.Speed * 0.5f, spec.Speed);
                main.startSize = spec.Size;
                main.startColor = spec.Color;
                main.gravityModifier = spec.Gravity;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.stopAction = spec.DestroyWhenDone ? ParticleSystemStopAction.Destroy : ParticleSystemStopAction.None;

                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)spec.Count) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = spec.Size;

                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

                var color = ps.colorOverLifetime;
                color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(spec.Color, 0f), new GradientColorKey(spec.Color, 1f) },
                                 new[] { new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
                color.color = gradient;

                var renderer = root.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                renderer.sortingOrder = SortingOrders.Bursts;
            });
        }

        // ---------------------------------------------------------------- helpers

        public static void EnsureFolder(string folder)
        {
            folder = (folder ?? "Assets").Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
