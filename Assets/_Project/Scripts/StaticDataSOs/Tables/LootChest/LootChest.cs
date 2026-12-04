using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public class LootChest : StaticDataScriptableObject<LootChestDesc>, InteriorToolAsset
    {
        [StaticDataFilterable, RenameAssetField]
        public string chestName;

        [Required, StaticDataFilterable]
        public ChestRarity rarity;

        public string prefabAddress;

        [LabelText("Get LootTables from"), ToggleButtons("Rarity", "Explicit")]
        [OnValueChanged(nameof(GenerateAutoLootTable)), HorizontalGroup("Loot")]
        public bool autoGenTables = false;

        [HideIf(nameof(autoGenTables)), ListDrawerSettings(ShowFoldout = false), HorizontalGroup("Loot")]
        public List<LootTable> lootTables;

        [ShowIf(nameof(autoGenTables)), ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
        [LabelText("Loot Tables"), ShowInInspector, HorizontalGroup("Loot")]
        public List<LootTable> AutoLootTable { get; private set; }

        public override string DisplayName => chestName;

        int InteriorToolAsset.Id => this.id;
        string InteriorToolAsset.iconAssetName => "Sprites/GeneratedIcons/Other/Buildings/Storage/ChestSmallT1";

        string InteriorToolAsset.prefabAssetName => this.prefabAddress;

        protected override LootChestDesc ToSats()
        {
            return new LootChestDesc
            {
                Id = id,
                Name = chestName,
                ChestRarity = rarity.id,
                PrefabAddress = prefabAddress,
                LootTables = autoGenTables ? GetAutoLootTables().Select(t => t.id).ToList() :
                    lootTables?.Select(t => t.id).ToList() ?? new List<int>()
            };
        }

        public override Action<List<LootChestDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportLootChestDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_loot_chest_desc";
        }


        [OnInspectorInit]
        private void GenerateAutoLootTable()
        {
#if UNITY_EDITOR
            if (!autoGenTables)
            {
                return;
            }

            AutoLootTable = GetAutoLootTables().ToList();
#endif
        }

        private IEnumerable<LootTable> GetAutoLootTables()
        {
#if UNITY_EDITOR
            return rarity.possibilities
                .Select(p => p.rarity)
                .SelectMany(r => StaticDataCache<LootTable>.Get().Where(t => t.rarity == r));
#else
            Debug.LogError("You shouldn't be calling this outside of the editor!");
            return null;
#endif
        }

        public override object GetPrimaryKey(LootChestDesc sat)
        {
            return sat.Id;
        }

    }
}



