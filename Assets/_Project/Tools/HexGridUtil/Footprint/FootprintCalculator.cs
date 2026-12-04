using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using BitCraft.Spacetime;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;
using BitCraft;
using BitCraft.StaticData;

namespace HexGridUtil
{
    // Converts to BitCraft.Spacetime.FootprintType
    public enum FootprintMode
    {
        Hitbox,
        Walkable,
        Perimeter,
        Center,
        Portal,
        WalkableResource, // used in Resource.csv
    }

    [Obsolete("Use XZ Instead. Remove this class when no longer used. Seems to be used by Csv Data Containers and WorldGenCsvCache.")]
    public struct HexCoordinateData
    {
        public int X;
        public int Z;

        public HexCoordinateData(int x, int z)
        {
            X = x;
            Z = z;
        }

        public HexCoordinateData(HexCoordinates coordinates) : this(coordinates.X, coordinates.Z) { }

        public long GetLongHashCode()
        {
            HexCoordinates coordinates = HexCoordinates.FromHexCoordinateData(new Vector2Int(X, Z));
            return coordinates.GetLongHashCode();
        }

        public bool EqualPositions(HexCoordinateData another)
        {
            return this.X == another.X && this.Z == another.Z;
        }

        public Vector3 ToWorldPosition()
        {
            HexCoordinates coordinates = HexCoordinates.FromHexCoordinateData(new Vector2Int(X, Z));
            Vector3 worldPosition = coordinates.ToCenterPosition();

            return worldPosition;
        }

        public Vector3 ToWorldPosition(HexCoordinateData value)
        {
            return (this + value).ToWorldPosition();
        }

        public static HexCoordinateData operator +(HexCoordinateData a, HexCoordinateData b)
        {
            return new HexCoordinateData(a.X + b.X, a.Z + b.Z);
        }

        public static HexCoordinateData operator -(HexCoordinateData a, HexCoordinateData b)
        {
            return new HexCoordinateData(a.X - b.X, a.Z - b.Z);
        }

        public static HexCoordinateData operator -(HexCoordinateData a)
        {
            return new HexCoordinateData(-a.X, -a.Z);
        }

        public override string ToString()
        {
            return $"({this.X}, {this.Z})";
        }

        public static HexCoordinateData FromLongHashCode(XZ key)
        {
            return new HexCoordinateData(key.x, key.z);
        }

        public HexCoordinateData AddPosition(HexCoordinateData previousCenter)
        {
            return this + previousCenter;
        }
    }

    public delegate void OnCoordinateChangedDelegate(object sender, HexCoordinates coordinates);

    public class FootprintCalculator : MonoBehaviour
    {
        public event OnCoordinateChangedDelegate OnCenterTileChanged;

        public string CurrentBuildingId;
        public string CurrentBuilding;

        public bool DidInit => this.didInit;

        [SerializeField]
        private XZ defaultCenterTilePosition = new XZ(51, 84);

        [SerializeField]
        private FootprintMarker _footprintMarkerPrefab;

        public HexCoordinates? _centerCoordinates = null;
        private FootprintMarker _centerMarker;

        public Dictionary<XZ, (FootprintMarker, FootprintMode)> Markers { get; set; } = new Dictionary<XZ, (FootprintMarker, FootprintMode)>();
        public Dictionary<XZ, FootprintMarker> PortalMarkers { get; set; } = new Dictionary<XZ, FootprintMarker>(); // Because we may have both Walkable and Portal with the same key (coordinates), we need another dictionary to keep this info in addition to Markers

        [SerializeField]
        private DisplayPressedKey _displayPressedKey;

        [SerializeField]
        private Color _hitbox;

        [SerializeField]
        private Color _walkable;

        [SerializeField]
        private Color _perimeter;

        [SerializeField]
        private Color _center;

        [SerializeField]
        private Color _portal;

        [SerializeField]
        private string coordinateJson;

