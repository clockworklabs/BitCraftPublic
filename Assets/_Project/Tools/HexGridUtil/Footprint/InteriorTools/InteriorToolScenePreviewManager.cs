using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.GameSystems.AssetManagement;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;
using BitCraft;
using BitCraft.StaticData;
using static BitCraft.StaticData.ResourceClump;

namespace HexGridUtil
{
    public class InteriorToolScenePreviewManager : MonoBehaviour
    {
        public bool IsPreviewing => this.previewModelInstance != null;
        public event InteriorScenePreviewClickDelegate OnClickPreview; // Fires offset, not display coordinates
        public event InteriorScenePreviewClickDelegate OnClickPreviewFireOnce; // Fires offset, not display coordinates

        [SerializeField]
        private InteriorToolSceneManager interiorToolSceneManager;

        [SerializeField]
        public FootprintTileMarkerCreationTool tileMarkerCreationTool;

        [SerializeField]
        private HexCoordinates currentHoverCoordinates;
        public HexCoordinates CurrentHoverCoordinates => currentHoverCoordinates;

        [SerializeField]
        public HexDirection currentHexDirection;

        [SerializeField]
        private string data;

        [SerializeField]
        private int? buildingId;

        [SerializeField]
        private int? resourceClumpId;

        [SerializeField]
        private int? resourceId;

        [SerializeField]
        private int? lootChestId;

        [SerializeField]
        private int? npcId;

        [SerializeField]
        private int? pavingId;

        [SerializeField]
        public InteriorToolPreviewModel previewModelPrefab;

        [SerializeField]
        private InteriorToolPreviewModel previewModelInstance;

        [SerializeField]
        private GameObject previewTextContainer;
        private TMP_Text hintText;
        private string defaultHintText;
        private string modelDisplayName;
        private int modelCreatedFrameCount;

        // Repositories
        private IEnumerable<Building> buildings => StaticDataCache<Building>.Get();
        private IEnumerable<Resource> resources => StaticDataCache<Resource>.Get();
        private IEnumerable<ResourceClump> resourceClumps => StaticDataCache<ResourceClump>.Get();
        private IEnumerable<LootChest> lootChests => StaticDataCache<LootChest>.Get();
        private IEnumerable<Paving> pavings => StaticDataCache<Paving>.Get();

        private void Awake()
        {
            this.hintText = this.previewTextContainer.GetComponentInChildren<TMP_Text>(true);
            this.defaultHintText = this.hintText.text;
        }

        private void Update()
        {
            this.previewTextContainer.SetActive(this.IsPreviewing);

            string modelId = string.Empty;

            if (this.buildingId.HasValue)
            {
                modelId = $"Building {this.modelDisplayName} ID: ({this.buildingId})";
            }

            if (this.resourceId.HasValue)
            {
                modelId = $"Resource {this.modelDisplayName} ID: ({this.resourceId})";
            }

            if (this.resourceClumpId.HasValue)
            {
                modelId = $"Resource Clump {this.modelDisplayName} ID: ({this.resourceClumpId})";
            }

            if (this.lootChestId.HasValue)
            {
                modelId = $"Loot Chest {this.modelDisplayName} ID: ({this.lootChestId})";
            }

            if (this.npcId.HasValue)
            {
                modelId = $"NPC {this.modelDisplayName} ID: ({this.npcId})";
            }

            if (this.pavingId.HasValue)
            {
                modelId = $"Paving {this.modelDisplayName} ID: ({this.pavingId})";
            }

            if (this.interiorToolSceneManager.SelectedInstanceBuildingIdToPlace.HasValue)
            {
                modelId = $"Building {this.modelDisplayName} ID: ({this.interiorToolSceneManager.SelectedInstanceBuildingIdToPlace})";
            }

            if (this.resourceId.HasValue)
            {
                modelId = $"Resource {this.modelDisplayName} ID: ({this.resourceId})";
            }

            if (this.resourceClumpId.HasValue)
            {
                modelId = $"Resource Clump {this.modelDisplayName} ID: ({this.resourceClumpId})";
            }

            if (this.lootChestId.HasValue)
            {
                modelId = $"Loot Chest {this.modelDisplayName} ID: ({this.lootChestId})";
            }

            string fullHintText = $"{this.defaultHintText}\nPlacing {modelId}\nOffset: {(this.currentHoverCoordinates - this.interiorToolSceneManager.CenterCoordinatesRaw).ToString()}\nDirection: (int) {(int)this.currentHexDirection} == {this.currentHexDirection.ToDisplayString()} == {this.currentHexDirection.ToEulerForTiles()}";
            this.hintText.text = fullHintText;
        }

