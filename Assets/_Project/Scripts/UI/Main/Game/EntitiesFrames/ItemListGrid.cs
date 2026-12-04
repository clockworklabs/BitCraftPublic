using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ItemListGrid : RishElement<ItemListGridProps>
    {
        private const float ColWidth = 100;

        protected override Element Render()
        {
            var cols = new RishList<ColData>();
            foreach (var item in Props.items)
            {
                cols.Add(item.type switch
                {
                    ItemType.Item => new ColData
                    {
                        xs = 1,
                        children = item.quantity.HasValue
                            ? ItemInstance.Create(
                                id: item.id,
                                quantity: item.quantity.Value,
                                error: Props.error,
                                disabled: Props.disabled,
                                selectable: Props.selectable,
                                advancedAction: SappyProps.AdvancedAction)
                            : ItemConcept.Create(
                                id: item.id,
                                error: Props.error,
                                disabled: Props.disabled,
                                selectable: Props.selectable,
                                advancedAction: SappyProps.AdvancedAction)
                    },
                    ItemType.Cargo => new ColData
                    {
                        xs = 2,
                        children = item.quantity.HasValue
                            ? CargoInstance.Create(
                                id: item.id,
                                quantity: item.quantity.Value,
                                error: Props.error,
                                disabled: Props.disabled,
                                selectable: Props.selectable,
                                advancedAction: SappyProps.AdvancedAction)
                            : CargoConcept.Create(
                                id: item.id,
                                selectable: Props.selectable,
                                advancedAction: SappyProps.AdvancedAction)
                    },
                });
            }
            if (Props.colsCount.HasValue)
            {
                var colsCount = Mathf.Min(Props.colsCount.Value, Props.items.Count);
                return ResponsiveContext.Create(
                    style: new Style
                    {
                        width = ColWidth * colsCount,
                    },
                    children: Roots.Grid.Create(
                        xs: colsCount,
                        xsGutter: Spacer.V1().GetSizeInPixels(),
                        cols: cols));
            }

            var children = new Children();
            foreach (var col in cols)
            {
                children.Add(col.children);
            }
            
            return HStack.Create(className: "flex-wrap", gap: 1, children: children);
        }
    }

    [RishValueType]
    public struct ItemListGridProps
    {
        public int? colsCount;
        public RishList<ItemListOutput> items;
        public bool disabled;
        public bool error;
        public bool selectable;
        public Action<ItemType, int> advancedAction;
    }
}