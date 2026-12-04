#if ODIN_INSPECTOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class FoodSatiationShift : BatchAction
    {
        public int MinHunger = 1;
        public int MaxHunger = 10;
        public int SetHunger;

        protected override string Description => "Sets the Hunger value of any Food to the SetHunger value if its hunger falls between the MinHunger and MaxHunger values, inclusive.";
        protected override void Execute()
        {
            var counter = 0;

            foreach (var x in StaticDataCache<Food>.Get())
            {
                if (x.hunger >= MinHunger && x.hunger <= MaxHunger)
                {
                    x.hunger = SetHunger;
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