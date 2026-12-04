using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using BitCraft;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;

namespace HexGridUtil
{
    public delegate void CoordinatesDelegate(object sender, XZ data);
    public delegate void MarkerDelegate(object sender, XZ key, Footprint.Tile data);
    // public delegate void MarkerDelegate(object sender, XZ key, FootprintMode data); // is this better?
    public delegate void PortalMarkerDelegate(object sender, XZ key, TempBuildingPortalData data);

    // Data that will be created as Scriptable Object once the user Creates them.
    public class TempBuildingPortalData
    {
        public int id;
        public int buildingId;
        public string portalName;
        public XZ xz;

        public TempBuildingPortalData() { }

        public TempBuildingPortalData(int id, string spawnPortalName, int buildingId, XZ coordinates)
        {
            this.id = id;
            this.buildingId = buildingId;
            this.portalName = spawnPortalName;
            this.xz = coordinates;
        }

        public TempBuildingPortalData(BuildingPortal so) : this(so.id, so.portalName, so.building.id, so.position)
        {
        }

        public TempBuildingPortalData(TempBuildingPortalData so, XZ centerCoordinates) : this(so.id, so.portalName, so.buildingId, so.xz - centerCoordinates)
        {
        }
    }

    public class FootprintBuildingTool
    {
        public event CoordinatesDelegate OnCenterTileChanged;
        public event MarkerDelegate OnMarkerAdded;
        public event MarkerDelegate OnMarkerRemoved;
        public event PortalMarkerDelegate OnPortalMarkerAdded;
        public event PortalMarkerDelegate OnPortalMarkerRemoved;

        public Dictionary<XZ, Footprint.Tile> Markers { get; set; } = new Dictionary<XZ, Footprint.Tile>();

        // TODO: 
        // These are Scriptable Objects. We cannot just create instances of them without writing the files.
        public Dictionary<XZ, TempBuildingPortalData> PortalMarkers { get; set; } = new Dictionary<XZ, TempBuildingPortalData>(); // Because we may have both Walkable and Portal with the same key (coordinates), we need another dictionary to keep this info in addition to Markers

        // Modifying these items will replace the rows in the CSV when it's saved
        private IEnumerable<BuildingPortal> buildingPortals => StaticDataCache<BuildingPortal>.Get();

        private Building buildingItem;
        private XZ centerCoordinates = new XZ(0, 0);

        public FootprintBuildingTool()
        {
        }

        public List<Footprint.Tile> ToTiles()
        {
            return this.Markers.Values.Select(x => x.AddPosition(-this.centerCoordinates)).ToList();
        }

        public List<TempBuildingPortalData> ToPortalMarkersWithoutOffset()
        {
            return this.PortalMarkers.Values.Select(x => new TempBuildingPortalData(x, this.centerCoordinates)).ToList();
        }

        public Building SelectBuilding(Building newBuilding)
        {
            Debug.Log($"[Footprint] SelectBuilding() : buildingId: {newBuilding.id}, Name: {newBuilding.DisplayName}, Footprint : {JsonConvert.SerializeObject(newBuilding.footprint)}");

            this.buildingItem = newBuilding;

            return this.buildingItem;
        }

