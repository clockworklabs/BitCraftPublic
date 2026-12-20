using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BitCraft.Internationalization;
using BitCraft.UI.Randy;

namespace BitCraft.Spacetime
{
    public partial class ItemDesc
    {
        public static IEnumerable<ItemDesc> Enumerator => SpacetimeService.conn.Db.ItemDesc.Iter();

        public static string IconAssetNameParsed(int itemId, int quantity)
        {
            if (itemId <= 0)
            {
                return null;
            }

            var item = Get(itemId);
            if (item == null)
            {
                return null;
            }

            var pathsAndQuantities = AssetPath.ParseAssetPath(item.IconAssetName);

            for (var i = pathsAndQuantities.Count - 1; i >= 0; --i)
            {
                var (p, q) = pathsAndQuantities[i];
                if (quantity >= q)
                {
                    return p;
                }
            }

            return pathsAndQuantities[0].Item1;
        }

        public static ItemDesc Get(int id) => SpacetimeService.conn.Db.ItemDesc.Id.Find(id);
        public static bool TryGet(int id, out ItemDesc result)
        {
            result = Get(id);

            return result != null;
        }

        // Note: Only used in cheats and linking via chat. If this becomes part of a hot loop, we might want to index it on the server to get a matching index on client.
        public static ItemDesc GetByName(string name, Language language = null) => Enumerator.FirstOrDefault(x => string.Equals(I18N.Get(x.Name, language), name, StringComparison.OrdinalIgnoreCase));
        public static bool TryGetByName(string name, out ItemDesc result) => TryGetByName(name, null, out result);
        public static bool TryGetByName(string name, Language language, out ItemDesc result)
        {
            result = GetByName(name, language);
            return result != null;
        }

        public string GetSpriteAddress(int qty = 1)
        {
            return IconAssetNameParsed(this.Id, qty);
        }

        public bool CanBeCrafted() => CraftingRecipeDesc.Enumerator.Any(recipe => Discovery.DiscoveredCrafting(recipe.Id) && recipe.CraftedItemId == Id);
        public bool CanBeUsedToCraft() => CraftingRecipeDesc.Enumerator.Any(recipe => Discovery.DiscoveredCrafting(recipe.Id) && recipe.ConsumedItemStacks.Any(stack => stack.ItemId == Id));

        public static string GetBackgroundSpriteAddress(int tier)
        {
            string sprite;
            switch (tier)
            {
                case 0:
                    sprite = "UI/ItemSlotT0";
                    break;
                case 1:
                    sprite = "UI/ItemSlotT1";
                    break;
                case 2:
                    sprite = "UI/ItemSlotT2";
                    break;
                default:
                    sprite = "UI/ItemSlotUntiered";
                    break;
            }
            return sprite;
        }

        // Roman numerals are the same in every language, so they are never translated.
        public static string GetTierNumeral(int tier)
        {
            var numeral = TierNumeral(tier);
            return numeral.Length == 0 ? numeral : I18N.DontLocalize(numeral);
        }

        [SkipI18n]
        private static string TierNumeral(int tier)
        {
            string numeral;
            switch (tier)
            {
                case 0:
                    numeral = "0";
                    break;
                case 1:
                    numeral = "I";
                    break;
                case 2:
                    numeral = "II";
                    break;
                default:
                    numeral = "";
                    break;
            }
            return numeral;
        }

