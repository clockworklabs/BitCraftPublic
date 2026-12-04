#if ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class UpdateTier9and10Names : BatchAction
    {

        public int TierToReplace = 0;
        public string TextToReplace = "";
        public string TextToReplaceWith = "";
        public string NameComp = "";

        protected override string Description => "Edit Names";

        protected override void Execute()
        {
            var counter = 0;


            foreach (var x in StaticDataCache<Item>.Get())
            {
                NameComp = x.itemName;

                // Do something to each recipe here.
                if (NameComp.Contains(TextToReplace) && x.tier == TierToReplace)
                {
                    x.itemName = NameComp.Replace(TextToReplace, TextToReplaceWith);
                    Debug.Log($"tested");
                    EditorUtility.SetDirty(x);
                }

                // Mark anything changed as dirty so that they can be saved correctly.                
                counter++;
            }


            Debug.Log($"Done processing {counter} items.");
            AssetDatabase.SaveAssets();

        }

    }
}
#endif