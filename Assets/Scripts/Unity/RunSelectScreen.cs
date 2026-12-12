using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using UnityEngine.SceneManagement;

namespace Game.Unity
{
    public class RunSelectScreen : MonoBehaviour
    {
        private GameObject _heading;
        private Transform _slotsPanel;
        private Transform _createPanel;
        private Transform _confirmPanel;
        private InputField _nameField;
        private ClassListView _classList;
        private Text _messageText;
        private Button _confirmButton;

        private RunSelectModel _model;

        private void Awake()
        {
            _model = new RunSelectModel(SaveServiceHolder.Current);
            _model.Changed += Refresh;

            _slotsPanel = transform.Find("SlotsPanel");
            _createPanel = transform.Find("CreatePanel");
            _confirmPanel = transform.Find("ConfirmPanel");
            _heading = transform.Find("Heading").gameObject;

            _nameField = transform.Find("CreatePanel/NameField").GetComponent<InputField>();
            _classList = transform.Find("CreatePanel/ClassList").GetComponent<ClassListView>();
            _confirmButton = transform.Find("CreatePanel/ConfirmButton").GetComponent<Button>();
            transform.Find("CreatePanel/CancelButton").GetComponent<Button>()
                .onClick.AddListener(() => _model.Cancel());

            transform.Find("SlotsPanel/Delete0").GetComponent<Button>()
                .onClick.AddListener(() => _model.BeginDelete(0));
            transform.Find("SlotsPanel/Delete1").GetComponent<Button>()
                .onClick.AddListener(() => _model.BeginDelete(1));
            transform.Find("SlotsPanel/Delete2").GetComponent<Button>()
                .onClick.AddListener(() => _model.BeginDelete(2));

            transform.Find("ConfirmPanel/YesButton").GetComponent<Button>()
                .onClick.AddListener(() => _ = _model.ConfirmDeleteAsync());
            transform.Find("ConfirmPanel/NoButton").GetComponent<Button>()
                .onClick.AddListener(() => _model.Cancel());

            for (int i = 0; i < 3; i++)
            {
                var slotBtn = transform.Find("SlotsPanel/Slot" + i).GetComponent<Button>();
                var slot = i;
                slotBtn.onClick.AddListener(() =>
                {
                    if (_model.Slots.Get(slot) == null)
                        _model.BeginCreate(slot);
                    else
                        _model.StartRun(slot);
                });
            }

            _messageText = transform.Find("MessageText").GetComponent<Text>();
        }

        private void Start()
        {
            _classList.Picked += OnClassPicked;
            _confirmButton.onClick.AddListener(() => _ = _model.ConfirmCreateAsync(_nameField.text));
            Refresh();
            _ = _model.LoadAsync();
        }

        private void OnDestroy()
        {
            _classList.Picked -= OnClassPicked;
            _model.Changed -= Refresh;
        }

        private void OnClassPicked(string id)
        {
            _model.SelectClass(id);
        }

        private void Refresh()
        {
            var state = _model.State;
            _slotsPanel.gameObject.SetActive(state == RunSelectState.Slots);
            _createPanel.gameObject.SetActive(state == RunSelectState.Create);
            _confirmPanel.gameObject.SetActive(state == RunSelectState.ConfirmDelete);
            _heading.SetActive(state == RunSelectState.Slots);

            _messageText.text = _model.Message;
            _messageText.color = Color.red;

            for (int i = 0; i < 3; i++)
            {
                var slotTransform = transform.Find("SlotsPanel/Slot" + i);
                var label = slotTransform.Find("Label").GetComponent<Text>();
                label.text = FormatSlotLabel(i);

                var deleteButton = transform.Find("SlotsPanel/Delete" + i).gameObject;
                deleteButton.SetActive(_model.Slots.Get(i) != null);
            }

            if (state == RunSelectState.Create)
            {
                _classList.Highlight(_model.SelectedClassId);
            }

            if (state == RunSelectState.Starting)
            {
                SceneManager.LoadScene(SceneNames.BaseCamp);
            }
        }

        private string FormatSlotLabel(int i)
        {
            var run = _model.Slots.Get(i);
            if (run == null)
                return "Empty slot";
            var displayName = ClassCatalog.Find(run.ClassId)?.DisplayName ?? "";
            return run.Name + " - " + displayName;
        }
    }
}