        public static string GetDetails(int id, int count = 0, int collectiblesInVault = 0) => GetDetails(Get(id), count, collectiblesInVault);
        public static string GetDetails(ItemDesc item, int count = 0, int collectiblesInVault = 0)
        {
            if (item == null)
            {
                return null;
            }
            bool acquired = Discovery.AcquiredItem(item.Id);
            bool discovered = Discovery.DiscoveredItem(item.Id);
            bool isCollectibleDeed = CollectibleDesc.TryGetCollectibleFromItemDeed(item.Id, out var collectible);
            var countStr = (count > 1) ? $" x{{0}}|~{count}" : "";
            string editorInfo = null;
#if UNITY_EDITOR
            editorInfo = $" [{{0}}]|~{item.Id}";
#endif

            string str = $"<style=p><style=h4><b>{{0}}{{1}}{{2}}</b></style>\n|~{item.Name}|~{countStr}|~{editorInfo}";
            if (item.Tier >= 1)
            {
                str = $"{{0}}<style=h4yellow>Tier {{1}} - {{2}}</style>\n|~{str}|~{item.Tier}|~{item.Tag}";
            }
            else
            {
                str = $"{{0}}<style=h4yellow>{{1}}</style>\n|~{str}|~{item.Tag}";
            }
            if (isCollectibleDeed)
            {
                if (collectiblesInVault == 0)
                {
                    str = $"{{0}}<style=red>Not collected</style>\n|~{str}";
                }
                else
                {
                    str = $"{{0}}<style=green>In collection - {{1}}</style>\n|~{str}|~{collectiblesInVault}";
                }
            }

            //Discovery State
            if (acquired)
            {
                str = $"{{0}}<style=green>[ACQUIRED]</style>\n|~{str}";
            }
            else if (discovered)
            {
                str = $"{{0}}<style=yellow>[DISCOVERED]</style>\n|~{str}";
                foreach (var recipe in CraftingRecipeDesc.Enumerator)
                {
                    if (recipe.ConsumedItemStacks.Any(itemStack => itemStack.ItemId == item.Id))
                    {
                        str = $"{{0}}<style=h4yellow>[Crafting Ingredient]</style>\nAcquiring this item may unlock new crafting recipes!\n\n|~{str}";
                        break;
                    }
                }
                foreach (var recipe in ConstructionRecipeDesc.Enumerator)
                {
                    if (recipe.ConsumedItemStacks.Any(itemStack => itemStack.ItemId == item.Id))
                    {
                        str = $"{{0}}<style=h4yellow>[Building Ingredient]</style>\nAcquiring this item may unlock new building recipes!\n\n|~{str}";
                        break;
                    }
                }
            }
            else
            {
                str = $"{{0}}<style=redbig>[UNKNOWN] - IF YOU ARE SEEING THIS SOMETHING IS BROKEN!!</style>\n|~{str}";
            }

            if (!string.IsNullOrEmpty(item.Description))
            {
                str = $"{{0}}{{1}}\n|~{str}|~{item.Description}";
            }

            var scroll = KnowledgeScrollDesc.Get(item.Id);
            if (scroll != null)
            {
                // Check if known?
                str = $"{{0}}<style=green>Right-click > Read to permanently gain knowledge\nYou can read the contents of this in the Lore section of your compendium after reading</style>\n|~{str}";
            }

            var repair = BuildingRepairsDesc.Get(item.Id);
            if (repair != null)
            {
                str = $"{{0}}\n<style=h4yellow>[Supplies]</style>\nCan be used to repair a building or supply a claim by {{1}} supply\n|~{str}|~{repair.RepairValue}";
            }

            var equipment = EquipmentDesc.Get(item.Id);
            if (equipment != null)
            {
                var tools = ToolDesc.Get(item.Id);
                var weapon = WeaponDesc.Get(item.Id);

                if (tools != null)
                {
                    str = $"{{0}}\n<style=h4yellow>[Equipment - Tool]</style>\n|~{str}";
                }
                else if (weapon != null)
                {
                    str = $"{{0}}\n<style=h4yellow>[Equipment - Weapon]</style>\n|~{str}";
                }
                else if (equipment.ClothingVisual != null && equipment.Stats.Count > 0)
                {
                    str = $"{{0}}\n<style=h4yellow>[Equipment - Artifact]</style>\n|~{str}";
                }
                else
                {
                    str = $"{{0}}\n<style=h4yellow>[Equipment - Cosmetic]</style>\n|~{str}";
                }

                foreach (var slot in equipment.Slots)
                {
                    str = $"{{0}}{{1}} Slot\n|~{str}|~{slot}";
                }

                var levelRequirement = equipment.LevelRequirement;
                if (levelRequirement != null)
                {
                    var skill = SkillDesc.Get(levelRequirement.SkillId);
                    if (skill != null)
                    {
                        str = $"{{0}}Requires {{1}} Lvl {{2}} to equip\n\n|~{str}|~{(skill.Id == 1 ? "any skill at" : skill.Name)}|~{levelRequirement.Level}";
                    }
                }

                if (tools != null)
                {
                    str = $"{{0}}\t<style=h4yellow>[Tool]</style>\n|~{str}";
                    foreach (var tool in tools)
                    {
                        var type = ToolTypeDesc.Get(tool.ToolType);
                        if (type != null)
                        {
                            str = $"{{0}}\t{{1}} - Power: {{2}}\n\tCan harvest/craft up to tier {{3}}\n|~{str}|~{type.Name}|~{tool.Power}|~{tool.Level}";
                        }
                    }
                }
                if (weapon != null)
                {
                    str = $"{{0}}\n\t<style=h4yellow>[Weapon]</style>\n|~{str}";
                    var type = WeaponTypeDesc.Get(weapon.WeaponType);
                    if (type != null)
                    {
                        str = $"{{0}}\t{{1}}\n|~{str}|~{type.Name}";
                    }
                }

                str = AppendStatsDetails(str, equipment.Stats);
                str = AppendEquipmentBuffProcDetails(str, equipment);
            }

            var food = FoodDesc.Get(item.Id);
            if (food != null)
            {
                str = $"{{0}}\n<style=h4yellow>[Consumable]</style>\n|~{str}";
                if (food.UpToHp > 0)
                {
                    str = $"{{0}}Restore Health: +{{1}} (up to {{2}})\n|~{str}|~{food.Hp}|~{food.UpToHp}";
                }
                else
                {
                    str = $"{{0}}Restore Health: +{{1}}\n|~{str}|~{food.Hp}";
                }
                if (food.UpToStamina > 0)
                {
                    str = $"{{0}}Restore Stamina: +{{1}} (up to {{2}})\n|~{str}|~{food.Stamina}|~{food.UpToStamina}";
                }
                else
                {
                    str = $"{{0}}Restore Stamina: +{{1}}\n|~{str}|~{food.Stamina}";
                }
                str = $"{{0}}Statiation: +{{1}}\n|~{str}|~{food.Hunger}";

                //Buffs
                str = $"{{0}}\n<style=h4yellow>Gain Effects:</style>\n|~{str}";
                str = AppendBuffDetails(str, food.Buffs.Select(b => b.BuffId).ToList());
            }

            if (isCollectibleDeed)
            {
                str = @$"{{0}}\n<style=h4yellow>[Collectible Deed]</style>
<i><#ffcc00>Right-click to add to vault</color></i>
{{1}}
{{2}} - <#{{3}}>{{4}}</color>\n|~{str}|~{collectible.Name}|~{CollectibleDesc.CategoryNames[collectible.CollectibleType]}|~{CollectibleDesc.RarityColors[collectible.CollectibleRarity]}|~{collectible.CollectibleRarity}";
            }

            return str;
        }

