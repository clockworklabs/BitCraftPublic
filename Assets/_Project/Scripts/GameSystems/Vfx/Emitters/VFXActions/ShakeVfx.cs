using System;
using System.Collections;
using BitCraft.IconsTool;
using JetBrains.Annotations;
using Sirenix.OdinInspector;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BitCraft.VFX.Emitters
{
    [Serializable]
    public class ShakeVfx
    {
        public enum ShakeMode
        {
            TreeChop,
            PositionalRandomShake,
            RotationalRandomShake
        }
        
        [LabelText("Shake")]
        public bool shakeEnabled;

        [ShowIf(nameof(shakeEnabled))]
        public ShakeMode mode;
        
        [ShowIf(nameof(shakeEnabled))]
        public Transform shakeTransform;
        
        [ShowIf(nameof(shakeEnabled)), MinMaxSlider(0, 5)]
        public Vector2 shakeAmplitude = new Vector2(.65f, 1.1f);
        
        [ShowIf(nameof(shakeEnabled)),MinMaxSlider(0, 1.0f)]
        public Vector2 shakeDuration = new Vector2(0.15f, 0.25f);

        private MonoBehaviour _coroutineComponent;
        private IEnumerator _shakeRoutine;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private ShakeMode _activeMode;
        private Quaternion _treeStartRotation;
        private Quaternion _treeHitRotation;
        private float _treeElapsed;
        private float _treeDuration;
        private bool _treeHitPending;
        private Vector3? _pendingTreeAxis;

        public void TryShake(MonoBehaviour coroutineComponent, Vector3? shakeAxis)
        {
            if (!shakeEnabled)
            {
                return;
            }

            // Accessibility: impact shakes can trigger motion sickness.
            if (UserPrefs.ReduceMotion)
            {
                return;
            }

            if (shakeTransform == null)
            {
                Debug.LogError($"Tree at {coroutineComponent.gameObject.GetGameObjectPath()} has no shakeTransform. Disabling.");
                shakeEnabled = false;
                return;
            }

            if (_shakeRoutine != null && _activeMode == ShakeMode.TreeChop && mode == ShakeMode.TreeChop)
            {
                // Finish the current pulse. Constant retargeting can hold the tree still under sustained hits.
                // Coalesce overlapping hits into one follow-up pulse instead of building an animation queue.
                _treeHitPending = true;
                _pendingTreeAxis = shakeAxis;
                return;
            }

            StopShake();
            _initialPosition = shakeTransform.position;
            _initialRotation = shakeTransform.localRotation;

            IEnumerator animation;
            switch (mode)
            {
                case ShakeMode.TreeChop:
                    SetTreeHit(shakeAxis);
                    animation = TreeShake();
                    break;
                
                case ShakeMode.PositionalRandomShake: animation = PositionalShake();
                    break;
                
                case ShakeMode.RotationalRandomShake: animation = RotationalShake();
                    break;

                default:
                    return;
            }

            _coroutineComponent = coroutineComponent;
            _activeMode = mode;
            _shakeRoutine = PlayShake(animation);
            coroutineComponent.StartCoroutine(_shakeRoutine);
        }

        public void StopShake()
        {
            _treeHitPending = false;
            if (_shakeRoutine == null)
                return;

            if (_coroutineComponent != null)
                _coroutineComponent.StopCoroutine(_shakeRoutine);

            _shakeRoutine = null;
            _coroutineComponent = null;

            if (shakeTransform == null)
                return;

            if (_activeMode == ShakeMode.PositionalRandomShake)
                shakeTransform.position = _initialPosition;
            else
                shakeTransform.localRotation = _initialRotation;
        }

        private IEnumerator PlayShake(IEnumerator animation)
        {
            while (animation.MoveNext())
                yield return animation.Current;

            _shakeRoutine = null;
            _coroutineComponent = null;
        }

        private void SetTreeHit(Vector3? shakeAxis)
        {
            Vector3 axis;
            if (!shakeAxis.HasValue)
            {
                float angle = Random.Range(0, 2 * Mathf.PI);
                axis = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            }
            else
            {
                axis = shakeAxis.Value;
            }

            // Hit axes are world-space; the animation and its fixed resting pose are local-space.
            if (shakeTransform.parent != null)
                axis = Quaternion.Inverse(shakeTransform.parent.rotation) * axis;

            float amplitude = Random.Range(shakeAmplitude.x, shakeAmplitude.y);
            _treeStartRotation = shakeTransform.localRotation;
            // Always offset the resting pose, so additional players cannot accumulate tilt.
            _treeHitRotation = Quaternion.AngleAxis(amplitude, axis) * _initialRotation;
            _treeElapsed = 0f;
            _treeDuration = Random.Range(shakeDuration.x, shakeDuration.y);
        }

        private IEnumerator TreeShake()
        {
            const float hitFraction = 0.2f;
            while (true)
            {
                while (_treeElapsed < _treeDuration)
                {
                    yield return null;
                    _treeElapsed += Time.deltaTime;

                    float progress = _treeElapsed / _treeDuration;
                    if (progress < hitFraction)
                    {
                        float blend = Mathf.SmoothStep(0f, 1f, progress / hitFraction);
                        shakeTransform.localRotation = Quaternion.Slerp(_treeStartRotation, _treeHitRotation, blend);
                    }
                    else
                    {
                        float blend = Mathf.SmoothStep(0f, 1f, (progress - hitFraction) / (1f - hitFraction));
                        shakeTransform.localRotation = Quaternion.Slerp(_treeHitRotation, _initialRotation, blend);
                    }
                }

                shakeTransform.localRotation = _initialRotation;
                if (!_treeHitPending)
                    yield break;

                _treeHitPending = false;
                SetTreeHit(_pendingTreeAxis);
            }
        }
        
        private IEnumerator PositionalShake()
        {
            Vector3 startPos = shakeTransform.position;
            
            float t = 0f;
            float duration = Random.Range(shakeDuration.x, shakeDuration.y);
            float startAmplitude = Random.Range(shakeAmplitude.x, shakeAmplitude.y);
            while (t < duration)
            {
                float progress = t / duration;

                float amplitude = startAmplitude * (1.0f - progress);
                float angle = Random.Range(0, Mathf.PI * 2);

                Vector3 displacement = amplitude * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                shakeTransform.position = startPos + displacement;
                
                t += Time.deltaTime;
                yield return null;
            }
            
            shakeTransform.position = startPos;
        }
        
        private IEnumerator RotationalShake()
        {
            Quaternion initialRotation = shakeTransform.localRotation;

            float t = 0f;
            float duration = Random.Range(shakeDuration.x, shakeDuration.y);
            float startAmplitude = Random.Range(shakeAmplitude.x, shakeAmplitude.y);
            while (t < duration)
            {
                float progress = t / duration;
                
                float amplitude = startAmplitude * (1.0f - progress);
                float axisAngle = Random.Range(0, 2 * Mathf.PI);
                var axis = new Vector3(Mathf.Cos(axisAngle), 0, Mathf.Sin(axisAngle));

                shakeTransform.localRotation = Quaternion.AngleAxis(amplitude, axis) * initialRotation;
                t += Time.deltaTime;
                yield return null;
            }
            
            shakeTransform.localRotation = initialRotation;
        }
    }
}
