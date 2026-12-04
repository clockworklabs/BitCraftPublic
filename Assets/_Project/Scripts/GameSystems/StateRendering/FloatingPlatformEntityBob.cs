using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes mobile entities (players, deployables, mobs...) standing on a bobbing floating platform ride its motion.
///
/// The offset is purely visual: it's added to the entity's transform at the very end of the frame (after every other LateUpdate,
/// including the camera, so the camera doesn't bob) and removed again at the very start of the next frame (before FixedUpdate/Update).
/// All game logic, movement interpolation and raycasts therefore never see it, and nothing has to know about platforms.
/// Entities parented to another mobile entity (e.g. a player mounted on a cart) are skipped: they already move with their parent.
/// </summary>
[DefaultExecutionOrder(32000)]
public class FloatingPlatformEntityBob : MonoBehaviour
{
    private struct AppliedOffset
    {
        public Transform Transform;
        public float Offset;
        public float ResultY;
    }

    private static readonly List<AppliedOffset> Applied = new(16);
    private static FloatingPlatformEntityBob _instance;

    public static void EnsureCreated()
    {
        if (_instance != null)
        {
            return;
        }
        var go = new GameObject(nameof(FloatingPlatformEntityBob));
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<FloatingPlatformEntityBob>();
        go.AddComponent<FloatingPlatformEntityBobRevert>();
    }

    private void LateUpdate()
    {
        //Normally already reverted at the start of the frame; this is just a safety net
        Revert();

        if (!FloatingPlatformBob.HasAny)
        {
            return;
        }

        var dimension = Dimensions.CurrentDimensionId;
        foreach (var mobileEntity in MobileEntityBehavior.All)
        {
            if (mobileEntity == null || !mobileEntity.gameObject.activeInHierarchy || mobileEntity.StaysAfloat)
            {
                continue;
            }
            var t = mobileEntity.transform;
            var pos = t.position;
            if (!FloatingPlatformBob.TryGetSurfaceOffset(pos, dimension, out var offset) || offset == 0f)
            {
                continue;
            }
            //Riding another mobile entity (mounted player, passenger...): it already moves with its parent
            if (t.parent != null && t.parent.GetComponentInParent<MobileEntityBehavior>() != null)
            {
                continue;
            }

            pos.y += offset;
            t.position = pos;
            Applied.Add(new AppliedOffset { Transform = t, Offset = offset, ResultY = pos.y });
        }
    }

    private void OnDestroy()
    {
        Revert();
        if (_instance == this)
        {
            _instance = null;
        }
    }

    /// <summary>
    /// Removes the offsets applied last frame. Skips any transform that was moved by something else in the meantime
    /// (e.g. teleported), so we never subtract from a position we didn't set.
    /// </summary>
    public static void Revert()
    {
        for (var i = 0; i < Applied.Count; i++)
        {
            var applied = Applied[i];
            if (applied.Transform == null)
            {
                continue;
            }
            var pos = applied.Transform.position;
            if (Mathf.Abs(pos.y - applied.ResultY) < 1e-4f)
            {
                pos.y -= applied.Offset;
                applied.Transform.position = pos;
            }
        }
        Applied.Clear();
    }
}
