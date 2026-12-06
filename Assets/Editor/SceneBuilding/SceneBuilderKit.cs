using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.EditorTools.SceneBuilding
{
    /// <summary>
    /// Helpers for scene builder scripts (Assets/Editor/SceneBuilders/). The pipeline runs a builder's
    /// static Build() method in Unity batch mode, so Unity itself writes the .unity/.meta files.
    /// Project facts baked in: Input System only (InputSystemUIInputModule), no TextMeshPro
    /// resources imported (legacy uGUI Text with the built-in font), 2D orthographic camera.
    /// </summary>
    public static class SceneBuilderKit
    {
        public static readonly Color Background = new Color(0.07f, 0.08f, 0.11f);
        public static readonly Color ButtonColor = new Color(0.20f, 0.25f, 0.35f);

        /// <summary>
        /// Creates and saves the scene at <paramref name="path"/> unless it already exists.
        /// Existing scenes belong to the owner and are never touched. Returns true if it was created.
        /// </summary>
        public static bool BuildSceneIfMissing(string path, Action populate)
        {
            if (File.Exists(path))
            {
                Debug.Log($"[SceneBuilder] {path} already exists, skipped.");
                return false;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            populate();
            Save(scene, path);
            Debug.Log($"[SceneBuilder] Created {path}.");
            return true;
        }

        public static void Save(Scene scene, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Assets");
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException($"Could not save scene {path}");
        }

        public static Camera AddCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            go.AddComponent<AudioListener>();
            return cam;
        }

        /// <summary>Screen-space canvas that scales with a 1920x1080 reference resolution.</summary>
        public static Canvas AddCanvas(string name = "Canvas")
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>EventSystem wired for the Input System (the project has the old Input Manager off).</summary>
        public static EventSystem AddEventSystem()
        {
            var go = new GameObject("EventSystem");
            var eventSystem = go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return eventSystem;
        }

        /// <summary>Centered-anchor text. Position is in reference pixels from the canvas center.</summary>
        public static Text AddText(Transform parent, string name, string text, int fontSize,
                                   Vector2 position, Vector2 size)
        {
            var rect = NewRect(parent, name, position, size);
            var label = rect.gameObject.AddComponent<Text>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.color = Color.white;
            return label;
        }

        /// <summary>Plain rectangle button with a centered label child named "Label".</summary>
        public static Button AddButton(Transform parent, string name, string label,
                                       Vector2 position, Vector2 size, int fontSize = 40)
        {
            var rect = NewRect(parent, name, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = ButtonColor;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = AddText(rect, "Label", label, fontSize, Vector2.zero, size);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            return button;
        }

        /// <summary>Input field with an Image background, Text (editable), and a gray Placeholder child.</summary>
        public static InputField AddInputField(Transform parent, string name, string placeholder,
                                               Vector2 position, Vector2 size, bool password = false)
        {
            var rect = NewRect(parent, name, position, size);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.15f, 0.17f, 0.22f);

            var inputField = rect.gameObject.AddComponent<InputField>();
            inputField.targetGraphic = image;

            // Editable text child ("Text") stretched to fill the input field
            var textRectTransform = NewRect(rect, "Text", Vector2.zero, size);
            textRectTransform.anchorMin = Vector2.zero;
            textRectTransform.anchorMax = Vector2.one;
            textRectTransform.sizeDelta = Vector2.zero;
            var textComponent = textRectTransform.gameObject.AddComponent<Text>();
            textComponent.text = "";
            textComponent.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            textComponent.fontSize = 36;
            textComponent.alignment = TextAnchor.MiddleLeft;
            textComponent.horizontalOverflow = HorizontalWrapMode.Overflow;
            textComponent.color = Color.white;
            inputField.textComponent = textComponent;

            // Placeholder text child ("Placeholder") stretched to fill, colored gray
            var placeholderRectTransform = NewRect(rect, "Placeholder", Vector2.zero, size);
            placeholderRectTransform.anchorMin = Vector2.zero;
            placeholderRectTransform.anchorMax = Vector2.one;
            placeholderRectTransform.sizeDelta = Vector2.zero;
            var placeholderComponent = placeholderRectTransform.gameObject.AddComponent<Text>();
            placeholderComponent.text = placeholder;
            placeholderComponent.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            placeholderComponent.fontSize = 36;
            placeholderComponent.alignment = TextAnchor.MiddleLeft;
            placeholderComponent.horizontalOverflow = HorizontalWrapMode.Overflow;
            placeholderComponent.color = new Color(0.6f, 0.6f, 0.6f);
            inputField.placeholder = placeholderComponent;

            inputField.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;

            return inputField;
        }

        /// <summary>Saved (persistent) OnClick listener, the same as wiring it in the Inspector.</summary>
        public static void AddClick(Button button, UnityAction action)
        {
            UnityEventTools.AddPersistentListener(button.onClick, action);
        }

        /// <summary>Sets a private [SerializeField] int or enum field, e.g. MenuButton._option.</summary>
        public static void SetSerializedField(Object target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field)
                ?? throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            property.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Adds or moves a scene in Build Settings. Index -1 appends; 0 makes it the start scene.</summary>
        public static void AddToBuildSettings(string path, int index = -1)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            var entry = new EditorBuildSettingsScene(path, true);
            if (index < 0 || index > scenes.Count) scenes.Add(entry);
            else scenes.Insert(index, entry);
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        private static RectTransform NewRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
