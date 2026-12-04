using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Sappy;


namespace BitCraft.UI.Randy
{
    public partial class ResourceInfo : RishElement<ResourceInfoProps>
    {
        protected override Element Render()
        {
            if (!ResourceDesc.TryGet(Props.id, out var resourceDesc))
            {
                return Element.Null;
            }

            var hasExtractionRecipe = ExtractionRecipeDesc.TryGetFromResource(resourceDesc.Id, out var extractionRecipe);
            var hasPlacementRecipe = ResourcePlacementRecipeDesc.TryGetByResourceId(resourceDesc.Id, out var resourcePlacementRecipe);
            hasExtractionRecipe = hasExtractionRecipe && (!Props.filterCompendiumRecipes || extractionRecipe.IsVisibleInCompendium());
            hasPlacementRecipe = hasPlacementRecipe && (!Props.filterCompendiumRecipes || resourcePlacementRecipe.IsVisibleInCompendium());

            var tag = $"{resourceDesc.Tag} - Tier {TierFormat.LongName(resourceDesc.Tier)}";

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                tier: resourceDesc.Tier,
                frame: Props.showHeader && Props.showFrame ? ResourceConcept.Create(id: Props.id) : Element.Null,
                title: resourceDesc.Name,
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
                rarity: resourceDesc.Rarity,
                hideOpenInCompendium: Props.hideOpenInCompendium,
                type: tag,
                children: new Children
                {
                    (hasExtractionRecipe) ? EntityLoot.Create(
                            recipeId: extractionRecipe.Id,
                            isCargo: false,
                            selectable: Props.selectable,
                            action: SappyProps.Action)
                        : Element.Null,
                    (hasPlacementRecipe) ? EntityResourcePlacementList.Create(recipeId: resourcePlacementRecipe.Id,
                        selectable: Props.selectable, action: SappyProps.Action) : Element.Null
                },
                showActions: Props.showActions,
                primaryAction: Props.primaryAction);
        }

        [SapTarget]
        private void OpenInCompendium() => UIState.Open(ModalType.Compendium, new CompendiumModalProps { initialTab = CompendiumModal.Tab.Resources, initialSelectedEntityId = Props.id });

        [SapTarget]
        private void CopyHyperlink() => Hyperlinks.CopyResourceHyperlink(Props.id);
    }

    [RishValueType]
    public struct ResourceInfoProps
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

        [IgnoreComparison]
        public Action<ItemType, int> action; //Needed for compendium navigation
    }
}