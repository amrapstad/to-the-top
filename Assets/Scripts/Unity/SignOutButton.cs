using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using UnityEngine.SceneManagement;

namespace Game.Unity
{
    public class SignOutButton : MonoBehaviour
    {
        [SerializeField] private Text _nameLabel;

        private void Start()
        {
            if (_nameLabel != null)
            {
                _nameLabel.text = "Signed in as " + AuthServiceHolder.Current.PlayerName;
            }
        }

        public void SignOut()
        {
            AuthServiceHolder.Current.SignOut();
            SceneManager.LoadScene(SceneNames.Login);
        }
    }
}
