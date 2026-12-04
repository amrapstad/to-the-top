using Game.EditorTools.SceneBuilding;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests.EditMode
{
    public class SceneBuilderKitTests
    {
        private Canvas _canvas;

        [SetUp]
        public void SetUp() => _canvas = SceneBuilderKit.AddCanvas("TestCanvas");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_canvas.gameObject);

        [Test]
        public void AddButton_HasImageTargetAndLabel()
        {
            var button = SceneBuilderKit.AddButton(_canvas.transform, "Play", "Play",
                                                   Vector2.zero, new Vector2(300f, 80f));

            Assert.IsInstanceOf<Image>(button.targetGraphic);
            var label = button.GetComponentInChildren<Text>();
            Assert.AreEqual("Play", label.text);
            Assert.IsNotNull(label.font, "built-in font must load");
        }

        [Test]
        public void SetSerializedField_ChangesPrivateField()
        {
            var text = SceneBuilderKit.AddText(_canvas.transform, "Title", "x", 20,
                                               Vector2.zero, new Vector2(100f, 50f));

            SceneBuilderKit.SetSerializedField(text, "m_FontData.m_FontSize", 64);

            Assert.AreEqual(64, text.fontSize);
        }

        [Test]
        public void SetSerializedField_UnknownField_Throws()
        {
            Assert.Throws<System.ArgumentException>(
                () => SceneBuilderKit.SetSerializedField(_canvas, "_nope", 1));
        }
    }
}
