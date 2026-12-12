using Game.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Unity
{
    /// <summary>Makes a 2D light breathe slowly between two strengths (GlowPulse in Core).</summary>
    [RequireComponent(typeof(Light2D))]
    public class LightPulse : MonoBehaviour
    {
        [SerializeField] private float _period = 6f;
        [SerializeField] private float _phase;
        [SerializeField] private float _min = 0.2f;
        [SerializeField] private float _max = 0.5f;

        private Light2D _light;

        private void Awake() => _light = GetComponent<Light2D>();

        private void Update() => Apply(Time.time);

        /// <summary>Sets the light for a moment in time (public so previews can step through time).</summary>
        public void Apply(float time)
        {
            if (_light == null) Awake();
            _light.intensity = GlowPulse.Intensity(time, _period, _phase, _min, _max);
        }
    }
}
