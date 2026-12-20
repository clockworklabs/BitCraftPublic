using System;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Enables the target behaviours only while this object's renderer is visible to a camera.
    /// Put it on the renderer whose bounds define "on screen" (e.g. a spray particle system, whose
    /// bounds cover every live droplet), so gated work such as a RotatorVfx stops exactly when the
    /// whole effect has left the screen and never freezes visibly at the screen edge.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public sealed class EnableWhileVisible : MonoBehaviour
    {
        [SerializeField, Tooltip("Behaviours enabled while this renderer is visible and disabled while it is not.")]
        private Behaviour[] targets = Array.Empty<Behaviour>();

        // Starts hidden: Unity only sends OnBecameVisible once the renderer is actually drawn.
        private void OnEnable() => SetTargets(GetComponent<Renderer>().isVisible);
        private void OnBecameVisible() => SetTargets(true);
        private void OnBecameInvisible() => SetTargets(false);

        private void SetTargets(bool enabled)
        {
            foreach (var target in targets)
            {
                if (target != null && target.enabled != enabled) target.enabled = enabled;
            }
        }
    }
}