using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal
    {
        public partial class EquipmentPresetTab : RishElement<NoProps, EquipmentPresetGroupState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.EquipmentPresetState.OnInsert += EquipmentPresetState_OnInsert;
                Setup();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.EquipmentPresetState.OnInsert -= EquipmentPresetState_OnInsert;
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


            private void EquipmentPresetState_OnInsert(EventContext context, EquipmentPresetState row)
            {
                Setup();
            }

            private void Setup()
            {
                var presetCount = SpacetimeService.conn.Db.EquipmentPresetState.PlayerEntityId.Filter(Player.LocalEntityId).Count();

                using (ManagedContext.New())
                {
                    var children = new Children();

                    if (presetCount > 1)
                    {
                        for (var i = 0; i <= presetCount; i++)
                        {
                            children.Add(AbilitiesModal.AbilityItem.Create(searchString: State.searchString, desc: new AbilityDesc
                            {
                                type = AbilityTypeEnum.EquipPreset,
                                targetId = i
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
        public struct EquipmentPresetGroupState
        {
            public Children children;
            public RishString searchString;
        }
    }
}