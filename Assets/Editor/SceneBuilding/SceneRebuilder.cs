using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools.SceneBuilding
{
    /// <summary>
    /// Rebuilds scenes that already exist: deletes them and runs their builder again. Builders
    /// only create missing scenes (BuildSceneIfMissing), so this is how an owner picks up a builder
    /// change. For the owner only, through the Tools > Rebuild Scene menu; the pipeline never calls
    /// Rebuild, because it throws away hand edits made in the scene.
    /// </summary>
    public static class SceneRebuilder
    {
        /// <summary>Backups go next to Assets (not inside it, so Unity doesn't import them); git ignores the folder.</summary>
        public const string BackupFolder = "SceneBackups";

        /// <summary>
        /// Asks first, saves open changes if the owner wants, backs the scenes up to SceneBackups/,
        /// then replaces them and opens the first one. Returns false if the owner cancelled.
        /// </summary>
        public static bool Rebuild(string label, string[] scenePaths, Action build)
        {
            var ok = EditorUtility.DisplayDialog("Rebuild " + label + "?",
                "Deletes and rebuilds:\n" + string.Join("\n", scenePaths) +
                "\n\nHand edits made in these scenes are lost. A copy of each is kept in " + BackupFolder + "/.",
                "Rebuild", "Cancel");
            if (!ok || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            foreach (var path in scenePaths) Backup(path, stamp);
            Replace(scenePaths, build);
            EditorSceneManager.OpenScene(scenePaths[0]);
            Debug.Log($"[SceneRebuilder] Rebuilt {label}. Backups: {BackupFolder}/*-{stamp}.unity");
            return true;
        }

        /// <summary>
        /// Deletes the scenes (with their .meta) and runs the builder, without asking or backing up.
        /// Used by Rebuild and by the CI check on a throwaway checkout.
        /// </summary>
        public static void Replace(string[] scenePaths, Action build)
        {
            // Leave any open scene first, so Unity isn't holding the files being deleted.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var path in scenePaths)
                if (File.Exists(path) && !AssetDatabase.DeleteAsset(path))
                    throw new InvalidOperationException($"Could not delete {path}");
            build();
            foreach (var path in scenePaths)
                if (!File.Exists(path))
                    throw new InvalidOperationException($"The builder did not create {path}");
        }

        private static void Backup(string scenePath, string stamp)
        {
            if (!File.Exists(scenePath)) return;
            Directory.CreateDirectory(BackupFolder);
            var name = Path.GetFileNameWithoutExtension(scenePath);
            File.Copy(scenePath, Path.Combine(BackupFolder, $"{name}-{stamp}.unity"));
        }
    }
}
