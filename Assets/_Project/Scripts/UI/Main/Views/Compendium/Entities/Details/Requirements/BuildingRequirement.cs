using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class BuildingRequirement : RishElement<BuildingRequirementProps>
        {
            protected override Element Render()
            {
                var toolText = Props.tier > 0 ? $"{TierFormat.LongName(Props.tier)} {BuildingTypeDesc.Get(Props.typeId).Name}" : BuildingTypeDesc.Get(Props.typeId).Name;

                var buildings = new Children();
                foreach (var building in BuildingDesc.Enumerator)
                {
                    if (!building.ShowInCompendium || !building.FulfillsFunction(Props.typeId, Props.tier)) continue;
                    buildings.Add(EntityConcept.Create(
                        type: EntityType.Building,
                        id: building.Id,
                        clickAction: OnEntityClicked));
                }

                return VStack.Create(gap: 2, children: new Children
                {
                    HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            BadgeLabel.Create(
                                badge: BasicIcons.House,
                                label: "Building"),
                            FlexibleRTL.Create(className: "flex-grow-1"),
                            P.Create(text: toolText)
                        }),
                    Grid.Create(gap: 1, children: buildings)
                });
            }

            private void OnEntityClicked(EntityType type, int id) => Props.entityNavigationAction?.Invoke(type, id);
        }

        [RishValueType]
        public struct BuildingRequirementProps
        {
            public int typeId;
            public int tier;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }
    }
}