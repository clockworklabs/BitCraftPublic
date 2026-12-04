#if ODIN_INSPECTOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class HideCraftingRecipesWithKnowledgeReq : BatchAction
    {
        public SecondaryKnowledge artOfCheating;

        protected override string Description => "Sets hideWithoutRequiredKnowledge to false on crafting recipes with art of cheating as a knowledge requirement.";

        protected override void Execute()
        {
            var counter = 0;

            foreach (var x in StaticDataCache<Crafting>.Get())
            {
                if (x.requiredKnowledges?.Contains(artOfCheating) ?? false)
                {
                    x.hideWithoutRequiredKnowledge = true;
                    EditorUtility.SetDirty(x);
                }

                counter++;
            }

            Debug.Log($"Done processing {counter} items.");
            AssetDatabase.SaveAssets();
        }
    }
}
#endif