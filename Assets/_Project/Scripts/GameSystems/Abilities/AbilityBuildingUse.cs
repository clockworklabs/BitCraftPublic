using BitCraft;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Collections.Generic;
using System.Linq;

public class AbilityBuildingUse : AbilityBase
{
    public override string Title
    {
        get
        {
            if (PortalState != null)
            {
                return PortalState.DestinationDimension == Dimensions.OVERWORLD ? "Leave" : "Enter";
            }
            return BuildingState.Description.Actions[ActionIndex];
        }
    }

    private ulong BuildingEntityId { get; set; }
    private int ActionIndex { get; set; }


    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    private PortalState PortalState => PortalState.Get(BuildingEntityId);

    private bool OpensCraftingStation => PortalState == null &&
        BuildingState.Description.HasCategory(BuildingCategory.Crafting) &&
        !BuildingState.Description.HasCategory(BuildingCategory.Elevator) &&
        !BuildingState.Description.HasCategory(BuildingCategory.PlayerHousing);

    protected override float ActivationRange
    {
        get
        {
            // Activation Range will be 0 for any building with no hitbox (aka farms)
            var footprint = BuildingState.Footprint(GameState.Coordinates(BuildingEntityId));
            if (footprint.All(f => f.Item2 != FootprintType.Hitbox))
            {
                return 0f;
            }
            return 1f;
        }
    }

    public static (HashSet<SmallHexTile> targets, HashSet<SmallHexTile> offLimits) Coordinates(FloatHexTile target, BuildingState buildingState)
    {
        HashSet<SmallHexTile> targetCoords = null;

        //For buildings with portals pathfind to portal tiles
        var portals = BuildingPortalDesc.GetByBuildingId(buildingState.BuildingDescriptionId)?.Where(a => InteriorPortalConnectionsDesc.GetByEntrancePortalId(a.Id) != null).ToList();
        if (portals != null && portals.Count > 0)
        {
            targetCoords = new HashSet<SmallHexTile>(portals.Count);
            foreach (var portal in portals)
            {
                if (DeployableEntity.Local != null && !portal.AllowDeployables)
                {
                    continue;
                }
                var portalSmallHexTile = target.ParentSmallTile + new SmallHexTile(portal.PosX, portal.PosZ, 0);
                portalSmallHexTile = portalSmallHexTile.RotateAround(target.ParentSmallTile, buildingState.DirectionIndex / 2);

                targetCoords.Add(portalSmallHexTile);
            }
        }

        var footprint = buildingState.Footprint(GameState.Coordinates(buildingState.EntityId));
        var hitboxes = footprint.Where(f => f.Item2 == FootprintType.Hitbox)
            .Select(f => f.Item1).ToHashSet();
        if (targetCoords == null)
        {
            if (!buildingState.Description.Unenterable)
            {
                //For enterable buildings pathfind to walkable tiles
                var walkable = footprint.Where(f => f.Item2 == FootprintType.Walkable || f.Item2 == FootprintType.Platform)
                    .Select(f => f.Item1).ToList();
                if (walkable.Count > 0)
                {
                    targetCoords = new HashSet<SmallHexTile>(walkable.Count);
                    foreach (var tile in walkable)
                    {
                        targetCoords.Add(tile);
                    }
                }
            }

            if (targetCoords == null)
            {
                //For unenterable buildings and buildings without walkable tiles use hitbox tiles
                if (hitboxes.Count > 0)
                {
                    targetCoords = hitboxes;
                }
            }

            if (targetCoords == null)
            {
                //Floating platforms only have platform tiles (players can stand on them)
                var platformTiles = footprint.Where(f => f.Item2 == FootprintType.Platform).Select(f => f.Item1).ToHashSet();
                if (platformTiles.Count > 0)
                {
                    targetCoords = platformTiles;
                }
            }

            if (targetCoords == null)
            {
                if (buildingState.Description.Unenterable)
                {
                    Log.Error($"Building {buildingState.BuildingDescriptionId} has no hitbox tiles but is unenterable");
                }
                else
                {
                    Log.Error($"Building {buildingState.BuildingDescriptionId} has no hitbox or walkable tiles");
                }

                //Use ANY tiles for pathfinding
                targetCoords = new HashSet<SmallHexTile>(footprint.Count);
                foreach (var tile in footprint)
                {
                    targetCoords.Add(tile.Item1);
                }
            }
        }
        return (targetCoords, hitboxes);
    }

    public AbilityBuildingUse(ulong buildingEntityId, int actionIndex)
    {
        BuildingEntityId = buildingEntityId;
        ActionIndex = actionIndex;
    }

    public override bool IsEnabled()
    {
        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        if (BuildingState.Description.InteractPermission == BuildingInteractionLevel.None)
        {
            // Not an interactive building
            return false;
        }

        if (!BuildingState.Description.HasAction || BuildingState.Description.Categories.Count == 0)
        {
            // No action or no building category
            return false;
        }

        if (BuildingState.Description.HasCategory(BuildingCategory.PlayerHousing))
        {
            if (ActionIndex == 0)   // "Enter my home" only appears if you do own a home
            {
                if (!PlayerHousingState.TryGet(Player.LocalEntityId, out var playerHousingState) || playerHousingState.EntranceBuildingEntityId != BuildingEntityId)
                {
                    // Not your house, cannot enter by default
                    return false;
                }
            }
        }

        if (BuildingState.Description.HasCategory(BuildingCategory.TradingPost))
        {
            if (SpacetimeService.conn.Db.NpcState.BuildingEntityId.Filter(BuildingEntityId).Any())
            {
                // Don't show Trade and Talk
                return false;
            }
        }

        return true;
    }


    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        if (PortalState != null && !PortalState.Enabled)
        {
            errorMessage = "Ruin is collapsed and is not accessible right now";
            return false;
        }

