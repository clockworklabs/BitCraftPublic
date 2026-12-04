using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class LootTable : StaticDataScriptableObject<LootTableDesc>
    {
        [StaticDataFilterable, Required]
        public LootRarity rarity;

        [ListDrawerSettings(ListElementLabelName = "GetListLabel")]
        public List<StackAndChance> loot;

        public override string DisplayName => rarity != null ? rarity.DisplayName : "=== Null Rarity ===";

        protected override LootTableDesc ToSats()
        {
            return new LootTableDesc
            {
                Id = id,
                LootRarity = rarity.id,
                LootItemStacks = loot?.Where(l => l.chance > 0) // Server cleared 0 chance items previously.
                    .Select(s => s.ToSats()).ToList() ?? new List<ProbabilisticItemStack>()
            };
        }

        public override Action<List<LootTableDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportLootTableDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_loot_table_desc";
        }

        public override object GetPrimaryKey(LootTableDesc sat)
        {
            return sat.Id;
        }

    }
}



