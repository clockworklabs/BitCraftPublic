#if ODIN_INSPECTOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class BatchActionTemplate : BatchAction
    {
        protected override string Description => "Describe what this batch action does. Don't be lazy, edit this text!";

        protected override void Execute()
        {
            var counter = 0;

            foreach (var x in StaticDataCache<Crafting>.Get())
            {
                // Do something to each recipe here.

                // Mark anything changed as dirty so that they can be saved correctly.
                EditorUtility.SetDirty(x);
                counter++;
            }

            Debug.Log($"Done processing {counter} items.");
            AssetDatabase.SaveAssets();
        }
    }
}
#endif