using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class CredentialValidatorTests
    {
        #region Username

        [Test]
        public void Username_Valid_ReturnsNull()
        {
            Assert.IsNull(CredentialValidator.ValidateUsername("Player_1"));
        }

        [Test]
        public void Username_ExactlyThree_Valid()
        {
            Assert.IsNull(CredentialValidator.ValidateUsername("abc"));
        }

        [Test]
        public void Username_ExactlyTwenty_Valid()
        {
            Assert.IsNull(CredentialValidator.ValidateUsername(new string('a', 20)));
        }

        [Test]
        public void Username_TooShort()
        {
            Assert.AreEqual("Username must be 3-20 characters.", CredentialValidator.ValidateUsername("ab"));
        }

        [Test]
        public void Username_TooLong()
        {
            Assert.AreEqual("Username must be 3-20 characters.", CredentialValidator.ValidateUsername(new string('a', 21)));
        }

        [TestCase("")]
        [TestCase(null)]
        public void Username_Empty_Or_Null(string input)
        {
            Assert.AreEqual("Enter a username.", CredentialValidator.ValidateUsername(input));
        }

        [Test]
        public void Username_BadChar()
        {
            Assert.AreEqual("Username may only use letters, digits and . - _ @", CredentialValidator.ValidateUsername("bad name"));
        }

        [Test]
        public void Username_AllowedSymbols()
        {
            Assert.IsNull(CredentialValidator.ValidateUsername("a.b-c_d@e"));
        }

        #endregion

        #region Password

        [Test]
        public void Password_Valid()
        {
            Assert.IsNull(CredentialValidator.ValidatePassword("Passw0rd!"));
        }

        [Test]
        public void Password_TooShort()
        {
            Assert.AreEqual("Password must be 8-30 characters.", CredentialValidator.ValidatePassword("Pa1!"));
        }

        [Test]
        public void Password_TooLong()
        {
            string longPassword = "Aa1!" + new string('x', 27); // 31 chars
            Assert.AreEqual("Password must be 8-30 characters.", CredentialValidator.ValidatePassword(longPassword));
        }

        [TestCase("passw0rd!", "Password needs an uppercase letter.")]
        [TestCase("PASSW0RD!", "Password needs a lowercase letter.")]
        [TestCase("Password!", "Password needs a digit.")]
        [TestCase("Passw0rdd", "Password needs a symbol.")]
        public void Password_MissingClasses(string password, string expected)
        {
            Assert.AreEqual(expected, CredentialValidator.ValidatePassword(password));
        }

        #endregion
    }
}
