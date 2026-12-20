using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using System.Text;

using Amazon.S3.Model;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CargoInfo : RishElement<CargoInfoProps>
    {
        protected override Element Render()
        {
            if (!CargoDesc.TryGet(Props.id, out var cargoDesc))
            {
                return Element.Null;
            }

            // Can this cargo be extracted
            ExtractionRecipeDesc extract;
            var hasExtract = ExtractionRecipeDesc.TryGetFromCargo(cargoDesc.Id, out extract);
            hasExtract = hasExtract && (!Props.filterCompendiumRecipes || extract.IsVisibleInCompendium());
            // Is this cargo a supplies pack
            BuildingRepairsDesc repair;
            var isRepair = BuildingRepairsDesc.TryGet(cargoDesc.Id, out repair);

            bool acquired = Discovery.AcquiredCargo(cargoDesc.Id);
            bool discovered = Discovery.DiscoveredCargo(cargoDesc.Id);

            // is this cargo a input in Crafting Recipe
            int countCraftingRecipes = 0;
            foreach (var recipe in CraftingRecipeDesc.Enumerator)
            {
                if (recipe.ConsumedItemStacks.Any(itemStack => itemStack.ItemId == cargoDesc.Id && itemStack.ItemType == ItemType.Cargo))
                {
                    countCraftingRecipes++;
                }
            }
            // is this cargo a input in Construction Recipe
            var countConstructionRecipes = 0;
            foreach (var recipe in ConstructionRecipeDesc.Enumerator)
            {
                if (recipe.ConsumedCargoStacks.Any(cargoStack => cargoStack.ItemId == cargoDesc.Id && cargoStack.ItemType == ItemType.Cargo))
                {
                    countConstructionRecipes++;
                }
            }
            // is this cargo a input in Traveler Trade
            var countTravelerTrades = 0;
            foreach (var trade in SpacetimeService.conn.Db.TravelerTradeOrderDesc.Iter())
            {
                if (trade.RequiredItems.Any(item => item.ItemId == cargoDesc.Id && item.ItemType == ItemType.Cargo))
                {
                    countTravelerTrades++;
                }
            }

            var tag = cargoDesc.Tier > 0 ? $"Tier {{0}} {{1}}|~{cargoDesc.Tier}|~{cargoDesc.Tag}" : $"{cargoDesc.Tag}";
            if (isRepair)
            {
                tag = $"Supply Pack - {{0}} supplies|~{repair.RepairValue}";
            }

            // Description
            string desc;
            if (!acquired && discovered)
            {
                //descStringBuilder.AppendLine("[UNACQUIRED]");
            }
            desc = cargoDesc.Description;
            if (countCraftingRecipes > 0)
            {
                desc = $"{{0}}\nCrafting Recipes {{1}}|~{desc}|~{countCraftingRecipes}";
            }
            if (countConstructionRecipes > 0)
            {
                desc = $"{{0}}\nBuilding Recipes {{1}}|~{desc}|~{countConstructionRecipes}";
            }
            if (countTravelerTrades > 0)
            {
                desc = $"{{0}}\nTraveler Trades {{1}}|~{desc}|~{countTravelerTrades}";
            }

            // Instructions
            string instructions = "";
            if (isRepair)
            {
                instructions = "Use on Claim Totem to add supplies to claim";
            }
            if (hasExtract)
            {
                instructions = $"{{0}}Drop on the ground and hold Right-click to Loot|~{instructions}";
            }

            // Requirements
            var requirements = new Children();
            if (hasExtract)
            {
                foreach (var levelRequirement in extract.LevelRequirements)
                {
                    if (SkillDesc.TryGet(levelRequirement.SkillId, out var skillDesc))
                    {
                        requirements.Add(EntityRequirement.Create(
                                             text: $"Requires {{0}} Lvl {{1}} to gather|~{(skillDesc.Id == 1 ? "any skill at" : skillDesc.Name)}|~{levelRequirement.Level}",
                                             isRequirementMet: RecipeUtils.MeetsLevelRequirement(levelRequirement, Player.Local.Experience.ExperienceStacks)));
                    }
                }
            }

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                tier: cargoDesc.Tier,
                frame: Props.showHeader && Props.showFrame ? CargoConcept.Create(id: Props.id) : Element.Null,
                title: cargoDesc.Name,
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
                rarity: cargoDesc.Rarity,
                type: tag,
                hideOpenInCompendium: Props.hideOpenInCompendium,
                children: new Children
                {
                    EntityDescription.Create(
                        description: desc,
                        requirements: requirements,
                        instructions: instructions),
                    hasExtract
                        ? EntityLoot.Create(
                            recipeId: extract.Id,
                            isCargo: true,
                            selectable: Props.selectable,
                            action: SappyProps.Action)
                        : Element.Null,
                },
                showActions: Props.showActions,
                primaryAction: Props.primaryAction);
        }

        [SapTarget]
        private void OpenInCompendium() => UIState.Open(ModalType.Compendium, new CompendiumModalProps { initialTab = CompendiumModal.Tab.Cargo, initialSelectedEntityId = Props.id });

        [SapTarget]
        private void CopyHyperlink() => Hyperlinks.CopyCargoHyperlink(Props.id);
    }

    [RishValueType]
    public struct CargoInfoProps
    {
        public int id;
        public bool showHeader;
        public bool showFrame;
        public bool showActions;
        public bool hideButtons;
        public bool hideOpenInCompendium;
        public bool filterCompendiumRecipes;
        public RishString primaryAction;
        public bool selectable;

        public Action<ItemType, int> action; //Needed for compendium navigation
    }
}