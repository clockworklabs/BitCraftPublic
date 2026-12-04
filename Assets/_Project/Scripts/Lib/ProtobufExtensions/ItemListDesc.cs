using System.Collections.Generic;
using System.Linq;
using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class ItemListDesc
    {
        public static ItemListDesc Get(int id) => SpacetimeService.conn.Db.ItemListDesc.Id.Find(id);
        
        public static bool TryGet(int id, out ItemListDesc result)
        {
            result = Get(id);
            return result != null;
        }
        
        public bool TryReduceList(bool includeQuantity, List<ItemListOutput> outputs) => TryReduceList(this, includeQuantity, outputs);
        public bool TryReduceList(bool includeQuantity, out List<ItemListOutput> outputs)
        {
            outputs = new List<ItemListOutput>();
            return TryReduceList(this, includeQuantity, outputs);
        }
        public static bool TryReduceList(int itemListId, bool includeQuantity, out List<ItemListOutput> outputs)
        {
            outputs = new List<ItemListOutput>();
            return TryReduceList(Get(itemListId), includeQuantity, outputs);
        }
        public static bool TryReduceList(int itemListId, bool includeQuantity, List<ItemListOutput> outputs) => TryReduceList(Get(itemListId), includeQuantity, outputs);
        public static bool TryReduceList(ItemListDesc desc, bool includeQuantity, out List<ItemListOutput> outputs)
        {
            outputs = new List<ItemListOutput>();
            return TryReduceList(desc, includeQuantity, outputs);
        }
        public static bool TryReduceList(ItemListDesc desc, bool includeQuantity, List<ItemListOutput> outputs)
        {
            if (desc == null) return false;
            
            outputs.Clear();
            ReduceList(desc, includeQuantity, outputs);
            if (includeQuantity)
            {
                FixQuantities(desc, outputs);
            }

            return true;
        }
        private static void ReduceList(ItemListDesc desc, bool includeQuantity, List<ItemListOutput> outputs)
        {
            foreach(var possibility in desc.Possibilities)
            {
                foreach (var item in possibility.Items)
                {
                    if (item.ItemType is ItemType.Item && ItemDesc.TryGet(item.ItemId, out var itemDesc) && TryGet(itemDesc.ItemListId, out var otherDesc))
                    {
                        ReduceList(otherDesc, includeQuantity, outputs);
                        continue;
                    }
                
                    var index = outputs.FindIndex(v => v.id == item.ItemId && v.type == item.ItemType);
                
                    if (index >= 0)
                    {
                        if (includeQuantity)
                        {
                            var output = outputs[index];
                            var currentQuantity = output.quantity.Value;
                            output.quantity = new QuantityRange(Mathf.Min(item.Quantity, currentQuantity.min), Mathf.Max(item.Quantity, currentQuantity.max));
                            outputs[index] = output;
                        }
                    }
                    else
                    {
                        outputs.Add(new ItemListOutput
                        {
                            id = item.ItemId,
                            type = item.ItemType,
                            quantity = includeQuantity ? item.Quantity : null,
                        });
                    }
                }
            }
        }
        private static void FixQuantities(ItemListDesc desc, List<ItemListOutput> outputs)
        {
            for(int i = 0, n = outputs.Count; i < n; i++)
            {
                var output = outputs[i];
                if (!desc.IsAGuaranteedDrop(output.id, output.type))
                {
                    var quantity = output.quantity.Value;
                    output.quantity = new QuantityRange(0, quantity.max);
                    outputs[i] = output;
                }
            }
            
        }
        public bool IsAGuaranteedDrop(int id, ItemType type)
        {
            foreach (var possibility in Possibilities)
            {
                if (possibility.Drops(id, type)) continue;
                return false;
            }

            return true;
        }
    }
    
    public struct ItemListOutput
    {
        public int id;
        public ItemType type;
        public QuantityRange? quantity;
    }
}