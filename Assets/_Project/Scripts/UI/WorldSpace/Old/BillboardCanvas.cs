using UnityEngine;

namespace BitCraft
{
    public class BillboardCanvas : MonoBehaviour
    {
        private Camera cam;
        private Transform trans;

        [SerializeField]
        private bool _scaleWorldSpace = true;
        [SerializeField]
        private float _scaleSize;

        private float _baseScale;
        public float ScaleSize { get { return _scaleSize; } set { _scaleSize = value; } }

        [SerializeField, Tooltip("Based on local player vs model distance")]
        private AnimationCurve _scaleByDistance;
        [SerializeField, Tooltip("By default, scale depends on player-to-billboard distance")]
        private bool _scaleByPlayerDistance = true;

        void Start()
        {
            trans = transform;
            cam = Camera.main;
            _baseScale = _scaleSize;
        }

        private void UpdateScaleSizeByDistance()
        {
            // Update scale based on position and camera distance
            float distance = ((_scaleByPlayerDistance ? Player.Local.transform.position : cam.transform.position) - transform.position).magnitude;
            float scale = _scaleByDistance.Evaluate(distance);
            ScaleSize = _baseScale * scale;
        }


        void LateUpdate()
        {
            // Can happen for a frame when player teleports outside his known chunks.
            if (Player.Local == null)
            {
                return;
            }

            var quat = cam.transform.rotation;
            trans.LookAt(transform.position + quat * Vector3.forward, quat * Vector3.up);

            if (_scaleWorldSpace)
            {
                UpdateScaleSizeByDistance();
                var distance = Vector3.Distance(transform.position, cam.transform.position);
                float d = distance * _scaleSize;
                transform.localScale = Vector3.one * d;
            }
        }
    }
}