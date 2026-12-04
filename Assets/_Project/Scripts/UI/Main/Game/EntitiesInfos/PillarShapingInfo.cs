using RishUI;
using BitCraft.Spacetime;


namespace BitCraft.UI.Randy
{
    public partial class PillarShapingInfo : RishElement<PillarShapingInfoProps>
    {
        protected override Element Render()
        {
            if (!PillarShapingDesc.TryGet(Props.id, out var pillarShapingDesc))
            {
                return Element.Null;
            }

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                tier: pillarShapingDesc.Tier,
                frame: Props.showHeader && Props.showFrame ? PillarShapingConcept.Create(id: pillarShapingDesc.Id) : Element.Null,
                title: pillarShapingDesc.Name,
                //rarity: PillarShapingDesc.Rarity,
                children: new Children
                {
                    EntityPillarShapingList.Create(recipeId: pillarShapingDesc.Id)
                },
                showActions: Props.showActions,
                primaryAction: Props.primaryAction,
                hideOpenInCompendium: true);
        }
    }

    [RishValueType]
    public struct PillarShapingInfoProps
    {
        public int id;
        public bool showHeader;
        public bool showFrame;
        public bool showActions;
        public RishString primaryAction;

        public bool playerBased;
    }
}