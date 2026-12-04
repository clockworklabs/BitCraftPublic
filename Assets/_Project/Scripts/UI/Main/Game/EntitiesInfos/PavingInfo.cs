using RishUI;
using BitCraft.Spacetime;


namespace BitCraft.UI.Randy
{
    public partial class PavingInfo : RishElement<PavingInfoProps>
    {
        protected override Element Render()
        {
            if (!PavingTileDesc.TryGet(Props.id, out var pavingDesc))
            {
                return Element.Null;
            }

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                tier: pavingDesc.Tier,
                frame: Props.showHeader && Props.showFrame ? PavingConcept.Create(id: pavingDesc.Id) : Element.Null,
                title: pavingDesc.Name,
                //rarity: pavingDesc.Rarity,
                children: new Children
                {
                    EntityPavingList.Create(recipeId: pavingDesc.Id)
                },
                showActions: Props.showActions,
                primaryAction: Props.primaryAction,
                hideOpenInCompendium: true);
        }
    }

    [RishValueType]
    public struct PavingInfoProps
    {
        public int id;
        public bool showHeader;
        public bool showFrame;
        public bool showActions;
        public RishString primaryAction;
    }
}