        public void LoadFootprintMarkers(int buildingId)
        {
            Assert.IsNotNull(this.buildingItem);
            Assert.AreEqual(this.buildingItem.id, buildingId);

            Debug.Log($"[Footprint] LoadFootprintMarkers() : buildingId: {buildingId}, Name: {this.buildingItem.DisplayName}");
            Debug.Log($"[Footprint] LoadFootprintMarkers() : this.centerCoordinates: {this.centerCoordinates}");
            Debug.Log($"[Footprint] LoadFootprintMarkers() : this.buildingItem.footprint.tiles.Count: {this.buildingItem.footprint.tiles.Count}");

            for (int i = 0; i < this.buildingItem.footprint.tiles.Count; i++)
            {
                Footprint.Tile tile = this.buildingItem.footprint.tiles[i];
                Debug.Log($"[Footprint] LoadFootprintMarkers() : [{i}]/[{this.buildingItem.footprint.tiles.Count - 1}]: {tile.xz.ToString()} : {tile.type.ToString()}");
            }

            IEnumerable<Footprint.Tile> footprints = this.buildingItem.footprint.tiles.Select(x => x.AddPosition(this.centerCoordinates));

            List<TempBuildingPortalData> portalOfBuilding = this.buildingPortals.Where(x => x.building.id == buildingId).Select(so => new TempBuildingPortalData(so)).ToList();
            // portalOfBuilding.ForEach(x => x.xz = x.xz + this.centerCoordinates);
            Debug.Log($"[Footprint] LoadFootprintMarkers() : this.buildingPortals : {this.buildingPortals.Count()} , portalOfBuilding : {portalOfBuilding.Count} , buildingId : {buildingId}, this.buildingPortals.building.id : {JsonConvert.SerializeObject(this.buildingPortals.Select(x => x.building.id))}");

            foreach (Footprint.Tile footprint in footprints)
            {
                this.HandleInput(footprint.xz, ToFootprintToolMode(footprint.type));
            }

            foreach (TempBuildingPortalData portal in portalOfBuilding)
            {
                this.HandleInput(portal.xz + this.centerCoordinates, FootprintMode.Portal);
            }
        }

        public (bool success, string reason) HandleInput(XZ coordinates, FootprintMode mode)
        {
            XZ key = coordinates;

            bool success = true;
            string reason = string.Empty;

            if (mode == FootprintMode.Center)
            {
                this.centerCoordinates = coordinates;
                this.OnCenterTileChanged?.Invoke(this, this.centerCoordinates);
            }
            else if (mode == FootprintMode.Portal)
            {
                bool isValidPlacement = false;

                if (this.Markers.ContainsKey(key))
                {
                    isValidPlacement = this.Markers[key].type == FootprintType.Walkable;
                }

                if (isValidPlacement)
                {
                    // Nothing to do if portal already exists in that location (except changing names?)
                    if (this.PortalMarkers.ContainsKey(key) == false)
                    {
                        // new, or replace
                        TempBuildingPortalData lastItem = this.PortalMarkers.Values.OrderByDescending(x => x.id).FirstOrDefault();
                        int id = lastItem == null ? 1 : lastItem.id + 1;

                        IEnumerable<int> existingIds = this.buildingPortals.Select(x => x.id);

                        // avoid duplicate ids
                        while (existingIds.Contains(id))
                        {
                            id = id + 1;
                        }

                        var currentPortalKeys = this.PortalMarkers.Keys.ToList();

                        // Delete other Portal Markers
                        foreach (var portalKey in currentPortalKeys)
                        {
                            var portalData = this.PortalMarkers[portalKey];

                            this.PortalMarkers.Remove(portalKey);
                            this.OnPortalMarkerRemoved?.Invoke(this, portalKey, portalData);
                        }

                        TempBuildingPortalData newPortal = new TempBuildingPortalData(id, $"{this.buildingItem.name} Portal {id}", this.buildingItem.id, coordinates);

                        this.PortalMarkers.Add(key, newPortal);
                        this.OnPortalMarkerAdded?.Invoke(this, key, newPortal);
                    }
                }
                else
                {
                    success = false;
                    reason = "Invalid placement of Portal! Portal can only be placed on an walkable tile.";
                }
            }
            else // Normal Footprints of [ Hitbox, Walkable, Perimeter, Center ]
            {
                if (this.Markers.ContainsKey(key))
                {
                    Footprint.Tile markerToRemove = this.Markers[key];
                    this.Markers.Remove(key);
                    this.OnMarkerRemoved?.Invoke(this, key, markerToRemove);
                }


                void addTile(XZ coordinates)
                {
                    Footprint.Tile newMarker = new Footprint.Tile(coordinates, ToFootprintType(mode));

                    Debug.Log($"[Footprint] Created newMarker using {mode.ToString()} -> {ToFootprintType(mode).ToString()} -> {newMarker.type.ToString()}");

                    this.Markers.Add(coordinates, newMarker);
                    this.OnMarkerAdded?.Invoke(this, coordinates, newMarker);

                    // Portal is only placable on Walkable
                    // Portal and Center may be placed on top of Walkable
                    if (mode != FootprintMode.Walkable && mode != FootprintMode.Portal && mode != FootprintMode.Center)
                    {
                        if (this.PortalMarkers.ContainsKey(coordinates))
                        {
                            TempBuildingPortalData portalDataToRemove = this.PortalMarkers[coordinates];
                            Debug.Log($"Destroying Portal Marker because CurrentMode is {mode.ToString()}");
                            this.PortalMarkers.Remove(coordinates);
                            this.OnPortalMarkerRemoved?.Invoke(this, coordinates, portalDataToRemove);
                        }
                    }
                }

                if (mode == FootprintMode.Walkable || mode == FootprintMode.WalkableResource || mode == FootprintMode.Perimeter || mode == FootprintMode.Hitbox)
                {
                    if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                    {
                        var tiles = Markers.Keys.Select(c => (SmallHexTile)c.ToHexCoordinates()).ToList();
                        var startCount = tiles.Count;
                        SmallHexTile.FloodFillWithinPerimiter(tiles, (SmallHexTile)coordinates.ToHexCoordinates(), 10000);
                        for (int i = startCount; i < tiles.Count; i++)
                        {
                            var tile = tiles[i];
                            addTile(new XZ(tile.Coordinates));
                        }
                    }
                    else
                    {
                        addTile(coordinates);
                    }
                }
                else
                {
                    addTile(coordinates);
                }
            }

            return (success, reason);
        }

