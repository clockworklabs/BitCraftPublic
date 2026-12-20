using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Collections.Generic;
using System.Linq;

public class AbilityExtract : AbilityBase
{
    public override string Title => ExtractionRecipeDesc.GetRecipeFromResource(ResourceState?.ResourceId ?? 0)?.VerbPhrase ?? "Cannot extract";

    protected FloatHexTile _target;
    protected override FloatHexTile Target => _target;
    protected override float ActivationRange => Recipe.Range;
    private ulong ResourceEntityId { get; set; }
    private ResourceState ResourceState => ResourceState.Get(ResourceEntityId);
    private ExtractionRecipeDesc Recipe => ExtractionRecipeDesc.GetRecipeFromResource(ResourceState?.ResourceId ?? 0);

    public AbilityExtract(ulong resourceEntityId)
    {
        ResourceEntityId = resourceEntityId;
        _target = (FloatHexTile)LocationState.Get(ResourceEntityId).SmallHexTileCoordinates;
    }

    public override bool IsEnabled()
    {
        return Recipe != null && ResourceHealthState.GetHealth(ResourceEntityId) > 0;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        if (!Player.Local.State.CanExtract())
        {
            errorMessage = $"You haven't learn to {{0}} yet|~{Recipe.VerbPhrase}";
            return false;
        }

        // Don't check range requirements here since extraction will be applied after moving to the target.
        // Similarily, don't check swimming blocker because pathfinding will bring the player within a valid tile.
        // The only issue which is very minor is that if you're 1 tile away already from the resource AND swimming,
        // it will show in green - but server will prevent it. The code below checks for it and properly show it in red,
        // but this flashes the resource in red when you pathfind towards it and climb the shore - which is worse than the very rare alternative
        // (where you're exactly 1 tile away from the resource and swimming).
        /*
        var distance = ClosestTile().DistanceTo(Player.Local.SmallHexTileCoordinates);
        if (Player.Local.IsSwimming && distance <= Recipe.Range)
        {
            errorMessage = $"Can't {Recipe.VerbPhrase} while swimming";
            return false;
        }
        */

        var contributionLock = SpacetimeService.conn.Db.CrumbTrailContributionLockState.EntityId.Find(ResourceEntityId);
        if (contributionLock != null)
        {
            var prospecting = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId);
            if (prospecting == null || prospecting.CrumbTrailEntityId != contributionLock.CrumbTrailEntityId)
            {
                if (SpacetimeService.conn.Db.CrumbTrailContributionSpentState.PlayerAndCrumbEntityId.Filter((Player.LocalEntityId, contributionLock.CrumbTrailEntityId)).FirstOrDefault() != null)
                {
                    errorMessage = "You've already gathered all you can from this";
                }
                else
                {
                    errorMessage = "You must have helped find this resource to be able to gather from it";
                }
                return false;
            }
        }

        if (Player.Local.Deployable != null)
        {
            if (!Player.Local.Deployable.Description.AllowPassengerExtract && Player.Local.IsPassenger)
            {
                errorMessage = $"Can't {{0}} from this deployable|~{Recipe.VerbPhrase}";
                return false;
            }
            /*
            if (!Player.Local.Deployable.Description.AllowDriverExtract && !Player.Local.IsPassenger)
            {
                errorMessage = $"Can't {Recipe.VerbPhrase} from this deployable";
                return false;
            }
            */

            var resourceLargeTile = ResourceState.GetLocation(ResourceEntityId).Value.ToLargeTileCenter().ParentLargeTile;
            if (TerrainChunks.TryGetIsCellSubmerged(resourceLargeTile, out var isSubmerged))
            {
                if ((Player.Local.Deployable.Description.MovementType == MovementType.Water) != isSubmerged)
                {
                    errorMessage = $"Can't {{0}} from this deployable|~{Recipe.VerbPhrase}";
                    return false;
                }
            }

        }

        // Validate empire requirements
        if (Recipe.EmpirePermissionRequired != null)
        {
            var rank = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId);
            if (rank == null)
            {
                errorMessage = "You need to be part of an empire to extract this";
                return false;
            }
            var chunkIndex = Target.ChunkCoordinates.ChunkIndex;
            var empireChunk = SpacetimeService.global.Db.EmpireChunkState.ChunkIndex.Find(chunkIndex);
            if (empireChunk == null)
            {
                errorMessage = "This resource is not controlled by your empire";
                return false;
            }

            if (empireChunk.EmpireEntityId != rank.EmpireEntityId)
            {
                errorMessage = "Cannot extract this resource when not under your empire control";
                return false;
            }


