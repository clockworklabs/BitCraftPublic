using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;
using BitCraft.VFX;
using System.Threading;

namespace BitCraft
{
    class FootprintRenderer : MonoBehaviour
    {
        public enum FootprintVisualType
        {
            Building,
            BuildingInvalid,
            Perimeter,
            PerimeterInvalid,
        }

        [Serializable]
        public struct FootprintMaterialInfo
        {
            public FootprintVisualType Type;
            public Material Mat;
        }

        private static FootprintRenderer Instance { get; set; }

        [SerializeField]
        private FootprintMaterialInfo[] _footprintMaterials;

        private Dictionary<FootprintVisualType, Material> _footprintMatsDict;

        private Dictionary<ulong, List<(VfxInstance gameObject, Renderer renderer)>> _footprints = new Dictionary<ulong, List<(VfxInstance gameObject, Renderer renderer)>>();
        private Dictionary<int, (SmallHexTile, VfxInstance)> _tileFootprints = new Dictionary<int, (SmallHexTile, VfxInstance)>();

        private Dictionary<ulong, List<(VfxInstance gameObject, Renderer renderer)>> _debugFootprints = new Dictionary<ulong, List<(VfxInstance gameObject, Renderer renderer)>>();
        private static Coroutine hideDebugCoroutine = null;

        public enum TileFootprintType
        {
            Paving,
            PillarShaping
        }
        private TileFootprintType _tileFootprintType { get; set; }

        private void Awake()
        {
            Instance = this;

            _footprintMatsDict = new Dictionary<FootprintVisualType, Material>(_footprintMaterials.Length);
            foreach (var matInfo in _footprintMaterials)
            {
                _footprintMatsDict.Add(matInfo.Type, matInfo.Mat);
            }

        }


        private BuildingState GetBuildingState(ulong entityId)
        {
            return entityId == PlaceProjectSiteController.CurrentPseudoEntity?.EntityId ? PlaceProjectSiteController.CurrentPseudoEntity.BuildingState : null;
        }

        private ResourceState GetResourceState(ulong entityId)
        {
            return entityId == PlaceProjectSiteController.CurrentPseudoEntity?.EntityId ? PlaceProjectSiteController.CurrentPseudoEntity.ResourceState : null;
        }

        private static SmallHexTile GetLocation(ulong entityId)
        {
            return entityId == PlaceProjectSiteController.CurrentPseudoEntity?.EntityId ? PlaceProjectSiteController.CurrentPseudoEntity.Location : GameState.Coordinates(entityId);
        }

        public static void AddPseudoFootprint(IPseudoEntity pseudoEntity, bool allowPartiallySubmerged)
        {
            if (!Instance._footprints.ContainsKey(pseudoEntity.EntityId))
            {
                Instance._footprints[pseudoEntity.EntityId] = new List<(VfxInstance gameObject, Renderer renderer)>();
                for (int i = 0; i < pseudoEntity.FootprintCount; i++)
                {
                    Instance._footprints[pseudoEntity.EntityId].Add(CreateFootprintObject());
                }
            }
            Instance.RefreshFootprints(pseudoEntity.MovedEntityId, allowPartiallySubmerged);
        }

        public static void RemoveFootprint(ulong footprintEntityId)
        {
            if (Instance._footprints.ContainsKey(footprintEntityId))
            {
                foreach (var footprint in Instance._footprints[footprintEntityId])
                {
                    footprint.gameObject.ReleaseImmediate();
                }
                Instance._footprints.Remove(footprintEntityId);
            }
            Instance.RefreshFootprints();
        }

        public static void AddResource(ulong resourceEntityId, ResourceState resourceDeposit)
        {
            if (!Instance._footprints.ContainsKey(resourceEntityId))
            {
                Instance._footprints[resourceEntityId] = new List<(VfxInstance gameObject, Renderer renderer)>();
                var resourceDesc = ResourceDesc.Get(resourceDeposit.ResourceId);
                for (int i = 0; i < resourceDesc.Footprint.Count; i++)
                {
                    Instance._footprints[resourceEntityId].Add(CreateFootprintObject());
                }
            }
            Instance.RefreshFootprints();
        }

