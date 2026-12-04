using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.VFX;
using UnityEngine;

namespace BitCraft
{
    public class WakeController : MonoBehaviour
    {
        [SerializeField]
        private TrailRenderer trail;

        [SerializeField]
        private AnimationCurve slowDownCurve;

        [SerializeField]
        private AnimationCurve frontRippleAnimCurve;

        [SerializeField]
        private List<ParticleSystem> splashes;

        [SerializeField]
        private List<ParticleSystem> bigSplashes;

        [SerializeField]
        private MeshRenderer frontRippleMesh;

        private static readonly int CustomTimePropId = Shader.PropertyToID("_CustomTime");
        private static readonly int WakeStartWidthPropId = Shader.PropertyToID("_WakeStartWidth");
        private static readonly int AlphaMultPropId = Shader.PropertyToID("_AlphaMult");
        private static readonly int AnimPropID = Shader.PropertyToID("_Anim");

        private bool _isStopping;
        private float _trailFrontWidth;
        private float _customTime;
        private float _customTimeScale;
        private Vector3 _trailOriginalPositionLocal;
        private WindSystem.ContributionLevel _prevSplashLevel;

        private void Awake()
        {
            _trailOriginalPositionLocal = trail.transform.localPosition;
        }

        private void Update()
        {
            _customTime += Time.deltaTime * _customTimeScale;
            trail.material.SetFloat(CustomTimePropId, _customTime);
        }

        public void SetWindAlignment(float windAlignment)
        {
            UpdateSplashesWithWind(windAlignment);
        }

        public void Stop(Vector3 stopVelocity, VfxInstance vfxInstance)
        {
            StartCoroutine(StopAnimation(stopVelocity, vfxInstance));
        }

        public void Emit(float trailFrontWidth)
        {
            _trailFrontWidth = trailFrontWidth;
            trail.transform.localPosition = _trailOriginalPositionLocal;
            trail.material.SetFloat(WakeStartWidthPropId, _trailFrontWidth);
            trail.material.SetFloat(AlphaMultPropId, 1);
            _customTimeScale = 1;
            StartCoroutine(DelayEnableSplashes());
        }

        private IEnumerator DelayEnableSplashes()
        {
            EnableSplashes(false);
            yield return new WaitForSeconds(0.1f);
            EnableSplashes(true);
            SetSplashLevel(WindSystem.ContributionLevel.None);
        }

        private IEnumerator StopAnimation(Vector3 stopVelocity, VfxInstance vfxInstance)
        {
            _isStopping = true;
            SetAllSplashesEmitting(false);

            var elapsedTime = 0f;
            while (elapsedTime < trail.time)
            {
                elapsedTime += Time.deltaTime;
                var factor = Mathf.Clamp01(elapsedTime / trail.time);

                var newWidth = Mathf.Lerp(_trailFrontWidth, 1.0f, factor);

                trail.material.SetFloat(WakeStartWidthPropId, newWidth);
                trail.material.SetFloat(AlphaMultPropId, 1 - factor);

                var speedFactor = slowDownCurve.Evaluate(factor);
                _customTimeScale = speedFactor;
                trail.transform.position += stopVelocity * speedFactor * Time.deltaTime;

                frontRippleMesh.material.SetFloat(AnimPropID, frontRippleAnimCurve.Evaluate(factor));

                yield return null;
            }

            frontRippleMesh.material.SetFloat(AnimPropID, 0.0f);
            SetAllSplashesEmitting(true);
            _isStopping = false;
            vfxInstance.StopAndRelease();
        }

        private void EnableSplashes(bool enable)
        {
            if (splashes != null)
            {
                foreach (var s in splashes)
                {
                    s.gameObject.SetActive(enable);
                }
            }

            if (bigSplashes != null)
            {
                foreach (var s in bigSplashes)
                {
                    s.gameObject.SetActive(enable);
                }
            }
        }

        private void UpdateSplashesWithWind(float windAlignment)
        {
            if (_isStopping)
            {
                return;
            }

            var newAlignment = (WindSystem.ContributionLevel)Mathf.RoundToInt(windAlignment * 2.0f);
            if (newAlignment != _prevSplashLevel)
            {
                SetSplashLevel(newAlignment);
            }
        }

        private void SetSplashLevel(WindSystem.ContributionLevel level)
        {
            _prevSplashLevel = level;
            SetSplashesEmitting(splashes, level >= WindSystem.ContributionLevel.Mid);
            SetSplashesEmitting(bigSplashes, level == WindSystem.ContributionLevel.Max);
        }

        private void SetAllSplashesEmitting(bool emitting)
        {
            SetSplashesEmitting(splashes, emitting);
            SetSplashesEmitting(bigSplashes, emitting);
        }

        private void SetSplashesEmitting(List<ParticleSystem> splashSet, bool emitting)
        {
            if (splashSet == null)
            {
                return;
            }

            foreach (var s in splashSet)
            {
                if (emitting)
                {
                    s.Play(true);
                }
                else
                {
                    s.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }
}