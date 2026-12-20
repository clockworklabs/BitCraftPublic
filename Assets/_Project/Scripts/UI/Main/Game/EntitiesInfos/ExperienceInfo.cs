using RishUI;
using BitCraft.Spacetime;


namespace BitCraft.UI.Randy
{
    public partial class ExperienceInfo : RishElement<ExperienceInfoProps>
    {
        protected override Element Render()
        {
            if (!SkillDesc.TryGet(Props.id, out var skillDesc))
            {
                return Element.Null;
            }

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                // tier: 1,
                frame: /*Props.showHeader && Props.showFrame ? PavingConcept.Create(id: pavingDesc.Id) : */Element.Null,
                title: $"{{0}} {{1}} Experience|~{Props.amount}|~{skillDesc.Name}",
                //rarity: pavingDesc.Rarity,
                // children: new Children
                // {
                //     EntityPavingList.Create(recipeId: pavingDesc.Id)
                // },
                // showActions: Props.showActions,
                // primaryAction: Props.primaryAction,
                hideOpenInCompendium: true);
        }
    }

    [RishValueType]
    public struct ExperienceInfoProps
    {
        public int id;
        public bool showHeader;
        public int amount;
        // public bool showActions;
        // public RishString primaryAction;
    }
}