        // TODO: Maybe make it same as FootprintOptionDropdown.IsBuildingPlacementMode ?
        public bool IsBuildingPlacementMode
        {
            get { return this.isBuildingPlacementMode; }
            set
            {
                if (value == false)
                {
                    if (CurrentMode == FootprintMode.Portal)
                    {
                        CurrentMode = FootprintMode.Hitbox;
                        _displayPressedKey.Show("Changed Footprint mode from Portal -> Hitbox");
                    }
                }

                this.isBuildingPlacementMode = value;
            }
        }

        [Header("Debug - Read Only")]
        [SerializeField]
        private bool isBuildingPlacementMode = false;
        public bool IsResourcePlacementMode = false;
        private bool didInit;
        public readonly FootprintBuildingTool FootprintBuildingTool = new FootprintBuildingTool();

        private FootprintMode CurrentMode { get; set; } = FootprintMode.Hitbox;

        private void SetHitboxMode()
        {
            CurrentMode = FootprintMode.Hitbox;
            _displayPressedKey.Show("1 - Hitbox");
        }

        private void SetWalkableMode()
        {
            CurrentMode = FootprintMode.Walkable;
            _displayPressedKey.Show("2 - Walkable");
        }

        private void SetPerimeterOrWalkableResourceMode()
        {
            if (isBuildingPlacementMode)
            {
                this.CurrentMode = FootprintMode.Perimeter;
                this._displayPressedKey.Show("3 - Perimeter");
            }
            else if (IsResourcePlacementMode)
            {
                this.CurrentMode = FootprintMode.WalkableResource;
                this._displayPressedKey.Show("3 - WalkableResource");
            }
        }

        private void SetCenterMode()
        {
            CurrentMode = FootprintMode.Center;
            _displayPressedKey.Show("4 - Center");
        }

        private void SetPortalMode()
        {
            if (this.IsBuildingPlacementMode)
            {
                CurrentMode = FootprintMode.Portal;
                _displayPressedKey.Show("5 - Portal");
            }
            else
            {
                _displayPressedKey.Show("Portal can only be placed for Buildings!");
            }
        }

        private bool DestroyFootprintMarker(XZ key)
        {
            if (Markers.TryGetValue(key, out var previousMarker))
            {
                Destroy(previousMarker.Item1.gameObject);
                Markers.Remove(key);

                return true;
            }
            else
            {
                return false;
            }
        }

        private bool DestroyPortalMarker(XZ key)
        {
            if (PortalMarkers.TryGetValue(key, out var previousPortalMarker))
            {
                Debug.Log("1");
                Destroy(previousPortalMarker.gameObject);
                PortalMarkers.Remove(key);

                return true;
            }
            else
            {
                return false;
            }
        }

        public void Init()
        {
            if (this.didInit)
            {
                return;
            }

            this.didInit = true;

            InputHandler.Init();

            InputHandler.OnMouseClickOnGrid += OnMouseClickOnGrid;

            InputHandler.OnMouseRightClickOnGrid += (coordinates) =>
            {
                this.FootprintBuildingTool.HandleInputRightClick(coordinates);
            };

            InputHandler.OnKeyDown(KeyCode.Alpha1, SetHitboxMode);
            InputHandler.OnKeyDown(KeyCode.Keypad1, SetHitboxMode);

            InputHandler.OnKeyDown(KeyCode.Alpha2, SetWalkableMode);
            InputHandler.OnKeyDown(KeyCode.Keypad2, SetWalkableMode);

            InputHandler.OnKeyDown(KeyCode.Alpha3, SetPerimeterOrWalkableResourceMode);
            InputHandler.OnKeyDown(KeyCode.Keypad3, SetPerimeterOrWalkableResourceMode);

            InputHandler.OnKeyDown(KeyCode.Alpha4, SetCenterMode);
            InputHandler.OnKeyDown(KeyCode.Keypad4, SetCenterMode);

            InputHandler.OnKeyDown(KeyCode.Alpha5, SetPortalMode);
            InputHandler.OnKeyDown(KeyCode.Keypad5, SetPortalMode);

            this.FootprintBuildingTool.OnCenterTileChanged += OnCoreCenterTileChanged;
            this.FootprintBuildingTool.OnMarkerAdded += OnCoreMarkerAdded;
            this.FootprintBuildingTool.OnMarkerRemoved += OnCoreMarkerRemoved;
            this.FootprintBuildingTool.OnPortalMarkerAdded += OnCorePortalMarkerAdded;
            this.FootprintBuildingTool.OnPortalMarkerRemoved += OnCorePortalMarkerRemoved;

            SetCenterMode();
            OnMouseClickOnGrid(HexCoordinates.FromHexCoordinateData(this.defaultCenterTilePosition));
        }

