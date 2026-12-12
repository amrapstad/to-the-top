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
            cam.orthographic = false;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.transform.position = new Vector3(0f, 7f, -10f);
            cam.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
            cam.gameObject.AddComponent<PhysicsRaycaster>();
            SceneBuilderKit.AddEventSystem();
            var loader = new GameObject("SceneLoader").AddComponent<SceneLoader>();

            // Sky and far forest: plain sprites far behind the ground (best effort; #51 replaces them).
            AddBackdrop("CampSky", new Vector3(0f, 5f, 30f), -2);
            AddBackdrop("CampForestFar", new Vector3(0f, 5f, 29f), -1);

            // Ground lies flat; +X rotation puts the picture's top edge farther from the camera.
            var ground = new GameObject("Ground").transform;
            ground.rotation = Quaternion.Euler(60f, 0f, 0f);
            var floor = new GameObject("Floor");
            floor.transform.SetParent(ground, false);
            floor.transform.localScale = Vector3.one * 2f;
            var floorRenderer = floor.AddComponent<SpriteRenderer>();
            floorRenderer.sprite = Load("CampBackground");
            floorRenderer.sortingOrder = 0;

            AddProp(ground, "Campfire", 0f, 0f);
            AddProp(ground, "Lantern", -2.5f, 0.8f);
            AddProp(ground, "Lantern", 2.5f, 0.8f);
            AddProp(ground, "Banner", -6.5f, 0.5f);
            AddProp(ground, "Banner", 6.5f, 0.5f);
            AddProp(ground, "Rock", -6f, -3f);

            AddSection(ground, "Blacksmith", -5f, 1.8f, CampSection.Blacksmith);
            AddSection(ground, "Storage", 5f, 1.8f, CampSection.Storage);
            AddSection(ground, "Kitchen", -1.5f, -2.2f, CampSection.Kitchen);
            AddSection(ground, "Barracks", 2.5f, -2.2f, CampSection.Barracks);

            AddProp(ground, "PineTree", -7f, -1f);
            AddProp(ground, "PineTree", -3.5f, -3f);
            AddProp(ground, "PineTree", 7f, 3f);
            AddProp(ground, "OakTree", 7f, -1.5f);
            AddProp(ground, "OakTree", 3f, -3f);
            AddProp(ground, "OakTree", -7f, 3f);
            AddProp(ground, "Bush", -3f, -2.5f);
            AddProp(ground, "Bush", 2.5f, -3f);

            BuildUi(loader);
        }

        private static Sprite Load(string name)
        {
            return AnimationBuilderKit.ImportStaticSprite(ArtFolder + name + ".aseprite", SpriteAlignment.Center);
        }

        private static Sprite LoadFeet(string name)
        {
            return AnimationBuilderKit.ImportStaticSprite(ArtFolder + name + ".aseprite", SpriteAlignment.BottomCenter);
        }

        private static int OrderFor(float y)
        {
            return 10 + Mathf.RoundToInt(-y * 10f);
        }

        private static void AddBackdrop(string artName, Vector3 position, int order)
        {
            var go = new GameObject(artName);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 4f;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(artName);
            renderer.sortingOrder = order;
        }

        private static void AddProp(Transform ground, string artName, float x, float y)
        {
            if (!CampLayout.Contains(x, y))
                Debug.LogError("BaseCampBuilder: prop " + artName + " is outside the camp patch.");
            var go = new GameObject(artName);
            go.transform.SetParent(ground, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localScale = Vector3.one * 1.5f;
            go.AddComponent<Billboard>();
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadFeet(artName);
            renderer.sortingOrder = OrderFor(y);
        }

        private static void AddSection(Transform parent, string name, float x, float y, CampSection section)
        {
            if (!CampLayout.Contains(x, y, CampLayout.SectionHalfWidth, CampLayout.SectionHalfDepth))
                Debug.LogError("BaseCampBuilder: section " + name + " is outside the camp patch.");

            var sprite = LoadFeet(name);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, y, 0f);
            root.transform.localScale = Vector3.one * 1.6f;
            root.AddComponent<Billboard>();

            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(sprite.bounds.size.x, sprite.bounds.size.y, 0.2f);
            box.center = new Vector3(0f, sprite.bounds.size.y / 2f, 0f);

            var order = OrderFor(y);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var visualRenderer = visual.AddComponent<SpriteRenderer>();
            visualRenderer.sprite = sprite;
            visualRenderer.sortingOrder = order;

            var outline = new GameObject("Outline");
            outline.transform.SetParent(root.transform, false);
            outline.transform.localScale = Vector3.one * 1.1f;
            var outlineRenderer = outline.AddComponent<SpriteRenderer>();
            outlineRenderer.sprite = sprite;
            outlineRenderer.color = new Color(1f, 0.95f, 0.6f);
            outlineRenderer.sortingOrder = order - 1;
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
