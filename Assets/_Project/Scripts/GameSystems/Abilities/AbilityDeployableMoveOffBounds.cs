using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Collections.Generic;
using System.Linq;

public class AbilityDeployableMoveOffBounds : AbilityBase
{
    public override string Title => $"Move {{0}} Out|~{DeployableStateV2.Get(DeployableEntityId)?.Description?.Name}";
    private ulong DeployableEntityId { get; set; }

    private static List<AbilityDeployableMoveOffBounds> generatedAbilities = new List<AbilityDeployableMoveOffBounds>();

    public AbilityDeployableMoveOffBounds(ulong deployableEntityId)
    {
        DeployableEntityId = deployableEntityId;
    }

    public override bool IsEnabled()
    {
        var vem = MainSceneController.Shared.VisibleEntityManager;
        if (!vem.Deployables.TryGetValue(DeployableEntityId, out var deployable))
        {
            // Silent denial, this won't be enabled
            return false;
        }

        var tile = (SmallHexTile)deployable.LocalFloatCoordinates;

        if (!FootprintTileState.TryGetFootprintsOnLocation(tile, out var footprints))
        {
            // No footprint to move off from, disable option
            return false;
        }

        if (!footprints.Any(f => f.FootprintType == FootprintType.Hitbox))
        {
            // No bounds to move off from, disable option
            return false;
        }

        // Siege engines can only be moved by sieging empire members
        var siegeEngine = SpacetimeService.global.Db.EmpireSiegeEngineState.EntityId.Find(deployable.EntityId);
        if (siegeEngine != null)
        {
            var playerEmpire = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId);
            if (playerEmpire == null)
            {
                // Player is not part of an empire
                return false;
            }
            var node = SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(siegeEngine.BuildingEntityId);
            if (playerEmpire.EmpireEntityId == node.EmpireEntityId)
            {
                // Sieged members can't move the siege engine
                return false;
            }
            var sieges = SpacetimeService.global.Db.EmpireNodeSiegeState.BuildingEntityId.Filter(siegeEngine.BuildingEntityId);
            if (!sieges.Any(s => s.EmpireEntityId == playerEmpire.EmpireEntityId))
            {
                // Player is not part of an empire involved in the siege
                return false;
            }
        }
        else
        {
            // Only deployable owner can move it
            if (deployable.State.OwnerId != Player.LocalEntityId)
            {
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

        errorMessage = "";
        return true;
    }

    public static List<AbilityDeployableMoveOffBounds> GenerateAllFromEntity(ulong entityId)
    {
        generatedAbilities.Clear();
        if (BuildingState.TryGet(entityId, out var building))
        {
            if (!LocationState.TryGet(building.EntityId, out var buildingLocation))
            {
                return generatedAbilities;
            }
            foreach (var (loc, footprintType) in building.Footprint(buildingLocation.SmallHexTileCoordinates))
            {
                if (footprintType == FootprintType.Hitbox)
                {
                    var deployable = MainSceneController.Shared.VisibleEntityManager.DeployableOn(loc, true);
                    if (deployable != null)
                    {
                        var ability = new AbilityDeployableMoveOffBounds(deployable.EntityId);
                        if (ability.IsEnabled())
                        {
                            generatedAbilities.Add(ability);
                        }
                    }
                }
            }
        }
        else if (ProjectSiteState.TryGet(entityId, out var projectSite))
        {
            foreach (var (loc, footprintType) in projectSite.Footprint)
            {
                if (footprintType == FootprintType.Hitbox)
                {
                    var deployable = MainSceneController.Shared.VisibleEntityManager.DeployableOn(loc, true);
                    if (deployable != null)
                    {
                        var ability = new AbilityDeployableMoveOffBounds(deployable.EntityId);
                        if (ability.IsEnabled())
                        {
                            generatedAbilities.Add(ability);
                        }
                    }
                }
            }
        }
        else if (ResourceState.TryGet(entityId, out var resource))
        {
            if (!LocationState.TryGet(resource.EntityId, out var resourceLocation))
            {
                return generatedAbilities;
            }
            var footprint = resource.Footprint(resourceLocation.SmallHexTileCoordinates);
            if (footprint == null)
            {
                return generatedAbilities;
            }
            foreach (var (loc, footprintType) in footprint)
            {
                if (footprintType == FootprintType.Hitbox)
                {
                    var deployable = MainSceneController.Shared.VisibleEntityManager.DeployableOn(loc, true);
                    if (deployable != null)
                    {
                        var ability = new AbilityDeployableMoveOffBounds(deployable.EntityId);
                        if (ability.IsEnabled())
                        {
                            generatedAbilities.Add(ability);
                        }
                    }
                }
            }
        }
        return generatedAbilities;
    }

    protected override void Execute()
    {
        SpacetimeService.conn.Reducers.DeployableMoveOffBounds(DeployableEntityId);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -500);
    }
}