        if (!ClaimState.CanInteractWithBuilding(BuildingState, ClaimPermission.Usage) && !BuildingState.IsPortalToWhiteListedInteriorOrOverworld())
        {
            if (BuildingState.Description.InteractPermission == BuildingInteractionLevel.Empire)
            {
                errorMessage = "Only Empire Authorities can interact with Empire structures";
            }
            else
            {
                errorMessage = "You do not have permission to interact with this building";
            }
            return false;
        }


        if (PortalState != null)
        {
            if (!OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Teleport))
            {
                // Cannot enter portals until teleport is learned
                // Note: original code was blocking "Enter" action, but this should be effectively the same
                errorMessage = "You didn't learn to do that yet";
                return false;
            }

            if (DeployableEntity.Local != null && Coordinates(Target, BuildingState).targets.Count == 0)
            {
                errorMessage = "This portal does not allow deployables";
                return false;
            }

            if (DeployableEntity.Local != null && !DeployableEntity.Local.Description.CanEnterPortals)
            {
                errorMessage = "This deployable cannot enter portals";
                return false;
            }
        }

        if (BuildingState.Description.HasCategory(BuildingCategory.TownMarket) && BuildingState.ClaimEntityId == 0)
        {
            errorMessage = "This building requires a claim";
            return false;
        }

        else if (BuildingState.ClaimEntityId != 0 && !BuildingState.IsPortalToWhiteListedInteriorOrOverworld()
            && !BuildingState.Description.HasCategory(BuildingCategory.Crafting)
            && !ClaimState.CanInteractWithBuilding(BuildingState, ClaimPermission.Usage))
        {
            errorMessage = "Can't use someone else's building";
            return false;
        }

        if ((BuildingState.Description.HasCategory(BuildingCategory.Waystone) || BuildingState.Description.HasCategory(BuildingCategory.OneWayWaystone)) && BuildingState.ClaimEntityId == 0)
        {
            errorMessage = "Waystone can only be accessed when fully under a claim";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        var opensCraftingStation = OpensCraftingStation;
        if (!opensCraftingStation || Player.Local.IsMoving || Player.Local.Deployable?.IsMoving == true)
        {
            Player.Local.StopMove();
        }

        if (!opensCraftingStation && PlayerActionState.GetBaseLayer(Player.LocalEntityId).Target != BuildingEntityId)
        {
            RequestManager.Shared.PlayerCancel();
        }

        if (PortalState != null)
        {
            MainSceneController.Shared.UsePortal(BuildingEntityId);
            return;
        }

        if (BuildingState.Description.HasCategory(BuildingCategory.Elevator))
        {
            RequestManager.Shared.UseElevator(BuildingEntityId);
            return;
        }

        if (PlayerHousingState.TryGet(Player.LocalEntityId, out var playerHousingState) && playerHousingState.EntranceBuildingEntityId == BuildingEntityId)
        {
            if (ActionIndex == 0)
            {
                MainSceneController.EnterPlayerHousing(Player.LocalEntityId);
                return;
            }
        }

        UIState.OpenInterior(BuildingEntityId);
    }

    protected override bool Pathfind(Action atDestination)
    {
        // We need to pathfind inside terraforming bases, not adjacent to it
        if (BuildingState.Description.HasCategory(BuildingCategory.TerrraformingBase))
        {
            return base.Pathfind(atDestination);
        }

        var buildingTile = GameState.Coordinates(BuildingEntityId);
        var footprint = BuildingState.Footprint(buildingTile);
        if (OpensCraftingStation)
        {
            var playerTile = Player.Local.LocalFloatCoordinates.ParentSmallTile;
            // The player can craft from farther away, but approaching within one tile looks better.
            var shouldCraftFromCurrentTile = BuildingState.Description.Unenterable
                ? playerTile.DistanceTo(footprint) <= 1
                : BuildingState.GetBuildingEntityId(playerTile) == BuildingEntityId;
            if (playerTile.Dimension == buildingTile.Dimension && shouldCraftFromCurrentTile)
            {
                return false;
            }
        }

        if (footprint.All(f => f.Item2 != FootprintType.Hitbox))
        {
            return base.Pathfind(atDestination);
        }

        var (targets, offLimits) = Coordinates(Target, BuildingState);
        var playerCoord = Player.Local.Deployable?.LocalFloatCoordinates.ParentSmallTile ?? Player.Local.SmallHexTileCoordinates;
        if (targets.Count == 0 || targets.Any(h => h.DistanceTo(playerCoord) < 1))
        {
            // Adjacent to a target, or no target.
            return false;
        }

        if (Player.Local.Deployable == null)
        {
            if (BuildingState.Description.Unenterable)
            {
                LocalPlayerAction.FollowPathToOneOfNeighbors(targets, offLimits, () =>
                {
                    atDestination?.Invoke();
                });
            }
            else
            {
                LocalPlayerAction.FollowPathToOneOfTiles(targets, offLimits, () =>
                {
                    atDestination?.Invoke();
                });
            }
        }
        else
        {
            var path = WorldPathFinder.ShortestPathToOneOfNeighbors(Player.Local.Deployable.LocalFloatCoordinates, targets.First(), targets, offLimits: offLimits, distanceFromTarget: BuildingState.Description.Unenterable ? 1f : 0.1f);
            LocalPlayerAction.FollowDeployablePath(path, atDestination);
        }
        return true;
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 2000);
    }

}