        private void OnCoreCenterTileChanged(object sender, XZ data)
        {
            if (_centerMarker != null)
            {
                Debug.LogWarning($"Destroying {_centerMarker.gameObject.name}");
                Destroy(_centerMarker.gameObject);
            }

            _centerCoordinates = HexCoordinates.FromHexCoordinateData(data);

            FootprintMarker marker = InstantiateMarker(_centerCoordinates.Value, this.CurrentMode);
            marker.transform.position += new Vector3(0, -0.001f, 0);
            _centerMarker = marker;

            marker.Text.text = $"({data.x}, {data.z})";
            UpdateOffsetTexts();
            this.OnCenterTileChanged?.Invoke(this, _centerCoordinates.Value);
        }

        private void OnCoreMarkerAdded(object sender, XZ key, Footprint.Tile data)
        {
            this.CurrentMode = FootprintBuildingTool.ToFootprintToolMode(data.type);

            HexCoordinates hex = HexCoordinates.FromHexCoordinateData(key);
            FootprintMarker marker = InstantiateMarker(hex, this.CurrentMode);

            Markers.Add(key, (marker, CurrentMode));

            if (CurrentMode == FootprintMode.Walkable)
            {
                if (PortalMarkers.ContainsKey(key))
                {
                    marker.gameObject.SetActive(false);
                }
            }

            UpdateOffsetTextsItem(key);
        }

        private void OnCorePortalMarkerAdded(object sender, XZ key, TempBuildingPortalData data)
        {
            this.CurrentMode = FootprintMode.Portal;

            HexCoordinates hex = key.ToHexCoordinates();
            FootprintMarker marker = InstantiateMarker(hex, this.CurrentMode);

            this.PortalMarkers.Add(key, marker);
            this.Markers[key].Item1.gameObject.SetActive(false); // Renderers.enabled = false
            UpdateOffsetTextsItem(key);

            marker.Id = this.CurrentBuildingId;
            marker.CustomData = this.CurrentBuilding;

            string message = "Portal Placed!";
            _displayPressedKey.Show(message);
        }

        private void OnCoreMarkerRemoved(object sender, XZ key, Footprint.Tile data)
        {
            DestroyFootprintMarker(key);
        }

        private void OnCorePortalMarkerRemoved(object sender, XZ key, TempBuildingPortalData data)
        {
            if (this.Markers.ContainsKey(key))
            {
                this.Markers[key].Item1.gameObject.SetActive(true); // Renderers.enabled = false
            }

            DestroyPortalMarker(key);
        }

        private FootprintMarker InstantiateMarker(HexCoordinates coordinates, FootprintMode mode)
        {
            FootprintMarker marker = Instantiate(_footprintMarkerPrefab);

            marker.transform.position = coordinates.ToCenterPosition();
            switch (mode)
            {
                case FootprintMode.Hitbox:
                    marker.Material.color = _hitbox;
                    break;
                case FootprintMode.Walkable:
                    marker.Material.color = _walkable;
                    break;
                case FootprintMode.Perimeter:
                    marker.Material.color = _perimeter;
                    break;
                case FootprintMode.Center:
                    marker.Material.color = _center;
                    break;
                case FootprintMode.Portal:
                    marker.Material.color = _portal;
                    break;
            }

            return marker;
        }

        private void OnDestroy()
        {
            InputHandler.ResetEvents();
        }

        void Awake()
        {
            this._displayPressedKey.HideImmediate();
        }

        private void Start()
        {
            Init();
        }

