using BitCraft;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System;
using System.Collections.Generic;
using System.Linq;

public class AbilityBuildingActivateBuff : AbilityBase
{
    public override string Title => "Activate Buff";

    private ulong BuildingEntityId { get; set; }

    protected override FloatHexTile Target => (FloatHexTile)LocationState.Get(BuildingEntityId).SmallHexTileCoordinates;

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);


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

    public AbilityBuildingActivateBuff(ulong buildingEntityId)
    {
        BuildingEntityId = buildingEntityId;
    }

    public override bool IsEnabled()
    {
        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        // Not a buff building
        if (SpacetimeService.conn.Db.BuildingBuffDesc.BuildingId.Filter(BuildingState.BuildingDescriptionId).FirstOrDefault() == null)
        {
            return false;
        }

        if (BuildingState.Description.InteractPermission == BuildingInteractionLevel.None)
        {
            // Not an interactive building
            return false;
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

        if (!ClaimState.CanInteractWithBuilding(BuildingState, ClaimPermission.Usage))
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

        var buildingBuff = SpacetimeService.conn.Db.BuildingBuffDesc.BuildingId.Filter(BuildingState.BuildingDescriptionId).FirstOrDefault();
        
        // Comment the next line if we want 0-cost buffs to be disabled if not under an empire
        if (buildingBuff.EmpireCurrencyCost > 0)
        {
            // Buff Buildings only care about the empire in the chunk controlling them.
            // Hopefully they won't be build in settlements aligned with a different empire.
            var buildingLocation = LocationState.Get(BuildingState.EntityId);
            var chunkIndex = LocationState.Get(BuildingState.EntityId).ChunkIndex;
            if (buildingLocation.Dimension != Dimensions.OVERWORLD)
            {
                // ToDo: If we have interiors within interiors, we might require a query.
                // This only support 1-room interior (which is all we have right now)
                var portal = SpacetimeService.conn.Db.PortalState.DestinationDimension.Filter(Dimensions.OVERWORLD).FirstOrDefault();
                if (portal != null)
                {
                    var destination = new OffsetCoordinates
                    {
                        X = portal.DestinationX,
                        Z = portal.DestinationZ,
                        Dimension = portal.DestinationDimension
                    };
                    chunkIndex = SmallHexTile.FromOffsetCoordinates(destination).ChunkCoordinates.ChunkIndex;
                }
            }
            var empire = SpacetimeService.global.Db.EmpireChunkState.ChunkIndex.Find(chunkIndex);
            if (empire == null)
            {
                errorMessage = "Only empire aligned buildings can provide buffs";
                return false;
            }

            // if (buildingBuff.EmpireCurrencyCost > 0) { // Uncomment this if we want 0-cost buffs to be disabled if not under an empire
            // Not enough currency
            var inventories = InventoryState.GetNearbyPlayerInventories(Player.Local, BuildingState.Get(BuildingEntityId)).ToArray();
            var total = inventories.Sum(inv => inv.ItemCount(ItemDesc.EmpireCurrencyId, ItemType.Item));
            if (total < buildingBuff.EmpireCurrencyCost)
            {
                errorMessage = $"You require {{0}} {{1}} to activate|~{buildingBuff.EmpireCurrencyCost}|~{ItemDesc.EmpireCurrencyName}";
                return false;
            }
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        Player.Local.StopMove();
        var actionState = PlayerActionState.GetBaseLayer(Player.LocalEntityId);
        if (actionState.Target != BuildingEntityId)
        {
            RequestManager.Shared.PlayerCancel();
        }

        var building = BuildingState.Get(BuildingEntityId);
        var buildingBuff = SpacetimeService.conn.Db.BuildingBuffDesc.BuildingId.Filter(building.Description.Id).FirstOrDefault();
        var andMore = buildingBuff.Buffs.Count > 1 ? " and more" : "";
        var buff = BuffDesc.Get(buildingBuff.Buffs[0].BuffId).Description;
        var str = $"You'll be donating {{0}} {{1}} for {{2}}{{3}}.|~{buildingBuff.EmpireCurrencyCost}|~{ItemDesc.EmpireCurrencyName}|~{buff}|~{andMore}";

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new SimpleTakeover
            {
                title = $"Acquire Buff",
                message = str,
                submitText = "Yes",
                submitAction = () => SpacetimeService.conn.Reducers.ActivateBuildingBuff(BuildingEntityId),
                showCancel = true
            });
        }
    }

    private void OnConfirmAction()
    {

    }

    protected override bool Pathfind(Action atDestination)
    {
        var footprint = BuildingState.Footprint(GameState.Coordinates(BuildingEntityId));
        if (footprint.All(f => f.Item2 != FootprintType.Hitbox))
        {
            return base.Pathfind(atDestination);
        }

        var (targets, offLimits) = AbilityBuildingUse.Coordinates(Target, BuildingState);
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
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: 3000);
    }

}