        [Button]
        private void StartPreviewBuilding()
        {
            LoadBuildingModel(this.buildingId.Value);
        }

        public void RotateLeft()
        {
            Debug.Log($"[Preview Manager] [Rotation] RotateLeft() : current : {this.currentHexDirection.ToString()}, previous : {this.currentHexDirection.Previous().Previous().ToString()}, next : {this.currentHexDirection.Next().Next()}");

            this.currentHexDirection = this.previewModelInstance != null && this.previewModelInstance.IsClumpPlacement
                ? (HexDirection)(((int)this.currentHexDirection + 5) % 6)
                : this.currentHexDirection.Previous().Previous();


            ApplyRotationOnPreview(this.previewModelInstance);
        }

        public void RotateRight()
        {
            Debug.Log($"[Preview Manager] [Rotation] RotateRight() : current : {this.currentHexDirection.ToString()}, previous : {this.currentHexDirection.Previous().Previous().ToString()}, next : {this.currentHexDirection.Next().Next()}");

            this.currentHexDirection = this.previewModelInstance != null && this.previewModelInstance.IsClumpPlacement
                ? (HexDirection)(((int)this.currentHexDirection + 1) % 6)
                : this.currentHexDirection.Next().Next();

            ApplyRotationOnPreview(this.previewModelInstance);
        }

        private void ApplyRotationOnPreview(InteriorToolPreviewModel previewModel)
        {
            ApplyRotationOnPreview(previewModel, this.currentHexDirection);
        }

        private static void ApplyRotationOnPreview(InteriorToolPreviewModel previewModel, HexDirection hexDirection)
        {
            if (previewModel == null)
            {
                return;
            }

            previewModel.CurrentDirection = hexDirection;
            if (previewModel.ApplyClumpRotation != null)
            {
                previewModel.ApplyClumpRotation(hexDirection);
                return;
            }

            // Clump placements store a count of 60-degree turns, rather than a HexDirection.
            var modelDirection = previewModel.IsClumpPlacement
                ? GetResourceClumpDirection(HexDirection.Ne, (int)hexDirection)
                : hexDirection;
            previewModel.ModelPreview.localRotation = modelDirection.ToQuaternion();
            // The server rotates footprint coordinates independently of model facing.
            previewModel.FootprintPreview.localEulerAngles = new Vector3(0, ((int)modelDirection / 2) * 60, 0);
        }

        internal static HexDirection GetResourceClumpDirection(HexDirection parentDirection, int placementDirection)
        {
            // Match spawn_interior_resource: next_flat is applied once per stored turn.
            var direction = parentDirection;
            for (int i = 0; i < placementDirection; i++)
            {
                direction = direction.NextFlat();
            }
            return direction;
        }

        // Confirm the placement
        public void OnMouseClickOnGrid(HexCoordinates worldCoordinates)
        {
            if (!this.IsPreviewing)
            {
                return;
            }

            XZ offset = worldCoordinates - this.interiorToolSceneManager.CenterCoordinates.Value;
            this.OnClickPreview?.Invoke(offset, this.currentHexDirection);
            this.OnClickPreviewFireOnce?.Invoke(offset, this.currentHexDirection);
            this.OnClickPreviewFireOnce = null;

            this.interiorToolSceneManager.SelectedInstanceBuildingIdToPlace = this.buildingId;
            this.interiorToolSceneManager.SelectedInstanceResourceClumpsIdToPlace = this.resourceClumpId;
            this.interiorToolSceneManager.SelectedInstanceResourceIdToPlace = this.resourceId;
            this.interiorToolSceneManager.SelectedInstanceLootChestIdToPlace = this.lootChestId;
            this.interiorToolSceneManager.SelectedInstancePavingIdToPlace = this.pavingId;

            this.interiorToolSceneManager.PreviewDirection = this.currentHexDirection;
            this.interiorToolSceneManager.OnMouseClickOnGrid(worldCoordinates);
            this.interiorToolSceneManager.PreviewDirection = null;

            // ClearAll();
        }