            if (!rank.HasPermission(BitCraft.Global.EmpirePermission.HarvestEmpireResources))
            {
                errorMessage = "You don't have the permissions to extract this";
                return false;
            }
        }

        // Check Claim Permissions
        var canInteract = ClaimState.CanInteractWithTile(Target.ParentSmallTile, ClaimPermission.Build);
        if (!canInteract && !ClaimState.GetClaimDescOnTile(Target.ParentSmallTile).Neutral)
        {
            errorMessage = $"You don't have the permission to {{0}} on this claim.|~{Recipe.VerbPhrase}";
            return false;
        }

        if (Recipe.RequiredBuffs != null && Recipe.RequiredBuffs.Count > 0)
        {
            var activeBuffs = ActiveBuffState.Get(Player.LocalEntityId);
            foreach (var requirement in Recipe.RequiredBuffs)
            {
                if (activeBuffs == null || activeBuffs.BuffRemainingTime(requirement.BuffId) == 0)
                {
                    var buff = BuffDesc.Get(requirement.BuffId);
                    var buffName = buff == null ? "Unknown buff" : SpacetimeService.conn.Db.BuffTypeDesc.Id.Find(buff.BuffTypeId)?.Name ?? "Unknown buff";
                    errorMessage = $"Requires active buff: {{0}}|~{buffName}";
                    return false;
                }
            }
        }

        // Check Equipped Tool vs Tool Requiremens
        bool toolReqMet = true;
        if (!Recipe.AllowUseHands)
        {
            foreach (var req in Recipe.ToolRequirements)
            {
                toolReqMet &= Player.Local.State.HasToolLevel(ToolTypeDesc.Get(req.ToolType), req.Level);
            }
        }

        if (!toolReqMet)
        {
            var tool = ToolTypeDesc.Get(Recipe.ToolRequirements[0].ToolType).Name;
            var firstLetter = tool.ToLower()[0];
            var vowel = false;
            switch (firstLetter)
            {
                case 'a':
                case 'e':
                case 'i':
                case 'o':
                case 'u':
                case 'y':
                    vowel = true;
                    break;
            }

            var tier = Recipe.ToolRequirements[0].Level;
            if (tier > 1)
            {
                errorMessage = $"Requires a Tier {{0}} {{1}} equipped to {{2}}|~{tier}|~{tool}|~{Recipe.VerbPhrase}";
                return false;
            }
            else
            {
                errorMessage = vowel ? $"Requires an {{0}} equipped to {{1}}|~{tool}|~{Recipe.VerbPhrase}" :
                    $"Requires a {{0}} equipped to {{1}}|~{tool}|~{Recipe.VerbPhrase}";
            }
            return false;
        }

        // Check Skill Level
        var skill = SkillDesc.Get(Recipe.LevelRequirements[0].SkillId);
        var skillName = skill.Name;
        var skillLevel = Recipe.LevelRequirements[0].Level;
        var playerSkillLevel = Player.Local.State.LevelInSkill(Recipe.LevelRequirements[0].SkillId);
        var expectedYield = YieldCalculator.GetYield(playerSkillLevel, skillLevel);

        // 0 yield
        if (expectedYield <= 0f)
        {
            if (skill.SkillType == (int)SkillType.Any)
            {
                errorMessage = $"Level {{0}} too low\nRequires level {{1}} in any skill|~{playerSkillLevel}|~{skillLevel}";
            }
            else
            {
                errorMessage = $"{{0}} level {{1}} too low\nRequires {{2}} level {{3}}|~{skillName}|~{playerSkillLevel}|~{skillName}|~{skillLevel}";
            }
            return false;
        }


        var inventories = InventoryState.GetNearbyDeployableInventories(Player.Local).Concat(new[] { Player.Local.Inventory, Player.Local.Wallet }).ToArray();
        foreach (var inputStack in Recipe.ConsumedItemStacks)
        {
            var ownedQuantity = inventories.Sum(x => x.QuantityOf(inputStack.ItemType, inputStack.ItemId));
            if (ownedQuantity < inputStack.Quantity)
            {
                var itemName = inputStack.ItemType == ItemType.Item
                    ? ItemDesc.Get(inputStack.ItemId).Name
                    : CargoDesc.Get(inputStack.ItemId).Name;
                errorMessage = $"Requires {{0}} {{1}} (you have {{2}})|~{inputStack.Quantity}|~{itemName}|~{ownedQuantity}";
                return false;
            }
        }

        foreach (var req in Recipe.RequiredKnowledges)
        {
            if (!Discovery.AcquiredSecondaryKnowledge(req))
            {
                errorMessage = "You don't have the knowledge required to perform this action";
                return false;
            }
        }

        errorMessage = "";
        return true;
    }


    protected override void Execute()
    {
        PlayerActionController.Shared.CancelMoveInstant();
        RequestManager.Shared.Extract(ResourceEntityId, Recipe, false);
    }

    protected override void PlayerPathfinding(System.Action atDestination)
    {
        LocalPlayerAction.FollowPathToResource(ResourceEntityId, Target.ParentSmallTile, (int)ActivationRange, atDestination);
    }

    protected override void DeployablePathfinding(System.Action atDestination, float deployableRadius, MovementType deployableMovementType)
    {
        LocalPlayerAction.FollowDeployablePathToResource(ResourceState, deployableMovementType, (int)(ActivationRange + deployableRadius), atDestination);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: PlayerActionController.Shared.AllowRightClickExtract ? 1000 : -1000);
    }

    private SmallHexTile ClosestTile()
    {
        var distanceCheckTarget = Target.ParentSmallTile;
        var footprint = ResourceState.Footprint(GameState.Coordinates(ResourceEntityId));
        if (footprint != null)
        {
            var hitboxTiles = footprint
                                .Where((a) => a.Item2 == FootprintType.Hitbox)
                                .OrderBy(a => a.Item1.DistanceTo(Player.Local.SmallHexTileCoordinates))
                                .ToArray();

            if (hitboxTiles.Any())
            {
                distanceCheckTarget = hitboxTiles[0].Item1;
            }
        }
        return distanceCheckTarget;
    }
}