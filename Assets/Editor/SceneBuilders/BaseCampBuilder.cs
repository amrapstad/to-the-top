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
    /// Builds the BaseCamp scene (#40): the camp on the cave floor, lit by fire, lanterns and crystals (#50, #51). CampScreen finds UI children by exact name, so names here must not change.
    /// Run: Unity -batchmode -quit -projectPath . -executeMethod Game.EditorTools.SceneBuilders.BaseCampBuilder.Build
    /// </summary>
    public static class BaseCampBuilder
    {
        private const string ScenePath = "Assets/Scenes/" + SceneNames.BaseCamp + ".unity";
        private const string ArtFolder = "Assets/Art/Props/";

        public static void Build()
        {
            SortByYAxis();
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

        // Sorting: the cave and crystals below everything; the floor at 0; props and sections at 1,
        // drawn back to front by their feet (Renderer2D sorts along Y), so lower is in front.
        private const int PropOrder = 1;

        private static readonly Color CaveLight = new Color(0.62f, 0.62f, 0.85f);
        private static readonly Color FireLight = new Color(1f, 0.66f, 0.38f);
        private static readonly Color LanternLight = new Color(1f, 0.8f, 0.5f);
        private static readonly Color Cyan = new Color(0.2f, 0.9f, 1f);
        private static readonly Color Violet = new Color(0.7f, 0.4f, 1f);

        private static void Populate()
        {
            var cam = SceneBuilderKit.AddCamera();
            cam.orthographicSize = ViewHalfHeight;
            cam.backgroundColor = new Color(0.06f, 0.07f, 0.12f);
            cam.gameObject.AddComponent<Physics2DRaycaster>();
            SceneBuilderKit.AddEventSystem();
            var loader = new GameObject("SceneLoader").AddComponent<SceneLoader>();

            // Cave (#51): four full-screen layers, back to front.
            var cave = new GameObject("Cave").transform;
            AddBackdrop(cave, "CaveLayer1Void", -8);
            AddBackdrop(cave, "CaveLayer2Fog", -7);
            AddBackdrop(cave, "CaveLayer3BackPillars", -6);
            AddBackdrop(cave, "CaveLayer4FrontPillars", -5);

            // Crystals on the cave walls and pillars, out of phase, each lighting the rock around it (#51).
            var crystals = new GameObject("Crystals").transform;
            AddCrystal(crystals, "WallCrystal", new Vector2(-7.0f, 3.6f), false, Cyan, 0f);
            AddCrystal(crystals, "WallCrystal2", new Vector2(-3.5f, 4.3f), false, Violet, 0.17f);
            AddCrystal(crystals, "WallCrystal3", new Vector2(2.5f, 4.4f), false, Cyan, 0.33f);
            AddCrystal(crystals, "WallCrystal4", new Vector2(6.8f, 3.7f), true, Violet, 0.5f);
            AddCrystal(crystals, "WallCrystal4", new Vector2(-9.2f, 0.4f), false, Cyan, 0.67f);
            AddCrystal(crystals, "WallCrystal2", new Vector2(9.2f, -0.3f), true, Violet, 0.83f);

            // Ground: a worn patch of the cave's own floor, fading into the backdrop at its edges.
            var ground = new GameObject("Ground").transform;
            var floor = new GameObject("Floor");
            floor.transform.SetParent(ground, false);
            floor.transform.position = new Vector3(0f, -ViewHalfHeight, 0f);
            var floorRenderer = floor.AddComponent<SpriteRenderer>();
            floorRenderer.sprite = LoadFeet("CampCaveFloor");
            floorRenderer.sortingOrder = 0;

            var props = new GameObject("Props").transform;
            props.SetParent(ground, false);
            AddProp(props, "Campfire", CampLayout.FireX, CampLayout.FireY);
            AddProp(props, "Lantern", -2.2f, -2.3f);
            AddProp(props, "Lantern", 2.2f, -2.3f);
            AddProp(props, "Banner", -7.0f, -2.6f);
            AddProp(props, "Banner", 7.0f, -2.6f);
            AddProp(props, "Rock", -6.3f, -4.7f);
            AddProp(props, "Rock", 6.2f, -3.9f);
            AddProp(props, "Rock", -0.6f, -5.3f);

            AddSection(props, "Blacksmith", CampSection.Blacksmith);
            AddSection(props, "Storage", CampSection.Storage);
            AddSection(props, "Kitchen", CampSection.Kitchen);
            AddSection(props, "Barracks", CampSection.Barracks);

            // Light: the cave is dim and cool; the campfire and lanterns throw warm pools.
            var lights = new GameObject("Lights").transform;
            AddLight(lights, "CaveLight", Light2D.LightType.Global, Vector2.zero, CaveLight, 0.55f, 0f);
            AddLight(lights, "FireLight", Light2D.LightType.Point,
                     new Vector2(CampLayout.FireX, CampLayout.FireY + 0.4f), FireLight, 1.3f, 6f);
            AddLight(lights, "LanternLight", Light2D.LightType.Point, new Vector2(-2.2f, -1.6f), LanternLight, 0.7f, 2.2f);
            AddLight(lights, "LanternLight", Light2D.LightType.Point, new Vector2(2.2f, -1.6f), LanternLight, 0.7f, 2.2f);

            BuildUi(loader);
        }

        private static void AddLight(Transform parent, string name, Light2D.LightType type, Vector2 position,
                                     Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light2D>();
            light.lightType = type;
            light.color = color;
            light.intensity = intensity;
            if (type == Light2D.LightType.Point)
            {
                light.pointLightInnerRadius = radius * 0.15f;
                light.pointLightOuterRadius = radius;
                light.falloffIntensity = 0.7f;
            }
        }

        private static void AddCrystal(Transform parent, string artName, Vector2 position, bool flipX, Color haloColor, float phase)
        {
            var go = new GameObject(artName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(artName);
            renderer.sortingOrder = -3;
            renderer.flipX = flipX;

            var haloGo = new GameObject("Halo");
            haloGo.transform.SetParent(go.transform, false);
            // The placeholder circle's pivot is its bottom: shift it down by half its height
            // (1 unit x 1.3) so the glow is centred on the crystal.
            haloGo.transform.localPosition = new Vector3(0f, -0.6f, 0f);
            haloGo.transform.localScale = Vector3.one * 1.3f;
            var halo = haloGo.AddComponent<SpriteRenderer>();
            halo.sprite = AnimationBuilderKit.PlaceholderSprite(AnimationBuilderKit.PlaceholderShape.Circle);
            halo.color = new Color(haloColor.r, haloColor.g, haloColor.b, 0.2f);
            halo.sortingOrder = -4;

            var glow = new GameObject("Light");
            glow.transform.SetParent(go.transform, false);
            var light = glow.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = haloColor;
            light.intensity = 1.2f;
            light.pointLightInnerRadius = 0.3f;
            light.pointLightOuterRadius = 3.2f;
            light.falloffIntensity = 0.7f;

            var pulse = go.AddComponent<GlowPulseBehaviour>();
            var so = new SerializedObject(pulse);
            so.FindProperty("_halo").objectReferenceValue = halo;
            so.FindProperty("_phase").floatValue = phase;
            so.FindProperty("_period").floatValue = 3f;
            so.FindProperty("_min").floatValue = 0.08f;
            so.FindProperty("_max").floatValue = 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();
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
        private static void AddProp(Transform parent, string artName, float x, float y)
        {
            if (!CampLayout.Contains(x, y))
                Debug.LogError("BaseCampBuilder: prop " + artName + " is outside the camp patch.");
            var go = new GameObject(artName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadFeet(artName);
            renderer.sortingOrder = PropOrder;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        private static void AddSection(Transform parent, string name, CampSection section)
        {
            var (x, y) = CampLayout.SectionPosition(section);
            if (!CampLayout.Contains(x, y, CampLayout.SectionHalfWidth, CampLayout.SectionHalfDepth))
                Debug.LogError("BaseCampBuilder: section " + name + " is outside the camp patch.");

            var sprite = LoadFeet(name);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(x, y, 0f);
            // One sorting unit at the section's feet, so the outline stays right behind the building.
            var group = root.AddComponent<SortingGroup>();
            group.sortingOrder = PropOrder;

            var box = root.AddComponent<BoxCollider2D>();
            box.size = sprite.bounds.size;
            box.offset = new Vector2(0f, sprite.bounds.size.y / 2f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var visualRenderer = visual.AddComponent<SpriteRenderer>();
            visualRenderer.sprite = sprite;
            visualRenderer.sortingOrder = 1;

            var outline = new GameObject("Outline");
            outline.transform.SetParent(root.transform, false);
            outline.transform.localScale = Vector3.one * 1.1f;
            var outlineRenderer = outline.AddComponent<SpriteRenderer>();
            outlineRenderer.sprite = sprite;
            outlineRenderer.color = new Color(1f, 0.95f, 0.6f);
            outlineRenderer.sortingOrder = 0;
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
