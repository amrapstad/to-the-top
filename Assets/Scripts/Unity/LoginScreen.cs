using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using UnityEngine.SceneManagement;

namespace Game.Unity
{
    public class LoginScreen : MonoBehaviour
    {
        [SerializeField] private InputField _usernameField;
        [SerializeField] private InputField _passwordField;
        [SerializeField] private Button _signInButton;
        [SerializeField] private Button _createButton;
        [SerializeField] private Text _errorText;

        private LoginModel _model;

        private void Awake()
        {
            _model = new LoginModel(AuthServiceHolder.Current);
            _model.Changed += Refresh;
            _signInButton.onClick.AddListener(() => _ = _model.SignInAsync(_usernameField.text, _passwordField.text));
            _createButton.onClick.AddListener(() => _ = _model.SignUpAsync(_usernameField.text, _passwordField.text));
        }

        private void Start()
        {
            _ = _model.TryRestoreAsync();
        }

        private void Refresh()
        {
            _signInButton.interactable = _model.CanSubmit;
            _createButton.interactable = _model.CanSubmit;
            _errorText.text = _model.ErrorMessage;
            _errorText.color = Color.red;

            if (_model.State == LoginState.SignedIn)
            {
                SceneManager.LoadScene(SceneNames.MainMenu);
            }
        }

        private void OnDestroy()
        {
            _model.Changed -= Refresh;
        }
    }
}
