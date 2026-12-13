using Game.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Unity
{
    /// <summary>Makes a 2D light flicker like fire: strength, reach and a small sway (Flicker in Core).</summary>
    [RequireComponent(typeof(Light2D))]
    public class LightFlicker : MonoBehaviour
    {
        [SerializeField] private int _seed = 1;
        [SerializeField] private float _speed = 6f;
        [SerializeField, Range(0f, 1f)] private float _intensityAmount = 0.18f;
        [SerializeField, Range(0f, 1f)] private float _radiusAmount = 0.05f;
        [SerializeField] private float _sway = 0.04f;

        private Light2D _light;
        private float _baseIntensity, _baseRadius;
        private Vector3 _basePosition;

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _baseIntensity = _light.intensity;
            _baseRadius = _light.pointLightOuterRadius;
            _basePosition = transform.localPosition;
        }

        private void Update() => Apply(Time.time);

        /// <summary>Sets the light for a moment in time (public so previews can step through time).</summary>
        public void Apply(float time)
        {
            if (_light == null) Awake();
            _light.intensity = Flicker.Value(time, _seed, _speed, _baseIntensity, _intensityAmount);
            _light.pointLightOuterRadius = Flicker.Value(time, _seed + 31, _speed * 0.7f, _baseRadius, _radiusAmount);
            var dx = (Flicker.Noise(time * _speed * 0.5f, _seed + 97) * 2f - 1f) * _sway;
            transform.localPosition = _basePosition + new Vector3(dx, 0f, 0f);
        }
    }
}