        public static void DebugShowEntityFootprint(ulong entityId)
        {
            if (hideDebugCoroutine == null)
            {
                hideDebugCoroutine = SharedGameObject.Instance.StartCoroutine(HideDebugFootprints());
            }
            var footprint = new List<(SmallHexTile, FootprintType)>();
            if (Instance._debugFootprints.ContainsKey(entityId))
            {
                return;
            }
            Instance._debugFootprints[entityId] = new();

            if (ResourceState.TryGet(entityId, out var resourceState))
            {
                var location = GameState.Coordinates(entityId);
                footprint = resourceState.Footprint(location);
            }

            if (BuildingState.TryGet(entityId, out var buildingState))
            {
                var location = GameState.Coordinates(entityId);
                footprint = buildingState.Footprint(location);
            }

            for (int i = 0; i < footprint.Count(); i++)
            {
                var footprintObject = CreateFootprintObject();
                var (coord, type) = footprint[i];
                var elevation = GetSlantedElevation(coord);
                var tile = footprintObject.gameObject;
                tile.gameObject.transform.SetPositionAndRotation(coord.ToCenterPosition(elevation: elevation) + Vector3.up * 0.01f, Quaternion.identity);
                switch (type)
                {
                    case FootprintType.Hitbox:
                        footprintObject.renderer.material = Instance._footprintMatsDict[FootprintVisualType.BuildingInvalid];
                        break;
                    case FootprintType.Walkable:
                    case FootprintType.Platform:
                        footprintObject.renderer.material = Instance._footprintMatsDict[FootprintVisualType.Building];
                        break;
                    case FootprintType.Perimeter:
                        footprintObject.renderer.material = Instance._footprintMatsDict[FootprintVisualType.Perimeter];
                        break;
                }

                Instance._debugFootprints[entityId].Add(footprintObject);
            }

            CameraController.Instance.FootprintCamera.gameObject.SetActive(true);
        }

