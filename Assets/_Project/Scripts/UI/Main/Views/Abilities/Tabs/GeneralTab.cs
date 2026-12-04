using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal
    {
        public partial class GeneralTab : RishElement<NoProps, GeneralGroupState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                Setup();
            }

            void IMountingListener.ElementWillUnmount() { }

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

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    var children = new Children();

                    foreach (var abilityDesc in SpacetimeService.conn.Db.AbilityCustomDesc.Iter())
                    {
                        var ability = new AbilityType.Custom(abilityDesc.Id);
                        if (AbilityUnlockDesc.Evaluate(ability, out _))
                        {
                            children.Add(AbilityCustom.Create(
                                             searchString: State.searchString,
                                             desc: new AbilityDesc
                                             {
                                                 type = AbilityTypeEnum.Custom,
                                                 targetId = abilityDesc.Id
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
        public struct GeneralGroupState
        {
            public Children children;
            public RishString searchString;
        }
    }
}