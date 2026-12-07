using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;

namespace Game.Unity
{
    public class ClassListView : MonoBehaviour
    {
        public event System.Action<string> Picked;

        private readonly Dictionary<string, Image> _rows = new();
        private Transform _template;

        private void Awake()
        {
            _template = transform.Find("ClassRowTemplate");
        }

        private void Start()
        {
            foreach (var def in ClassCatalog.All)
            {
                var row = Instantiate(_template, transform);
                row.gameObject.SetActive(true);

                var label = row.Find("Label").GetComponent<Text>();
                label.text = def.DisplayName + "\n" + def.Description;

                var image = row.GetComponent<Image>();
                if (image != null)
                    image.color = new Color(0.20f, 0.25f, 0.35f);
                _rows[def.Id] = image;

                var button = row.GetComponent<Button>();
                if (button != null)
                    button.onClick.AddListener(() => Picked?.Invoke(def.Id));
            }
        }

        public void Highlight(string id)
        {
            foreach (var pair in _rows)
            {
                pair.Value.color = pair.Key == id
                    ? new Color(0.35f, 0.5f, 0.8f)
                    : new Color(0.20f, 0.25f, 0.35f);
            }
        }
    }
}
