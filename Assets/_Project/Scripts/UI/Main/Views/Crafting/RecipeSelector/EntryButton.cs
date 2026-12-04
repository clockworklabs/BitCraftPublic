using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        private partial class EntryButton : RishElement<EntryButtonProps>
        {
            protected override Element Render()
            {
                var badges = EntityBadges.None;
                if (Props.craftable)
                {
                    badges |= EntityBadges.Sufficient;
                }

                if (Props.cargo)
                {
                    return CargoConcept.Create(
                        id: Props.id,
                        badges: (CargoBadges)badges,
                        selectable: true,
                        selected: Props.selected,
                        action: Sappy.OnAction);
                }

                return ItemConcept.Create(
                    id: Props.id,
                    badges: (ItemBadges)badges,
                    selectable: true,
                    selected: Props.selected,
                    action: Sappy.OnAction);
            }

            [SapTarget]
            private void OnAction() => Action(Props.selected ? -1 : Props.recipeId);
        }

        [RishValueType]
        public struct EntryButtonProps
        {
            public int id;
            public bool cargo;
            public int recipeId;
            public bool selected;
            public bool craftable;

            public Action<int> action;
        }
    }
}