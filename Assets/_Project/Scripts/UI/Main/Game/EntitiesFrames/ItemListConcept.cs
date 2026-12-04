using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ItemListConcept : RishElement<ItemListConceptProps>
    {
        private List<ItemListOutput> Outputs { get; } = new();

        protected override Element Render() => ItemListDesc.TryReduceList(Props.itemListId, false, Outputs)
            ? ItemListGrid.Create(
                colsCount: Props.colsCount,
                items: Outputs,
                selectable: Props.selectable,
                advancedAction: SappyProps.AdvancedAction)
            : Element.Null;
    }

    [RishValueType]
    public struct ItemListConceptProps
    {
        public int? colsCount;
        
        public int itemListId;
        public bool selectable;

        public Action<ItemType, int> advancedAction; //Needed for compendium navigation
    }
}