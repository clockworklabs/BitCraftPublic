using System.Collections.Generic;
using System.Linq;
using BitCraft;
using BitCraft.Spacetime;

public static class RecipeUtils
{
    public static bool MeetsRequirements(CraftingRecipeDesc recipe, Player player, BuildingState building, int inventoryIndex, int attemptedQty)
    {
        var levelRequirementFulfilled = MeetsLevelRequirement(recipe.LevelRequirements[0], player.Experience.ExperienceStacks);

        return levelRequirementFulfilled && CanBeCrafted(recipe, player, building, attemptedQty, false);
    }

    public static bool CanBeCrafted(CraftingRecipeDesc recipe, Player player, BuildingState building, int attemptedQty, bool isPublic)
    {
        if (!MeetsMaterialRequirements(recipe.ConsumedItemStacks, attemptedQty, InventoryState.GetNearbyPlayerInventories(player, building).ToArray()) ||
            !MeetsBuildingRequirement(recipe.BuildingRequirement, building) ||
            !MeetsSlotRequirement(recipe, building))
        {
            return false;
        }

        if (isPublic) //Public crafts can be started regardless of level and tool requirements, so other players can finish them.
        {
            return true;
        }

        return MeetsLevelRequirement(recipe.LevelRequirements[0], player.Experience.ExperienceStacks) &&
               (recipe.AllowUseHands || MeetsToolRequirement(recipe.ToolRequirements.FirstOrDefault(), player.State));
    }

    public static bool MeetsLevelRequirement(LevelRequirement levelRequirement, IEnumerable<ExperienceStack> playerExperiences)
    {
        if (levelRequirement == null)
        {
            return true;
        }

        var skillId = levelRequirement.SkillId;
        // ANY skill means highest level skill
        if (skillId == SkillDesc.Any)
        {
            skillId = ExperienceState.GetBestSkill(playerExperiences.ToList()).SkillId;
        }

        var playerLevel =
            (from experience in playerExperiences
             where experience.Skill.Id == skillId
             select experience.Level).FirstOrDefault();
        if (playerLevel < levelRequirement.Level)
        {
            return false;
        }

        //check yield < threshold
        if (YieldCalculator.GetYield(playerLevel, levelRequirement.Level) <= 0f)
        {
            return false;
        }

        return true;
    }

    public static bool MeetsMaterialRequirements(List<InputItemStack> materialRequirements, int quantity = 1, params InventoryState[] inventories)
    {
        if (materialRequirements == null || !materialRequirements.Any())
        {
            return true;
        }

        foreach (var matReq in materialRequirements)
        {
            var reqQuantity = matReq.Quantity * quantity;
            var currentQuantity = inventories.Sum(x => x.QuantityOf(matReq.ItemType, matReq.ItemId));

            if (currentQuantity < reqQuantity)
            {
                return false;
            }
        }

        return true;
    }

    public static bool MeetsMaterialRequirements(List<ItemStack> materialRequirements, InventoryState inventory, int quantity = 1)
    {
        if (materialRequirements == null || !materialRequirements.Any())
        {
            return true;
        }

        foreach (var matReq in materialRequirements)
        {
            var reqQuantity = matReq.Quantity * quantity;
            var currentQuantity = matReq.ItemType == ItemType.Cargo ? inventory.QuantityOfCargo(matReq.ItemId) : inventory.QuantityOfItem(matReq.ItemId);

            if (currentQuantity < reqQuantity)
            {
                return false;
            }
        }

        return true;
    }

    public static bool MeetsStaminaRequirement(float staminaRequirement, float stamina)
    {
        return stamina >= staminaRequirement;
    }

    public static bool MeetsBuildingRequirement(BuildingRequirement buildingRequirement, BuildingState building)
    {
        return MeetsBuildingRequirement(buildingRequirement, building?.Description);
    }

    public static bool MeetsBuildingRequirement(BuildingRequirement buildingRequirement, BuildingDesc building)
    {
        if (buildingRequirement == null)
        {
            return true;
        }

        if (building == null)
        {
            return false;
        }

        return building.FulfillsFunction(buildingRequirement.BuildingType, buildingRequirement.Tier);
    }

    public static bool MeetsSlotRequirement(CraftingRecipeDesc recipe, BuildingState building)
    {
        if (recipe.IsPassive)
        {
            return true;
        }

        return GetFreeSlotsCount(building) >= 1 && GetFreePlayerSlotsCount(building) >= 1;
    }

