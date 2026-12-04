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
    public class MassWeaponDeletion : BatchAction
    {
        [ReadOnly]
        public string[] WeaponsToDelete =
        {
            "Ferralith Shortsword", "Ferralith Claymore", "Ferralith Mace", "Ferralith Spear & Shield"
        };

        protected override string Description =>
            "Deletes all tiered content of weapons listed. Specifically, the Item, Equipment, Weapon, Crafting, and ItemList entries associated with each armor. The tier 1 Common versions of each will be left intact. " +
            "If you want to edit this list, then edit this script in a code editor.";

        private int _deleteCount;

        protected override void Execute()
        {
            StaticDataCache.RefreshAll();

            var yes = EditorUtility.DisplayDialog("Mass Delete", "Are you sure you want to delete all of these weapons?",
                "Yes", "Cancel");
            if (!yes)
            {
                return;
            }

            _deleteCount = 0;

            foreach (var w in WeaponsToDelete)
            {
                var weaponItem = StaticDataCache<Item>.Get().FirstOrDefault(i => i.itemName == w);
                if (weaponItem != null)
                {
                    Delete(weaponItem);
                }
            }

            Debug.Log($"Deleted {_deleteCount} entries.");
        }

        private void Delete(Item baseWeaponItem)
        {
            var settings = StaticDataHelper.LoadGlobal<WeaponFunnelUpSettings>();

            var itemNames = settings.tiers.Select((t, i) => settings.GetUpgradedName(i + 1, baseWeaponItem.itemName)).ToList();

            var items = StaticDataCache<Item>.Get().Where(i => itemNames.Contains(i.itemName) && ShouldBeDeleted(i)).ToList();
            var weapons = StaticDataCache<Weapon>.Get().Where(w => items.Contains(w.item)).ToList();
            var equipment = StaticDataCache<Equipment>.Get().Where(eq => items.Contains(eq.item)).ToList();
            var recipes = StaticDataCache<Crafting>.Get().Where(r => r.input.Any(st => items.Contains(st.item) || st.item == baseWeaponItem))
                .ToList();
            var itemListItems = recipes.Select(r => r.output.First().item).ToList();
            var itemLists = itemListItems.Select(i => i.itemList);

            foreach (var x in items)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(x));
                _deleteCount++;
            }

            foreach (var x in weapons)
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
        }

        private bool ShouldBeDeleted(Item item)
        {
            if (item.tier > 1)
                return true;

            return item.rarity != Rarity.Common;
        }
    }
}
#endif