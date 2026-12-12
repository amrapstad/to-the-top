using System;
using UnityEngine;
using UnityEngine.EventSystems;
using Game.Core;

namespace Game.Unity
{
    /// <summary>Highlights a camp section on hover and reports clicks via Clicked.</summary>
    public class SectionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private CampSection _section;
        [SerializeField] private GameObject _outline;
        private Vector3 _baseScale;

        public event Action<CampSection> Clicked;
        public CampSection Section => _section;

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (_outline != null) _outline.SetActive(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_outline != null) _outline.SetActive(true);
            transform.localScale = _baseScale * 1.05f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_outline != null) _outline.SetActive(false);
            transform.localScale = _baseScale;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Clicked?.Invoke(_section);
        }
    }
}