using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class AuthMessagesTests
    {
        [Test]
        public void Message_InvalidCredentials()
        {
            Assert.AreEqual("Wrong username or password.", AuthMessages.For(AuthError.InvalidCredentials));
        }

        [Test]
        public void Message_NameTaken()
        {
            Assert.AreEqual("That username is already taken.", AuthMessages.For(AuthError.NameTaken));
        }

        [Test]
        public void Message_NoNetwork()
        {
            Assert.AreEqual("No connection. Check your internet and try again.", AuthMessages.For(AuthError.NoNetwork));
        }

        [Test]
        public void Message_Unknown()
        {
            Assert.AreEqual("Something went wrong. Please try again.", AuthMessages.For(AuthError.Unknown));
        }

        [Test]
        public void Message_None_Empty()
        {
            Assert.AreEqual("", AuthMessages.For(AuthError.None));
        }

        [Test]
        public void Result_Ok()
        {
            var result = AuthResult.Ok("bob");
            Assert.IsTrue(result.Success);
            Assert.AreEqual(AuthError.None, result.Error);
            Assert.AreEqual("bob", result.PlayerName);
        }

        [Test]
        public void Result_Fail()
        {
            var result = AuthResult.Fail(AuthError.NameTaken);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(AuthError.NameTaken, result.Error);
            Assert.IsNull(result.PlayerName);
        }

        [Test]
        public void Mapper_Network()
        {
            Assert.AreEqual(AuthError.NoNetwork, AuthErrorMapper.Map("anything", true));
        }

        [Test]
        public void Mapper_WrongPassword()
        {
            Assert.AreEqual(AuthError.InvalidCredentials, AuthErrorMapper.Map("WRONG_USERNAME_PASSWORD", false));
        }

        [Test]
        public void Mapper_NameTaken()
        {
            Assert.AreEqual(AuthError.NameTaken, AuthErrorMapper.Map("USERNAME_ALREADY_EXISTS", false));
        }

        [Test]
        public void Mapper_UnknownAndNull()
        {
            Assert.AreEqual(AuthError.Unknown, AuthErrorMapper.Map("boom", false));
            Assert.AreEqual(AuthError.Unknown, AuthErrorMapper.Map(null, false));
        }
    }
}
