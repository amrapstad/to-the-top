using System;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using UnityEngine.SceneManagement;

namespace Game.Unity
{
    [RequireComponent(typeof(Button))]
    public class MenuButton : MonoBehaviour
    {
        [SerializeField] private MenuOption _option;

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            SceneManager.LoadScene(MainMenuModel.Resolve(_option));
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(OnClick);
        }
    }
}