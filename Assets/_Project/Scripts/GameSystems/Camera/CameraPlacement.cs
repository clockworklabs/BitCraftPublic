using UnityEngine;

namespace BitCraft
{
    public class CameraPlacement : MonoBehaviour
    {
        [SerializeField]
        private float _zoom;
        [SerializeField]
        private float _horizontalAngle;
        [SerializeField]
        private float _verticalAngle;

        private bool _active;

        private void Start()
        {
            Setup(gameObject.activeInHierarchy);
        }
        private void OnDestroy()
        {
            Setup(false);
        }

        private void OnTransformParentChanged()
        {
            if (!Application.isPlaying) return;

            Setup(gameObject.activeInHierarchy);
        }

        private void Setup(bool active)
        {
            if (_active == active) return;

            _active = active;

            if (active)
            {
                UpdateCameraPosition();
                GameInitializer.OnLoadingScreenEnd += UpdateCameraPosition;
            }
            else
            {
                GameInitializer.OnLoadingScreenEnd -= UpdateCameraPosition;
            }
        }

        private void UpdateCameraPosition()
        {
            if (Dimensions.CurrentDimensionId == Dimensions.OVERWORLD) return;
            MainSceneController.Shared.CameraController.ForcePosition(_zoom, _horizontalAngle, _verticalAngle);
        }
    }
}