        public void OnMouseMovementOnGrid(HexCoordinates coordinates)
        {
            this.currentHoverCoordinates = coordinates;
            this.data = coordinates.ToString();

            if (this.previewModelInstance != null)
            {
                // Position
                Vector3 worldPosition = this.currentHoverCoordinates.ToCenterPosition();
                this.previewModelInstance.transform.position = worldPosition;
            }
        }

        public void ClearAll()
        {
            bool toIgnore = Time.frameCount - this.modelCreatedFrameCount < 5; // at least wait for 5 frames to avoid double clicking
            Debug.Log($"InteriorToolScenePreviewManager.ClearAll(): toIgnore: {toIgnore}");

            if (toIgnore)
            {
                return;
            }

            if (this.previewModelInstance != null && this.previewModelInstance.gameObject != null)
            {
                Debug.Log($"InteriorToolScenePreviewManager.ClearAll(): Destroying previous this.previewModelInstance: {this.previewModelInstance.name}");
                DestroyImmediate(this.previewModelInstance.gameObject);
            }
            this.previewModelInstance = null;
            this.buildingId = -1;
            this.resourceId = null;
            this.resourceClumpId = null;
            this.lootChestId = null;
            this.pavingId = null;

            this.OnClickPreviewFireOnce = null;
        }

        public void LoadBuildingModel(int buildingId)
        {
            ClearAll();

            this.buildingId = buildingId;

            if (this.IsPreviewing)
            {
                return;
            }

            Building modelData = this.buildings.FirstOrDefault(x => x.id == buildingId);

            if (modelData == null)
            {
                return;
            }

            this.modelDisplayName = modelData.buildingName;
            string prefabKey = modelData.modelAssetName;

            this.previewModelInstance = InstantiatePreviewInstanceWithTimestamp();
            this.previewModelInstance.InstanceType = InstanceTypeCode.Building;
            this.previewModelInstance.name = $"[Building] {this.previewModelInstance.name} {this.modelDisplayName}";

            Assert.IsNotNull(this.previewModelInstance);
            Debug.Log($"LoadResourceClumpModel(): Instantiated InteriorToolPreviewModel with name {this.previewModelInstance.name}");

            if (string.IsNullOrWhiteSpace(prefabKey))
            {
                return;
            }

            AddressableAssetsManager.LoadPrefab(prefabKey, (nullablePrefab) =>
            {
                if (nullablePrefab)
                {
                    GameObject model = Instantiate(nullablePrefab);
                    model.transform.SetParent(this.previewModelInstance.ModelPreview, false);
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;

                    // Position
                    Vector3 worldPosition = this.currentHoverCoordinates.ToCenterPosition();
                    this.previewModelInstance.transform.position = worldPosition;

                    // Rotation
                    this.currentHexDirection = InteriorToolSceneManager.GetDefaultDirectionForType(InteriorToolMode1.PlaceBuilding);
                    ApplyRotationOnPreview(this.previewModelInstance);

                    List<Footprint.Tile> tiles = new List<Footprint.Tile>(modelData.footprint.tiles);

                    BuildingClaim buildingClaim = StaticDataCache<BuildingClaim>.Get().SingleOrDefault(x => x.building.id == buildingId);
                    if (buildingClaim != null)
                    {
                        AppendClaimRadiusFootprint(tiles, buildingClaim);
                    }

                    foreach (Footprint.Tile tile in tiles)
                    {
                        FootprintMarker marker = this.tileMarkerCreationTool.InstantiateMarker(tile);
                        marker.transform.SetParent(this.previewModelInstance.FootprintPreview.transform, false);

                        marker.transform.position += new Vector3(0, 0.002f, 0);
                        marker.transform.localScale *= 0.8f;
                    }

                    // Debug.Log($"[Model] InteriorToolSceneManager.LoadBuildingModel(): Loaded {instantiated.name} with {prefabKey} from spawn: {JsonConvert.SerializeObject(spawn)}, modelData {JsonConvert.SerializeObject(modelData)}");
                }
            });
        }

