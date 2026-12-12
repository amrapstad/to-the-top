using System;
using System.Linq;
using Game.EditorTools.SceneBuilders;
using Game.EditorTools.SceneBuilding;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// Deletes every builder's scenes and builds them again from scratch, so a PR that breaks a
    /// builder (missing art or tag, a thrown exception, a Debug.LogError) fails. Only runs when Unity
    /// was started with -rebuildScenesForCi, as the PR check on its throwaway checkout does; anywhere
    /// else it is skipped, because it would replace the owner's scenes.
    /// </summary>
    public class SceneBuildersCiTests
    {
        private const string CiFlag = "-rebuildScenesForCi";

        [TestCaseSource(typeof(RebuildSceneMenu), nameof(RebuildSceneMenu.All))]
        public void Builder_RebuildsItsScenesFromScratch(SceneBuilderEntry entry)
        {
            if (!Environment.GetCommandLineArgs().Contains(CiFlag))
                Assert.Ignore("Only in the CI check: it deletes and rebuilds the scenes.");

            SceneRebuilder.Replace(entry.ScenePaths, entry.Build);

            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo(LoginSceneBuilder.ScenePath),
                "Login must stay the start scene (first in Build Settings) after any rebuild.");
        }
    }
}
