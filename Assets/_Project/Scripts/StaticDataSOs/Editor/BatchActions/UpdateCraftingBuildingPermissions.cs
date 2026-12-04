#if ODIN_INSPECTOR
using System.Linq;
using BitCraft.Spacetime;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class UpdateCraftingBuildingPermissions : BatchAction
    {
        protected override string Description => "Updates the interact permissions of all buildings with the Crafting category to All.";

        protected override void Execute()
        {
            var counter = 0;

            foreach (var x in StaticDataCache<Building>.Get().Where(x => x.BuildingCategories.Contains(BuildingCategory.Crafting)))
            {
                x.interactPermission = BuildingInteractionLevel.All;
                EditorUtility.SetDirty(x);
                counter++;
            }

            Debug.Log($"Updated permissions for {counter} buildings.");
            AssetDatabase.SaveAssets();
        }
    }
}
#endif