        public static IEnumerator HideDebugFootprints()
        {
            while (true)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    foreach (var kvp in Instance._debugFootprints)
                    {
                        foreach (var footprintObject in kvp.Value)
                        {
                            footprintObject.gameObject.ReleaseImmediate();
                        }
                    }
                    Instance._debugFootprints.Clear();
                    SharedGameObject.Instance.StopCoroutine(hideDebugCoroutine);
                    hideDebugCoroutine = null;
                    CameraController.Instance.FootprintCamera.gameObject.SetActive(false);
                    break;
                }
                yield return null;
            }
        }

        public static void AddResource(ulong footprintEntityId, ulong movedResourceEntityId)
        {
            if (!Instance._footprints.ContainsKey(footprintEntityId))
            {
                Instance._footprints[footprintEntityId] = new List<(VfxInstance gameObject, Renderer renderer)>();
                var resourceState = Instance.GetResourceState(footprintEntityId);
                var resourceDesc = BuildingDesc.Get(resourceState.ResourceId);
                for (int i = 0; i < resourceDesc.Footprint.Count; i++)
                {
                    Instance._footprints[footprintEntityId].Add(CreateFootprintObject());
                }
            }
            Instance.RefreshFootprints(movedResourceEntityId);
        }

        private static (VfxInstance gameObject, Renderer renderer) CreateFootprintObject()
        {
            var go = Vfx.CreateInstance("HexMarker", null);
            var renderer = go.GetComponentInChildren<Renderer>();
            return (go, renderer);
        }

        public static void AddTile(int id, SmallHexTile tile, TileFootprintType tileType)
        {
            Instance._tileFootprints[id] = (tile, Vfx.CreateInstance("HexMarker", null));
            Instance._tileFootprintType = tileType;
            Instance.RefreshFootprints();
        }

        public static void AddLargeTile(int id, LargeHexTile largeTile, TileFootprintType tileType)
        {
            var centerTile = largeTile.CenterTile;
            Instance._tileFootprints[id] = (centerTile, Vfx.CreateInstance("HexMarker", 3f, null));
            Instance._tileFootprintType = tileType;
            Instance.RefreshFootprints();
        }

        public static void RemoveTile(int id)
        {
            if (Instance._tileFootprints.TryGetValue(id, out var value))
            {
                value.Item2.ReleaseImmediate();
                Instance._tileFootprints.Remove(id);
            }
            Instance.RefreshFootprints();
        }

        public static void RemoveLargeTile(int id)
        {
            RemoveTile(id);
        }

        private void RefreshFootprints(ulong movedBuildingEntityId = 0, bool allowPartiallySubmerged = false)
        {
            bool enableCamera = false;
            bool invalidDimension = PlaceProjectSiteController.Instance.IsValidDimension() != null;
            foreach (var kvp in _footprints)
            {
                var center = GetLocation(kvp.Key);
                var footprint = kvp.Key == PlaceProjectSiteController.CurrentPseudoEntity?.EntityId ?
                    PlaceProjectSiteController.CurrentPseudoEntity.GetFootprint(center) :
                    new List<(SmallHexTile, FootprintType)>(1) { (center, FootprintType.Hitbox) };

                var buildingElevation = 0;
                var flatSurface = true;
                for (var i = 0; i != footprint.Count; ++i)
                {
                    var (coord, type) = footprint[i];
                    if (type != FootprintType.Perimeter)
                    {
                        var elevation = TerrainChunks.GetElevation(coord);
                        flatSurface &= buildingElevation == 0 || buildingElevation == elevation;
                        buildingElevation = elevation;
                    }
                }

                var massPlace = kvp.Key == PlaceProjectSiteController.CurrentPseudoEntity?.EntityId &&
                    PlaceProjectSiteController.CurrentPseudoEntity is PseudoPlaceable { MassPlace: true } mass ? mass : null;
                var massPreview = massPlace?.GetMassPlacementPreview(center);
                var isCompletelyBlocked = invalidDimension || (massPlace == null && !flatSurface);
                if (kvp.Key == PlaceProjectSiteController.CurrentPseudoEntity?.EntityId)
                {
                    isCompletelyBlocked |= PlaceProjectSiteController.CurrentPseudoEntity.IsValidPlacement(center, footprint, out var _) != null;
                }

                var isFloatingPlatform = PlaceProjectSiteController.CurrentPseudoEntity is PseudoBuilding { IsFloatingPlatform: true } &&
                    kvp.Key == PlaceProjectSiteController.CurrentPseudoEntity.EntityId;
                for (var i = 0; i != footprint.Count; ++i)
                {
                    var (coord, type) = footprint[i];
                    //Draw floating platform tiles just above the deck of the ghost so the placement validity stays visible
                    var elevation = isFloatingPlatform ? FloatingPlatformDesc.PlacementElevation(coord) + 0.05f : GetSlantedElevation(coord);
                    var tile = kvp.Value[i];
                    tile.gameObject.transform.position = coord.ToCenterPosition(elevation: elevation) + Vector3.up * 0.01f;
                    tile.gameObject.transform.rotation = Quaternion.identity;

                    var isPerimeter = type == FootprintType.Perimeter;
                    var isBlocked = isCompletelyBlocked;
                    if (kvp.Key == PlaceProjectSiteController.CurrentPseudoEntity?.EntityId)
                    {
                        isBlocked |= massPreview != null
                            ? massPreview[i].Error != null
                            : PlaceProjectSiteController.CurrentPseudoEntity.IsValidTilePlacement(coord, type) != null;
                    }

                    var footprintType = FootprintVisualType.Building;
                    if (isPerimeter)
                    {
                        footprintType = isBlocked ? FootprintVisualType.PerimeterInvalid : FootprintVisualType.Perimeter;
                    }
                    else if (isBlocked)
                    {
                        footprintType = FootprintVisualType.BuildingInvalid;
                    }
                    tile.renderer.material = _footprintMatsDict[footprintType];
                }
                if (footprint.Count > 0)
                {
                    enableCamera = true;
                }
            }

            foreach (var kvp in _tileFootprints)
            {
                var tileTypeId = kvp.Key;
                var coord = kvp.Value.Item1;
                var flatSurface = true;
                var elevationN = TerrainChunkState.GetSurfaceElevation(coord);
                if (!elevationN.HasValue)
                {
                    // Ignore uneven corner tiles
                    continue;
                }
                var elevation = elevationN.Value;

                var tile = kvp.Value.Item2;
                tile.transform.position = coord.ToCenterPosition(elevation) + Vector3.up * 0.01f;
                tile.transform.rotation = Quaternion.identity;

                bool isBlocked;
                var claimEntityId = PlayerActionController.Shared.ExpandingClaim;
                if (claimEntityId != 0)
                {
                    var claimOnTile = ClaimState.GetClaimDescOnTile(coord);

                    if (tileTypeId >= 0)
                    {
                        isBlocked = claimOnTile != null ||
                            ClaimTileState.DoesHaveClaimsInRadius(coord, ParametersDesc.Values.MinDistanceBetweenClaims,
                                ParametersDesc.Values.MinDistanceToNeutralClaims, claimEntityId) ||
                            !ClaimTileState.HasClaimOnNeighbor(coord, claimEntityId) ||
                            !PlayerActionController.CanClaimTile(coord, claimEntityId);
                    }
                    else
                    {
                        if (claimOnTile == null)
                        {
                            isBlocked = true;
                        }
                        else
                        {
                            var playerClaim = ClaimState.Get(claimEntityId);
                            var totem = BuildingState.Get(playerClaim.OwnerBuildingEntityId);
                            var claimRadius = totem == null ? 0 : BuildingClaimDesc.Get(totem.BuildingDescriptionId).Radius;    // If the totem is outside subscription, we can safely assume we're not unclaiming close to it
                            var totemLocation = GameState.Coordinates(playerClaim.OwnerBuildingEntityId);
                            isBlocked = claimOnTile.EntityId != claimEntityId ||
                                GameState.Coordinates(claimOnTile.OwnerBuildingEntityId).DistanceTo(coord) <= claimRadius ||
                                ClaimTileState.WouldOrphan(coord, claimEntityId);
                        }
                    }
                }
                else
                {
                    if (_tileFootprintType == TileFootprintType.Paving)
                    {
                        var paveAbility = new AbilityPavingAdd((FloatHexTile)coord, tileTypeId);
                        isBlocked = !flatSurface || (tileTypeId > 0 && !paveAbility.Evaluate(out string errorMsg)) ||
                            (tileTypeId == -1 && !PavedTileState.HasElementAtLocation(coord));
                    }
                    else
                    {
                        isBlocked = tileTypeId > 0 ||
                            (tileTypeId == -1 && !PillarShapingState.HasElementAtLocation(coord.ParentLargeTile));
                    }
                }
                var footprintType = isBlocked ? FootprintVisualType.BuildingInvalid : FootprintVisualType.Building;
                tile.GetComponentInChildren<Renderer>().material = _footprintMaterials.First(m => m.Type == footprintType).Mat;
            }
            if (_tileFootprints.Count > 0)
            {
                enableCamera = true;
            }

            CameraController.Instance.FootprintCamera.gameObject.SetActive(enableCamera);
        }

        private bool IsValid(BuildingState state, SmallHexTile coord, FootprintType footprintType, ulong movedBuildingEntityId, bool allowPartiallySubmerged, bool allowSubmerged, bool bypassClaims)
        {
            var buildingDesc = BuildingDesc.Get(state.BuildingDescriptionId);
            if (buildingDesc.HasCategory(BuildingCategory.ClaimTotem) && !string.IsNullOrEmpty(PlaceProjectSiteController.Instance.IsValidClaim()))
            {
                return false;
            }

            if (buildingDesc.HasCategory(BuildingCategory.Elevator) && !IsValidElevator(coord, state.Direction))
            {
                return false;
            }

            if (movedBuildingEntityId != 0)
            {
                var previousCoord = GetLocation(movedBuildingEntityId);
                var previousClaim = ClaimState.GetClaimDescOnTile(previousCoord);
                var newClaim = ClaimState.GetClaimDescOnTile(coord);
                if (previousClaim != newClaim)
                {
                    // Make sure we move the building inside a claim
                    return false;
                }
            }

            if (!IsValidBiome(coord))
            {
                return false;
            }

            // Detecting whether the placement is valid or not to pick the right material for the footprint cells
            return CanPlaceFootprintTile(coord, footprintType, movedBuildingEntityId, allowPartiallySubmerged, allowSubmerged, bypassClaims) == null;
        }

        public static string IsValidPlacement(List<(SmallHexTile, FootprintType)> footprint, SmallHexTile coordinates, out bool destroyResourcesWarning, ulong movedBuildingEntityId)
        {
            destroyResourcesWarning = false;
            var mainElevation = TerrainChunks.GetElevation(coordinates);

            if (movedBuildingEntityId != 0)
            {
                var previousCoord = GetLocation(movedBuildingEntityId);
                var previousClaim = ClaimState.GetClaimDescOnTile(previousCoord);
                var newClaim = ClaimState.GetClaimDescOnTile(coordinates);
                if (previousClaim != newClaim)
                {
                    // Make sure we move the building inside a claim
                    return "Can't move the building outside the claim";
                }
            }

#if !BITCRAFT_PRODUCTION
            if (CheatModes.PlaceBuilding)
            {
                return null;
            }
#endif

            for (var i = 0; i != footprint.Count; ++i)
            {
                var (coord, type) = footprint[i];
                //destroyResourcesWarning isn't currently used anywhere
                //var resourceDeposit = ResourceState.GetComponentAtLocation(coord);
                //destroyResourcesWarning |=
                //    resourceDeposit != null && ResourceDesc.Get(resourceDeposit.ResourceId).Flattenable;

                if (type != FootprintType.Perimeter)
                {
                    if (coord.IsSlantedCorner() || TerrainChunks.GetElevation(coord) != mainElevation)
                    {
                        return "Can't build over uneven ground";
                    }
                }
            }

            return null;
        }

        public static string CanPlaceFootprintTile(SmallHexTile coord, FootprintType footprintType, ulong movedBuildingEntityId, bool allowPartiallySubmerged, bool allowSubmerged, bool bypassClaims, bool requiresBuildingSupport = true)
        {
#if !BITCRAFT_PRODUCTION
            if (CheatModes.PlaceBuilding)
            {
                return null;
            }
#endif

            if (ResourceState.TryGetComponentAtLocation(coord, out var resourceDeposit))
            {
                if (FootprintTileState.IsHitbox(coord) || !resourceDeposit.Resource.Flattenable)
                {
                    return "Can't build over a blocking resource";
                }
            }
            else
            {
                if (FootprintTileState.TryGetFootprintsOnLocation(coord, out var existingFootprint))
                {
                    foreach (var f in existingFootprint)
                    {
                        if (movedBuildingEntityId == 0 || f.OwnerEntityId != movedBuildingEntityId)
                        {
                            if (!FootprintTile.IsCompatible(f.FootprintType, footprintType))
                            {
                                return "Can't build too close to another building";
                            }
                        }
                    }
                }
            }

            if (requiresBuildingSupport && footprintType != FootprintType.Perimeter && footprintType != FootprintType.Platform &&
                FloatingPlatformDesc.GetPlatformsAt(coord).Any(platform =>
                    FloatingPlatformDesc.TryGet(platform.BuildingDescriptionId, out var platformDesc) && !platformDesc.SupportsBuildings))
            {
                return "Can't build on this platform";
            }

            if (footprintType != FootprintType.Perimeter)
            {
                if (coord.Dimension != Dimensions.OVERWORLD && (!Dimensions.IsInBounds(coord) || !WorldPathFinder.IsInteriorTileWalkable(coord)))
                {
                    return "Can't build outside interior";
                }

                if (HexTerrain.IsSlantedCorner(coord))
                {
                    return "Can't build over an uneven ground";
                }
            }

            if (!allowSubmerged)
            {
                if (allowPartiallySubmerged)
                {
                    if (!TerrainChunks.IsCellPartiallyUnsubmerged(coord))
                    {
                        return "Can't build over a submerged terrain";
                    }
                }
                else
                {
                    if (TerrainChunks.IsCellSubmergedOrPartiallySubmerged(coord))
                    {
                        return "Can't build over a submerged terrain";
                    }
                }
            }

            if (!bypassClaims && !ClaimState.CanInteractWithTile(coord, ClaimPermission.Build))
            {
                return "You don't have the permission to build";
            }

            foreach (var entityId in MobileEntityState.EntityIdsOnTile(coord))
            {
                //if (DeployableStateV2.TryGet(entityId, out var _))
                //{
                //    return "Can't build over a deployable";
                //}
                if (EnemyState.TryGet(entityId, out var _))
                {
                    return "Can't build over an enemy";
                }
            }

            return null;
        }

        public static bool IsValidBiome(SmallHexTile coord)
        {
#if !BITCRAFT_PRODUCTION
            if (CheatModes.PlaceBuilding)
            {
                return true;
            }
#endif
            foreach (var biome in SpacetimeService.conn.Db.BiomeDesc.Iter())
            {
                if (biome.DisallowPlayerBuild &&
                    (!TerrainChunks.TryGetBiomePercentage(coord.ParentLargeTile, (Biome)biome.BiomeType, out var biomePercentage) ||
                     biomePercentage > 0f))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsValidElevator(SmallHexTile coord, HexDirection direction)
        {
            var neighbor = coord.Neighbor(direction);
            if (neighbor.IsCorner)
            {
                return false;
            }

            // TODO
            var isClimbAvailable = PlayerActionController.IsClimbActionAvailable((FloatHexTile)coord, neighbor.ParentLargeTile, direction.Opposite(), out _, out _, out _, out var blockedTile);
            return isClimbAvailable || blockedTile.HasValue;
        }

        private static int GetSlantedElevation(SmallHexTile coordinates)
        {
            if (coordinates.IsCorner)
            {
                var terrainCoordinates = coordinates.TerrainCoordinates();
                TerrainChunks.TryGetElevation(terrainCoordinates.Item1, out int elevation1);
                TerrainChunks.TryGetElevation(terrainCoordinates.Item2, out int elevation2);
                TerrainChunks.TryGetElevation(terrainCoordinates.Item3, out int elevation3);
                return Math.Max(Math.Max(elevation1, elevation2), elevation3);
            }
            return TerrainChunks.GetElevation(coordinates.ParentLargeTile);
        }
    }
}