using UnityEngine;

namespace Game.Unity
{
    /// <summary>Keeps this object upright, always facing the camera, with no scale change.</summary>
    [DisallowMultipleComponent]
    public class Billboard : MonoBehaviour
    {
        private Camera _camera;

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera != null)
            {
                transform.rotation = _camera.transform.rotation;
            }
        }
    }
}