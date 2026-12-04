using System;
using lisandroct.Core.Utils;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX.Emitters
{
    public class SailBillowVfx : MonoBehaviour
    {
        private static readonly int SpeedParamId = Animator.StringToHash("Speed");

        [Serializable]
        private class SailData
        {
            public Transform sailBone;

            [Range(0, 2)]
            public float amplitudeFactor;

            public float timeOffset;
            public Vector3 Origin { get; set; }
        }
        [SerializeField]
        private Animator animator;

        [SerializeField]
        private GameObject[] enableAtMax;

        [SerializeField]
        private Transform forwardTransform;

        [SerializeField]
        private SailData[] sails;

        [SerializeField, MinMaxSlider(-2, 10)]
        private Vector2 sinDisplacementMin;

        [SerializeField, MinMaxSlider(-2, 10)]
        private Vector2 sinDisplacementMax;

        [SerializeField, MinMaxSlider(0, 10)]
        private Vector2 sinFrequencyMinMax = new Vector2(2.0f, 5.0f);

        [SerializeField, Range(1, 8)]
        private int sinCascades = 1;

        [SerializeField, Range(0, 1)]
        private float cascadeFalloff = 0.7f;

        [SerializeField, BoxGroup("Debug")]
        private bool debugMode;

        [SerializeField, BoxGroup("Debug"), ShowIf(nameof(debugMode)), Range(0, 1)]
        private float debugAlignment;

        public float AlignmentFactor { get; private set; }

        private MoveDetector _moveDetector;
        private float _animationSailingSpeedParam;

        public void SetDebugAlignment(float alignment)
        {
            debugAlignment = alignment;
            debugMode = true;
        }

        private void Start()
        {
            _moveDetector = new MoveDetector(forwardTransform, 0, 0);

            foreach (var sail in sails)
            {
                sail.Origin = sail.sailBone.localPosition;
            }
        }

        private void Update()
        {
            _moveDetector.Update(Time.deltaTime);

            var sampleWindMap = !debugMode && ServerTime.Initialized;
            if (sampleWindMap)
            {
                AlignmentFactor = (float)WindSystem.GetContributionLevel(forwardTransform) / 2.0f;
            }
            else
            {
                AlignmentFactor = debugMode ? debugAlignment : 0;
            }
            UpdateAlignment(AlignmentFactor);
        }

        private void UpdateAlignment(float alignment)
        {
            UpdateSail(alignment);
            UpdateAnimator(alignment);
            UpdateEnableState(alignment);
        }

        private void UpdateSail(float alignment)
        {
            foreach (var sail in sails)
            {
                var displacement = 0.0f;
                var baseFrequency = Mathf.Lerp(sinFrequencyMinMax.x, sinFrequencyMinMax.y, alignment);
                for (int i = 0; i < sinCascades; i++)
                {
                    var falloffFactor = Mathf.Pow(cascadeFalloff, i);
                    var a = falloffFactor;
                    var f = baseFrequency / falloffFactor;
                    displacement += a * Mathf.Sin((Time.time + sail.timeOffset) * f);
                }

                var sinLerp = (displacement + 1) / 2.0f;
                var sinMin = Mathf.LerpUnclamped(sinDisplacementMin.x, sinDisplacementMin.y, sinLerp);
                var sinMax = Mathf.LerpUnclamped(sinDisplacementMax.x, sinDisplacementMax.y, sinLerp);
                displacement = Mathf.LerpUnclamped(sinMin, sinMax, alignment);

                var scaledDisplacement = displacement * sail.amplitudeFactor;
                var worldOrigin = sail.sailBone.parent.TransformPoint(sail.Origin);
                sail.sailBone.transform.position = worldOrigin + scaledDisplacement * sail.sailBone.up;
            }
        }

        private void UpdateAnimator(float alignment)
        {
            if (animator == null)
            {
                return;
            }

            var isSailing = _moveDetector.SmoothedVelocity.sqrMagnitude > 0.5f || debugMode;
            var animTarget = !isSailing ? 0.0f : alignment;
            _animationSailingSpeedParam =
                Mathf.MoveTowards(_animationSailingSpeedParam, animTarget, Time.deltaTime * 2.0f);

            animator.SetFloat(SpeedParamId, _animationSailingSpeedParam);
        }

        private void UpdateEnableState(float alignment)
        {
            var isSailing = _moveDetector.SmoothedVelocity.sqrMagnitude > 0.5f || debugMode;
            var enable = alignment > 0.9f && isSailing;
            foreach (var g in enableAtMax)
            {
                if (g.activeSelf != enable)
                {
                    g.SetActive(enable);
                }
            }
        }
    }
}