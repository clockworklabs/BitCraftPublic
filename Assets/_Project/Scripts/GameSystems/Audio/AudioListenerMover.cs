using UnityEngine;

namespace BitCraft
{
    public class AudioListenerMover : MonoBehaviour
    {
        public Vector3 offsetWorldspace;

        private UserPrefs.AudioLocationOption _audioLocation;

        private void OnEnable()
        {
            _audioLocation = UserPrefs.AudioLocation.Value;
            UserPrefs.AudioLocation.ValueChanged += OnAudioLocationChanged;
        }

        private void OnDisable()
        {
            UserPrefs.AudioLocation.ValueChanged -= OnAudioLocationChanged;
        }

        private void OnAudioLocationChanged(UserPrefs.AudioLocationOption value) => _audioLocation = value;

        private void LateUpdate()
        {
            if (_audioLocation == UserPrefs.AudioLocationOption.Player)
            {
                if (Player.Local != null)
                {
                    transform.position = Player.Local.transform.position + offsetWorldspace;
                }
            }
            else if (_audioLocation == UserPrefs.AudioLocationOption.Camera)
            {
                if (CameraController.Instance.Camera != null)
                {
                    transform.position = CameraController.Instance.Camera.transform.position;
                }
            }

            if (CameraController.Instance.Camera != null)
            {
                transform.rotation = CameraController.Instance.Camera.transform.rotation;
            }
        }
    }
}