using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using BitCraft.Spacetime;
using BitCraft.GameSystems.AssetManagement;
using Newtonsoft.Json;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.EventSystems;
using BitCraft;
using BitCraft.StaticData;
using static BitCraft.StaticData.ResourceClump;
using System.Collections;

namespace HexGridUtil
{
    /// <summary>
    /// Used in InteriorTool.unity
    /// Handles BuildingSpawn.cs
    /// Ticket : https://www.notion.so/clockworklabs/New-Building-Spawns-Tool-445c6b8b037a47d2ba2facc08e4cce3c
    /// Philosophy
    /// - easy to reset the status when moving out of this mode or when switching to a different building
    /// </summary>
    public class BuildingSpawnToolManager : MonoBehaviour
    {
        private class DeletableObject
        {
            public XZ XZ;
            public GameObject Obj;

            public DeletableObject(XZ xz, GameObject obj)
            {
                XZ = xz;
                Obj = obj;
            }
        }

        public const string ToggleKeyClaimTile = "ClaimTile";

        public static Action<int> OnBuildingSpawnUpdated;

        public Building ActiveBuilding { get; private set; }

        private InteriorToolSceneManager interiorToolSceneManager;
        private BuildingSpawnToolManagerMode mode;
        private int? selectedBuildingId;
        private Transform spawnedModelsParent;

        private List<DeletableObject> deletableObjects = new List<DeletableObject>();

        private Dictionary<string, List<GameObject>> toggleVisualsByTags = new Dictionary<string, List<GameObject>>();

        private IEnumerable<Building> buildings => StaticDataCache<Building>.Get();

        public void Initialize(InteriorToolSceneManager interiorToolSceneManager, int buildingId)
        {
            // clean up
            if (this.spawnedModelsParent)
            {
                Destroy(this.spawnedModelsParent.gameObject);
            }

            this.selectedBuildingId = buildingId;

            if (this.interiorToolSceneManager == null)
            {
                this.interiorToolSceneManager = interiorToolSceneManager;
                interiorToolSceneManager.InteriorSceneLeftClickEvent += HandleLeftClick;
                interiorToolSceneManager.InteriorSceneRightClickEvent += HandleRightClick;

                // InputHandler.OnMouseClickOnGrid += this.HandleLeftClickWrapper;
                // InputHandler.OnMouseRightClickOnGrid += this.HandleRightClickWrapper;
            }

            this.spawnedModelsParent = new GameObject("Spawned Models Parent").transform;
            this.spawnedModelsParent.transform.parent = this.transform;
            this.spawnedModelsParent.transform.position = interiorToolSceneManager.CenterCoordinates.Value.ToWorldPosition();

            Building building = buildings.Single(x => x.id == buildingId);
            this.ActiveBuilding = building;

            SpawnBuilding(buildingId, new XZ(0, 0));

            foreach (BuildingSpawn buildingSpawn in StaticDataCache<BuildingSpawn>.Get().Where(x => x.building.id == buildingId))
            {
                SpawnInstance(buildingSpawn);
            }
        }

        private void HandleLeftClickWrapper(HexCoordinates coordinates)
        {
            HandleLeftClick(coordinates);
        }

        private void HandleRightClickWrapper(HexCoordinates coordinates)
        {
            HandleRightClick(coordinates);
        }

        private void OnDestroy()
        {
            // InputHandler.OnMouseClickOnGrid -= this.HandleLeftClickWrapper;
            // InputHandler.OnMouseRightClickOnGrid -= this.HandleRightClickWrapper;

            interiorToolSceneManager.InteriorSceneLeftClickEvent -= HandleLeftClick;
            interiorToolSceneManager.InteriorSceneRightClickEvent -= HandleRightClick;
        }