        private static string AppendStatsDetails(string builder, List<CsvStatEntry> stats)
        {
            var statsStr = CharacterStatDesc.StatsDetailsString(stats, "\t");
            return $"{{0}}{{1}}|~{builder}|~{statsStr}";
        }

        private static string AppendBuffDetails(string builder, List<int> buffIds)
        {
            var buffsStr = BuffDesc.BuffDetailsString(buffIds);
            return $"{{0}}{{1}}|~{builder}|~{buffsStr}";
        }

        private static string AppendEquipmentBuffProcDetails(string builder, EquipmentDesc equipment)
        {
            if (equipment.EquipmentBuffId <= 0 || equipment.EquipmentBuffChancePerHit <= 0)
            {
                return builder;
            }

            var buff = BuffDesc.Get(equipment.EquipmentBuffId);
            if (buff == null)
            {
                return builder;
            }

            var chancePercent = (equipment.EquipmentBuffChancePerHit * 100f).ToString("0.##", CultureInfo.InvariantCulture);
            var skillClause = equipment.EquipmentBuffSkillId == (int)SkillType.Any
                ? string.Empty
                : SkillDesc.TryGet(equipment.EquipmentBuffSkillId, out var equipmentBuffSkill)
                    ? $" with every {{0}} action taken|~{equipmentBuffSkill.Name}"
                    : string.Empty;
            var buffStats = CharacterStatDesc.StatsDetailsString(buff.Stats, "\t");
            return $"{{0}}\n<style=h4yellow>Profession Effect:</style>\n{{1}}% chance{{2}} to give <style=h4yellow>{{3}}</style> for {{4}}\n{{5}}|~{builder}|~{chancePercent}|~{skillClause}|~{buff.Description}|~{TimeFormat.Long(buff.Duration)}|~{buffStats}";
        }

        public static int EmpireCurrencyId => SpacetimeService.conn.Db.ItemDesc.Iter().FirstOrDefault(i => i.Tag == "Empire Currency").Id;

        public static string EmpireCurrencySpriteAddress => Get(EmpireCurrencyId).GetSpriteAddress();

        public static string EmpireCurrencyName => Get(EmpireCurrencyId).Name;
    }
}