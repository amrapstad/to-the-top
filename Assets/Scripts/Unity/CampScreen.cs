using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;

namespace Game.Unity
{
    public class CampScreen : MonoBehaviour
    {
        private GameObject _panel;
        private Text _nameText;
        private Text _soonText;
        private readonly List<SectionHover> _sections = new();

        private void Awake()
        {
            _panel = transform.Find("InfoPanel").gameObject;
            _nameText = transform.Find("InfoPanel/NameText").GetComponent<Text>();
            _soonText = transform.Find("InfoPanel/SoonText").GetComponent<Text>();
            transform.Find("InfoPanel/CloseButton").GetComponent<Button>()
                .onClick.AddListener(() => _panel.SetActive(false));
            transform.Find("ClimbButton").GetComponent<Button>()
                .onClick.AddListener(() => Show(CampSection.ClimbTower));
            _panel.SetActive(false);
        }

        private void Start()
        {
            foreach (var section in FindObjectsByType<SectionHover>(FindObjectsSortMode.None))
            {
                section.Clicked += Show;
                _sections.Add(section);
            }
        }

        private void OnDestroy()
        {
            foreach (var section in _sections)
            {
                if (section != null) section.Clicked -= Show;
            }
        }

        private void Show(CampSection section)
        {
            _nameText.text = CampModel.Name(section);
            _soonText.text = CampModel.Resolve(section);
            _panel.SetActive(true);
        }
    }
}