        public static FootprintType ToFootprintType(FootprintMode mode)
        {
            switch (mode)
            {
                case FootprintMode.Hitbox:
                    return FootprintType.Hitbox;
                case FootprintMode.Walkable:
                    return FootprintType.Walkable;
                case FootprintMode.Perimeter:
                    return FootprintType.Perimeter;
                case FootprintMode.WalkableResource:
                    return FootprintType.WalkableResource;

                case FootprintMode.Center:
                case FootprintMode.Portal:
                default:
                    throw new Exception($"Unexpected Mode : {mode.ToString()}");
            }
        }

        public static FootprintMode ToFootprintToolMode(FootprintType type)
        {
            switch (type)
            {
                case FootprintType.Hitbox:
                    return FootprintMode.Hitbox;
                case FootprintType.Walkable:
                    return FootprintMode.Walkable;
                case FootprintType.Perimeter:
                    return FootprintMode.Perimeter;
                case FootprintType.WalkableResource:
                    return FootprintMode.WalkableResource;
                default:
                    throw new Exception($"Unexpected Mode : {type.ToString()}");
            }
        }

        public void HandleInputRightClick(XZ coordinates)
        {
            XZ key = coordinates;

            if (this.PortalMarkers.ContainsKey(key))
            {
                TempBuildingPortalData portalDataToRemove = this.PortalMarkers[key];
                this.PortalMarkers.Remove(key);
                this.OnPortalMarkerRemoved?.Invoke(this, key, portalDataToRemove);
            }
            else if (this.Markers.ContainsKey(key))
            {
                Footprint.Tile markerToRemove = this.Markers[key];
                this.Markers.Remove(key);
                this.OnMarkerRemoved?.Invoke(this, key, markerToRemove);
            }
        }

        public void ResetAllData()
        {
            this.buildingItem = null;

            this.Markers.Clear();
            this.PortalMarkers.Clear();
        }
    }
}