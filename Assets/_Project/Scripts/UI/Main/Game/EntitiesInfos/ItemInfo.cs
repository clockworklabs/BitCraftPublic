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

            var tag = itemDesc.Tier > 0 ? $"Tier {itemDesc.Tier} {itemDesc.Tag}" : $"{itemDesc.Tag}";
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
                    desc = $"{desc}\n\n";
                    if (deployable.Capacity >= 1)
                    {
                        desc = $"{desc}Driver Seats: 1\n";
                    }
                    if (deployable.Capacity >= 2)
                    {
                        desc = $"{desc}Passenger Seats: {deployable.Capacity - 1}\n";
                    }

                    if (deployable.Capacity > 0)
                    {
                        if (deployable.DeployableType == DeployableType.Boat)
                        {
                            desc = $"{desc}Speed: {deployable.Speed[(int)SurfaceType.Lake].Speed}\nWater Climb Height: {deployable.Pathfinding.MaxSwimHeightDelta}\n";
                        }
                        else
                        {
                            desc = $"{desc}Speed: {deployable.Speed[(int)SurfaceType.Ground].Speed}\n";
                        }
                    }
                    if (deployable.Storage > 0)
                    {
                        desc = $"{desc}Item Slots: {deployable.Storage}\nItem Slot Depth: {deployable.ItemSlotSize / 6000}x\n";
                    }
                    if (deployable.Stockpile > 0)
                    {
                        desc = $"{desc}Cargo Slots: {deployable.Stockpile}\nCargo Slot Depth: {deployable.CargoSlotSize / 6000}x\n";
                    }

                    if (deployable.Stats?.Count > 0)
                    {
                        desc = $"{desc}{CharacterStatDesc.StatsDetailsString(deployable.Stats)}";
                    }
                }
            }

            if (countCraftingRecipes > 0)
            {
                desc = $"{desc}\nCrafting Recipes {countCraftingRecipes}";
            }
            if (countConstructionRecipes > 0)
            {
                desc = $"{desc}\nBuilding Recipes {countConstructionRecipes}";
            }
            if (countConversionRecipes > 0)
            {
                desc = $"{desc}\nConversion Recipes {countConversionRecipes}";
            }
            if (countTravelerTrades > 0)
            {
                desc = $"{desc}\nTraveler Trades {countTravelerTrades}";
            }

            var instructionsStringBuilder = new StringBuilder();
            // Instructions
            //if (isEquipment)
            //{
            //    instructionsStringBuilder.AppendLine($"Left-click to equip.");
            //}
            if (isFood)
            {
                desc = $"{desc}\n\nShift + E will eat the first item in your inventory\n";
            }
            if (isPlaceablePlacementSourceItem)
            {
                desc = $"{desc}\n\nCan be placed in the world.";
            }
            if (isKnowledgeScroll)
            {
                desc = $"{desc}\n\nConsuming this will permanently add knowledge to your character.";
            }
            if (isCollectibleDeed)
            {
                desc = $"{desc}\n\nConsuming this will add a collectible to your vault. Can be converted back to a deed from the vault.";
            }
            if (isEquipment && equipment.EquipmentBuffId > 0 && equipment.EquipmentBuffChancePerHit > 0 && BuffDesc.TryGet(equipment.EquipmentBuffId, out var equipmentBuff))
            {
                var chancePercent = (equipment.EquipmentBuffChancePerHit * 100f).ToString("0.##", CultureInfo.InvariantCulture);
                var skillClause = equipment.EquipmentBuffSkillId == (int)SkillType.Any
                    ? string.Empty
                    : SkillDesc.TryGet(equipment.EquipmentBuffSkillId, out var equipmentBuffSkill)
                        ? $" with every {equipmentBuffSkill.Name} action taken"
                        : string.Empty;
                desc = $"{desc}\n\n{chancePercent}% chance{skillClause} to give {equipmentBuff.Description} for {TimeFormat.Long(equipmentBuff.Duration)}";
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
                                             text: $"Requires {(skillDesc.Id == 1 ? "any skill at" : skillDesc.Name)} Lvl {equipment.LevelRequirement.Level} to equip",
                                             isRequirementMet: equipment.MeetsLevelRequirement()));
                    }
                }

                foreach (var achievementId in equipment.RequiredAchievements)
                {
                    if (AchievementDesc.TryGet(achievementId, out var achievementDesc))
                    {
                        requirements.Add(EntityRequirement.Create(text: $"Requires Achievement {achievementDesc.Name} to equip", isRequirementMet: achievementDesc.GetCompletion() >= 1f));
                    }
                }
                foreach (var requirement in equipment.RequiredKnowledges)
                {
                    var knowledgeDesc = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(requirement);
                    if (knowledgeDesc != null)
                    {
                        var met = Discovery.AcquiredSecondaryKnowledge(requirement);
                        requirements.Add(EntityRequirement.Create(text: $"Requires {knowledgeDesc.Name} to equip", isRequirementMet: met));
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
                        requirements.Add(EntityRequirement.Create(text: $"Requires {knowledgeDesc.Name} to convert to deed", isRequirementMet: met));
                    }
                }
                foreach (var requirement in collectible.RequiredKnowledgesToUse)
                {
                    var knowledgeDesc = SpacetimeService.conn.Db.SecondaryKnowledgeDesc.Id.Find(requirement);
                    if (knowledgeDesc != null)
                    {
                        var met = Discovery.AcquiredSecondaryKnowledge(requirement);
                        requirements.Add(EntityRequirement.Create(text: $"Requires {knowledgeDesc.Name} to use", isRequirementMet: met));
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
                    stats.Add(EntityStat.FromString($"Can Gather, Hunt and Craft up to tier {tool.Level}"));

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

            if (recipe.AcceptablePavements is { Count: > 0 })
            {
                yield return new EntityStat
                {
                    icon = BasicIcons.Pin,
                    name = "Acceptable Pavements",
                    value = string.Join(", ", recipe.AcceptablePavements
                        .Select(id => PavingTileDesc.Get(id)?.Name ?? $"Pavement {id}"))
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
