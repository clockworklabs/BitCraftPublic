using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal
    {
        public partial class ProspectingTab : RishElement<NoProps, ProspectingGroupState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceState_OnUpdate;
                Setup();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceState_OnUpdate;
            }

            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 2,
                children: new Children
                {
                    TextInput.Create(displayValue: "Search", displayValueIsPlaceholder: true, value: State.searchString, onChange: Sappy.OnSearchChanged),
                    State.children.Count > 0
                        ? GridScrollView.Create(className: "flex-grow-1", elementsPerRow: 2, gap: 2, children: State.children)
                        : Empty.Create(className: "flex-grow-1", text: "You have no abilities in this group")
                });

            private void ExperienceState_OnUpdate(EventContext context, ExperienceState oldRow, ExperienceState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;
                // Unlocks likely happen on gaining skill levels
                Setup();
            }

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    var children = new Children();

                    foreach (var prospecting in SpacetimeService.conn.Db.ProspectingDesc.Iter())
                    {
                        var prospectingAbility = new AbilityType.Prospecting(prospecting.Id);
                        if (AbilityUnlockDesc.Evaluate(prospectingAbility, out _))
                        {
                            children.Add(AbilitiesModal.AbilityItem.Create(searchString: State.searchString, desc: new AbilityDesc
                            {
                                type = AbilityTypeEnum.Prospecting,
                                targetId = prospecting.Id
                            }));
                        }
                    }

                    SetChildren(children);
                }
            }

            [SapTarget]
            private void OnSearchChanged(string value)
            {
                SetSearchString(value);
                Setup();
            }
        }

        [RishValueType]
        public struct ProspectingGroupState
        {
            public Children children;
            public RishString searchString;
        }
    }
}