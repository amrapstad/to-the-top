using UnityEngine;
using UnityEngine.InputSystem;
using Game.Core;

namespace Game.Unity
{
    /// <summary>Shifts this layer against the mouse using ParallaxMath.</summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private float _depth = 0.5f;
        [SerializeField] private float _maxShift = 0.3f;
        private Vector3 _start;

        private void Awake()
        {
            _start = transform.position;
        }

        private void LateUpdate()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();
            float nx = pos.x / Screen.width * 2f - 1f;
            float ny = pos.y / Screen.height * 2f - 1f;
            transform.position = _start + new Vector3(
                ParallaxMath.Offset(nx, _depth, _maxShift),
                ParallaxMath.Offset(ny, _depth, _maxShift), 0f);
        }
    }
}