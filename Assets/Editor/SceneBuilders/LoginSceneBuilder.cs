using System;
using Game.Core;
using Game.EditorTools.SceneBuilding;
using Game.Unity;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.EditorTools.SceneBuilders
{
    /// <summary>Creates Assets/Scenes/Login.unity (skipped if it exists) and makes it build index 0.</summary>
    public static class LoginSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Login.unity";

        public static void Build()
        {
            SceneBuilderKit.BuildSceneIfMissing(ScenePath, Populate);
            SceneBuilderKit.AddToBuildSettings(ScenePath, 0);
        }

        private static void Populate()
        {
            SceneBuilderKit.AddCamera();
            SceneBuilderKit.AddEventSystem();
            var canvas = SceneBuilderKit.AddCanvas().transform;

            SceneBuilderKit.AddText(canvas, "Title", GameInfo.Title, 110,
                new Vector2(0f, 330f), new Vector2(1400f, 180f));
            var username = SceneBuilderKit.AddInputField(canvas, "UsernameField", "Username",
                new Vector2(0f, 150f), new Vector2(600f, 70f));
            var password = SceneBuilderKit.AddInputField(canvas, "PasswordField", "Password",
                new Vector2(0f, 50f), new Vector2(600f, 70f), true);
            var error = SceneBuilderKit.AddText(canvas, "ErrorText", "", 36,
                new Vector2(0f, -40f), new Vector2(1400f, 120f));
            error.color = Color.red;
            var signIn = SceneBuilderKit.AddButton(canvas, "SignInButton", "Sign In",
                new Vector2(-170f, -170f), new Vector2(320f, 90f));
            var create = SceneBuilderKit.AddButton(canvas, "CreateAccountButton", "Create Account",
                new Vector2(170f, -170f), new Vector2(320f, 90f), 34);

            var screen = new GameObject("LoginScreen").AddComponent<LoginScreen>();
            var serialized = new SerializedObject(screen);
            SetReference(serialized, "_usernameField", username);
            SetReference(serialized, "_passwordField", password);
            SetReference(serialized, "_signInButton", signIn);
            SetReference(serialized, "_createButton", create);
            SetReference(serialized, "_errorText", error);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetReference(SerializedObject serialized, string field, Object value)
        {
            var property = serialized.FindProperty(field)
                ?? throw new ArgumentException($"LoginScreen has no serialized field '{field}'");
            property.objectReferenceValue = value;
        }
    }
}
