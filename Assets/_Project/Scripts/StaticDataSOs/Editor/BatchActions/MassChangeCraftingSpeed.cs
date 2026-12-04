#if ODIN_INSPECTOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class MassChangeCraftingSpeed : BatchAction
    {
        public float newTime;

        protected override string Description => "Sets the crafting time required of all Crafting recipes to the value specified.";

        protected override void Execute()
        {
            var counter = 0;

            foreach (var x in StaticDataCache<Crafting>.Get())
            {
                // Do something to each recipe here.

                // Mark anything changed as dirty so that they can be saved correctly.
                if (x.isPassive == false)
                {
                    x.timeRequired = newTime;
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