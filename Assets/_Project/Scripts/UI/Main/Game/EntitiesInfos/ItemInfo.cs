using System.Globalization;
using BitCraft.Spacetime;
using RishUI;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ItemInfo : RishElement<ItemInfoProps>
    {
        protected override Element Render()
        {
            if (!ItemDesc.TryGet(Props.id, out var itemDesc))
            {
                return Element.Null;
            }

            // Is this item food
            var isFood = FoodDesc.TryGet(itemDesc.Id, out var food);
            // Is this item a tool
            var isTool = ToolDesc.TryGet(itemDesc.Id, out var tool);
            // Is this item a weapon
            var isWeapon = WeaponDesc.TryGet(itemDesc.Id, out var weapon);
            // Is this item a power source / artifact
            var isEquipment = EquipmentDesc.TryGet(itemDesc.Id, out var equipment);
            // Is this item a collectible deed
            var isCollectibleDeed = CollectibleDesc.TryGetCollectibleFromItemDeed(itemDesc.Id, out var collectible);
            // TODO How many in vault
            // Is this item a knowledge scroll
            var isKnowledgeScroll = KnowledgeScrollDesc.TryGet(itemDesc.Id, out var knowledge);
            // Is this item an itemlist
            var isItemList = itemDesc.ItemListId > 0;
            var placeablePlacementRecipes = GetPlaceablePlacementRecipes(itemDesc.Id).ToList();
            var isPlaceablePlacementSourceItem = placeablePlacementRecipes.Count > 0;
            // ItemListDesc itemlist;
            // if (isItemList)
            // {
            //     itemlist = SpacetimeService.conn.Db.ItemListDesc.Id.Find(itemDesc.ItemListId);
            // }
            // Is this item a teleport item
            // var isTeleport = TeleportItemDesc.TryGet(itemDesc.Id, out var teleport);

            var acquired = Discovery.AcquiredItem(itemDesc.Id);
            var discovered = Discovery.DiscoveredItem(itemDesc.Id);

            // TODO Maybe
            // is this item a input in Crafting Recipe
            var countCraftingRecipes = 0;
            foreach (var recipe in CraftingRecipeDesc.Enumerator)
            {
                if (recipe.ConsumedItemStacks.Any(itemStack => itemStack.ItemId == itemDesc.Id && itemStack.ItemType == ItemType.Item))
                {
                    countCraftingRecipes++;
                }
            }
            // is this item a input in Construction Recipe
            var countConstructionRecipes = 0;
            foreach (var recipe in ConstructionRecipeDesc.Enumerator)
            {
                if (recipe.ConsumedItemStacks.Any(itemStack => itemStack.ItemId == itemDesc.Id && itemStack.ItemType == ItemType.Item))
                {
                    countConstructionRecipes++;
                }
            }
            // is this item a input in Conversion Recipe
            var countConversionRecipes = 0;
            foreach (var recipe in ItemConversionRecipeDesc.Enumerator)
            {
                if (recipe.InputItems.Any(itemStack => itemStack.ItemId == itemDesc.Id && itemStack.ItemType == ItemType.Item))
                {
                    countConversionRecipes++;
                }
            }
            // is this item a input in Traveler Trade
            var countTravelerTrades = 0;
            foreach (var trade in SpacetimeService.conn.Db.TravelerTradeOrderDesc.Iter())
            {
                if (trade.RequiredItems.Any(itemStack => itemStack.ItemId == itemDesc.Id && itemStack.ItemType == ItemType.Item))
                {
                    countTravelerTrades++;
                }
            }

            var tag = itemDesc.Tier > 0 ? $"Tier {{0}} {{1}}|~{itemDesc.Tier}|~{itemDesc.Tag}" : $"{itemDesc.Tag}";
            if (isEquipment)
            {
                switch (equipment.Slots[0])
                {
                    case EquipmentSlotType.HeadArtifact:
                        tag = "Automata Heart";
                        break;
                    case EquipmentSlotType.TorsoArtifact:
                        tag = "Torso Power Source";
                        break;
                    case EquipmentSlotType.HandArtifact:
                        tag = "Jewelry";
                        break;
                    case EquipmentSlotType.FeetArtifact:
                        tag = "Trinket";
                        break;
                }
            }

            // Description
            if (!acquired && discovered)
            {
                //descStringBuilder.Append("[UNACQUIRED]");
            }
            string desc = itemDesc.Description;

            if (isCollectibleDeed)
            {
                var deployable = SpacetimeService.conn.Db.DeployableDesc.DeployFromCollectibleId.Find(collectible.Id);
                if (deployable != null)
                {
                    desc = $"{{0}}\n\n|~{desc}";
                    if (deployable.Capacity >= 1)
                    {
                        desc = $"{{0}}Driver Seats: 1\n|~{desc}";
                    }
                    if (deployable.Capacity >= 2)
                    {
                        desc = $"{{0}}Passenger Seats: {{1}}\n|~{desc}|~{deployable.Capacity - 1}";
                    }

                    if (deployable.Capacity > 0)
                    {
                        if (deployable.DeployableType == DeployableType.Boat)
                        {
                            desc = $"{{0}}Speed: {{1}}\nWater Climb Height: {{2}}\n|~{desc}|~{deployable.Speed[(int)SurfaceType.Lake].Speed}|~{deployable.Pathfinding.MaxSwimHeightDelta}";
                        }
                        else
                        {
                            desc = $"{{0}}Speed: {{1}}\n|~{desc}|~{deployable.Speed[(int)SurfaceType.Ground].Speed}";
                        }
                    }
                    if (deployable.Storage > 0)
                    {
                        desc = $"{{0}}Item Slots: {{1}}\nItem Slot Depth: {{2}}x\n|~{desc}|~{deployable.Storage}|~{deployable.ItemSlotSize / 6000}";
                    }
                    if (deployable.Stockpile > 0)
                    {
                        desc = $"{{0}}Cargo Slots: {{1}}\nCargo Slot Depth: {{2}}x\n|~{desc}|~{deployable.Stockpile}|~{deployable.CargoSlotSize / 6000}";
                    }

                    if (deployable.Stats?.Count > 0)
                    {
                        desc = $"{{0}}{{1}}|~{desc}|~{CharacterStatDesc.StatsDetailsString(deployable.Stats)}";
                    }
                }
            }

            if (countCraftingRecipes > 0)
            {
                desc = $"{{0}}\nCrafting Recipes {{1}}|~{desc}|~{countCraftingRecipes}";
            }
            if (countConstructionRecipes > 0)
            {
                desc = $"{{0}}\nBuilding Recipes {{1}}|~{desc}|~{countConstructionRecipes}";
            }
            if (countConversionRecipes > 0)
            {
                desc = $"{{0}}\nConversion Recipes {{1}}|~{desc}|~{countConversionRecipes}";
            }
            if (countTravelerTrades > 0)
            {
                desc = $"{{0}}\nTraveler Trades {{1}}|~{desc}|~{countTravelerTrades}";
            }

            var instructionsStringBuilder = new StringBuilder();
            // Instructions
            //if (isEquipment)
            //{
            //    instructionsStringBuilder.AppendLine($"Left-click to equip.");
            //}
            if (isFood)
            {
                desc = $"{{0}}\n\nShift + E will eat the first item in your inventory\n|~{desc}";
            }
            if (isPlaceablePlacementSourceItem)
            {
                desc = $"{{0}}\n\nCan be placed in the world.|~{desc}";
            }
            if (isKnowledgeScroll)
            {
                desc = $"{{0}}\n\nConsuming this will permanently add knowledge to your character.|~{desc}";
            }
            if (isCollectibleDeed)
            {
                desc = $"{{0}}\n\nConsuming this will add a collectible to your vault. Can be converted back to a deed from the vault.|~{desc}";
            }
            if (isEquipment && equipment.EquipmentBuffId > 0 && equipment.EquipmentBuffChancePerHit > 0 && BuffDesc.TryGet(equipment.EquipmentBuffId, out var equipmentBuff))
            {
                var chancePercent = (equipment.EquipmentBuffChancePerHit * 100f).ToString("0.##", CultureInfo.InvariantCulture);
                var skillClause = equipment.EquipmentBuffSkillId == (int)SkillType.Any
                    ? string.Empty
                    : SkillDesc.TryGet(equipment.EquipmentBuffSkillId, out var equipmentBuffSkill)
                        ? $" with every {{0}} action taken|~{equipmentBuffSkill.Name}"
                        : string.Empty;
                desc = $"{{0}}\n\n{{1}}% chance{{2}} to give {{3}} for {{4}}|~{desc}|~{chancePercent}|~{skillClause}|~{equipmentBuff.Description}|~{TimeFormat.Long(equipmentBuff.Duration)}";
            }

            // Requirements
            var requirements = new Children();
            if (isEquipment)
            {
                if (equipment.LevelRequirement != null && equipment.LevelRequirement.Level != 0)
                {
                    if (equipment.LevelRequirement?.Level > 0 && SkillDesc.TryGet(equipment.LevelRequirement.SkillId, out var skillDesc))
                    {
                        requirements.Add(EntityRequirement.Create(
                                             text: $"Requires {{0}} Lvl {{1}} to equip|~{(skillDesc.Id == 1 ? "any skill at" : skillDesc.Name)}|~{equipment.LevelRequirement.Level}",
                                             isRequirementMet: equipment.MeetsLevelRequirement()));
                    }
                }

                foreach (var achievementId in equipment.RequiredAchievements)
                {
                    if (AchievementDesc.TryGet(achievementId, out var achievementDesc))
                    {
                        requirements.Add(EntityRequirement.Create(text: $"Requires Achievement {{0}} to equip|~{achievementDesc.Name}", isRequirementMet: achievementDesc.GetCompletion() >= 1f));
                    }
                }
                foreach (var requirement in equipment.RequiredKnowledges)
                {
                    var knowledgeDesc = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(requirement);
                    if (knowledgeDesc != null)
                    {
                        var met = Discovery.AcquiredSecondaryKnowledge(requirement);
                        requirements.Add(EntityRequirement.Create(text: $"Requires {{0}} to equip|~{knowledgeDesc.Name}", isRequirementMet: met));
                    }
                }
            }

            if (isCollectibleDeed)
            {
                foreach (var requirement in collectible.RequiredKnowledgesToConvert)
                {
                    var knowledgeDesc = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(requirement);
                    if (knowledgeDesc != null)
                    {
                        var met = Discovery.AcquiredSecondaryKnowledge(requirement);
                        requirements.Add(EntityRequirement.Create(text: $"Requires {{0}} to convert to deed|~{knowledgeDesc.Name}", isRequirementMet: met));
                    }
                }
                foreach (var requirement in collectible.RequiredKnowledgesToUse)
                {
                    var knowledgeDesc = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(requirement);
                    if (knowledgeDesc != null)
                    {
                        var met = Discovery.AcquiredSecondaryKnowledge(requirement);
                        requirements.Add(EntityRequirement.Create(text: $"Requires {{0}} to use|~{knowledgeDesc.Name}", isRequirementMet: met));
                    }
                }
            }

            // ========= STATS
            var stats = new RishList<EntityStat>();

            if (isFood)
            {
                if (food.Hp > 0)
                {
                    stats.Add(EntityStat.Health((int)food.Hp));
                }
                if (food.Stamina > 0)
                {
                    stats.Add(EntityStat.Stamina((int)food.Stamina));
                }
                if (food.TeleportationEnergy > 0)
                {
                    stats.Add(new EntityStat
                    {
                        icon = BasicIcons.Teleport,
                        name = "Teleportation Energy",
                        value = food.TeleportationEnergy.ToString(CultureInfo.InvariantCulture)
                    });
                }
                stats.Add(EntityStat.Satiation((int)food.Hunger));
            }
            foreach (var placementRecipe in placeablePlacementRecipes)
            {
                foreach (var stat in GetPlaceablePlacementStats(placementRecipe))
                {
                    stats.Add(stat);
                }
            }
            if (isEquipment)
            {
                if (isTool)
                {
                    var toolType = ToolTypeDesc.Get(tool.ToolType);
                    stats.Add(EntityStat.FromString($"Can Gather, Hunt and Craft up to tier {{0}}|~{tool.Level}"));

                    stats.Add(EntityStat.ToolPower(tool.Power, tool.ToolType, toolType.Name));
                }
                if (isWeapon)
                {
                    var weaponType = WeaponTypeDesc.Get(weapon.WeaponType);
                    stats.Add(EntityStat.WeaponDamage(weaponType.Name, weapon.MinDamage, weapon.MaxDamage));
                    stats.Add(EntityStat.WeaponCooldownMultiplier(weapon.Cooldown));
                    stats.Add(EntityStat.WeaponStaminaMultiplier(weapon.StaminaUseMultiplier));
                }

                foreach (var stat in equipment.Stats)
                {
                    stats.Add(EntityStat.FromCsvStatEntry(stat));
                }
            }

            // Buffs
            var buffs = new RishList<int>();
            var buffDurationOverrides = new RishList<int>();
            if (isFood)
            {
                foreach (var buffEffect in food.Buffs)
                {
                    buffs.Add(buffEffect.BuffId);
                    buffDurationOverrides.Add(buffEffect.Duration ?? 0);
                }
            }
            if (isEquipment && equipment.EquipmentBuffId > 0 && equipment.EquipmentBuffChancePerHit > 0)
            {
                buffs.Add(equipment.EquipmentBuffId);
                buffDurationOverrides.Add(0);
            }

            // Associated Skills
            var skills = new RishList<int>();

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                tier: itemDesc.Tier,
                frame: Props.showHeader && Props.showFrame ? ItemConcept.Create(id: Props.id) : Element.Null,
                title: itemDesc.Name,
                compendiumButton: Props.hideButtons || !Props.showHeader
                    ? Element.Null
                    : SmallButton.Create(
                        action: Sappy.OpenInCompendium,
                        icon: BasicIcons.Branch),
                hyperlinkButton: Props.hideButtons || !Props.showHeader
                    ? Element.Null
                    : SmallButton.Create(
                        action: Sappy.CopyHyperlink,
                        icon: BasicIcons.Link),
                rarity: itemDesc.Rarity,
                type: tag,
                children: new Children
                {
                    EntityDescription.Create(
                        description: desc,
                        requirements: requirements,
                        instructions: instructionsStringBuilder.ToString(),
                        durability: Props.durability,
                        maxDurability: Props.maxDurability),
                    stats.Count > 0 ? EntityStats.Create(stats: stats) : Element.Null,
                    skills.Count > 0 ? EntityAssociatedSkills.Create(skills: skills) : Element.Null,
                    buffs.Count > 0 ? EntityBuffsAndDebuffs.Create(buffsAndDebuffs: buffs, buffDurationOverrides: buffDurationOverrides) : Element.Null,
                },
                hideOpenInCompendium: Props.hideOpenInCompendium,
                showActions: Props.showActions,
                primaryAction: Props.primaryAction);
        }

        [SapTarget]
        private void OpenInCompendium() => UIState.Open(ModalType.Compendium, new CompendiumModalProps { initialTab = CompendiumModal.Tab.Items, initialSelectedEntityId = Props.id });

        [SapTarget]
        private void CopyHyperlink() => Hyperlinks.CopyItemHyperlink(Props.id);

        private static IEnumerable<PlaceablePlacementDesc> GetPlaceablePlacementRecipes(int itemId)
        {
            return SpacetimeService.conn.Db.PlaceablePlacementDesc.Iter()
                .Where(recipe => recipe.InputItem.ItemType == ItemType.Item && recipe.InputItem.ItemId == itemId);
        }

        private static IEnumerable<EntityStat> GetPlaceablePlacementStats(PlaceablePlacementDesc recipe)
        {
            yield return new EntityStat
            {
                icon = BasicIcons.Pin,
                name = "Valid Biomes",
                value = FormatRequiredBiomes(recipe)
            };

            var hasPavementTypes = recipe.AcceptablePavements is { Count: > 0 };
            var hasPavingRequirement = hasPavementTypes || recipe.RequiredPavingTier >= 0;
            var hasPlatformRequirement = recipe.AcceptableRiverPlatforms is { Count: > 0 };
            if (hasPavingRequirement || hasPlatformRequirement)
            {
                var surfaces = new List<string>();
                if (hasPavingRequirement)
                {
                    var paving = hasPavementTypes
                        ? string.Join(", ", recipe.AcceptablePavements.Select(id => PavingTileDesc.Get(id)?.Name ?? $"Pavement {{0}}|~{id}"))
                        : "Any pavement";
                    if (recipe.RequiredPavingTier > 0)
                    {
                        paving += $" (tier {{0}}+ required)|~{recipe.RequiredPavingTier}";
                    }
                    surfaces.Add(paving);
                }
                if (hasPlatformRequirement)
                {
                    surfaces.Add(string.Join(", ", recipe.AcceptableRiverPlatforms.Select(id => BuildingDesc.Get(id)?.Name ?? $"River platform {{0}}|~{id}")));
                }
                yield return new EntityStat
                {
                    icon = BasicIcons.Pin,
                    name = hasPlatformRequirement ? "Placement Surface" : "Acceptable Pavements",
                    value = string.Join(" OR ", surfaces)
                };
            }

            if (recipe.MassPlaceable)
            {
                var requirements = new List<string>();
                if (recipe.MassPlaceLevelRequirements != null)
                {
                    requirements.AddRange(recipe.MassPlaceLevelRequirements.Select(requirement =>
                        $"{{0}} level {{1}}|~{SkillDesc.Get(requirement.SkillId)?.Name}|~{requirement.Level}"));
                }
                if (recipe.MassPlaceRequiredKnowledges != null)
                {
                    requirements.AddRange(recipe.MassPlaceRequiredKnowledges.Select(id => SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(id)?.Name ?? $"Knowledge {{0}}|~{id}"));
                }
                yield return new EntityStat
                {
                    icon = BasicIcons.Pin,
                    name = "Mass Place",
                    value = requirements.Count == 0 ? "Available" : $"Requires {{0}} (plus normal placement requirements)|~{string.Join(", ", requirements)}"
                };
            }

            if (recipe.MinDistanceToGroup > 0)
            {
                yield return new EntityStat
                {
                    icon = BasicIcons.Range,
                    name = "Placement Spacing",
                    value = recipe.MinDistanceToGroup.ToString(CultureInfo.InvariantCulture)
                };
            }

            if (TryGetPlacementLimit(recipe, out var placementLimit))
            {
                yield return new EntityStat
                {
                    icon = BasicIcons.Placeholder,
                    name = "Placement Limit",
                    value = placementLimit.ToString(CultureInfo.InvariantCulture)
                };
            }
        }

        private static string FormatRequiredBiomes(PlaceablePlacementDesc recipe)
        {
            if (recipe.RequiredBiomes.Count == 0)
            {
                return "Any";
            }

            return string.Join(", ", recipe.RequiredBiomes
                .Select(biome => BiomeDesc.Get(biome)?.Name ?? biome.ToString()));
        }

        private static bool TryGetPlacementLimit(PlaceablePlacementDesc recipe, out ushort placementLimit)
        {
            var group = SpacetimeService.conn.Db.PlaceableGroupDesc.Iter()
                .FirstOrDefault(group => group.PlaceableIds.Contains(recipe.PlacedPlaceableId));

            placementLimit = group?.PlacementLimit ?? 0;
            return group != null;
        }
    }

    [RishValueType]
    public struct ItemInfoProps
    {
        public int id;
        public bool showHeader;
        // public int comparisonId;
        public int? durability;
        public int? maxDurability;
        public bool showFrame;
        public bool showActions;
        public bool hideButtons;
        public RishString primaryAction;
        public bool hideOpenInCompendium;
    }
}