        private void SpawnBuilding(int buildingId, XZ offset)
        {
            Building building = buildings.Single(x => x.id == buildingId);

            // Spawn Building Model
            SpawnGamePrefabKey(building.modelAssetName, offset, HexDirection.Ne, BuildingSpawnType.Building);

            // Spawn Footprint Tiles
            SpawnFootprints(offset, HexDirection.Ne, building.footprint);

            SpawnClaimRadiusFootprints(building, new XZ(0, 0), HexDirection.N);
        }

        private void SpawnGamePrefabKey(string prefabKey, XZ offset, HexDirection direction, BuildingSpawnType buildingSpawnType, XZ? spawnRemovalKey = null)
        {
            if (string.IsNullOrWhiteSpace(prefabKey))
            {
                throw new Exception($"BuildingSpawnToolManager.SpawnGamePrefab(): prefabKey is empty : '{prefabKey}'");
            }

            AddressableAssetsManager.LoadPrefab(prefabKey, (nullablePrefab) =>
            {
                if (nullablePrefab)
                {
                    SpawnGamePrefab(nullablePrefab, offset, direction, buildingSpawnType, spawnRemovalKey);
                }
                else
                {
                    throw new Exception($"BuildingSpawnToolManager.SpawnGamePrefab(): prefabKey '{prefabKey}' could not be found by AddressableAssetsManager. No GameObject could be instantiated.");
                }
            });
        }

        private void SpawnGamePrefab(GameObject prefab, XZ offset, HexDirection direction, BuildingSpawnType buildingSpawnType, XZ? spawnRemovalKey = null)
        {
            GameObject instantiated = Instantiate(prefab);
            instantiated.transform.SetParent(this.spawnedModelsParent, true);

            HexCoordinates hex = HexCoordinates.FromHexCoordinateData(offset);

            // Position
            Vector3 position = hex.ToCenterPosition();
            instantiated.transform.localPosition = position;

            // Rotation
            HexDirection hexDirection = direction;
            instantiated.transform.forward = hexDirection.Forward();

            string toggleKey = buildingSpawnType.ToString();

            if (!this.toggleVisualsByTags.ContainsKey(toggleKey))
            {
                this.toggleVisualsByTags[toggleKey] = new List<GameObject>();
            }

            this.toggleVisualsByTags[toggleKey].Add(instantiated);

            if (spawnRemovalKey.HasValue)
            {
                this.deletableObjects.Add(new DeletableObject(spawnRemovalKey.Value, instantiated));
            }
        }

        private List<FootprintMarker> SpawnFootprints(XZ offset, HexDirection direction, Footprint footprintSource, XZ? spawnRemovalKey = null)
        {
            List<FootprintMarker> markers = new List<FootprintMarker>();

            XZ markerKey = offset;

            List<Footprint.Tile> footprint = footprintSource.tiles;
            List<Footprint.Tile> tileOffsetPositions = footprint.Select(x => x.RotateAround(new XZ(0, 0), direction).AddPosition(offset)).ToList();

            foreach (Footprint.Tile tileOffsetPosition in tileOffsetPositions)
            {
                FootprintMarker marker = SpawnMarkersAtWorldPosition(tileOffsetPosition, this.spawnedModelsParent, spawnRemovalKey);
                markers.Add(marker);

                marker.transform.position += new Vector3(0, 0.002f, 0);
                marker.transform.localScale *= 0.8f;
            }

            return markers;
        }

        public static List<Footprint.Tile> SpawnClaimFootprint(BuildingClaim buildingClaim, List<Footprint.Tile> footprintTiles)
        {
            List<Footprint.Tile> tiles = new List<Footprint.Tile>();

            IEnumerable<HexCoordinates> claimRadius = HexCoordinates.CoordinatesInRadius(new HexCoordinates(0, 0, 0), buildingClaim.radius);

            foreach (HexCoordinates coordinates in claimRadius)
            {
                if (footprintTiles.Where(x => x.EqualPositions(coordinates)).Count() == 0)
                {
                    tiles.Add(new Footprint.Tile(coordinates, FootprintType.Perimeter));
                }
            }

            return tiles;
        }

