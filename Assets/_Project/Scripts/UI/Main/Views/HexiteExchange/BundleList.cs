using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class BundleList : RishElement<BundleListProps>
        {
            private Dictionary<int, int> Quantities { get; } = new();

            protected override Element Render()
            {
                Quantities.Clear();
                foreach (var id in Props.ids)
                {
                    var currentQuantity = Quantities.GetValueOrDefault(id, 0);
                    Quantities[id] = currentQuantity + 1;
                }
                var children = new RishList<ColData>();
                foreach (var (id, quantity) in Quantities)
                {
                    if (CollectibleDesc.TryGet(id, out _))
                    {
                        children.Add(BundleItem.Create(
                            key: (ulong)id,
                            id: id,
                            quantity: quantity,
                            action: SappyProps.OnSelection,
                            selectable: Props.selectable.Contains(id),
                            selected: Props.selected.Contains(id)));
                    }
                }

                return SelectorContext.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "overflow-hidden"
                    },
                    children: VScrollView.Create(
                        className: "flex-grow-1",
                        children: Roots.Grid.Create(
                            xs: 7,
                            xsGutter: Spacer.V1().GetSizeInPixels(),
                            cols: children)));
            }
        }

        [RishValueType]
        public struct BundleListProps
        {
            public RishList<int> ids;
            public RishList<int> selectable;
            public RishList<int> selected;

            public Action<int> onSelection;
        }
    }
}