    public static int GetFreePlayerSlotsCount(BuildingState building)
    {
        var max = building.Description.ConcurrentSlots();
        var current = SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(building.EntityId).Where(p => p.OwnerEntityId == Player.LocalEntityId).Count();
        return max - current;
    }

    public static int GetFreeSlotsCount(BuildingState building)
    {
        if (building == null)
        {
            return 0;
        }

        var actionsCount = SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(building.EntityId).Where(p => p.GetStatus() == ProgressiveActionStatus.Active).Count();
        var maxCount = building.Description.CraftingSlots();
        return maxCount - actionsCount;
    }

    public static int GetFreeSlotsCount(ulong buildingEntityId)
    {
        var building = SpacetimeService.conn.Db.BuildingState.EntityId.Find(buildingEntityId);
        return GetFreeSlotsCount(building);
    }

    public static bool MeetsToolRequirement(ToolRequirement requirement, PlayerState playerState)
    {
        return requirement == null || MeetsToolRequirement(requirement.ToolType, requirement.Level, playerState);
    }

    public static bool MeetsToolRequirement(int toolType, int toolTier, PlayerState playerState)
    {
        return BestToolForRequirement(toolType, toolTier, playerState) != null;
    }

    public static ToolDesc MeetsRequirement(ToolRequirement requirement, int itemId) =>
        MeetsRequirement(requirement.ToolType, requirement.Level, itemId);

    public static ToolDesc MeetsRequirement(int toolType, int toolTier, int itemId)
    {
        var tools = ToolDesc.Get(itemId);
        if (tools != null)
        {
            foreach (var tool in tools)
            {
                if (tool.ToolType == toolType && tool.Level >= toolTier)
                {
                    return tool;
                }
            }
        }

        return null;
    }

    public static ToolDesc BestToolForRequirement(ToolRequirement requirement, PlayerState playerState)
    {
        return requirement == null ? null : BestToolForRequirement(requirement.ToolType, requirement.Level, playerState);
    }

    public static ToolDesc BestToolForRequirement(int toolType, int toolTier, PlayerState playerState)
    {
        var toolbelt = playerState.Toolbelt;

        var i = 0;
        ToolDesc bestTool = null;
        foreach (var pocket in toolbelt.Pockets)
        {
            var index = i;
            i++;
            if (pocket.Contents == null)
            {
                continue;
            }

            var itemId = pocket.Contents.ItemId;
            var tools = ToolDesc.Get(itemId);
            if (tools == null)
            {
                continue;
            }

            foreach (var tool in tools)
            {
                if (tool.ToolType != toolType)
                {
                    continue;
                }

                if (tool.Level >= toolTier && (bestTool == null || bestTool.Level < tool.Level))
                {
                    bestTool = tool;
                }
            }
        }

        // also check equipped item
        var equippedTool = playerState.EquipmentSlots[(int)EquipmentSlotType.MainHand];
        if (equippedTool?.ItemId != 0)
        {
            var tool = MeetsRequirement(toolType, toolTier, equippedTool.ItemId);
            if (tool != null && tool.ToolType == toolType && tool.Level >= toolTier && (bestTool == null || bestTool.Level < tool.Level))
            {
                bestTool = tool;
            }
        }

        return bestTool;
    }

    public static int BestToolInInventory(ToolRequirement equipmentRequirement, InventoryState inventory)
    {
        if (equipmentRequirement == null)
        {
            return -1;
        }

        var i = 0;
        var bestIndex = -1;
        ToolDesc bestTool = null;
        foreach (var pocket in inventory.Pockets)
        {
            var index = i;
            i++;
            if (pocket.Contents == null)
            {
                continue;
            }

            var itemId = pocket.Contents.ItemId;
            var tools = ToolDesc.Get(itemId);
            if (tools == null)
            {
                continue;
            }

            foreach (var tool in tools)
            {
                if (tool.ToolType != equipmentRequirement.ToolType)
                {
                    continue;
                }

                if (tool.Level >= equipmentRequirement.Level && (bestTool == null || bestTool.Level < tool.Level))
                {
                    bestTool = tool;
                }
            }
        }

        return bestIndex;
    }

    public static ToolDesc GetToolOverride(List<ToolRequirement> req, Player player) => (req == null || req.Count == 0) ? null : BestToolForRequirement(req[0], player.State);
    public static ToolDesc GetToolOverride(ToolRequirement req, Player player) => req == null ? null : BestToolForRequirement(req, player.State);
    public static ToolDesc GetToolOverride(ToolRequirement req, PlayerState player) => req == null ? null : BestToolForRequirement(req, player);
}