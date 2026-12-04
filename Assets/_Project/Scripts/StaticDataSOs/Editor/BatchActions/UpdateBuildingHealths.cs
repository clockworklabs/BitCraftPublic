#if ODIN_INSPECTOR
using JetBrains.Annotations;
using Sirenix.Utilities;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BitCraft.StaticData
{
    public class UpdateBuildingHealths : BatchAction
    {
        public int LowerHealthSelect = 0;
        public int UpperHealthSelect = 0;
        public int NewHealth = 0;
        public int IgnoreDefenseAbove = 0;
        public float TierMultiplier = 0;
        private int HealthAddition = 0;
        private int Tier = 1;

        protected override string Description => "Updates the health of all buildings which meets the criteria.";

        protected override void Execute()
        {
            var counter = 0;

            foreach (var x in StaticDataCache<Building>.Get())
            {
                if (x.BuildingCategories.Contains(Spacetime.BuildingCategory.Crafting) || x.BuildingCategories.Contains(Spacetime.BuildingCategory.Storage))
                {
                    if (x.Tier >= 1)
                    {
                        Tier = x.Tier;
                        if (x.maxHealth > LowerHealthSelect & x.maxHealth < UpperHealthSelect & x.defenseLevel < IgnoreDefenseAbove)
                        {
                            x.maxHealth = (NewHealth + (int)(NewHealth * (Tier * TierMultiplier)));
                            EditorUtility.SetDirty(x);
                        }

                    }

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