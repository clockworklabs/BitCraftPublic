using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    public partial class ChestRarity
    {
        [Serializable]
        public struct Possibility
        {
            public LootRarity rarity;
            public float chance;
            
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
                    float totalProbability = parentList?.Sum(roll => roll.chance) ?? 1.0f;
                    actualProbability = thisObj.chance / totalProbability;
                }

                return thisObj.rarity != null ? 
                    $"[{actualProbability * 100:0.0}%] {thisObj.rarity.DisplayName}" : 
                    $"[{actualProbability * 100:0.0}%] === Null Rarity ===";
            }
#endif

            public ChestLootRarity ToSats()
            {
                return new ChestLootRarity
                {
                    Rarity = rarity.id,
                    Probability = chance
                };
            }
        }
    }
}