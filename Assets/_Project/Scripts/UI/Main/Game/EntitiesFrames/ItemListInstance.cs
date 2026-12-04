using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.Events;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ItemListInstance : RishElement<ItemListInstanceProps>
    {
        private List<ItemListOutput> Outputs { get; } = new();

        protected override Element Render()
        {
            if (ItemListDesc.TryReduceList(Props.itemListId, true, Outputs))
            {
                for(int i = 0, n = Outputs.Count; i < n; i++)
                {
                    var output = Outputs[i];
                    output.quantity *= Props.quantity;
                    Outputs[i]  = output;
                }

                return ItemListGrid.Create(
                    colsCount: Props.colsCount,
                    items: Outputs,
                    selectable: Props.selectable,
                    advancedAction: SappyProps.AdvancedAction);
            }
            
            return Element.Null;
        }
    }

    [RishValueType]
    public struct ItemListInstanceProps
    {
        public int? colsCount;
        
        public int itemListId;
        public bool disabled;
        public bool error;
        public bool selectable;
        public QuantityRange quantity;

        public Action<ItemType, int> advancedAction; //Needed for compendium navigation
    }
}