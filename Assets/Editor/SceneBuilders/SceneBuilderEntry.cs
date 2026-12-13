using System;

namespace Game.EditorTools.SceneBuilders
{
    /// <summary>One scene builder: a label, the scenes its Build() makes, and Build() itself.</summary>
    public sealed class SceneBuilderEntry
    {
        public string Label { get; }
        public string[] ScenePaths { get; }
        public Action Build { get; }

        public SceneBuilderEntry(string label, string[] scenePaths, Action build)
        {
            Label = label;
            ScenePaths = scenePaths;
            Build = build;
        }

        /// <summary>Shown as the test case name in the CI check.</summary>
        public override string ToString() => Label;
    }
}
