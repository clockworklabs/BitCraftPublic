using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

namespace BitCraft.VFX
{
    /// <summary>
    /// Pauses and hides the particle systems and visual effects under this object while it is far from the camera.
    /// Small ambient effects such as lamp embers and smoke are a few pixels tall at a distance but still cost a
    /// simulation and a separately sorted transparent draw each.
    /// </summary>
    public class DistanceCulledEffects : MonoBehaviour
    {
        // Culled beyond CullDistance, shown again inside ShowDistance, so effects don't flicker at the boundary.
        private const float CullDistance = 160f;
        private const float ShowDistance = 140f;
        private const int FramesPerCheck = 10;

        private static readonly List<DistanceCulledEffects> Active = new();

        private ParticleSystem[] _particleSystems;
        private bool[] _particleSystemWasPlaying;
        private VisualEffect[] _visualEffects;
        private bool[] _visualEffectWasPaused;
        private bool _culled;

        private void Awake()
        {
            _particleSystems = GetComponentsInChildren<ParticleSystem>(true);
            _particleSystemWasPlaying = new bool[_particleSystems.Length];
            _visualEffects = GetComponentsInChildren<VisualEffect>(true);
            _visualEffectWasPaused = new bool[_visualEffects.Length];
        }

        private void OnEnable()
        {
            Active.Add(this);
            Runner.EnsureExists();
        }

        private void OnDisable()
        {
            Active.Remove(this);
            SetCulled(false);
        }

        // One updater for all instances, instead of a LateUpdate on every effect.
        private sealed class Runner : MonoBehaviour
        {
            private static Runner _instance;

            public static void EnsureExists()
            {
                if (_instance != null)
                {
                    return;
                }

                var runnerObject = new GameObject(nameof(DistanceCulledEffects)) { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(runnerObject);
                _instance = runnerObject.AddComponent<Runner>();
            }

            private void LateUpdate()
            {
                CheckDistances();
            }
        }

        private static void CheckDistances()
        {
            if (Time.frameCount % FramesPerCheck != 0)
            {
                return;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            var cameraPosition = camera.transform.position;
            const float cullDistanceSqr = CullDistance * CullDistance;
            const float showDistanceSqr = ShowDistance * ShowDistance;
            foreach (var effects in Active)
            {
                var distanceSqr = (effects.transform.position - cameraPosition).sqrMagnitude;
                if (effects._culled ? distanceSqr < showDistanceSqr : distanceSqr > cullDistanceSqr)
                {
                    effects.SetCulled(!effects._culled);
                }
                else if (effects._culled)
                {
                    effects.PauseRestartedEffects();
                }
            }
        }

        /// <summary>
        /// Other code can play an effect while it is culled (e.g. the particle settings re-enabling building
        /// particles, or an animation event). It would then simulate unseen until shown again, so pause it and
        /// remember to resume it when it comes back into range.
        /// </summary>
        private void PauseRestartedEffects()
        {
            for (var i = 0; i < _particleSystems.Length; i++)
            {
                var particleSystem = _particleSystems[i];
                if (particleSystem != null && particleSystem.isPlaying)
                {
                    _particleSystemWasPlaying[i] = true;
                    particleSystem.Pause(false);
                }
            }

            for (var i = 0; i < _visualEffects.Length; i++)
            {
                var visualEffect = _visualEffects[i];
                if (visualEffect != null && !visualEffect.pause)
                {
                    _visualEffectWasPaused[i] = false;
                    visualEffect.pause = true;
                }
            }
        }

        private void SetCulled(bool culled)
        {
            if (_culled == culled)
            {
                return;
            }

            _culled = culled;
            for (var i = 0; i < _particleSystems.Length; i++)
            {
                var particleSystem = _particleSystems[i];
                if (particleSystem == null)
                {
                    continue;
                }

                if (culled)
                {
                    _particleSystemWasPlaying[i] = particleSystem.isPlaying;
                    particleSystem.Pause(false);
                }
                else if (_particleSystemWasPlaying[i])
                {
                    particleSystem.Play(false);
                }

                if (particleSystem.TryGetComponent(out ParticleSystemRenderer particleRenderer))
                {
                    particleRenderer.forceRenderingOff = culled;
                }
            }

            for (var i = 0; i < _visualEffects.Length; i++)
            {
                var visualEffect = _visualEffects[i];
                if (visualEffect == null)
                {
                    continue;
                }

                if (culled)
                {
                    _visualEffectWasPaused[i] = visualEffect.pause;
                    visualEffect.pause = true;
                }
                else
                {
                    visualEffect.pause = _visualEffectWasPaused[i];
                }

                if (visualEffect.TryGetComponent(out Renderer vfxRenderer))
                {
                    vfxRenderer.forceRenderingOff = culled;
                }
            }
        }
    }
}
