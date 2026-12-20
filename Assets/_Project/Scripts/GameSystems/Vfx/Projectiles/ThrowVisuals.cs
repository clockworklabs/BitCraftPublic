using System;
using UnityEngine;

namespace BitCraft.VFX
{
    /// <summary>
    /// Shared presentation for throws (e.g. Snowball). Used by ThrowController in game and by the
    /// ThrowSandbox test scene, so both show exactly the same thing.
    /// </summary>
    public static class ThrowVisuals
    {
        /// <summary>Furthest tile, in small tiles from the thrower's tile, that can be targeted.</summary>
        public const int MaxRangeTiles = 8;

        public static bool IsInRange(SmallHexTile from, SmallHexTile to) => from.DistanceTo(to) <= MaxRangeTiles;

        /// <summary>World radius of the range ring for <see cref="MaxRangeTiles"/>.</summary>
        public static float RangeRadius => (MaxRangeTiles + 0.5f) * 2f * HexMetrics.InnerRadius;

        public static Vector3 TileCenter(SmallHexTile tile, float elevation) => tile.Coordinates.ToCenterPosition(elevation: elevation);

        /// <summary>Pulls <paramref name="aimPoint"/> in horizontally so it is at most <see cref="RangeRadius"/> from <paramref name="from"/>.</summary>
        public static Vector3 ClampToRange(Vector3 from, Vector3 aimPoint)
        {
            var flat = aimPoint - from;
            flat.y = 0f;
            var max = RangeRadius;
            if (flat.sqrMagnitude <= max * max)
            {
                return aimPoint;
            }

            var clamped = from + flat.normalized * max;
            clamped.y = aimPoint.y;
            return clamped;
        }

        /// <summary>
        /// Throws the item's projectile from <paramref name="origin"/> toward <paramref name="aimPoint"/>; it bursts on the
        /// first thing it hits other than <paramref name="thrower"/>, or on the ground.
        /// Vfx keys follow the item name: Snowball -> SnowballProjectile / SnowballSplat.
        /// </summary>
        public static void Play(string itemName, Vector3 origin, Vector3 aimPoint, Transform thrower, Func<Vector3, float> groundHeight)
        {
            var prefix = itemName.Replace(" ", "");
            ThrownProjectile.Fire(new VfxReference { key = prefix + "Projectile" }, new VfxReference { key = prefix + "Splat" },
                origin, aimPoint, thrower, groundHeight);
        }
    }

    /// <summary>Range ring around the thrower plus an outline of the hovered tile, drawn with the ThrowAimIndicator vfx.</summary>
    public class ThrowAimIndicatorView
    {
        private const string VfxKey = "ThrowAimIndicator";
        private const int RangeSegments = 64;
        private static readonly Color InRangeColor = new(1f, 1f, 1f, 0.9f);
        private static readonly Color OutOfRangeColor = new(1f, 0.35f, 0.3f, 0.9f);

        private VfxInstance _instance;
        private LineRenderer _range;
        private LineRenderer _tile;

        public void Show()
        {
            if (_instance != null)
            {
                return;
            }

            _instance = Vfx.CreateInstance(VfxKey, null);
            if (_instance == null)
            {
                return;
            }

            _range = _instance.transform.Find("Range")?.GetComponent<LineRenderer>();
            _tile = _instance.transform.Find("Tile")?.GetComponent<LineRenderer>();
            if (_range != null)
            {
                _range.loop = true;
                _range.positionCount = RangeSegments;
            }

            if (_tile != null)
            {
                _tile.loop = true;
                _tile.positionCount = 6;
            }
        }

        public void Hide()
        {
            if (_instance != null)
            {
                _instance.StopAndRelease();
            }

            _instance = null;
            _range = null;
            _tile = null;
        }

        public void Draw(Vector3 throwerPosition, Vector3? hoveredTileCenter, bool inRange)
        {
            if (_instance == null)
            {
                return;
            }

            const float lift = 0.15f;
            if (_range != null)
            {
                var center = throwerPosition + Vector3.up * lift;
                var radius = ThrowVisuals.RangeRadius;
                for (var i = 0; i < RangeSegments; i++)
                {
                    var angle = i * Mathf.PI * 2f / RangeSegments;
                    _range.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
                }
            }

            if (_tile != null)
            {
                _tile.enabled = hoveredTileCenter.HasValue;
                if (hoveredTileCenter.HasValue)
                {
                    var center = hoveredTileCenter.Value + Vector3.up * lift;
                    for (var i = 0; i < 6; i++)
                    {
                        _tile.SetPosition(i, center + HexMetrics.SmallHexTileCorners[i] * 0.9f);
                    }

                    var color = inRange ? InRangeColor : OutOfRangeColor;
                    _tile.startColor = color;
                    _tile.endColor = color;
                }
            }
        }
    }
}