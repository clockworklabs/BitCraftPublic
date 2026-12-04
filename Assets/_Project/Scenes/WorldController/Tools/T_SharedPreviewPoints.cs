using System;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Central store for preview points used by placement tools.
    /// Keys by SMALL-HEX TILE (x,z), so each preview point is a SmallHexTile center.
    /// </summary>
    public class T_SharedPreviewPoints : MonoBehaviour
    {
        public enum Status { None, Accepted, Rejected }

        [Header("Sampling")]
        [Tooltip("Minimum spacing between points (world units). 0 = off")]
        public float MinSeparation = 0f;

        public static T_SharedPreviewPoints Instance { get; private set; }

        public IReadOnlyCollection<Vector3> Points => _keyToPoint.Values;

        public IEnumerable<Vector3> AcceptedPoints
        {
            get
            {
                foreach (var kv in _keyToPoint)
                    if (_status.TryGetValue(kv.Key, out var s) && s == Status.Accepted)
                        yield return kv.Value;
            }
        }

        public IEnumerable<Vector3> RejectedPoints
        {
            get
            {
                foreach (var kv in _keyToPoint)
                    if (_status.TryGetValue(kv.Key, out var s) && s == Status.Rejected)
                        yield return kv.Value;
            }
        }

        public static event Action OnPreviewSetChanged;
        public static event Action OnPreviewStatusesChanged;

        private readonly Dictionary<SmallHexTile, Vector3> _keyToPoint = new();
        private readonly Dictionary<SmallHexTile, Status> _status = new();

        // Cached "source" set for regen (original points before apply/override).
        private readonly Dictionary<SmallHexTile, Vector3> _cachedSourceKeyToPoint = new();
        private bool _hasCachedSource = false;

        private readonly Dictionary<(int, int), List<Vector2>> _grid = new();
        private float _cell = 1f;
        private float _sepSqr = 0f;

        private readonly List<SmallHexTile> _tmpKeys = new(256);
        private readonly HashSet<SmallHexTile> _chosenKeys = new();

        [Tooltip("Fixed Y used for all preview points (ignores input Y).")]
        public float PreviewY = 0.1f;

        private void Awake()
        {
            Instance = this;
            RecomputeSeparation();
        }

        private void OnValidate() => RecomputeSeparation();

        private void RecomputeSeparation()
        {
            _cell = Mathf.Max(0.0001f, MinSeparation);
            _sepSqr = MinSeparation * MinSeparation;
        }

        private (int, int) Cell(float x, float z) => (Mathf.FloorToInt(x / _cell), Mathf.FloorToInt(z / _cell));

        private SmallHexTile MakeKeyFromWorld(in Vector3 world)
        {
            var tile = SmallHexTile.FromPosition(world, Dimensions.OVERWORLD);
            return tile;
        }

        private Vector3 SnapToSmallTileCenter(in Vector3 world)
        {
            var tile = SmallHexTile.FromPosition(world, Dimensions.OVERWORLD);
            var p = tile.ToCenterPosition(addFloatingOriginOffset: true);
            p.y = PreviewY;
            return p;
        }

        public void Clear()
        {
            _keyToPoint.Clear();
            _status.Clear();
            _grid.Clear();
            _cachedSourceKeyToPoint.Clear();
            _hasCachedSource = false;
            FireSetChanged();
        }

        public void ReplaceWith(IEnumerable<Vector3> worldPositions)
        {
            _keyToPoint.Clear();
            _status.Clear();
            _grid.Clear();

            foreach (var p in worldPositions)
                TryAdd(p, false, false);

            CacheCurrentAsSource();
            FireSetChanged();
        }

        /// <summary>
        /// Replace all points with given positions WITHOUT snapping to SmallHexTile centers.
        /// Use this for empire growth mode where points must stay at exact chunk centers.
        /// Does NOT deduplicate by SmallHexTile - stores all positions exactly as given.
        /// </summary>
        public void ReplaceWithRaw(IEnumerable<Vector3> worldPositions)
        {
            _keyToPoint.Clear();
            _status.Clear();
            _grid.Clear();

            int index = 0;
            foreach (var p in worldPositions)
            {
                var pos = new Vector3(p.x, PreviewY, p.z);

                // Create a unique key for each position (don't deduplicate by SmallHexTile)
                var key = SmallHexTile.FromPosition(new Vector3(index * 10000f, 0, 0), Dimensions.OVERWORLD);
                _keyToPoint[key] = pos;
                index++;

                if (MinSeparation > 0f)
                {
                    var p2 = new Vector2(pos.x, pos.z);
                    var cell = Cell(p2.x, p2.y);
                    (_grid.TryGetValue(cell, out var bucket) ? bucket : _grid[cell] = new List<Vector2>()).Add(p2);
                }
            }

            CacheCurrentAsSource();
            FireSetChanged();
        }

        public int RemoveInRadius(Vector3 center, float radius)
        {
            center.y = 0f;
            var r2 = radius * radius;

            _tmpKeys.Clear();
            foreach (var kv in _keyToPoint)
            {
                var p = kv.Value;
                var dx = p.x - center.x;
                var dz = p.z - center.z;
                if (dx * dx + dz * dz <= r2)
                    _tmpKeys.Add(kv.Key);
            }

            var changed = false;

            foreach (var k in _tmpKeys)
            {
                if (_keyToPoint.Remove(k, out var removed))
                {
                    changed = true;

                    if (MinSeparation > 0f)
                    {
                        var p2 = new Vector2(removed.x, removed.z);
                        var cell = Cell(p2.x, p2.y);
                        if (_grid.TryGetValue(cell, out var list))
                        {
                            var idx = list.IndexOf(p2);
                            if (idx >= 0) list.RemoveAt(idx);
                            if (list.Count == 0) _grid.Remove(cell);
                        }
                    }
                }
            }

            var count = _tmpKeys.Count;
            _tmpKeys.Clear();

            if (changed)
            {
                _status.Clear();
                CacheCurrentAsSource();
                FireSetChanged();
            }

            return count;
        }

        public void ResetStatuses()
        {
            _status.Clear();
            FireStatusesChanged();
        }

        public void CacheCurrentAsSource()
        {
            _cachedSourceKeyToPoint.Clear();
            foreach (var kv in _keyToPoint)
                _cachedSourceKeyToPoint[kv.Key] = kv.Value;

            _hasCachedSource = true;
        }

        public bool RestoreSource(bool invokeEvents = true)
        {
            if (!_hasCachedSource) return false;

            _keyToPoint.Clear();
            _grid.Clear();

            foreach (var kv in _cachedSourceKeyToPoint)
            {
                _keyToPoint[kv.Key] = kv.Value;

                if (MinSeparation > 0f)
                {
                    var p = kv.Value;
                    var p2 = new Vector2(p.x, p.z);
                    var cell = Cell(p2.x, p2.y);
                    (_grid.TryGetValue(cell, out var bucket) ? bucket : _grid[cell] = new List<Vector2>()).Add(p2);
                }
            }

            _status.Clear();

            if (invokeEvents) FireSetChanged();
            return true;
        }

        public void ApplyPlacementResults(IEnumerable<SmallHexTile> chosenTiles, bool overrideExisting = false, bool additive = false)
        {
            _chosenKeys.Clear();
            foreach (var t in chosenTiles)
                _chosenKeys.Add(t);

            if (overrideExisting && !additive)
                CacheCurrentAsSource();

            if (overrideExisting)
                OverrideSetWithChosen(_chosenKeys, additive);
            else
                ApplyChosenKeySet(_chosenKeys);

            _chosenKeys.Clear();
        }

        private void OverrideSetWithChosen(HashSet<SmallHexTile> chosen, bool additive = false)
        {
            if (!additive)
            {
                _keyToPoint.Clear();
                _grid.Clear();
            }

            foreach (var k in chosen)
            {
                var p = k.ToCenterPosition(addFloatingOriginOffset: true);
                p.y = PreviewY;
                _keyToPoint[k] = p;

                if (MinSeparation > 0f)
                {
                    var p2 = new Vector2(p.x, p.z);
                    var cell = Cell(p2.x, p2.y);
                    (_grid.TryGetValue(cell, out var bucket) ? bucket : _grid[cell] = new List<Vector2>()).Add(p2);
                }
            }

            if (!additive)
                _status.Clear();

            foreach (var k in _keyToPoint.Keys)
                _status[k] = Status.Accepted;

            FireSetChanged();
        }

        private void ApplyChosenKeySet(HashSet<SmallHexTile> chosen)
        {
            if (_keyToPoint.Count == 0)
            {
                ResetStatuses();
                return;
            }

            _status.Clear();
            foreach (var k in _keyToPoint.Keys)
                _status[k] = chosen.Contains(k) ? Status.Accepted : Status.Rejected;

            FireStatusesChanged();
        }

        public Status GetStatus(Vector3 world) => GetStatus(MakeKeyFromWorld(world));

        private Status GetStatus(SmallHexTile k) => _status.GetValueOrDefault(k, Status.None);

        public bool TryAdd(Vector3 world, bool invokeEvents = true, bool updateStatuses = true)
        {
            var snapped = SnapToSmallTileCenter(world);
            var smallHexTile = MakeKeyFromWorld(snapped);

            if (_keyToPoint.ContainsKey(smallHexTile))
                return false;

            if (!T_PlacementUtilities.FindRegionIdForLocation(world, out _, out _))
                return false;

            if (MinSeparation > 0f)
            {
                var p2 = new Vector2(snapped.x, snapped.z);
                var cell = Cell(p2.x, p2.y);

                for (var dz = -1; dz <= 1; dz++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var nk = (cell.Item1 + dx, cell.Item2 + dz);
                        if (_grid.TryGetValue(nk, out var list))
                        {
                            for (var i = 0; i < list.Count; i++)
                                if ((p2 - list[i]).sqrMagnitude < _sepSqr)
                                    return false;
                        }
                    }

                (_grid.TryGetValue(cell, out var bucket) ? bucket : _grid[cell] = new()).Add(p2);
            }

            _keyToPoint[smallHexTile] = snapped;

            if (updateStatuses)
                _status.Clear();

            if (invokeEvents)
                FireSetChanged();

            return true;
        }

        private void FireSetChanged()
        {
            OnPreviewSetChanged?.Invoke();
            OnPreviewStatusesChanged?.Invoke();
        }

        private void FireStatusesChanged()
        {
            OnPreviewStatusesChanged?.Invoke();
        }
    }
}