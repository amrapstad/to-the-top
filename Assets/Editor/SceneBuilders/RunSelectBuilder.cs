using Game.Core;
using Game.EditorTools.SceneBuilding;
using Game.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace Game.EditorTools.SceneBuilders
{
    /// <summary>
    /// Builds the RunSelect scene (#18). RunSelectScreen finds children by exact name, so names here must not change.
    /// Run: Unity -batchmode -quit -projectPath . -executeMethod Game.EditorTools.SceneBuilders.RunSelectBuilder.Build
    /// </summary>
    public static class RunSelectBuilder
    {
        private const string ScenePath = "Assets/Scenes/" + SceneNames.RunSelect + ".unity";

        public static void Build()
        {
            SceneBuilderKit.BuildSceneIfMissing(ScenePath, Populate);
            SceneBuilderKit.AddToBuildSettings(ScenePath);
        }

        private static void Populate()
        {
            SceneBuilderKit.AddCamera();
            SceneBuilderKit.AddEventSystem();
            var loader = new GameObject("SceneLoader").AddComponent<SceneLoader>();
            var canvas = SceneBuilderKit.AddCanvas();
            canvas.gameObject.AddComponent<RunSelectScreen>();
            var root = canvas.transform;

            SceneBuilderKit.AddText(root, "Heading", "Choose your run", 90,
                                    new Vector2(0f, 380f), new Vector2(1400f, 150f));
            SceneBuilderKit.AddText(root, "MessageText", "", 36,
                                    new Vector2(0f, -420f), new Vector2(1400f, 80f));

            BuildSlotsPanel(NewPanel(root, "SlotsPanel"), loader);
            BuildCreatePanel(NewPanel(root, "CreatePanel"));
            BuildConfirmPanel(NewPanel(root, "ConfirmPanel"));
        }

        private static Transform NewPanel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private static RectTransform NewCenteredRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void BuildSlotsPanel(Transform panel, SceneLoader loader)
        {
            float[] ys = { 180f, 30f, -120f };
            for (int i = 0; i < 3; i++)
            {
                SceneBuilderKit.AddButton(panel, "Slot" + i, "Empty slot",
                                          new Vector2(-110f, ys[i]), new Vector2(700f, 120f));
                SceneBuilderKit.AddButton(panel, "Delete" + i, "Delete",
                                          new Vector2(360f, ys[i]), new Vector2(200f, 120f));
            }
            var back = SceneBuilderKit.AddButton(panel, "BackButton", "Back",
                                                 new Vector2(-800f, 440f), new Vector2(220f, 80f));
            SceneBuilderKit.AddClick(back, loader.LoadMenu);
        }

        private static void BuildCreatePanel(Transform panel)
        {
            SceneBuilderKit.AddText(panel, "CreateHeading", "New run", 70,
                                    new Vector2(0f, 330f), new Vector2(1000f, 100f));
            SceneBuilderKit.AddInputField(panel, "NameField", "Run name (1-16)",
                                          new Vector2(-300f, 200f), new Vector2(600f, 90f));

            var portrait = NewCenteredRect(panel, "ClassPortrait", new Vector2(600f, 150f), new Vector2(200f, 200f));
            portrait.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.5f, 0.5f, 0.5f);

            var list = NewCenteredRect(panel, "ClassList", new Vector2(-300f, -30f), new Vector2(800f, 300f));
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            list.gameObject.AddComponent<ClassListView>();

            var template = SceneBuilderKit.AddButton(list, "ClassRowTemplate", "Class",
                                                     Vector2.zero, new Vector2(800f, 110f), 30);
            template.gameObject.AddComponent<LayoutElement>().preferredHeight = 110f;
            template.gameObject.SetActive(false);

            SceneBuilderKit.AddButton(panel, "ConfirmButton", "Confirm",
                                      new Vector2(-200f, -300f), new Vector2(300f, 100f));
            SceneBuilderKit.AddButton(panel, "CancelButton", "Cancel",
                                      new Vector2(200f, -300f), new Vector2(300f, 100f));
        }

        private static void BuildConfirmPanel(Transform panel)
        {
            SceneBuilderKit.AddText(panel, "ConfirmText", "Delete this run?", 60,
                                    new Vector2(0f, 100f), new Vector2(1000f, 100f));
            SceneBuilderKit.AddButton(panel, "YesButton", "Delete",
                                      new Vector2(-200f, -60f), new Vector2(300f, 100f));
            SceneBuilderKit.AddButton(panel, "NoButton", "Keep",
                                      new Vector2(200f, -60f), new Vector2(300f, 100f));
        }
    }
}
