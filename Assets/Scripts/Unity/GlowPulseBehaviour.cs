using UnityEngine;
using Game.Core;

namespace Game.Unity
{
    /// <summary>Pulses a glow halo sprite between a min and max intensity.</summary>
    public class GlowPulseBehaviour : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _halo;
        [SerializeField] private float _period = 3f;
        [SerializeField] private float _phase;
        [SerializeField] private float _min = 0.2f;
        [SerializeField] private float _max = 0.7f;
        [SerializeField] private float _scaleBoost = 0.15f;

        private Vector3 _baseScale;
        private Color _baseColor;

        private void Awake()
        {
            if (_halo == null) _halo = GetComponent<SpriteRenderer>();
            _baseScale = _halo.transform.localScale;
            _baseColor = _halo.color;
        }

        private void Update()
        {
            if (_halo == null) return;
            var i = GlowPulse.Intensity(Time.time, _period, _phase, _min, _max);
            _halo.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, i);
            _halo.transform.localScale = _baseScale * (1f + _scaleBoost * i);
        }
    }
}