        private FootprintMarker SpawnMarkersAtWorldPosition(Footprint.Tile tile, Transform parent, XZ? spawnRemovalKey = null)
        {
            XZ offsetKey = tile.xz;

            FootprintMarker marker = this.interiorToolSceneManager.TileMarkerCreationTool.InstantiateMarker(tile);
            Vector3 offset = marker.transform.position;

            marker.transform.SetParent(parent, true);
            marker.transform.localPosition = offset;
            marker.name = $"{marker.name} at Key {offsetKey.ToString()}";

            if (spawnRemovalKey.HasValue)
            {
                deletableObjects.Add(new DeletableObject(spawnRemovalKey.Value, marker.gameObject));
            }

            return marker;
        }

        /// <summary>
        /// The logic to create a new data on left click is currently done by PreviewManager.OnClickPreviewFireOnce.
        /// </summary>
        private void HandleLeftClick(HexCoordinates coordinates)
        {
            var offset = coordinates - interiorToolSceneManager.CenterCoordinates;

            Debug.Log($"BuildingSpawnToolManager.HandleLeftClick() : {offset.ToString()} {mode}");

            Assert.IsTrue(this.selectedBuildingId.HasValue);

            switch (mode)
            {
                case BuildingSpawnToolManagerMode.SelectObject:
                    interiorToolSceneManager.interiorToolSelectionManager.SelectPosition(coordinates,
                        Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                        Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
                    break;
                case BuildingSpawnToolManagerMode.PlaceNewBuildingSpawn:
                    // If not has building on that position, place the currently selected building
                    break;
            }
        }

        private void HandleRightClick(HexCoordinates coords)
        {
            var offset = coords - this.interiorToolSceneManager.CenterCoordinates.Value;
            Debug.Log($"BuildingSpawnToolManager.HandleRightClick() : {offset.ToString()}");
            Debug.Log($"BuildingSpawnToolManager.HandleRightClick() : deletableObjects: {JsonConvert.SerializeObject(deletableObjects.Select(x => x.XZ.ToString()))}");

            Assert.IsTrue(this.selectedBuildingId.HasValue);

            DeleteObjectAtPosition(offset);
        }

        private void DeleteObjectAtPosition(XZ offset, BuildingSpawnType? type = null)
        {
            Debug.Log($"BuildingSpawnToolManager.HandleRightClick() : {offset.ToString()}");
            Debug.Log($"BuildingSpawnToolManager.HandleRightClick() : deletableObjects: {JsonConvert.SerializeObject(deletableObjects.Select(x => x.XZ.ToString()))}");

            Assert.IsTrue(this.selectedBuildingId.HasValue);

            var toDelete = this.deletableObjects.Where(x => x.XZ.EqualPositions(offset))
                                                        .Where(x => IsSpawnType(x.Obj, type))
                                                        .ToList();

            this.deletableObjects.RemoveAll(x => x.XZ.EqualPositions(offset));

            foreach (var item in toDelete)
            {
                GameObject visualObject = item.Obj;

                foreach (var objectsByTag in this.toggleVisualsByTags)
                {
                    List<GameObject> visualList = objectsByTag.Value;

                    if (visualList.Contains(visualObject))
                    {
                        visualList.Remove(visualObject);
                    }
                }
            }

            Debug.Log($"BuildingSpawnToolManager.HandleRightClick() : toDelete: {JsonConvert.SerializeObject(toDelete.Select(x => x.XZ.ToString()))}");

            foreach (var item in toDelete)
            {
                IEnumerable<BuildingSpawn> buildingSpawns = StaticDataCache<BuildingSpawn>.Get()
                                                            .Where(x => this.ActiveBuilding.id == x.building?.id && offset.EqualPositions(x.spawnOffset))
                                                            .Where(x => IsSpawnType(x, type));

                foreach (var so in buildingSpawns)
                {
                    InteriorDataTool.DeleteAsset<BuildingSpawn>(so, true);
                }

                Destroy(item.Obj);
            }

            OnBuildingSpawnUpdated?.Invoke(this.ActiveBuilding.id);
        }

        /// <summary>
        /// This method is called before creating the ScriptableObject for this BuildingSpawn item
        /// </summary>
        public void BeforeSpawnInstance(BuildingSpawn obj)
        {
            BuildingSpawnType buildingSpawnType = obj.type;

            switch (buildingSpawnType)
            {
                case BuildingSpawnType.Paving:
                    {
                        // Note: Do not allow multiple paving tiles on the same position
                        DeleteObjectAtPosition(obj.spawnOffset, BuildingSpawnType.Paving);

                        break;
                    }
            }
        }

        public void SpawnInstance(BuildingSpawn obj)
        {
            BuildingSpawnType buildingSpawnType = obj.type;

            Debug.Log($"BuildingSpawnToolManager.SpawnInstance() : {obj.type.ToString()} -> {obj.spawnOffset.ToString()}");

            switch (buildingSpawnType)
            {
                case BuildingSpawnType.TravelerCamp:
                case BuildingSpawnType.Building:
                    {
                        Building spawnItem = StaticDataCache<Building>.Get().Single(x => x.id == obj.spawnIds.First());
                        InteriorToolAsset assetInfo = (InteriorToolAsset)spawnItem;
                        SpawnGamePrefabKey(assetInfo.prefabAssetName, obj.spawnOffset, (HexDirection)obj.direction, buildingSpawnType, obj.spawnOffset);
                        SpawnFootprints(obj.spawnOffset, (HexDirection)obj.direction, spawnItem.footprint, obj.spawnOffset);

                        // Spawn black tiles only for multi-tile objects.
                        FootprintMarker debugCenterMarker = this.interiorToolSceneManager.TileMarkerCreationTool.InstantiateMarkerDebug(obj.spawnOffset + this.interiorToolSceneManager.CenterCoordinates.Value, Color.black, 0.6f, 0.8f);
                        debugCenterMarker.transform.SetParent(this.spawnedModelsParent, true);
                        deletableObjects.Add(new DeletableObject(obj.spawnOffset, debugCenterMarker.gameObject));

                        SpawnClaimRadiusFootprints(spawnItem, obj.spawnOffset, (HexDirection)obj.direction);

                        break;
                    }
                case BuildingSpawnType.Chest:
                    {
                        LootChest spawnItem = StaticDataCache<LootChest>.Get().Single(x => x.id == obj.spawnIds.First());
                        InteriorToolAsset assetInfo = (InteriorToolAsset)spawnItem;
                        SpawnGamePrefabKey(assetInfo.prefabAssetName, obj.spawnOffset, (HexDirection)obj.direction, buildingSpawnType, obj.spawnOffset);
                        SpawnFootprints(obj.spawnOffset, (HexDirection)obj.direction, new Footprint() { tiles = new List<Footprint.Tile>() { new Footprint.Tile(new XZ(0, 0), FootprintType.Hitbox) } }, obj.spawnOffset);

                        break;
                    }
                case BuildingSpawnType.Resource:
                    {
                        Resource spawnItem = StaticDataCache<Resource>.Get().Single(x => x.id == obj.spawnIds.First());
                        InteriorToolAsset assetInfo = (InteriorToolAsset)spawnItem;
                        SpawnResourcePrefab(spawnItem, obj.spawnOffset, (HexDirection)obj.direction, buildingSpawnType, obj.spawnOffset);
                        SpawnFootprints(obj.spawnOffset, (HexDirection)obj.direction, spawnItem.footprint, obj.spawnOffset);

                        break;
                    }
                case BuildingSpawnType.StationaryNpc:
                    {
                        Npc spawnItem = StaticDataCache<Npc>.Get().Single(x => x.id == obj.spawnIds.First());
                        InteriorToolAsset assetInfo = (InteriorToolAsset)spawnItem;
                        SpawnGamePrefabKey(assetInfo.prefabAssetName, obj.spawnOffset, (HexDirection)obj.direction, buildingSpawnType, obj.spawnOffset);
                        SpawnFootprints(obj.spawnOffset, (HexDirection)obj.direction, new Footprint() { tiles = new List<Footprint.Tile>() { new Footprint.Tile(new XZ(0, 0), FootprintType.Hitbox) } }, obj.spawnOffset);

                        break;
                    }
                case BuildingSpawnType.Paving:
                    {
                        // Note : Pavements do not have footprints.
                        Paving spawnItem = StaticDataCache<Paving>.Get().Single(x => x.id == obj.spawnIds.First());
                        InteriorToolAsset assetInfo = (InteriorToolAsset)spawnItem;
                        SpawnGamePrefabKey(assetInfo.prefabAssetName, obj.spawnOffset, (HexDirection)obj.direction, buildingSpawnType, obj.spawnOffset);

                        break;
                    }
                default:
                    {
                        throw new Exception($"Unexpected case : {buildingSpawnType.ToString()}");
                    }
            }

            Debug.Log($"BuildingSpawnToolManager.SpawnInstance() : deletableObjects: {JsonConvert.SerializeObject(deletableObjects.Select(x => x.XZ.ToString()))}");
        }

        private void SpawnClaimRadiusFootprints(BuildingSpawn obj, Building spawnItem)
        {
            BuildingClaim buildingClaim = StaticDataCache<BuildingClaim>.Get().SingleOrDefault(x => x.building.id == spawnItem.id);
            if (buildingClaim != null)
            {
                List<Footprint.Tile> claimTiles = SpawnClaimFootprint(buildingClaim, spawnItem.footprint.tiles);

                List<FootprintMarker> claimMarkers = SpawnFootprints(obj.spawnOffset, (HexDirection)obj.direction, new Footprint() { tiles = claimTiles }, obj.spawnOffset);

                if (!this.toggleVisualsByTags.ContainsKey(ToggleKeyClaimTile))
                {
                    this.toggleVisualsByTags[ToggleKeyClaimTile] = new List<GameObject>();
                }

                this.toggleVisualsByTags[ToggleKeyClaimTile].AddRange(claimMarkers.Select(x => x.gameObject));

                claimMarkers.ForEach(x => x.gameObject.SetActive(this.interiorToolSceneManager.ToggleShowClaimRadiusFootprints.isOn));
            }
        }

        private void SpawnClaimRadiusFootprints(Building building, XZ spawnOffset, HexDirection direction)
        {
            BuildingClaim buildingClaim = StaticDataCache<BuildingClaim>.Get().SingleOrDefault(x => x.building.id == building.id);
            if (buildingClaim != null)
            {
                List<Footprint.Tile> claimTiles = SpawnClaimFootprint(buildingClaim, building.footprint.tiles);

                List<FootprintMarker> claimMarkers = SpawnFootprints(spawnOffset, direction, new Footprint() { tiles = claimTiles }, spawnOffset);

                if (!this.toggleVisualsByTags.ContainsKey(ToggleKeyClaimTile))
                {
                    this.toggleVisualsByTags[ToggleKeyClaimTile] = new List<GameObject>();
                }

                this.toggleVisualsByTags[ToggleKeyClaimTile].AddRange(claimMarkers.Select(x => x.gameObject));

                claimMarkers.ForEach(x => x.gameObject.SetActive(this.interiorToolSceneManager.ToggleShowClaimRadiusFootprints.isOn));
            }
        }

        private void SpawnResourcePrefab(Resource spawnItem, XZ spawnOffset, HexDirection direction, BuildingSpawnType buildingSpawnType, XZ? spawnRemovalKey = null)
        {
            AddressableAssetsManager.LoadScriptableObject<ResourceModels>(spawnItem.modelAssetName, (nullableScriptableObject) =>
            {
                if (nullableScriptableObject != null)
                {
                    GameObject toSpawn = nullableScriptableObject.available;

                    if (toSpawn == null)
                    {
                        toSpawn = nullableScriptableObject.depleted;
                    }

                    if (toSpawn != null)
                    {
                        SpawnGamePrefab(toSpawn, spawnOffset, direction, buildingSpawnType, spawnRemovalKey);
                    }
                }
            });
        }

        private bool IsSpawnType(GameObject gameObject, BuildingSpawnType? type = null)
        {
            // If type is not specified, always return true.
            // Otherwise, return only if matching type is found.
            if (type == null)
            {
                return true;
            }

            string toggleKey = type.Value.ToString();

            if (this.toggleVisualsByTags.ContainsKey(toggleKey))
            {
                return this.toggleVisualsByTags[toggleKey].Contains(gameObject);
            }

            return false;
        }

        private bool IsSpawnType(BuildingSpawn buildingSpawn, BuildingSpawnType? type = null)
        {
            if (type == null)
            {
                return true;
            }

            return buildingSpawn.type == type.Value;
        }

        public void OnToggleDisplayPavings(bool shouldDisplay)
        {
            string groupKey = BuildingSpawnType.Paving.ToString();

            if (this.toggleVisualsByTags.ContainsKey(groupKey))
            {
                List<GameObject> pavingVisuals = this.toggleVisualsByTags[groupKey];

                foreach (GameObject visual in pavingVisuals)
                {
                    visual.SetActive(shouldDisplay);
                }
            }
        }

        public void OnToggleDisplayClaimRadius(bool shouldDisplay)
        {
            string groupKey = ToggleKeyClaimTile;

            if (this.toggleVisualsByTags.ContainsKey(groupKey))
            {
                List<GameObject> pavingVisuals = this.toggleVisualsByTags[groupKey];

                foreach (GameObject visual in pavingVisuals)
                {
                    visual.SetActive(shouldDisplay);
                }
            }
        }

        public void MoveSelectedPositions(List<(HexCoordinates, HexCoordinates)> positionMovements)
        {
            foreach (var moveInfo in positionMovements)
            {
                var originalPosition = moveInfo.Item1;
                var newPosition = moveInfo.Item2;

                var offsetCoordinatesOriginal = originalPosition - interiorToolSceneManager.CenterCoordinates.Value;
                var offsetCoordinatesNew = newPosition - interiorToolSceneManager.CenterCoordinates.Value;

                BuildingSpawnType? spawnType = null;

                var objsAtPosition = this.deletableObjects.Where(x => x.XZ.EqualPositions(offsetCoordinatesOriginal))
                                                      .ToList();

                var buildingSpawns = StaticDataCache<BuildingSpawn>.Get()
                                                                   .Where(x => this.ActiveBuilding.id == x.building?.id &&
                                                                               offsetCoordinatesOriginal.EqualPositions(x.spawnOffset));

                foreach (var so in buildingSpawns)
                {
                    so.spawnOffset = offsetCoordinatesNew;
                }

                var displayPositionOriginal = interiorToolSceneManager.CenterCoordinates.Value + offsetCoordinatesOriginal;
                var displayPositionNew = interiorToolSceneManager.CenterCoordinates.Value + offsetCoordinatesNew;

                //get new position
                var newPositionDelta = displayPositionNew.ToWorldPosition() - displayPositionOriginal.ToWorldPosition();

                for (var i = 0; i < objsAtPosition.Count; i++)
                {
                    var item = objsAtPosition[i];
                    item.XZ = offsetCoordinatesNew;
                    item.Obj.transform.position += newPositionDelta;
                }
            }
            ;
        }
    }

    public delegate void InteriorSceneClickDelegate(HexCoordinates coordinates);
    public delegate void InteriorScenePreviewClickDelegate(XZ offset, HexDirection hexDirection);

    public enum InteriorSceneClickMode
    {
        BuildingSpawnToolMode, // will not need because only one mode is active
    }

    public enum BuildingSpawnToolManagerMode
    {
        SelectObject,
        PlaceNewBuildingSpawn,
    }
}