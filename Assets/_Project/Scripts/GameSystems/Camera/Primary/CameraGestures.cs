using UnityEngine;

namespace BitCraft
{
    public delegate void OnZoom(float velocity);
    public delegate void OnPan(Vector2 velocity, bool keyboard);
    public delegate void OnRotation(float velocity);

    public abstract class CameraGestures : MonoBehaviour
    {
        public event OnZoom OnZoom;
        public event OnPan OnPan;

        [SerializeField]
        private float _zoomMultiplier = 1;
        private float ZoomMultiplier => _zoomMultiplier;

        [SerializeField]
        private float _panMultiplier = 1;
        private float PanMultiplier => _panMultiplier;

        public bool HandlingInput { get; set; } = true;
        public bool ZoomEnabled { get; set; } = true;
        public bool PanEnabled { get; set; } = true;

        protected void RaiseZoom(float velocity)
        {
            if (!HandlingInput || !ZoomEnabled)
            {
                return;
            }

            OnZoom?.Invoke(velocity * ZoomMultiplier);
        }

        protected void RaisePan(Vector2 velocity, bool keyboard)
        {
            if (!HandlingInput || !PanEnabled)
            {
                return;
            }

            OnPan?.Invoke(velocity * PanMultiplier * Mathf.Sqrt(Time.deltaTime * 60f), keyboard);
        }
    }
}