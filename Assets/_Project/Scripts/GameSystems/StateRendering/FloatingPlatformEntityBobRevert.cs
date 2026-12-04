using UnityEngine;

/// <summary>
/// Removes the visual platform bob offsets before anything else runs in the frame.
/// </summary>
[DefaultExecutionOrder(-32000)]
public class FloatingPlatformEntityBobRevert : MonoBehaviour
{
    private void FixedUpdate()
    {
        FloatingPlatformEntityBob.Revert();
    }

    private void Update()
    {
        FloatingPlatformEntityBob.Revert();
    }
}