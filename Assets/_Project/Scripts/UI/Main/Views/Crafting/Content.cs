using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        private partial class Content : RishElement<ContentProps, ContentState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetBuildingId(BuildingState.Get(Props.entityId)?.Description?.Id ?? 0);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!BuildingDesc.TryGet(State.buildingId, out var building))
                {
                    return Element.Null;
                }

                var functions = building.Functions;
                var n = functions?.Count ?? 0;
                if (n <= 0)
                {
                    return Element.Null;
                }

                var tabs = new RishList<SmallTab>();

                var inventoriesCount = -1;
                for (var i = 0; i < n; i++)
                {
                    var function = functions[i];
                    if (function == null)
                    {
                        continue;
                    }

                    var inventoryIndex = function.HasInventory() ? ++inventoriesCount : -1;

                    tabs.Add(new SmallTab
                    {
                        title = BuildingTypeDesc.Get(function.FunctionType).Name,
                        // subtitle = $"Tier {function.Level} | 00/00",
                        // content = inventoryIndex >= 0 ? PassiveCraftingInterior.Create(entityId: props.entityId, functionType: function.FunctionType, inventoryIndex: inventoryIndex) : ActiveCraftingInterior.Create(entityId: props.entityId, functionType: function.FunctionType)
                        content = Interior.Create(
                            entityId: Props.entityId,
                            functionType: function.FunctionType,
                            inventoryIndex: inventoryIndex,
                            onOverlay: OnOverlay)
                    });
                }

                if (tabs.Count == 1)
                {
                    return tabs[0].content;
                }

                return SmallTabsAutoNavigator.Create(gap: 3, tabs: tabs);
            }

            private void OnOverlay(Element value) => Props.onOverlay?.Invoke(value);
        }

        [RishValueType]
        public struct ContentProps
        {
            public ulong entityId;

            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct ContentState
        {
            public int buildingId;
        }
    }
}