using NUnit.Framework;
using Game.Core;

namespace Game.Tests.EditMode
{
    public class RunNameValidatorTests
    {
        [Test]
        public void Validate_Normal_OkAndTrimmed()
        {
            RunError err = RunNameValidator.Validate("  Bob  ", out string trimmed);
            Assert.That(err, Is.EqualTo(RunError.None));
            Assert.That(trimmed, Is.EqualTo("Bob"));
        }

        [Test]
        public void Validate_Null_NameEmpty()
        {
            RunError err = RunNameValidator.Validate(null, out string trimmed);
            Assert.That(err, Is.EqualTo(RunError.NameEmpty));
            Assert.That(trimmed, Is.EqualTo(""));
        }

        [Test]
        public void Validate_Whitespace_NameEmpty()
        {
            RunError err = RunNameValidator.Validate("   ", out string trimmed);
            Assert.That(err, Is.EqualTo(RunError.NameEmpty));
            Assert.That(trimmed, Is.EqualTo(""));
        }

        [Test]
        public void Validate_Exactly16_Ok()
        {
            RunError err = RunNameValidator.Validate("abcdefghijklmnop", out string trimmed);
            Assert.That(err, Is.EqualTo(RunError.None));
            Assert.That(trimmed, Is.EqualTo("abcdefghijklmnop"));
        }

        [Test]
        public void Validate_17_TooLong()
        {
            RunError err = RunNameValidator.Validate("abcdefghijklmnopq", out string trimmed);
            Assert.That(err, Is.EqualTo(RunError.NameTooLong));
            Assert.That(trimmed, Is.EqualTo("abcdefghijklmnopq"));
        }

        [Test]
        public void Validate_PaddedTo17WithSpaces_Ok()
        {
            RunError err = RunNameValidator.Validate(" abcdefghijklmnop ", out string trimmed);
            Assert.That(err, Is.EqualTo(RunError.None));
            Assert.That(trimmed, Is.EqualTo("abcdefghijklmnop"));
        }

        [Test]
        public void Validate_Symbol_InvalidChars()
        {
            RunError err = RunNameValidator.Validate("Bob!", out string trimmed);
            Assert.That(err, Is.EqualTo(RunError.NameInvalidChars));
            Assert.That(trimmed, Is.EqualTo("Bob!"));
        }

        [Test]
        public void Validate_InnerSpace_Ok()
        {
            RunError err = RunNameValidator.Validate("Big Bob 2", out string trimmed);
            Assert.That(err, Is.EqualTo(RunError.None));
            Assert.That(trimmed, Is.EqualTo("Big Bob 2"));
        }
    }
}