        private void OnMouseClickOnGrid(HexCoordinates coordinates)
        {
            Debug.Log($"OnMouseClickOnGrid(): coordinates: {this.CurrentMode} with {JsonConvert.SerializeObject(new { X = coordinates.X, Y = coordinates.Z })} as offset {coordinates.ToOffsetCoordinates()}");

            XZ hexCoordinateData = new XZ(coordinates);

            (bool success, string reason) = this.FootprintBuildingTool.HandleInput(hexCoordinateData, this.CurrentMode);

            if (success == false)
            {
                this._displayPressedKey.Show(reason);
            }
        }

        [Button]
        public void DestroyMarkers()
        {
            Debug.Log($"FootprintCalculator.DestroyMarkers()");

            foreach (KeyValuePair<XZ, (FootprintMarker, FootprintMode)> pair in this.Markers)
            {
                Destroy(pair.Value.Item1.gameObject);
            }

            this.Markers.Clear();
        }

        public void DestroyPortalMarkers()
        {
            Debug.Log($"FootprintCalculator.DestroyPortalMarkers()");

            foreach (XZ key in this.PortalMarkers.Keys.ToList())
            {
                DestroyPortalMarker(key);
            }

            this.PortalMarkers.Clear();
        }

        public void SpawnMarkersFromModel(Footprint footprint)
        {
            Debug.Log($"FootprintCalculator.SpawnMarkersFromModel(): footprintJson: {JsonConvert.SerializeObject(footprint)}");
            DestroyMarkers();

            if (footprint.tiles == null)
            {
                return;
            }

            List<Footprint.Tile> data = footprint.tiles;
            HexCoordinates[] data2 = data.Select(x => x.xz.ToHexCoordinates()).ToArray();

            Debug.Log($"DrawFromJson(): data.Length: {data.Count}");
            Debug.Log($"DrawFromJson(): data2.Length: {data2.Length}");

            XZ center;

            if (_centerCoordinates.HasValue)
            {
                center = new XZ(_centerCoordinates.Value);
            }
            else
            {
                center = new XZ(this.defaultCenterTilePosition);
            }

            FootprintMode originalSelectedMode = this.CurrentMode;

            foreach (Footprint.Tile item in data)
            {
                HexCoordinates coordinatesWithOffset = item.xz.ToHexCoordinates();
                HexCoordinates coordinatesToDraw = coordinatesWithOffset;

                coordinatesToDraw += HexCoordinates.FromFootprintCoordinates(center);

                this.CurrentMode = FootprintBuildingTool.ToFootprintToolMode(item.type);

                Debug.Log($"DrawFromJson(): Sending {this.CurrentMode} with {JsonConvert.SerializeObject(item)}");

                OnMouseClickOnGrid(coordinatesToDraw);
            }

            this.CurrentMode = originalSelectedMode;
        }

        public void UpdateOffsetTexts()
        {
            if (!_centerCoordinates.HasValue)
            {
                Debug.LogError("Missing Center! Can't generate footprint");
            }

            FootprintMode originalSelectedMode = this.CurrentMode;

            foreach (KeyValuePair<XZ, (FootprintMarker, FootprintMode)> pair in Markers)
            {
                UpdateOffsetTextsItem(pair.Key);
            }

            this.CurrentMode = originalSelectedMode;
        }

        public void UpdateOffsetTextsItem(XZ key)
        {
            (FootprintMarker, FootprintMode) item = Markers[key];

            if (!_centerCoordinates.HasValue)
            {
                item.Item1.Text.enabled = false;
            }
            else
            {
                item.Item1.Text.enabled = true;

                HexCoordinates coordinates = key.ToHexCoordinates() - _centerCoordinates.Value;

                FootprintMode mode = item.Item2;

                item.Item1.Text.text = $"({coordinates.X}, {coordinates.Z})";
            }
        }
    }

    [Obsolete("Use XZ Instead. Remove this class when no longer used. Seems to be used by Csv Data Containers and WorldGenCsvCache.")]
    public class HexCoordinateFootprintData { }
}