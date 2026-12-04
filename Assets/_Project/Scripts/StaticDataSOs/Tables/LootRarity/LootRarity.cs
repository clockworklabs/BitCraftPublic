using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class LootRarity : StaticDataScriptableObject<LootRarityDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string rarityName;

        public override string DisplayName => rarityName;

        protected override LootRarityDesc ToSats()
        {
            return new LootRarityDesc
            {
                Id = id,
                Name = rarityName
            };
        }

        public override Action<List<LootRarityDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportLootRarityDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_loot_rarity_desc";
        }

        public override object GetPrimaryKey(LootRarityDesc sat)
        {
            return sat.Id;
        }

    }
}



