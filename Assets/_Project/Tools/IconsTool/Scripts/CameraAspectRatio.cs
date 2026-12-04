#if UNITY_EDITOR
using UnityEngine;

namespace BitCraft.IconsTool
{
    [ExecuteInEditMode]
    public class CameraAspectRatio : MonoBehaviour
    {
        private Camera _camera;
        private Camera Camera
        {
            get
            {
                if (_camera == null)
                {
                    _camera = GetComponent<Camera>();
                }

                return _camera;
            }
        }
        
        void Update()
        {
            Camera.ResetAspect();
        }
    }
}
#endif