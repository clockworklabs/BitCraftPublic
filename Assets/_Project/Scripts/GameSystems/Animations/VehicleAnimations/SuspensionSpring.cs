using System;
using UnityEngine;

/// <summary>
/// Cheap 1D damped spring used to smooth vehicle suspension (wheel/handle heights).
/// Under-damped settings (damping ratio &lt; 1) give a small overshoot and rebound, like a wheel settling after a bump.
/// </summary>
[Serializable]
public struct SuspensionSpring
{
    //Larger frame hitches are clamped so a long frame can't make the spring explode or take many substeps
    private const float MAX_DELTA_TIME = 0.1f;
    //Semi-implicit Euler is stable for these frequencies as long as the step stays small
    private const float MAX_SUBSTEP = 1f / 60f;

    public float Value;
    public float Velocity;

    public float Reset(float value)
    {
        Value = value;
        Velocity = 0f;
        return Value;
    }

    /// <param name="target">Value the spring is pulled towards</param>
    /// <param name="frequency">Natural frequency in Hz (how fast it reacts)</param>
    /// <param name="dampingRatio">1 = no overshoot, ~0.4-0.6 = a small rebound, lower = bouncy</param>
    public float Step(float target, float frequency, float dampingRatio, float deltaTime)
    {
        var omega = 2f * Mathf.PI * frequency;
        var stiffness = omega * omega;
        var damping = 2f * dampingRatio * omega;

        var remaining = Mathf.Min(deltaTime, MAX_DELTA_TIME);
        while (remaining > 0f)
        {
            var h = Mathf.Min(remaining, MAX_SUBSTEP);
            Velocity += (stiffness * (target - Value) - damping * Velocity) * h;
            Value += Velocity * h;
            remaining -= h;
        }
        return Value;
    }

    public bool IsSettled(float target, float epsilon = 0.001f)
    {
        return Mathf.Abs(target - Value) < epsilon && Mathf.Abs(Velocity) < epsilon;
    }
}