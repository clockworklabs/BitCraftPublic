#if ODIN_INSPECTOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace BitCraft.StaticData
{
    public class MassToolDeletion : BatchAction
    {
        protected override string Description => "Deletes all tiered content of the ToolTypes specified. Specifically, the Item, Tool, Equipment, Crafting, and ItemList entries associated with each tool item.";

        [ValueDropdown(nameof(GetAllToolTypes), IsUniqueList = true, DrawDropdownForListElements = false)]
        public List<ToolType> toolsToDelete;

        private int _deleteCount;

        protected override void Execute()
        {
            StaticDataCache.RefreshAll();

            var yes = EditorUtility.DisplayDialog("Mass Delete", "Are you sure you want to delete all of these tool types?", "Yes", "Cancel");
            if (!yes)
            {
                return;
            }

            _deleteCount = 0;

            foreach (var toolType in toolsToDelete)
            {
                Delete(toolType);
            }

            Debug.Log($"Deleted {_deleteCount} entries.");
        }

        private void Delete(ToolType toolToDelete)
        {
            var settings = StaticDataHelper.LoadGlobal<ToolFunnelUpSettings>();
            var tools = StaticDataCache<Tool>.Get().Where(t => t.toolType == toolToDelete)
                .Where(t => settings.tiers.Any(tier => t.DisplayName.Contains(tier.name)))
                .ToList();
            var items = tools.Select(t => t.item).ToList();
            var equipment = StaticDataCache<Equipment>.Get().Where(eq => items.Contains(eq.item)).ToList();
            var recipes = StaticDataCache<Crafting>.Get().Where(r => r.input.Any(st => items.Contains(st.item))).ToList();
            var itemListItems = recipes.Select(r => r.output.First().item).ToList();
            var itemLists = itemListItems.Select(i => i.itemList);
            var weapons = StaticDataCache<Weapon>.Get().Where(w => items.Contains(w.item)).ToList();

            foreach (var x in tools)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(x));
                _deleteCount++;
            }

            foreach (var x in items)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(x));
                _deleteCount++;
            }

            foreach (var x in equipment)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(x));
                _deleteCount++;
            }

            foreach (var x in recipes)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(x));
                _deleteCount++;
            }

            foreach (var x in itemListItems)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(x));
                _deleteCount++;
            }

            foreach (var x in itemLists)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(x));
                _deleteCount++;
            }

            foreach (var x in weapons)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(x));
                _deleteCount++;
            }
        }

        private IEnumerable GetAllToolTypes()
        {
            return StaticDataCache<ToolType>.Get();
        }
    }
}
#endif