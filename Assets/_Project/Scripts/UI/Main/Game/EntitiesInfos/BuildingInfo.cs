using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using System.Text;
using System;
using RishUI;
using Sappy;


namespace BitCraft.UI.Randy
{
    public partial class BuildingInfo : RishElement<BuildingInfoProps>
    {
        protected override Element Render()
        {
            if (!BuildingDesc.TryGet(Props.id, out var buildingDesc)) return Element.Null;

            var hasRecipe = ConstructionRecipeDesc.TryGetByBuildingId(buildingDesc.Id, out var constructionRecipe);
            hasRecipe = hasRecipe && (!Props.filterCompendiumRecipes || constructionRecipe.IsVisibleInCompendium());

            string desc = "";
            string instructions = "";
            var instructionsStringBuilder = new StringBuilder();
            var tag = "";
            foreach (var function in buildingDesc.Functions)
            {
                var type = SpacetimeService.conn.Db.BuildingTypeDesc.Id.Find(function.FunctionType);
                switch (type.Category)
                {
                    case BuildingCategory.Infrastructure:
                        tag = type.Name;
                        desc = $"{{0}}Effect radius: {{1}}\n|~{desc}|~{buildingDesc.InfrastructureRadius}";
                        break;
                    case BuildingCategory.Crafting:
                        {
                            tag = $"{{0}} - Tier {{1}}|~{type.Name}|~{function.Level}";
                            var isPassive = (function.RefiningSlots + function.RefiningCargoSlots) > 0;
                            var slots = (isPassive) ? function.RefiningSlots : function.CraftingSlots;
                            var passiveactive = (isPassive) ? "Passive Crafting Slots" : "Active Project Slots";
                            desc = $"{{0}}{{1}}: {{2}}\n|~{desc}|~{passiveactive}|~{slots}";
                            break;
                        }
                    case BuildingCategory.TerrraformingBase:
                        tag = "Terraforming Site";
                        instructions = $"{{0}}Can be used to alter the height of terrain|~{instructions}";
                        break;
                    case BuildingCategory.Barter:
                        desc = $"{{0}}{{1}} - Tier {{2}}\nCan list up to {{3}} trades\n|~{desc}|~{type.Name}|~{function.Level}|~{function.TradeOrders}";
                        break;
                    case BuildingCategory.Storage:
                        {
                            var isStockpile = (function.CargoSlots) > 0;
                            if (string.IsNullOrWhiteSpace(tag))
                            {
                                tag = isStockpile ? "Cargo Stockpile" : $"Storage Container";
                            }
                            var slots = (isStockpile) ? $"{{0}} slots, {{1}} cargo each|~{function.CargoSlots}|~{function.CargoSlotSize / 6000}" : $"{function.StorageSlots}";
                            var storagestockpile = (isStockpile) ? "Cargo Stockpile" : "Item Storage";
                            desc = $"{{0}}{{1}} - Tier {{2}}\n{{3}}: {{4}}\n|~{desc}|~{type.Name}|~{function.Level}|~{storagestockpile}|~{slots}";
                            break;
                        }
                    case BuildingCategory.Bed:
                        tag = "Player Bed";
                        instructions = $"{{0}}Can be slept in to quickly regen stats|~{instructions}";
                        break;
                    case BuildingCategory.Residential:
                        tag = "Residential";
                        instructions = $"{{0}}Can set your home teleport|~{instructions}";
                        break;
                    case BuildingCategory.Ornamental:
                        tag = "Decoration";
                        break;
                    case BuildingCategory.EmpireFoundry:
                        tag = "Foundry";
                        break;
                    case BuildingCategory.PlayerHousing:
                        instructions = $"{{0}}Housing slots: {{1}}\nIncome per slot: {{2}}\n|~{instructions}|~{function.HousingSlots}|~{function.HousingIncome}";
                        break;
                }
            }
            var portal = BuildingPortalDesc.GetByBuildingId(buildingDesc.Id).FirstOrDefault();
            if (portal != null)
            {
                tag = "Enterable Building";
                if (InteriorPortalConnectionsDesc.GetByEntrancePortalId(portal.Id) == null)
                {
                    UnityEngine.Debug.Log(buildingDesc.Name);
                }
                else
                {
                    var insideExit = InteriorPortalConnectionsDesc.GetByEntrancePortalId(portal.Id).ExitSpawnId;
                    var interiorInstanceId = SpacetimeService.conn.Db.InteriorSpawnDesc.Id.Find(insideExit).InteriorInstanceId;
                    var shapeId = InteriorInstanceDesc.Get(interiorInstanceId).InteriorShapeId;
                    var size = InteriorShapeDesc.Get(shapeId).InteriorSize();
                    desc = $"{{0}}Interior Size {{1}} tiles\n|~{desc}|~{size}";
                }
            }
            desc = $"{{0}}{{1}}|~{desc}|~{buildingDesc.Description}";

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                tier: buildingDesc.Level,
                frame: Props.showHeader && Props.showFrame ? CargoConcept.Create(id: Props.id) : Element.Null,
                title: buildingDesc.Name,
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
                type: tag,
                hideOpenInCompendium: Props.hideOpenInCompendium,
                /*rarity: buildingDesc.Rarity,*/
                children: new Children
                {
                    EntityDescription.Create(
                        description: desc,
                        //requirementsMet: requirementsMet,
                        //requirements: requirements,
                        instructions: instructions),
                    (hasRecipe) ? EntityConstructionList.Create(recipeId: constructionRecipe.Id,
                        selectable: Props.selectable, action: SappyProps.Action) : Element.Null
                },
                showActions: Props.showActions,
                primaryAction: Props.primaryAction);
        }

        [SapTarget]
        private void OpenInCompendium() => UIState.Open(ModalType.Compendium, new CompendiumModalProps { initialTab = CompendiumModal.Tab.Structures, initialSelectedEntityId = Props.id });

        [SapTarget]
        private void CopyHyperlink() => Hyperlinks.CopyBuildingHyperlink(Props.id);
    }

    [RishValueType]
    public struct BuildingInfoProps
    {
        public int id;
        public bool showHeader;
        public bool showFrame;
        public bool showActions;
        public bool hideButtons;
        public bool hideOpenInCompendium;
        public bool filterCompendiumRecipes;
        public bool selectable;

        [IgnoreComparison]
        public Action<ItemType, int> action;
        public RishString primaryAction;
    }
}