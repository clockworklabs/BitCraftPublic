using System.Collections.Generic;
using BitCraft;
using BitCraft.Spacetime;
using UnityEngine;

/// <summary>
/// Gently bobs and rocks the visual mesh of a floating platform as if a swell were rolling under it.
/// Only the visual transform moves: colliders and the gameplay elevation stay put. Mobile entities standing on the platform
/// (players, deployables, mobs...) ride the same motion through <see cref="FloatingPlatformEntityBob"/>.
/// The swell is a travelling wave in world space, so adjacent platforms (e.g. a bridge) bob in sequence rather than in unison.
/// </summary>
public class FloatingPlatformBob : MonoBehaviour
{
    [Tooltip("Transform to animate (the deck mesh). Defaults to this transform. Don't put colliders under it.")]
    public Transform Target;

    [Tooltip("How far the deck sinks below its rest height at the bottom of the swell (world units). The deck never rises above rest from heave alone.")]
    public float HeaveAmplitude = 0.05f;

    [Tooltip("Max tilt following the swell, in degrees. At the edge of a large hex (10 units) 0.25 deg is ~4cm.")]
    public float TiltAmplitude = 0.25f;

    [Tooltip("Extra side-to-side roll across the swell direction, in degrees")]
    public float CrossRollAmplitude = 0.12f;

    [Tooltip("Seconds per swell")]
    public float Period = 4.5f;

    [Tooltip("Length of the swell in world units")]
    public float Wavelength = 40f;

    [Tooltip("Direction the swell travels in (world XZ)")]
    public Vector2 WaveDirection = new(1f, 0.35f);

    //Platforms by the large tile they cover, used to find the platform under a mobile entity
    private static readonly Dictionary<LargeHexTile, FloatingPlatformBob> ByCell = new();

    public static bool HasAny => ByCell.Count > 0;

    private Vector3 _restLocalPosition;
    private Quaternion _restLocalRotation;
    private bool _initialized;
    private bool _registered;
    private LargeHexTile _cell;
    private IEntity _entity;

    private void Awake()
    {
        if (Target == null)
        {
            Target = transform;
        }
        _restLocalPosition = Target.localPosition;
        _restLocalRotation = Target.localRotation;
        _initialized = true;
    }

    private void OnDisable()
    {
        Unregister();
        if (_initialized)
        {
            Target.localPosition = _restLocalPosition;
            Target.localRotation = _restLocalRotation;
        }
    }

    private void OnDestroy()
    {
        Unregister();
    }

    private void LateUpdate()
    {
        var parent = Target.parent;
        if (parent == null)
        {
            return;
        }

        //Registered lazily (the entity id is set after instantiation), and only for actual platforms: the placement preview uses the same
        //prefab but must not move the entities around it. Re-registered if the building moves.
        _entity ??= GetComponentInParent<IEntity>();
        if (_entity != null && FloatingPlatforms.TryGetCell(_entity.EntityId, out var cell))
        {
            if (!_registered || cell != _cell)
            {
                Unregister();
                _cell = cell;
                ByCell[_cell] = this;
                _registered = true;
                FloatingPlatformEntityBob.EnsureCreated();
            }
        }
        else
        {
            Unregister();
        }

        Evaluate(parent, out var pivot, out var heave, out var tilt);
        Target.position = pivot + Vector3.up * heave;
        Target.rotation = tilt * (parent.rotation * _restLocalRotation);
    }

    private void Unregister()
    {
        if (_registered)
        {
            if (ByCell.TryGetValue(_cell, out var bob) && bob == this)
            {
                ByCell.Remove(_cell);
            }
            _registered = false;
        }
    }

    /// <summary>
    /// Current motion of the deck: rest position (pivot) of the deck, vertical heave and tilt (world space).
    /// Depends only on the platform position and time, so it can be evaluated from anywhere in the frame.
    /// </summary>
    private void Evaluate(Transform parent, out Vector3 pivot, out float heave, out Quaternion tilt)
    {
        pivot = parent.TransformPoint(_restLocalPosition);

        //Use the absolute world position so the phase doesn't jump when the floating origin shifts
        var worldPos = parent.position - FloatingOriginManager.Offset.Data;
        var dir = WaveDirection.sqrMagnitude > 0f ? WaveDirection.normalized : Vector2.right;
        var k = 2f * Mathf.PI / Mathf.Max(0.01f, Wavelength);
        var omega = 2f * Mathf.PI / Mathf.Max(0.01f, Period);
        var phase = (worldPos.x * dir.x + worldPos.z * dir.y) * k - Time.time * omega;

        //Heave in [-HeaveAmplitude, 0] so the deck doesn't rise into the feet of anything standing on it
        heave = HeaveAmplitude * 0.5f * (Mathf.Sin(phase) - 1f);

        //Tilt along the swell (following the wave slope) plus a slower, smaller side-to-side roll
        var waveDir = new Vector3(dir.x, 0f, dir.y);
        var alongAxis = Vector3.Cross(Vector3.up, waveDir);
        tilt = Quaternion.AngleAxis(TiltAmplitude * Mathf.Cos(phase), alongAxis) *
               Quaternion.AngleAxis(CrossRollAmplitude * Mathf.Sin(phase * 0.61f + 1.3f), waveDir);
    }

    /// <summary>
    /// Vertical displacement of the deck surface at a world position, relative to its rest height.
    /// </summary>
    private float SurfaceOffsetAt(Vector3 worldPos)
    {
        var parent = Target.parent;
        if (parent == null)
        {
            return 0f;
        }
        Evaluate(parent, out var pivot, out var heave, out var tilt);
        var onDeck = new Vector3(worldPos.x, pivot.y, worldPos.z);
        var displaced = pivot + tilt * (onDeck - pivot);
        return displaced.y - pivot.y + heave;
    }

    /// <summary>
    /// If the position is over a bobbing platform, returns how far the deck surface there is currently displaced vertically.
    /// </summary>
    public static bool TryGetSurfaceOffset(Vector3 worldPos, uint dimension, out float offset)
    {
        offset = 0f;
        if (ByCell.Count == 0)
        {
            return false;
        }
        var cell = LargeHexTile.FromPosition(worldPos, dimension);
        if (!ByCell.TryGetValue(cell, out var bob) || bob == null || !bob.isActiveAndEnabled)
        {
            return false;
        }
        offset = bob.SurfaceOffsetAt(worldPos);
        return true;
    }
}