        [Button]
        public void LoadResourceClumpModel(int resourceClumpId)
        {
            ClearAll();

            this.resourceClumpId = resourceClumpId;

            if (this.IsPreviewing)
            {
                return;
            }

            ResourceClump resourceClump = this.resourceClumps.FirstOrDefault(x => x.id == resourceClumpId);

            if (resourceClump == null)
            {
                return;
            }

            this.currentHexDirection = InteriorToolSceneManager.GetDefaultDirectionForType(InteriorToolMode1.PlaceResourceClumps);
            this.modelDisplayName = resourceClump.DisplayName;

            this.previewModelInstance = SpawnResourceClumps(this.previewModelPrefab, this.tileMarkerCreationTool, resourceClump, this.currentHoverCoordinates, this.currentHexDirection, null);
        }

        public static InteriorToolPreviewModel SpawnResourceClumps(InteriorToolPreviewModel prefab, FootprintTileMarkerCreationTool tileMarkerCreationTool, ResourceClump resourceClump, HexCoordinates parentCoordinates, HexDirection parentDirection, Action<List<FootprintMarker>> onCompleteLoadingObjects)
        {
            if (resourceClump == null)
            {
                return null;
            }

            InteriorToolPreviewModel previewModelInstance = Instantiate(prefab);
            previewModelInstance.name = $"[Resource Clump] {previewModelInstance.name} {resourceClump.DisplayName}";
            previewModelInstance.transform.localPosition = parentCoordinates.ToCenterPosition();
            previewModelInstance.InstanceType = InstanceTypeCode.Resource;

            // Keep the containers unrotated: tile positions and model facing use different rules.
            previewModelInstance.ModelPreview.localRotation = Quaternion.identity;
            previewModelInstance.FootprintPreview.localRotation = Quaternion.identity;
            previewModelInstance.ApplyClumpRotation = _ => { };

            ApplyRotationOnPreview(previewModelInstance, parentDirection);

            Assert.IsNotNull(previewModelInstance);
            Debug.Log($"LoadResourceClumpModel(): Instantiated InteriorToolPreviewModel with name {previewModelInstance.name}");

            List<FootprintMarker> instantiatedMarkers = new List<FootprintMarker>();

            // spawn children
            foreach (Placement placement in resourceClump.placements)
            {
                if (placement.resource == null)
                {
                    continue;
                }

                Placement placementCopy = placement;

                Resource resource = placement.resource;
                string prefabKey = resource.modelAssetName;

                if (string.IsNullOrWhiteSpace(prefabKey))
                {
                    continue;
                }

                AddressableAssetsManager.LoadScriptableObject<ResourceModels>(prefabKey, (nullableScriptableObject) =>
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
                            if (previewModelInstance == null)
                            {
                                return;
                            }

                            GameObject instantiatedResourceModel = Instantiate(toSpawn);
                            instantiatedResourceModel.name = $"[Resource Clump] {prefabKey}";
                            instantiatedResourceModel.transform.SetParent(previewModelInstance.ModelPreview, false);

                            GameObject instantiatedResourceFootprint = new GameObject($"[Resource Clump] {prefabKey}");
                            instantiatedResourceFootprint.transform.SetParent(previewModelInstance.FootprintPreview, false);

                            // Random directions cannot be predicted from static data. Keep a representative
                            // facing stable while rotating this preview, without changing the saved -1.
                            var randomDirection = placementCopy.direction == -1
                                ? HexDirectionExtensions.Flat[UnityEngine.Random.Range(0, 6)]
                                : HexDirection.Ne;
                            void ApplyPlacementRotation(HexDirection direction)
                            {
                                int steps = (int)direction / 2;
                                var position = placementCopy.xz.RotateAround(new XZ(0, 0), steps).ToWorldPosition();
                                instantiatedResourceModel.transform.localPosition = position;
                                var facing = placementCopy.direction == -1
                                    ? randomDirection
                                    : GetResourceClumpDirection(direction, placementCopy.direction);
                                instantiatedResourceModel.transform.localRotation = facing.ToQuaternion();

                                instantiatedResourceFootprint.transform.localPosition = position;
                                // ResourceState::spawn creates the footprint using the final resource facing.
                                instantiatedResourceFootprint.transform.localEulerAngles = new Vector3(0, ((int)facing / 2) * 60, 0);
                            }
                            previewModelInstance.ApplyClumpRotation += ApplyPlacementRotation;
                            ApplyPlacementRotation(previewModelInstance.CurrentDirection);

                            Debug.Log($"LoadResourceClumpModel(): Assigning ResourceModels to InteriorToolPreviewModel");

                            Assert.IsNotNull(instantiatedResourceModel);
                            Assert.IsNotNull(previewModelInstance);

                            // Empty footprints intentionally have no marker. Adding a fallback tile here
                            // adds a renderer, text and material instance for every such resource.
                            foreach (Footprint.Tile tile in resource.footprint.tiles ?? Enumerable.Empty<Footprint.Tile>())
                            {
                                FootprintMarker marker = tileMarkerCreationTool.InstantiateMarker(tile);
                                marker.transform.SetParent(instantiatedResourceFootprint.transform, false);
                                marker.name = $"{marker.name} {tile.ToString()}";

                                marker.Placement = placement;
                                marker.ResourceClumpsToDelete.Add(instantiatedResourceModel);
                                marker.ResourceClumpsToDelete.Add(instantiatedResourceFootprint);

                                marker.CustomData = placement.GetListLabel();

                                instantiatedMarkers.Add(marker);
                            }
                        }
                    }

                    onCompleteLoadingObjects?.Invoke(instantiatedMarkers);
                });
            }

            return previewModelInstance;
        }

        private InteriorToolPreviewModel InstantiatePreviewInstanceWithTimestamp()
        {
            InteriorToolPreviewModel model = Instantiate(this.previewModelPrefab);
            this.modelCreatedFrameCount = Time.frameCount;

            return model;
        }

        public void LoadLootChestModel(int lootChestId)
        {
            ClearAll();

            this.lootChestId = lootChestId;

            if (this.IsPreviewing)
            {
                return;
            }

            LootChest modelData = this.lootChests.FirstOrDefault(x => x.id == lootChestId);

            if (modelData == null)
            {
                return;
            }

            this.modelDisplayName = modelData.DisplayName;
            string prefabKey = modelData.prefabAddress;

            if (string.IsNullOrWhiteSpace(prefabKey))
            {
                return;
            }

            this.previewModelInstance = InstantiatePreviewInstanceWithTimestamp();
            this.previewModelInstance.name = $"[LootChest] {this.previewModelInstance.name} {this.modelDisplayName}";
            this.previewModelInstance.InstanceType = InstanceTypeCode.LootChest;

            Assert.IsNotNull(this.previewModelInstance);
            Debug.Log($"LoadResourceClumpModel(): Instantiated InteriorToolPreviewModel with name {this.previewModelInstance.name}");

            AddressableAssetsManager.LoadPrefab(prefabKey, (nullablePrefab) =>
            {
                if (nullablePrefab)
                {
                    GameObject model = Instantiate(nullablePrefab);
                    model.transform.SetParent(this.previewModelInstance.ModelPreview, false);
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;

                    // Position
                    Vector3 worldPosition = this.currentHoverCoordinates.ToCenterPosition();
                    this.previewModelInstance.transform.position = worldPosition;

                    // Rotation
                    this.currentHexDirection = InteriorToolSceneManager.GetDefaultDirectionForType(InteriorToolMode1.PlaceLootChest);
                    ApplyRotationOnPreview(this.previewModelInstance);

                    FootprintMarker marker = this.tileMarkerCreationTool.InstantiateMarker(new XZ(0, 0), FootprintMode.Hitbox);
                    marker.transform.SetParent(this.previewModelInstance.FootprintPreview.transform, false);
                }
            });
        }

        public void LoadBuildingSpawnModel(int id, string displayName, string prefabKey, InstanceTypeCode instanceTypeCode, BuildingSpawnType buildingSpawnType)
        {
            ClearAll();

            Debug.Log($"LoadBuildingSpawnModel(): '{this.IsPreviewing}', '{displayName}', '{prefabKey}', '{instanceTypeCode.ToString()}'");

            if (this.IsPreviewing)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(prefabKey))
            {
                return;
            }

            this.previewModelInstance = InstantiatePreviewInstanceWithTimestamp();
            this.previewModelInstance.name = $"[Preview] {this.previewModelInstance.name} {displayName}";
            this.previewModelInstance.InstanceType = instanceTypeCode;

            Assert.IsNotNull(this.previewModelInstance);
            Debug.Log($"LoadResourceClumpModel(): Instantiated InteriorToolPreviewModel with name {this.previewModelInstance.name}");

            if (instanceTypeCode == InstanceTypeCode.Resource)
            {
                AddressableAssetsManager.LoadScriptableObject<ResourceModels>(prefabKey, (nullableScriptableObject) =>
                {
                    Assert.IsNotNull(nullableScriptableObject, prefabKey);

                    if (nullableScriptableObject != null)
                    {
                        GameObject toSpawn = nullableScriptableObject.available;

                        if (toSpawn == null)
                        {
                            toSpawn = nullableScriptableObject.depleted;
                        }

                        Assert.IsNotNull(toSpawn, prefabKey);

                        if (toSpawn != null)
                        {
                            SpawnPrefab(toSpawn);
                        }
                    }
                });
            }
            else
            {
                AddressableAssetsManager.LoadPrefab(prefabKey, (nullablePrefab) =>
                {
                    if (nullablePrefab)
                    {
                        SpawnPrefab(nullablePrefab);
                    }
                });
            }

            Footprint footprint = new Footprint();

            switch (buildingSpawnType)
            {
                case BuildingSpawnType.TravelerCamp:
                case BuildingSpawnType.Building:
                    {
                        Building spawnItem = StaticDataCache<Building>.Get().Single(x => x.id == id);
                        footprint = new Footprint() { tiles = new List<Footprint.Tile>(spawnItem.footprint.tiles) };

                        // This will display the hints
                        this.buildingId = id;
                        this.modelDisplayName = spawnItem?.DisplayName;

                        BuildingClaim buildingClaim = StaticDataCache<BuildingClaim>.Get().SingleOrDefault(x => x.building.id == spawnItem.id);
                        if (buildingClaim != null)
                        {
                            AppendClaimRadiusFootprint(footprint.tiles, buildingClaim);
                        }

                        break;
                    }
                case BuildingSpawnType.Chest:
                    {
                        footprint = new Footprint() { tiles = new List<Footprint.Tile>() { new Footprint.Tile(new XZ(0, 0), FootprintType.Hitbox) } };

                        // This will display the hints
                        this.lootChestId = id;
                        this.modelDisplayName = StaticDataCache<LootChest>.Get().FirstOrDefault(x => x.id == id)?.DisplayName;

                        break;
                    }
                case BuildingSpawnType.Resource:
                    {
                        Resource spawnItem = StaticDataCache<Resource>.Get().Single(x => x.id == id);
                        footprint = new Footprint() { tiles = new List<Footprint.Tile>() { new Footprint.Tile(new XZ(0, 0), FootprintType.Hitbox) } };

                        // This will display the hints
                        this.resourceId = id;
                        this.modelDisplayName = spawnItem?.DisplayName;

                        break;
                    }
                case BuildingSpawnType.StationaryNpc:
                    {
                        footprint = new Footprint() { tiles = new List<Footprint.Tile>() { new Footprint.Tile(new XZ(0, 0), FootprintType.Hitbox) } };

                        // This will display the hints
                        this.npcId = id;
                        this.modelDisplayName = StaticDataCache<Npc>.Get().FirstOrDefault(x => x.id == id)?.DisplayName;

                        break;
                    }
                case BuildingSpawnType.Paving:
                    {
                        footprint = new Footprint() { tiles = new List<Footprint.Tile>() { new Footprint.Tile(new XZ(0, 0), FootprintType.Walkable) } };

                        // This will display the hints
                        this.pavingId = id;
                        this.modelDisplayName = StaticDataCache<Paving>.Get().FirstOrDefault(x => x.id == id)?.DisplayName;

                        break;
                    }
                default:
                    {
                        throw new Exception($"Unexpected case : {buildingSpawnType.ToString()}");
                    }
            }

            SpawnFootprints(footprint);

            void SpawnPrefab(GameObject prefab)
            {
                GameObject model = Instantiate(prefab);
                model.transform.SetParent(this.previewModelInstance.ModelPreview, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                // Position
                Vector3 worldPosition = this.currentHoverCoordinates.ToCenterPosition();
                this.previewModelInstance.transform.position = worldPosition;

                // Rotation
                this.currentHexDirection = InteriorToolSceneManager.GetDefaultDirectionForType(InteriorToolMode1.PlaceLootChest);
                ApplyRotationOnPreview(this.previewModelInstance);
            }

            void SpawnFootprints(Footprint footprintSource)
            {
                List<Footprint.Tile> tileOffsetPositions = footprintSource.tiles;

                foreach (Footprint.Tile tileOffsetPosition in tileOffsetPositions)
                {
                    FootprintMarker marker = SpawnMarkersAtWorldPosition(tileOffsetPosition, this.previewModelInstance.FootprintPreview.transform);

                    marker.transform.position += new Vector3(0, 0.002f, 0);
                    marker.transform.localScale *= 0.8f;
                }
            }

            FootprintMarker SpawnMarkersAtWorldPosition(Footprint.Tile tile, Transform parent, XZ? spawnRemovalKey = null)
            {
                XZ offsetKey = tile.xz;

                FootprintMarker marker = this.interiorToolSceneManager.TileMarkerCreationTool.InstantiateMarker(tile);
                Vector3 offset = marker.transform.position;

                marker.transform.SetParent(parent, false);
                marker.transform.localPosition = offset;
                marker.name = $"{marker.name} at Key {offsetKey.ToString()}";

                return marker;
            }
        }

        private void AppendClaimRadiusFootprint(List<Footprint.Tile> footprintTiles, BuildingClaim buildingClaim)
        {
            if (!this.interiorToolSceneManager.ToggleShowClaimRadiusFootprints.isOn)
            {
                return;
            }

            IEnumerable<HexCoordinates> claimRadius = HexCoordinates.CoordinatesInRadius(new HexCoordinates(0, 0, 0), buildingClaim.radius);

            foreach (HexCoordinates coordinates in claimRadius)
            {
                if (footprintTiles.Where(x => x.EqualPositions(coordinates)).Count() == 0)
                {
                    footprintTiles.Add(new Footprint.Tile(coordinates, FootprintType.Perimeter));
                }
            }
        }

        public void LoadResourceModel(int resourceId)
        {
            ClearAll();

            this.resourceId = resourceId;

            Resource resource = this.resources.FirstOrDefault(x => x.id == resourceId);

            if (resource == null)
            {
                return;
            }

            this.modelDisplayName = resource.DisplayName;
            string prefabKey = resource.modelAssetName;

            this.previewModelInstance = InstantiatePreviewInstanceWithTimestamp();
            this.previewModelInstance.name = $"[Resource] {this.previewModelInstance.name} {this.modelDisplayName}";
            this.previewModelInstance.InstanceType = InstanceTypeCode.Resource;
            this.previewModelInstance.IsClumpPlacement = true;

            Assert.IsNotNull(this.previewModelInstance);
            Debug.Log($"LoadResourceClumpModel(): Instantiated InteriorToolPreviewModel with name {this.previewModelInstance.name}");

            if (string.IsNullOrWhiteSpace(prefabKey) == false)
            {
                AddressableAssetsManager.LoadScriptableObject<ResourceModels>(prefabKey, (nullableScriptableObject) =>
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
                            GameObject model = Instantiate(toSpawn);
                            model.transform.SetParent(this.previewModelInstance.ModelPreview, false);
                            model.transform.localPosition = Vector3.zero;
                            model.transform.localRotation = Quaternion.identity;

                            // Position
                            Vector3 worldPosition = this.currentHoverCoordinates.ToCenterPosition();
                            this.previewModelInstance.transform.position = worldPosition;

                            // Rotation
                            this.currentHexDirection = InteriorToolSceneManager.GetDefaultDirectionForType(InteriorToolMode1.PlaceResource);
                            ApplyRotationOnPreview(this.previewModelInstance);

                            foreach (Footprint.Tile tile in resource.footprint.tiles)
                            {
                                FootprintMarker marker = this.tileMarkerCreationTool.InstantiateMarker(tile);
                                marker.transform.SetParent(this.previewModelInstance.FootprintPreview.transform, false);
                            }
                        }
                    }
                });
            }
        }

        public void LoadPavingModel(int pavingId)
        {
            ClearAll();

            this.pavingId = pavingId;

            Paving paving = this.pavings.FirstOrDefault(x => x.id == pavingId);

            Assert.IsNotNull(paving, $"pavingId: {pavingId}");

            if (paving == null)
            {
                return;
            }

            InteriorToolAsset data = paving;

            this.modelDisplayName = data.DisplayName;
            string prefabKey = data.prefabAssetName;

            this.previewModelInstance = InstantiatePreviewInstanceWithTimestamp();
            this.previewModelInstance.name = $"[Paving] {this.previewModelInstance.name} {this.modelDisplayName}";
            this.previewModelInstance.InstanceType = InstanceTypeCode.Building;

            Assert.IsNotNull(this.previewModelInstance);
            Debug.Log($"LoadPavingClumpModel(): Instantiated InteriorToolPreviewModel with name {this.previewModelInstance.name}");

            Assert.IsFalse(string.IsNullOrWhiteSpace(prefabKey), $"pavingId: {pavingId}");

            AddressableAssetsManager.LoadPrefab(prefabKey, (nullablePrefab) =>
            {
                Assert.IsTrue(nullablePrefab, $"pavingId: {pavingId}, prefabKey: {prefabKey}");

                GameObject model = Instantiate(nullablePrefab);
                model.transform.SetParent(this.previewModelInstance.ModelPreview, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                // Position
                Vector3 worldPosition = this.currentHoverCoordinates.ToCenterPosition();
                this.previewModelInstance.transform.position = worldPosition;

                // Rotation
                this.currentHexDirection = InteriorToolSceneManager.GetDefaultDirectionForType(InteriorToolMode1.PlaceBuilding);
                ApplyRotationOnPreview(this.previewModelInstance);

                List<Footprint.Tile> tiles = new List<Footprint.Tile>() { new Footprint.Tile(0, 0, FootprintType.Walkable) };
                IEnumerable<XZ> footprintOffsets = tiles.Select(x => x.xz);

                foreach (Footprint.Tile tile in tiles)
                {
                    FootprintMarker marker = this.tileMarkerCreationTool.InstantiateMarker(tile);
                    marker.transform.SetParent(this.previewModelInstance.FootprintPreview.transform, false);
                }

                // Debug.Log($"[Model] InteriorToolSceneManager.LoadBuildingModel(): Loaded {instantiated.name} with {prefabKey} from spawn: {JsonConvert.SerializeObject(spawn)}, modelData {JsonConvert.SerializeObject(modelData)}");
            });
        }

        public void ResetOnClickPreview()
        {
            this.OnClickPreview = null;
        }

        public enum InstanceTypeCode
        {
            Resource = 1,
            Building = 2,
            LootChest = 3,
        }
    }
}