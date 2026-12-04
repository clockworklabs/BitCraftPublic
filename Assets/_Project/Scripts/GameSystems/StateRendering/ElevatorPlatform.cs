using System.Collections;
using UnityEngine;

namespace BitCraft
{
    public class ElevatorPlatform : MonoBehaviour
    {
        public Vector3 RopePosition => _rope.transform.position;

        private IEnumerator _rotatePulleyWheelsCoroutine;

        [SerializeField] private GameObject _rope;
        [SerializeField] private float _ropeScalingFactor;
        [SerializeField] private GameObject[] _pulleyWheels;
        [SerializeField] private Vector3 _pulleyWheelRotationPerFrame;

        private void Awake()
        {
            if (_pulleyWheels?.Length > 0 && _pulleyWheelRotationPerFrame != Vector3.zero)
            {
                _rotatePulleyWheelsCoroutine = RotatePulleyWheels();
            }
        }

        #region Public Methods

        public void InitRopeLength(ElevatorPlatform otherPlatform)
        {
            var deltaY = (otherPlatform._rope.transform.position - _rope.transform.position).y;
            _rope.transform.localScale = new Vector3(1, deltaY * _ropeScalingFactor, 1);
        }

        public void SetRopeActive(bool active)
        {
            _rope.SetActive(active);
        }

        public void StartRotatingPulleyWheels()
        {
            if (_rotatePulleyWheelsCoroutine != null)
            {
                StartCoroutine(_rotatePulleyWheelsCoroutine);
            }
        }

        public void StopRotatingPulleyWheels()
        {
            if (_rotatePulleyWheelsCoroutine != null)
            {
                StopCoroutine(_rotatePulleyWheelsCoroutine);
            }
        }

        private IEnumerator RotatePulleyWheels()
        {
            while (gameObject.activeSelf)
            {
                foreach (var pulley in _pulleyWheels)
                {
                    pulley.transform.localRotation = Quaternion.Euler(pulley.transform.localRotation.eulerAngles + _pulleyWheelRotationPerFrame);
                }

                yield return null;
            }
        }

        #endregion
    }
}