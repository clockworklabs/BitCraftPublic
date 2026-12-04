using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

#if UNITY_EDITOR
using UnityEngine;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    public partial class ItemList
    {
        [Serializable]
        public struct Possibility
        {
            public float probability;

            [ListDrawerSettings(ShowFoldout = false), InlineButton("AddStack", SdfIconType.Plus, "")]
            public List<Stack> itemStacks;

#if UNITY_EDITOR && ODIN_INSPECTOR
            // Seems like the only way we can pass an InspectorProperty is by making this method static?
            public static string GetListLabel(InspectorProperty prop)
            {
                var thisObj = (Possibility)prop.ValueEntry.WeakSmartValue;
                float actualProbability = 1.0f;
                var parentListProp = prop.FindParent(parent => parent.ValueEntry.WeakSmartValue is List<Possibility>, false);
                if (parentListProp != null)
                {
                    var parentList = parentListProp.ValueEntry.WeakSmartValue as List<Possibility>;
                    float totalProbability = parentList?.Sum(roll => roll.probability) ?? 1.0f;
                    actualProbability = thisObj.probability / totalProbability;
                }

                return thisObj.itemStacks is { Count: > 0 } ? 
                    $"[{actualProbability * 100:0.0}%] {string.Join(", ", thisObj.itemStacks)}" : 
                    $"[{actualProbability * 100:0.0}%] -Nothing-";
            }

            private void AddStack()
            {
                itemStacks.Add(new Stack {quantity = 1});
            }
#endif
        }

        private List<ItemListPossibility> PossibilitiesToSats()
        {
            return possibilities.Select(p => new ItemListPossibility()
            {
                Probability = p.probability,
                Items = ItemAndQuantityToSats(p.itemStacks)
            }).ToList();
        }

        private List<ItemStack> ItemAndQuantityToSats(List<Stack> itemStacks)
        {
            return itemStacks.Select(stack => stack.ToSats()).ToList();
        }
    }
}