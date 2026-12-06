using Game.Core;
using NUnit.Framework;
using System;
using System.Threading.Tasks;

namespace Game.Tests.EditMode
{
    public class LoginModelTests
    {
        private LoginModel _model;
        private FakeAuthService _fake;

        [SetUp]
        public void SetUp()
        {
            _fake = new FakeAuthService();
            _model = new LoginModel(_fake);
        }

        [Test]
        public void Initial_IsIdle()
        {
            Assert.AreEqual(LoginState.Idle, _model.State);
            Assert.AreEqual("", _model.ErrorMessage);
            Assert.IsTrue(_model.CanSubmit);
        }

        [Test]
        public void SignIn_Success_ReachesSignedIn()
        {
            _fake.NextResult = AuthResult.Ok("bob");
            _model.SignInAsync("bob", "Passw0rd!").GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.SignedIn, _model.State);
            Assert.AreEqual("", _model.ErrorMessage);
            Assert.AreEqual("bob", _model.PlayerName);
            Assert.AreEqual(1, _fake.SignInCalls);
        }

        [Test]
        public void SignIn_WhileBusy_StateIsBusy()
        {
            _fake.Pending = new TaskCompletionSource<AuthResult>();
            var task = _model.SignInAsync("bob", "Passw0rd!");

            Assert.AreEqual(LoginState.Busy, _model.State);
            Assert.IsFalse(_model.CanSubmit);

            _fake.NextResult = AuthResult.Ok("bob");
            _fake.Pending.SetResult(_fake.NextResult);
            task.GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.SignedIn, _model.State);
        }

        [Test]
        public void Busy_IgnoresSecondSubmit()
        {
            _fake.Pending = new TaskCompletionSource<AuthResult>();
            var task = _model.SignInAsync("bob", "Passw0rd!");

            // Model is now Busy; second call should be ignored by the model.
            _model.SignInAsync("bob", "Passw0rd!").GetAwaiter().GetResult();
            Assert.AreEqual(1, _fake.SignInCalls);

            _fake.NextResult = AuthResult.Ok("bob");
            _fake.Pending.SetResult(_fake.NextResult);
            task.GetAwaiter().GetResult();
        }

        [Test]
        public void SignIn_WrongPassword_Error()
        {
            _fake.NextResult = AuthResult.Fail(AuthError.InvalidCredentials);
            _model.SignInAsync("bob", "Passw0rd!").GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.Error, _model.State);
            Assert.AreEqual("Wrong username or password.", _model.ErrorMessage);
        }

        [Test]
        public void SignUp_NameTaken_Error()
        {
            _fake.NextResult = AuthResult.Fail(AuthError.NameTaken);
            _model.SignUpAsync("bob", "Passw0rd!").GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.Error, _model.State);
            Assert.AreEqual("That username is already taken.", _model.ErrorMessage);
        }

        [Test]
        public void SignIn_NoNetwork_Error()
        {
            _fake.NextResult = AuthResult.Fail(AuthError.NoNetwork);
            _model.SignInAsync("bob", "Passw0rd!").GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.Error, _model.State);
            Assert.AreEqual("No connection. Check your internet and try again.", _model.ErrorMessage);
        }

        [Test]
        public void SignUp_BadUsername_NoServiceCall()
        {
            _model.SignUpAsync("ab", "Passw0rd!").GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.Error, _model.State);
            Assert.AreEqual("Username must be 3-20 characters.", _model.ErrorMessage);
            Assert.AreEqual(0, _fake.SignUpCalls);
        }

        [Test]
        public void SignUp_WeakPassword_NoServiceCall()
        {
            _model.SignUpAsync("bob", "password").GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.Error, _model.State);
            Assert.AreEqual("Password needs an uppercase letter.", _model.ErrorMessage);
            Assert.AreEqual(0, _fake.SignUpCalls);
        }

        [Test]
        public void SignIn_EmptyPassword_Error()
        {
            _model.SignInAsync("bob", "").GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.Error, _model.State);
            Assert.AreEqual("Enter a password.", _model.ErrorMessage);
            Assert.AreEqual(0, _fake.SignInCalls);
        }

        [Test]
        public void Restore_Success()
        {
            _fake.NextResult = AuthResult.Ok("bob");
            _model.TryRestoreAsync().GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.SignedIn, _model.State);
            Assert.AreEqual("bob", _model.PlayerName);
        }

        [Test]
        public void Restore_Failure_BackToIdle()
        {
            _fake.NextResult = AuthResult.Fail(AuthError.Unknown);
            _model.TryRestoreAsync().GetAwaiter().GetResult();

            Assert.AreEqual(LoginState.Idle, _model.State);
            Assert.AreEqual("", _model.ErrorMessage);
        }

        [Test]
        public void Changed_Raised()
        {
            var count = 0;
            _model.Changed += () => count++;

            _fake.NextResult = AuthResult.Ok("bob");
            _model.SignInAsync("bob", "Passw0rd!").GetAwaiter().GetResult();

            Assert.GreaterOrEqual(count, 2);
        }
    }
}
