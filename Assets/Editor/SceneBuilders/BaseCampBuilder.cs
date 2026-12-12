using Game.Core;
using Game.EditorTools.AssetBuilding;
using Game.EditorTools.SceneBuilding;
using Game.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.EditorTools.SceneBuilders
{
    /// <summary>
    /// Builds the BaseCamp scene (#40). CampScreen finds UI children by exact name, so names here must not change.
    /// Run: Unity -batchmode -quit -projectPath . -executeMethod Game.EditorTools.SceneBuilders.BaseCampBuilder.Build
    /// </summary>
    public static class BaseCampBuilder
    {
        private const string ScenePath = "Assets/Scenes/" + SceneNames.BaseCamp + ".unity";
        private const string ArtFolder = "Assets/Art/Props/";

        public static void Build()
        {
            SceneBuilderKit.BuildSceneIfMissing(ScenePath, Populate);
            SceneBuilderKit.AddToBuildSettings(ScenePath);
        }

        private static void Populate()
        {
            var cam = SceneBuilderKit.AddCamera();
            cam.gameObject.AddComponent<Physics2DRaycaster>();
            SceneBuilderKit.AddEventSystem();
            var loader = new GameObject("SceneLoader").AddComponent<SceneLoader>();

            var sky = NewLayer("Layer_Sky", 0.15f);
            var far = NewLayer("Layer_Far", 0.3f);
            var ground = NewLayer("Layer_Ground", 0.5f);
            var mid = NewLayer("Layer_Mid", 0.5f);
            var near = NewLayer("Layer_Near", 1.0f);

            AddSprite(sky, "CampSky", Vector2.zero, 2f, 0);
            AddSprite(far, "CampForestFar", Vector2.zero, 2f, 1);
            AddSprite(ground, "CampBackground", Vector2.zero, 2f, 2);

            AddSprite(mid, "Palisade", new Vector2(0f, 3.6f), 1.5f, 3);
            AddSprite(mid, "Campfire", Vector2.zero, 1.5f, 4);
            AddSprite(mid, "Lantern", new Vector2(-2.5f, 0.8f), 1.5f, 4);
            AddSprite(mid, "Lantern", new Vector2(2.5f, 0.8f), 1.5f, 4);
            AddSprite(mid, "Banner", new Vector2(-7f, -0.3f), 1.5f, 4);
            AddSprite(mid, "Banner", new Vector2(7f, -0.3f), 1.5f, 4);
            AddSprite(mid, "Rock", new Vector2(-6.5f, -3.5f), 1.5f, 4);

            AddSection(mid, "Blacksmith", new Vector2(-5.5f, 2.0f), CampSection.Blacksmith);
            AddSection(mid, "Storage", new Vector2(5.5f, 2.0f), CampSection.Storage);
            AddSection(mid, "Kitchen", new Vector2(-0.5f, -2.6f), CampSection.Kitchen);
            AddSection(mid, "Barracks", new Vector2(5.5f, -2.6f), CampSection.Barracks);

            AddSprite(near, "PineTree", new Vector2(-8f, -1f), 1.5f, 6);
            AddSprite(near, "PineTree", new Vector2(-3.5f, -4f), 1.5f, 6);
            AddSprite(near, "PineTree", new Vector2(8f, 2.5f), 1.5f, 6);
            AddSprite(near, "OakTree", new Vector2(8f, -1.5f), 1.5f, 6);
            AddSprite(near, "OakTree", new Vector2(3f, -4f), 1.5f, 6);
            AddSprite(near, "OakTree", new Vector2(-8f, 3f), 1.5f, 6);
            AddSprite(near, "Bush", new Vector2(-3f, -3.2f), 1.5f, 6);
            AddSprite(near, "Bush", new Vector2(2.5f, -3.5f), 1.5f, 6);

            BuildUi(loader);
        }

        private static Transform NewLayer(string name, float depth)
        {
            var go = new GameObject(name);
            var layer = go.AddComponent<ParallaxLayer>();
            SetFloat(layer, "_depth", depth);
            return go.transform;
        }

        private static void SetFloat(Object target, string field, float value)
        {
            var serialized = new UnityEditor.SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite Load(string name)
        {
            return AnimationBuilderKit.ImportStaticSprite(ArtFolder + name + ".aseprite", SpriteAlignment.Center);
        }

        private static GameObject AddSprite(Transform parent, string artName, Vector2 position, float scale, int order)
        {
            var go = new GameObject(artName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * scale;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(artName);
            renderer.sortingOrder = order;
            return go;
        }

        private static void AddSection(Transform parent, string name, Vector2 position, CampSection section)
        {
            var sprite = Load(name);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            root.transform.localScale = Vector3.one * 1.6f;

            var box = root.AddComponent<BoxCollider2D>();
            box.size = sprite.bounds.size;
            box.offset = Vector2.zero;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var visualRenderer = visual.AddComponent<SpriteRenderer>();
            visualRenderer.sprite = sprite;
            visualRenderer.sortingOrder = 5;

            var outline = new GameObject("Outline");
            outline.transform.SetParent(root.transform, false);
            outline.transform.localScale = Vector3.one * 1.1f;
            var outlineRenderer = outline.AddComponent<SpriteRenderer>();
            outlineRenderer.sprite = sprite;
            outlineRenderer.color = new Color(1f, 0.95f, 0.6f);
            outlineRenderer.sortingOrder = 4;
            outline.SetActive(false);

            var hover = root.AddComponent<SectionHover>();
            var serialized = new UnityEditor.SerializedObject(hover);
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
                                      new Vector2(-700f, -480f), new Vector2(400f, 100f));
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
