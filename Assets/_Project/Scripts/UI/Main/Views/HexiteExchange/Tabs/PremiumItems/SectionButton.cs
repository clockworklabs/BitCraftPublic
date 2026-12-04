using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class PremiumItemsSectionButton : RishElement<PremiumItemsSectionButtonProps>
        {
            protected override Element Render() => SmallTile.Create(
                icon: Props.section.GetIcon(),
                selected: Props.selected.HasValue && Props.section == Props.selected.Value,
                action: Sappy.DoAction);

            [SapTarget]
            private void DoAction() => Action(Props.section);
        }

        [RishValueType]
        public struct PremiumItemsSectionButtonProps
        {
            public PremiumItemsSection section;
            public PremiumItemsSection? selected;
            public Action<PremiumItemsSection> action;
        }
    }
}