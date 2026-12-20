using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft
{
    public static class PlayerActionClientValidation
    {
        public static bool ValidateExtractResource(SmallHexTile target, ResourceState resource, bool clearFromClaim,
            out string error, out string tooltip, bool checkDistance = true)
        {
            {
                error = null;
                tooltip = string.Empty;

                var recipe = ExtractionRecipeDesc.GetRecipeFromResource(resource.Resource.Id);
                if (recipe == null) return false;

                var player = Player.Local;
                var playerState = player.State;
                var resourceDesc = ResourceDesc.Get(resource.Resource.Id);
                var skill = SkillDesc.Get(recipe.LevelRequirements[0].SkillId);
                var skillName = skill.Name;
                var skillLevel = recipe.LevelRequirements[0].Level;
                var playerSkillLevel = playerState.LevelInSkill(recipe.LevelRequirements[0].SkillId);
                var resourceEntityId = resource.EntityId;

                var expectedYield = YieldCalculator.GetYield(playerSkillLevel, skillLevel);
                tooltip = $"{{0}} - Tier {{1}} {{2}}|~{resourceDesc.Name}|~{resourceDesc.Tier}|~{resourceDesc.Tag}";
                var valid = true;

                if (clearFromClaim && ClaimState.GetClaimDescOnTile(target) == null)
                {
                    error = $"This command can only be used on a claim.";
                    tooltip = $"{{0}}\n{{1}}|~{tooltip}|~{error}";
                    return false;

                }

                //claimed
                var canInteract =
                    ClaimState.CanInteractWithTile(target,
                        ClaimPermission.Usage);
                if (!canInteract)
                {
                    error = $"You don't have permission to interact on this claim.";
                    tooltip = $"{{0}}\n{{1}}|~{tooltip}|~{error}";
                    valid = false;
                }
                else
                {
                    if (clearFromClaim)
                    {
                        // other checks are tool & skill related
                        return true;
                    }

                    // tool
                    bool toolReqMet = true;
                    if (!recipe.AllowUseHands)
                    {
                        foreach (var req in recipe.ToolRequirements)
                        {
                            toolReqMet &= playerState.HasToolLevel(ToolTypeDesc.Get(req.ToolType), req.Level);
                        }
                    }

                    if (Player.Local.IsSwimming || (recipe.ToolRequirements.Count > 0 && !toolReqMet))
                    {
                        //find closest hitbox footprint
                        var distanceCheckTarget = target;
                        var footprint = resource.Footprint(GameState.Coordinates(resourceEntityId));
                        if (footprint != null)
                        {
                            var hitboxTiles = footprint
                                                .Where((a) => a.Item2 == FootprintType.Hitbox)
                                                .OrderBy(a => a.Item1.DistanceTo(player.SmallHexTileCoordinates))
                                                .ToArray();

                            if (hitboxTiles.Any())
                            {
                                distanceCheckTarget = hitboxTiles[0].Item1;
                            }
                        }

                        if (!checkDistance)
                        {
                            if (Player.Local.IsSwimming)
                            {
                                error = $"Can't {{0}} while swimming|~{recipe.VerbPhrase}";
                            }
                            else
                            {
                                var tool = ToolTypeDesc.Get(recipe.ToolRequirements[0].ToolType).Name;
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

                                var tier = recipe.ToolRequirements[0].Level;
                                if (tier > 1)
                                {
                                    error = $"Requires a Tier {{0}} {{1}} equipped to {{2}}|~{tier}|~{tool}|~{recipe.VerbPhrase}";
                                }
                                else
                                {
                                    error = vowel ? $"Requires an {{0}} equipped to {{1}}|~{tool}|~{recipe.VerbPhrase}" :
                                        $"Requires a {{0}} equipped to {{1}}|~{tool}|~{recipe.VerbPhrase}";
                                }
                            }

                            tooltip = $"{{0}}\n{{1}}|~{tooltip}|~{error}";
                            valid = false;
                        }
                    }
                    else
                    {
                        // 0 yield
                        if (expectedYield <= 0f)
                        {
                            if (skill.SkillType == (int)SkillType.Any)
                            {
                                error = $"Level {{0}} too low|~{playerSkillLevel}";
                                tooltip = $"{{0}}\n{{1}}\nRequires level {{2}} in any skill|~{tooltip}|~{error}|~{skillLevel}";
                            }
                            else
                            {
                                error = $"{{0}} level {{1}} too low|~{skillName}|~{playerSkillLevel}";
                                tooltip = $"{{0}}\n{{1}}\nRequires {{2}} level {{3}}|~{tooltip}|~{error}|~{skillName}|~{skillLevel}";
                            }
                            valid = false;
                        }
                        else
                        {
                            var inventories = InventoryState.GetNearbyDeployableInventories(Player.Local).Concat(new[] { Player.Local.Inventory, Player.Local.Wallet }).ToArray();
                            foreach (var inputStack in recipe.ConsumedItemStacks)
                            {
                                if (inventories.Sum(x => x.QuantityOf(inputStack.ItemType, inputStack.ItemId)) < inputStack.Quantity)
                                {
                                    error = $"Missing {{0}}|~{(inputStack.ItemType == ItemType.Item ? ItemDesc.Get(inputStack.ItemId).Name : CargoDesc.Get(inputStack.ItemId).Name)}";
                                    tooltip = $"{{0}}\n{{1}}|~{tooltip}|~{error}";
                                    valid = false;
                                }
                            }

                            if (valid)
                            {
                                // This shouldn't happen anymore
                                if (expectedYield < 1f)
                                {
                                    if (skill.SkillType == (int)SkillType.Any)
                                    {
                                        tooltip = $"{{0}}\nCurrent level {{1}}\nRequires level {{2}} in any skill|~{tooltip}|~{playerSkillLevel}|~{skillLevel}";
                                    }
                                    else
                                    {
                                        tooltip = $"{{0}}\nCurrent {{1}} level {{2}}\nRequires {{3}} level {{4}}|~{tooltip}|~{skillName}|~{playerSkillLevel}|~{skillName}|~{skillLevel}";
                                    }
                                }
                                else
                                {
                                    if (skill.SkillType == (int)SkillType.Any)
                                    {
                                        tooltip = $"{{0}}\nCurrent level {{1}}|~{tooltip}|~{playerSkillLevel}";
                                    }
                                    else
                                    {
                                        tooltip = $"{{0}}\nCurrent {{1}} level {{2}}|~{tooltip}|~{skillName}|~{playerSkillLevel}";
                                    }
                                }
                            }
                        }
                    }
                }

                return valid;
            }
        }
    }
}